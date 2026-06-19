using System.IO;
using bookstore.Security;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class DbManager
{
    private static readonly string DbDirectory =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DB");

    private static readonly string DbFilePath =
        Path.Combine(DbDirectory, "bookstore.db");

    private static readonly string LegacyDbFilePath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "bookstore.db");

    public static string ConnectionString => $"Data Source={DbFilePath}";

    public static void Initialize()
    {
        Directory.CreateDirectory(DbDirectory);
        MigrateLegacyDatabaseIfNeeded();

        if (File.Exists(DbFilePath))
        {
            EnsureStandardRoles();
            EnsureAuditLogsTable();
            return;
        }

        var schemaPath = Path.Combine(DbDirectory, "schema.sql");
        if (!File.Exists(schemaPath))
            throw new FileNotFoundException("Не знайдено файл схеми БД.", schemaPath);

        var schema = File.ReadAllText(schemaPath);

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var transaction = connection.BeginTransaction();
        try
        {
            ExecuteScript(connection, schema, transaction);
            SeedInitialData(connection, transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            if (File.Exists(DbFilePath))
                File.Delete(DbFilePath);
            throw;
        }
    }

    private static void MigrateLegacyDatabaseIfNeeded()
    {
        if (File.Exists(DbFilePath) || !File.Exists(LegacyDbFilePath))
            return;

        File.Move(LegacyDbFilePath, DbFilePath);

        var legacyDir = Path.GetDirectoryName(LegacyDbFilePath);
        if (legacyDir is not null && Directory.Exists(legacyDir) && !Directory.EnumerateFileSystemEntries(legacyDir).Any())
            Directory.Delete(legacyDir);
    }

    public static SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    private static void ExecuteScript(SqliteConnection connection, string script, SqliteTransaction transaction)
    {
        foreach (var statement in SplitSqlStatements(script))
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    private static IEnumerable<string> SplitSqlStatements(string script)
    {
        return script
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim());
    }

    private static void SeedInitialData(SqliteConnection connection, SqliteTransaction transaction)
    {
        ExecuteNonQuery(connection, transaction, "INSERT INTO Roles (Name) VALUES ('Власник')");
        ExecuteNonQuery(connection, transaction, "INSERT INTO Roles (Name) VALUES ('Менеджер')");
        ExecuteNonQuery(connection, transaction, "INSERT INTO Roles (Name) VALUES ('Продавець')");

        var adminHash = PasswordHasher.Hash("admin123");
        var cashierHash = PasswordHasher.Hash("cashier123");

        ExecuteNonQuery(connection, transaction,
            "INSERT INTO Users (RoleID, FullName, Login, PasswordHash) VALUES (1, 'Власник Системи', 'admin', @hash)",
            ("@hash", adminHash));

        ExecuteNonQuery(connection, transaction,
            "INSERT INTO Users (RoleID, FullName, Login, PasswordHash) VALUES (3, 'Іваненко Олена Петрівна', 'cashier', @hash)",
            ("@hash", cashierHash));
    }

    public static void EnsureStandardRoles()
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            MigrateLegacyRoleNames(connection, transaction);
            RoleRepository.EnsureStandardRoles(connection, transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public static void EnsureAuditLogsTable()
    {
        using var connection = OpenConnection();
        ExecuteNonQuery(connection, null, """
            CREATE TABLE IF NOT EXISTS AuditLogs (
                AuditLogID INTEGER PRIMARY KEY AUTOINCREMENT,
                UserID INTEGER NOT NULL,
                Action TEXT NOT NULL,
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (UserID) REFERENCES Users(UserID)
            )
            """);
    }

    private static void MigrateLegacyRoleNames(SqliteConnection connection, SqliteTransaction transaction)
    {
        ExecuteNonQuery(connection, transaction,
            "UPDATE Roles SET Name = 'Власник' WHERE Name = 'Адміністратор'");

        ExecuteNonQuery(connection, transaction, """
            UPDATE Users
            SET RoleID = (SELECT RoleID FROM Roles WHERE Name = 'Продавець' LIMIT 1)
            WHERE RoleID = (SELECT RoleID FROM Roles WHERE Name = 'Касир' LIMIT 1)
              AND EXISTS (SELECT 1 FROM Roles WHERE Name = 'Продавець')
              AND EXISTS (SELECT 1 FROM Roles WHERE Name = 'Касир')
            """);

        ExecuteNonQuery(connection, transaction, """
            DELETE FROM Roles
            WHERE Name = 'Касир'
              AND EXISTS (SELECT 1 FROM Roles WHERE Name = 'Продавець')
            """);

        ExecuteNonQuery(connection, transaction,
            "UPDATE Roles SET Name = 'Продавець' WHERE Name = 'Касир'");
    }

    private static void ExecuteNonQuery(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        command.ExecuteNonQuery();
    }
}
