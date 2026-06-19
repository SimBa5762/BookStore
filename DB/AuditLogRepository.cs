using bookstore.Models.Entities;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class AuditLogRepository
{
    public static void Add(int userId, string action)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO AuditLogs (UserID, Action, CreatedAt)
            VALUES (@userId, @action, @createdAt)
            """;
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@action", action.Trim());
        command.Parameters.AddWithValue("@createdAt", DateTime.Now);
        command.ExecuteNonQuery();
    }

    public static List<AuditLog> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.AuditLogID, a.UserID, a.Action, a.CreatedAt,
                   u.FullName, r.Name
            FROM AuditLogs a
            INNER JOIN Users u ON u.UserID = a.UserID
            LEFT JOIN Roles r ON r.RoleID = u.RoleID
            ORDER BY a.CreatedAt DESC
            """;

        var logs = new List<AuditLog>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            logs.Add(new AuditLog
            {
                AuditLogId = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                Action = reader.GetString(2),
                CreatedAt = DateTime.Parse(reader.GetString(3)),
                User = new User
                {
                    UserId = reader.GetInt32(1),
                    FullName = reader.GetString(4),
                    Role = reader.IsDBNull(5)
                        ? null
                        : new Role { Name = reader.GetString(5) }
                }
            });
        }

        return logs;
    }
}
