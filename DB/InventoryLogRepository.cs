using bookstore.Models.Entities;
using bookstore.Models.Enums;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class InventoryLogRepository
{
    public static List<InventoryLog> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT l.LogID, l.BookID, l.UserID, l.TransactionType, l.QuantityChange, l.Date, l.Reason,
                   u.FullName
            FROM InventoryLogs l
            INNER JOIN Users u ON u.UserID = l.UserID
            ORDER BY l.Date DESC
            """;

        var logs = new List<InventoryLog>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            logs.Add(new InventoryLog
            {
                LogId = reader.GetInt32(0),
                BookId = reader.GetInt32(1),
                UserId = reader.GetInt32(2),
                TransactionType = Enum.Parse<InventoryTransactionType>(reader.GetString(3)),
                QuantityChange = reader.GetInt32(4),
                Date = DateTime.Parse(reader.GetString(5)),
                Reason = reader.IsDBNull(6) ? null : reader.GetString(6),
                User = new User { UserId = reader.GetInt32(2), FullName = reader.GetString(7) }
            });
        }

        return logs;
    }
}
