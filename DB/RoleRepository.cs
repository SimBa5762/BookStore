using bookstore.Helpers;
using bookstore.Models.Entities;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class RoleRepository
{
    private static readonly string[] StaffRoleNames = [RoleNames.Manager, RoleNames.Seller];

    public static List<Role> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT RoleID, Name FROM Roles ORDER BY Name";

        var roles = new List<Role>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            roles.Add(new Role
            {
                RoleId = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return roles;
    }

    public static Role? GetById(int roleId)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT RoleID, Name FROM Roles WHERE RoleID = @roleId";
        command.Parameters.AddWithValue("@roleId", roleId);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        return new Role
        {
            RoleId = reader.GetInt32(0),
            Name = reader.GetString(1)
        };
    }

    public static List<Role> GetAssignableRoles()
    {
        DbManager.EnsureStandardRoles();
        return GetAll()
            .Where(r => StaffRoleNames.Contains(r.Name, StringComparer.OrdinalIgnoreCase))
            .OrderBy(r => r.Name)
            .ToList();
    }

    internal static void EnsureStandardRoles(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        foreach (var roleName in new[] { RoleNames.Owner, RoleNames.Manager, RoleNames.Seller })
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO Roles (Name)
                SELECT @name
                WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE Name = @name)
                """;
            command.Parameters.AddWithValue("@name", roleName);
            command.ExecuteNonQuery();
        }
    }
}
