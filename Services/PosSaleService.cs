using bookstore.DB;
using bookstore.Models;
using bookstore.Models.Entities;
using bookstore.Models.Enums;
using Microsoft.Data.Sqlite;

namespace bookstore.Services;

public static class PosSaleService
{
    public static int CompleteSale(int shiftId, PaymentMethod paymentMethod, IEnumerable<CartItem> cartItems, int userId)
    {
        var items = cartItems.ToList();
        if (items.Count == 0)
            throw new InvalidOperationException("Кошик порожній.");

        var order = new Order
        {
            ShiftId = shiftId,
            OrderDate = DateTime.Now,
            PaymentMethod = paymentMethod,
            Status = OrderStatus.Completed,
            Items = items.Select(i => new OrderItem
            {
                BookId = i.BookId,
                Quantity = i.Quantity,
                PriceAtSale = i.UnitPrice,
                CostAtSale = i.CostPrice,
                Subtotal = i.Subtotal
            }).ToList()
        };
        order.TotalAmount = order.Items.Sum(i => i.Subtotal);

        using var connection = DbManager.OpenConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            var orderId = InsertOrder(connection, transaction, order);

            foreach (var item in order.Items)
            {
                InsertOrderItem(connection, transaction, orderId, item);
                ReduceStock(connection, transaction, item.BookId, item.Quantity);
                LogSale(connection, transaction, item.BookId, userId, item.Quantity, orderId);
            }

            transaction.Commit();
            order.OrderId = orderId;

            AppDataService.RefreshOrdersCache();
            AppDataService.RefreshBooksCache();
            AppDataService.RefreshInventoryLogsCache();

            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static int InsertOrder(SqliteConnection connection, SqliteTransaction transaction, Order order)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Orders (ShiftID, OrderDate, TotalAmount, PaymentMethod, Status)
            VALUES (@shiftId, @orderDate, @totalAmount, @paymentMethod, @status);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("@shiftId", order.ShiftId);
        command.Parameters.AddWithValue("@orderDate", order.OrderDate);
        command.Parameters.AddWithValue("@totalAmount", order.TotalAmount);
        command.Parameters.AddWithValue("@paymentMethod", order.PaymentMethod.ToString());
        command.Parameters.AddWithValue("@status", order.Status.ToString());

        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void InsertOrderItem(SqliteConnection connection, SqliteTransaction transaction, int orderId, OrderItem item)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO OrderItems (OrderID, BookID, Quantity, PriceAtSale, CostAtSale, Subtotal)
            VALUES (@orderId, @bookId, @quantity, @priceAtSale, @costAtSale, @subtotal)
            """;
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@bookId", item.BookId);
        command.Parameters.AddWithValue("@quantity", item.Quantity);
        command.Parameters.AddWithValue("@priceAtSale", item.PriceAtSale);
        command.Parameters.AddWithValue("@costAtSale", item.CostAtSale);
        command.Parameters.AddWithValue("@subtotal", item.Subtotal);
        command.ExecuteNonQuery();
    }

    private static void ReduceStock(SqliteConnection connection, SqliteTransaction transaction, int bookId, int quantity)
    {
        var currentStock = GetCurrentStock(connection, transaction, bookId);
        if (currentStock < quantity)
            throw new InvalidOperationException($"Недостатній залишок на складі для книги №{bookId}.");

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Books
            SET StockQuantity = StockQuantity - @quantity
            WHERE BookID = @bookId
            """;
        command.Parameters.AddWithValue("@quantity", quantity);
        command.Parameters.AddWithValue("@bookId", bookId);
        command.ExecuteNonQuery();
    }

    private static int GetCurrentStock(SqliteConnection connection, SqliteTransaction transaction, int bookId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT StockQuantity FROM Books WHERE BookID = @bookId";
        command.Parameters.AddWithValue("@bookId", bookId);
        var result = command.ExecuteScalar();
        return result is null or DBNull ? 0 : Convert.ToInt32(result);
    }

    private static void LogSale(SqliteConnection connection, SqliteTransaction transaction, int bookId, int userId, int quantity, int orderId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO InventoryLogs (BookID, UserID, TransactionType, QuantityChange, Reason)
            VALUES (@bookId, @userId, 'Sale', @quantity, @reason)
            """;
        command.Parameters.AddWithValue("@bookId", bookId);
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@quantity", -quantity);
        command.Parameters.AddWithValue("@reason", $"Продаж — чек №{orderId}");
        command.ExecuteNonQuery();
    }
}
