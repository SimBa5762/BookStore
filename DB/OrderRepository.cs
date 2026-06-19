using bookstore.Models;
using bookstore.Models.Entities;
using bookstore.Models.Enums;
using bookstore.Services;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class OrderRepository
{
    public static List<Order> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT OrderID, ShiftID, OrderDate, TotalAmount, PaymentMethod, Status
            FROM Orders
            ORDER BY OrderDate DESC
            """;

        var orders = new List<Order>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            orders.Add(MapOrder(reader));

        return orders;
    }

    public static List<OrderItem> GetAllItems()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT OrderItemID, OrderID, BookID, Quantity, PriceAtSale, CostAtSale, Subtotal
            FROM OrderItems
            """;

        var items = new List<OrderItem>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            items.Add(MapOrderItem(reader));

        return items;
    }

    public static Order? GetById(int orderId)
    {
        using var connection = DbManager.OpenConnection();

        var order = LoadOrder(connection, orderId);
        if (order is null)
            return null;

        order.Items = LoadOrderItems(connection, orderId);
        return order;
    }

    public static int Save(Order order)
    {
        using var connection = DbManager.OpenConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            var orderId = InsertOrder(connection, transaction, order);
            foreach (var item in order.Items)
                InsertOrderItem(connection, transaction, orderId, item);

            transaction.Commit();
            order.OrderId = orderId;
            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public static void ReviseOrder(int orderId, IReadOnlyList<CartItem> newCartItems, int userId)
    {
        using var connection = DbManager.OpenConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            var order = LoadOrder(connection, orderId, transaction)
                ?? throw new InvalidOperationException($"Чек №{orderId} не знайдено.");

            if (order.Status is OrderStatus.Cancelled)
                throw new InvalidOperationException("Неможливо змінити скасований чек.");

            var oldItems = LoadOrderItems(connection, orderId, transaction);
            var oldByBook = oldItems.ToDictionary(i => i.BookId);
            var newByBook = newCartItems.GroupBy(i => i.BookId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

            foreach (var old in oldItems)
            {
                var newQty = newByBook.GetValueOrDefault(old.BookId, 0);
                var delta = newQty - old.Quantity;

                if (delta < 0)
                {
                    var returnQty = -delta;
                    RestoreStock(connection, transaction, old.BookId, returnQty);
                    LogInventoryChange(connection, transaction, old.BookId, userId, returnQty, "Refund", $"Коригування чека №{orderId}");
                }
                else if (delta > 0)
                {
                    ReduceStockForRevision(connection, transaction, old.BookId, delta);
                    LogInventoryChange(connection, transaction, old.BookId, userId, -delta, "Sale", $"Коригування чека №{orderId}");
                }
            }

            foreach (var pair in newByBook.Where(p => !oldByBook.ContainsKey(p.Key)))
            {
                ReduceStockForRevision(connection, transaction, pair.Key, pair.Value);
                LogInventoryChange(connection, transaction, pair.Key, userId, -pair.Value, "Sale", $"Додано до чека №{orderId}");
            }

            using (var deleteCmd = connection.CreateCommand())
            {
                deleteCmd.Transaction = transaction;
                deleteCmd.CommandText = "DELETE FROM OrderItems WHERE OrderID = @orderId";
                deleteCmd.Parameters.AddWithValue("@orderId", orderId);
                deleteCmd.ExecuteNonQuery();
            }

            decimal total = 0;
            foreach (var cartItem in newCartItems)
            {
                var subtotal = cartItem.UnitPrice * cartItem.Quantity;
                total += subtotal;

                using var insertCmd = connection.CreateCommand();
                insertCmd.Transaction = transaction;
                insertCmd.CommandText = """
                    INSERT INTO OrderItems (OrderID, BookID, Quantity, PriceAtSale, CostAtSale, Subtotal)
                    VALUES (@orderId, @bookId, @quantity, @priceAtSale, @costAtSale, @subtotal)
                    """;
                insertCmd.Parameters.AddWithValue("@orderId", orderId);
                insertCmd.Parameters.AddWithValue("@bookId", cartItem.BookId);
                insertCmd.Parameters.AddWithValue("@quantity", cartItem.Quantity);
                insertCmd.Parameters.AddWithValue("@priceAtSale", cartItem.UnitPrice);
                insertCmd.Parameters.AddWithValue("@costAtSale", cartItem.CostPrice);
                insertCmd.Parameters.AddWithValue("@subtotal", subtotal);
                insertCmd.ExecuteNonQuery();
            }

            var status = total <= 0
                ? OrderStatus.Refunded
                : newCartItems.Count == 0 ? OrderStatus.Refunded : OrderStatus.Completed;

            UpdateOrderTotal(connection, transaction, orderId, total, status);
            transaction.Commit();

            AppDataService.RefreshOrdersCache();
            AppDataService.RefreshBooksCache();
            AppDataService.RefreshInventoryLogsCache();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Повернення товару з чека: зменшує кількість у позиції або видаляє рядок,
    /// перераховує суму чека та повертає товар на склад.
    /// </summary>
    public static void RefundItem(int orderId, int orderItemId, int quantityToReturn, int userId)
    {
        if (quantityToReturn < 1)
            throw new ArgumentException("Кількість для повернення має бути більше нуля.", nameof(quantityToReturn));

        using var connection = DbManager.OpenConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            var order = LoadOrder(connection, orderId, transaction)
                ?? throw new InvalidOperationException($"Чек №{orderId} не знайдено.");

            if (order.Status is OrderStatus.Cancelled or OrderStatus.Refunded)
                throw new InvalidOperationException("Повернення для скасованого або повністю поверненого чека неможливе.");

            var item = LoadOrderItem(connection, orderItemId, transaction)
                ?? throw new InvalidOperationException("Позицію в чеку не знайдено.");

            if (item.OrderId != orderId)
                throw new InvalidOperationException("Позиція не належить до вказаного чека.");

            if (quantityToReturn > item.Quantity)
                throw new InvalidOperationException($"Неможливо повернути {quantityToReturn} од. — у чеку лише {item.Quantity}.");

            if (quantityToReturn == item.Quantity)
                DeleteOrderItem(connection, transaction, orderItemId);
            else
                UpdateOrderItemQuantity(connection, transaction, item, item.Quantity - quantityToReturn);

            RestoreStock(connection, transaction, item.BookId, quantityToReturn);
            LogInventoryRefund(connection, transaction, item.BookId, userId, quantityToReturn, orderId);

            var remainingItems = LoadOrderItems(connection, orderId, transaction);
            var newTotal = remainingItems.Sum(i => i.Subtotal);
            var newStatus = remainingItems.Count == 0
                ? OrderStatus.Refunded
                : OrderStatus.PartiallyRefunded;

            UpdateOrderTotal(connection, transaction, orderId, newTotal, newStatus);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static Order? LoadOrder(SqliteConnection connection, int orderId, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT OrderID, ShiftID, OrderDate, TotalAmount, PaymentMethod, Status
            FROM Orders
            WHERE OrderID = @orderId
            """;
        command.Parameters.AddWithValue("@orderId", orderId);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return MapOrder(reader);
    }

    private static OrderItem? LoadOrderItem(SqliteConnection connection, int orderItemId, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT OrderItemID, OrderID, BookID, Quantity, PriceAtSale, CostAtSale, Subtotal
            FROM OrderItems
            WHERE OrderItemID = @orderItemId
            """;
        command.Parameters.AddWithValue("@orderItemId", orderItemId);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapOrderItem(reader) : null;
    }

    private static List<OrderItem> LoadOrderItems(SqliteConnection connection, int orderId, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT oi.OrderItemID, oi.OrderID, oi.BookID, oi.Quantity,
                   oi.PriceAtSale, oi.CostAtSale, oi.Subtotal,
                   b.Title, b.ISBN
            FROM OrderItems oi
            INNER JOIN Books b ON b.BookID = oi.BookID
            WHERE oi.OrderID = @orderId
            ORDER BY oi.OrderItemID
            """;
        command.Parameters.AddWithValue("@orderId", orderId);

        var items = new List<OrderItem>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var item = MapOrderItem(reader);
            item.Book = new Book
            {
                BookId = reader.GetInt32(2),
                Title = reader.GetString(7),
                Isbn = reader.IsDBNull(8) ? null : reader.GetString(8)
            };
            items.Add(item);
        }

        return items;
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

    private static void DeleteOrderItem(SqliteConnection connection, SqliteTransaction transaction, int orderItemId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM OrderItems WHERE OrderItemID = @orderItemId";
        command.Parameters.AddWithValue("@orderItemId", orderItemId);
        command.ExecuteNonQuery();
    }

    private static void UpdateOrderItemQuantity(SqliteConnection connection, SqliteTransaction transaction, OrderItem item, int newQuantity)
    {
        var newSubtotal = item.PriceAtSale * newQuantity;
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE OrderItems
            SET Quantity = @quantity, Subtotal = @subtotal
            WHERE OrderItemID = @orderItemId
            """;
        command.Parameters.AddWithValue("@quantity", newQuantity);
        command.Parameters.AddWithValue("@subtotal", newSubtotal);
        command.Parameters.AddWithValue("@orderItemId", item.OrderItemId);
        command.ExecuteNonQuery();
    }

    private static void UpdateOrderTotal(SqliteConnection connection, SqliteTransaction transaction, int orderId, decimal total, OrderStatus status)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Orders
            SET TotalAmount = @total, Status = @status
            WHERE OrderID = @orderId
            """;
        command.Parameters.AddWithValue("@total", total);
        command.Parameters.AddWithValue("@status", status.ToString());
        command.Parameters.AddWithValue("@orderId", orderId);
        command.ExecuteNonQuery();
    }

    private static void RestoreStock(SqliteConnection connection, SqliteTransaction transaction, int bookId, int quantity)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Books
            SET StockQuantity = StockQuantity + @quantity
            WHERE BookID = @bookId
            """;
        command.Parameters.AddWithValue("@quantity", quantity);
        command.Parameters.AddWithValue("@bookId", bookId);
        command.ExecuteNonQuery();
    }

    private static void ReduceStockForRevision(SqliteConnection connection, SqliteTransaction transaction, int bookId, int quantity)
    {
        var currentStock = GetRevisionStock(connection, transaction, bookId);
        if (currentStock < quantity)
            throw new InvalidOperationException($"Недостатній залишок на складі для книги №{bookId}.");

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE Books SET StockQuantity = StockQuantity - @quantity WHERE BookID = @bookId";
        command.Parameters.AddWithValue("@quantity", quantity);
        command.Parameters.AddWithValue("@bookId", bookId);
        command.ExecuteNonQuery();
    }

    private static int GetRevisionStock(SqliteConnection connection, SqliteTransaction transaction, int bookId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT StockQuantity FROM Books WHERE BookID = @bookId";
        command.Parameters.AddWithValue("@bookId", bookId);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void LogInventoryChange(SqliteConnection connection, SqliteTransaction transaction,
        int bookId, int userId, int quantityChange, string type, string reason)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO InventoryLogs (BookID, UserID, TransactionType, QuantityChange, Reason)
            VALUES (@bookId, @userId, @type, @quantity, @reason)
            """;
        command.Parameters.AddWithValue("@bookId", bookId);
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@type", type);
        command.Parameters.AddWithValue("@quantity", quantityChange);
        command.Parameters.AddWithValue("@reason", reason);
        command.ExecuteNonQuery();
    }

    private static void LogInventoryRefund(SqliteConnection connection, SqliteTransaction transaction, int bookId, int userId, int quantity, int orderId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO InventoryLogs (BookID, UserID, TransactionType, QuantityChange, Reason)
            VALUES (@bookId, @userId, 'Refund', @quantity, @reason)
            """;
        command.Parameters.AddWithValue("@bookId", bookId);
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@quantity", quantity);
        command.Parameters.AddWithValue("@reason", $"Повернення з чека №{orderId}");
        command.ExecuteNonQuery();
    }

    private static Order MapOrder(SqliteDataReader reader) => new()
    {
        OrderId = reader.GetInt32(0),
        ShiftId = reader.GetInt32(1),
        OrderDate = DateTime.Parse(reader.GetString(2)),
        TotalAmount = reader.GetDecimal(3),
        PaymentMethod = Enum.Parse<PaymentMethod>(reader.GetString(4)),
        Status = Enum.Parse<OrderStatus>(reader.GetString(5))
    };

    private static OrderItem MapOrderItem(SqliteDataReader reader) => new()
    {
        OrderItemId = reader.GetInt32(0),
        OrderId = reader.GetInt32(1),
        BookId = reader.GetInt32(2),
        Quantity = reader.GetInt32(3),
        PriceAtSale = reader.GetDecimal(4),
        CostAtSale = reader.GetDecimal(5),
        Subtotal = reader.GetDecimal(6)
    };
}
