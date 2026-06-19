using bookstore.Models.Entities;
using bookstore.Security;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class UserRepository
{
    public static List<User> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.UserID, u.RoleID, u.FullName, u.Login, u.PasswordHash, u.IsActive,
                   r.RoleID, r.Name
            FROM Users u
            LEFT JOIN Roles r ON r.RoleID = u.RoleID
            ORDER BY u.FullName
            """;

        var users = new List<User>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(new User
            {
                UserId = reader.GetInt32(0),
                RoleId = reader.GetInt32(1),
                FullName = reader.GetString(2),
                Login = reader.GetString(3),
                PasswordHash = reader.GetString(4),
                IsActive = reader.GetInt32(5) == 1,
                Role = reader.IsDBNull(7)
                    ? new Role { RoleId = reader.GetInt32(1), Name = string.Empty }
                    : new Role { RoleId = reader.GetInt32(6), Name = reader.GetString(7) }
            });
        }

        return users;
    }

    public static List<string> GetActiveLogins()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Login
            FROM Users
            WHERE IsActive = 1
            ORDER BY Login
            """;

        var logins = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            logins.Add(reader.GetString(0));

        return logins;
    }

    public static User? Authenticate(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            return null;

        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.UserID, u.RoleID, u.FullName, u.Login, u.PasswordHash, u.IsActive,
                   r.RoleID, r.Name
            FROM Users u
            LEFT JOIN Roles r ON r.RoleID = u.RoleID
            WHERE u.Login = @login AND u.IsActive = 1
            """;
        command.Parameters.AddWithValue("@login", login.Trim());

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        var storedHash = reader.GetString(4);
        if (!PasswordHasher.Verify(password, storedHash))
            return null;

        return new User
        {
            UserId = reader.GetInt32(0),
            RoleId = reader.GetInt32(1),
            FullName = reader.GetString(2),
            Login = reader.GetString(3),
            PasswordHash = storedHash,
            IsActive = reader.GetInt32(5) == 1,
            Role = reader.IsDBNull(7)
                ? new Role { RoleId = reader.GetInt32(1), Name = string.Empty }
                : new Role { RoleId = reader.GetInt32(6), Name = reader.GetString(7) }
        };
    }

    public static User? GetById(int userId)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.UserID, u.RoleID, u.FullName, u.Login, u.PasswordHash, u.IsActive,
                   r.RoleID, r.Name
            FROM Users u
            LEFT JOIN Roles r ON r.RoleID = u.RoleID
            WHERE u.UserID = @userId
            """;
        command.Parameters.AddWithValue("@userId", userId);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        return MapUser(reader);
    }

    public static bool LoginExists(string login, int? excludeUserId = null)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(1)
            FROM Users
            WHERE Login = @login
              AND (@excludeUserId IS NULL OR UserID <> @excludeUserId)
            """;
        command.Parameters.AddWithValue("@login", login.Trim());
        command.Parameters.AddWithValue("@excludeUserId",
            excludeUserId.HasValue ? excludeUserId.Value : DBNull.Value);

        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    public static int Add(User user, string password)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Users (RoleID, FullName, Login, PasswordHash, IsActive)
            VALUES (@roleId, @fullName, @login, @passwordHash, @isActive);
            SELECT last_insert_rowid();
            """;
        FillUserParameters(command, user, PasswordHasher.Hash(password));
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public static void Update(User user, string? newPassword = null)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();

        if (string.IsNullOrEmpty(newPassword))
        {
            command.CommandText = """
                UPDATE Users
                SET RoleID = @roleId,
                    FullName = @fullName,
                    Login = @login,
                    IsActive = @isActive
                WHERE UserID = @userId
                """;
            FillUserParameters(command, user, user.PasswordHash);
        }
        else
        {
            command.CommandText = """
                UPDATE Users
                SET RoleID = @roleId,
                    FullName = @fullName,
                    Login = @login,
                    PasswordHash = @passwordHash,
                    IsActive = @isActive
                WHERE UserID = @userId
                """;
            FillUserParameters(command, user, PasswordHasher.Hash(newPassword));
        }

        command.Parameters.AddWithValue("@userId", user.UserId);
        command.ExecuteNonQuery();
    }

    public static void SetActive(int userId, bool isActive)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Users SET IsActive = @isActive WHERE UserID = @userId";
        command.Parameters.AddWithValue("@isActive", isActive ? 1 : 0);
        command.Parameters.AddWithValue("@userId", userId);
        command.ExecuteNonQuery();
    }

    private static User MapUser(SqliteDataReader reader) => new()
    {
        UserId = reader.GetInt32(0),
        RoleId = reader.GetInt32(1),
        FullName = reader.GetString(2),
        Login = reader.GetString(3),
        PasswordHash = reader.GetString(4),
        IsActive = reader.GetInt32(5) == 1,
        Role = reader.IsDBNull(7)
            ? new Role { RoleId = reader.GetInt32(1), Name = string.Empty }
            : new Role { RoleId = reader.GetInt32(6), Name = reader.GetString(7) }
    };

    private static void FillUserParameters(SqliteCommand command, User user, string passwordHash)
    {
        command.Parameters.AddWithValue("@roleId", user.RoleId);
        command.Parameters.AddWithValue("@fullName", user.FullName.Trim());
        command.Parameters.AddWithValue("@login", user.Login.Trim());
        command.Parameters.AddWithValue("@passwordHash", passwordHash);
        command.Parameters.AddWithValue("@isActive", user.IsActive ? 1 : 0);
    }
}
