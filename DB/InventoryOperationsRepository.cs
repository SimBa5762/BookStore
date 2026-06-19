using bookstore.Models;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class InventoryOperationsRepository
{
    public static void ReceiveGoods(int bookId, int quantity, decimal? newCostPrice, int userId)
    {
        if (quantity <= 0)
            throw new ArgumentException("Кількість має бути більше нуля.", nameof(quantity));

        using var connection = DbManager.OpenConnection();
        using var tx = connection.BeginTransaction();
        try
        {
            EnsureBookExists(connection, tx, bookId);

            using (var command = connection.CreateCommand())
            {
                command.Transaction = tx;
                command.CommandText = """
                    UPDATE Books
                    SET StockQuantity = StockQuantity + @quantity,
                        CostPrice = COALESCE(@newCostPrice, CostPrice)
                    WHERE BookID = @bookId
                    """;
                command.Parameters.AddWithValue("@quantity", quantity);
                command.Parameters.AddWithValue("@newCostPrice", (object?)newCostPrice ?? DBNull.Value);
                command.Parameters.AddWithValue("@bookId", bookId);
                command.ExecuteNonQuery();
            }

            AddInventoryLog(connection, tx, bookId, userId, "Receipt", quantity, "Оприбуткування товару");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public static void WriteOff(int bookId, int quantity, string reason, int userId)
    {
        if (quantity <= 0)
            throw new ArgumentException("Кількість має бути більше нуля.", nameof(quantity));

        using var connection = DbManager.OpenConnection();
        using var tx = connection.BeginTransaction();
        try
        {
            var currentStock = GetCurrentStock(connection, tx, bookId);
            if (currentStock < quantity)
                throw new InvalidOperationException($"Недостатній залишок на складі: {currentStock}.");

            using (var command = connection.CreateCommand())
            {
                command.Transaction = tx;
                command.CommandText = """
                    UPDATE Books
                    SET StockQuantity = StockQuantity - @quantity
                    WHERE BookID = @bookId
                    """;
                command.Parameters.AddWithValue("@quantity", quantity);
                command.Parameters.AddWithValue("@bookId", bookId);
                command.ExecuteNonQuery();
            }

            AddInventoryLog(connection, tx, bookId, userId, "WriteOff", -quantity, $"Списання: {reason}");
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public static int ApplyInventoryAdjustments(IEnumerable<InventoryCheckRow> rows, int userId)
    {
        using var connection = DbManager.OpenConnection();
        using var tx = connection.BeginTransaction();
        try
        {
            var applied = 0;

            foreach (var row in rows.Where(r => r.Difference != 0))
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = tx;
                    command.CommandText = """
                        UPDATE Books
                        SET StockQuantity = @actual
                        WHERE BookID = @bookId
                        """;
                    command.Parameters.AddWithValue("@actual", row.ActualQuantity);
                    command.Parameters.AddWithValue("@bookId", row.BookId);
                    command.ExecuteNonQuery();
                }

                AddInventoryLog(connection, tx, row.BookId, userId, "InventoryCheck",
                    row.Difference, $"Інвентаризація: очікувалося {row.ExpectedQuantity}, фактично {row.ActualQuantity}");
                applied++;
            }

            tx.Commit();
            return applied;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static void EnsureBookExists(SqliteConnection connection, SqliteTransaction tx, int bookId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = "SELECT COUNT(1) FROM Books WHERE BookID = @bookId";
        command.Parameters.AddWithValue("@bookId", bookId);
        var count = Convert.ToInt32(command.ExecuteScalar());
        if (count == 0)
            throw new InvalidOperationException($"Книгу з ID {bookId} не знайдено.");
    }

    private static int GetCurrentStock(SqliteConnection connection, SqliteTransaction tx, int bookId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = "SELECT StockQuantity FROM Books WHERE BookID = @bookId";
        command.Parameters.AddWithValue("@bookId", bookId);
        var value = command.ExecuteScalar();
        if (value is null || value is DBNull)
            throw new InvalidOperationException($"Книгу з ID {bookId} не знайдено.");

        return Convert.ToInt32(value);
    }

    private static void AddInventoryLog(
        SqliteConnection connection,
        SqliteTransaction tx,
        int bookId,
        int userId,
        string transactionType,
        int quantityChange,
        string reason)
    {
        using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = """
            INSERT INTO InventoryLogs (BookID, UserID, TransactionType, QuantityChange, Reason)
            VALUES (@bookId, @userId, @transactionType, @quantityChange, @reason)
            """;
        command.Parameters.AddWithValue("@bookId", bookId);
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@transactionType", transactionType);
        command.Parameters.AddWithValue("@quantityChange", quantityChange);
        command.Parameters.AddWithValue("@reason", reason);
        command.ExecuteNonQuery();
    }
}
