using bookstore.Models.Entities;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class CategoryRepository
{
    public static List<Category> GetAll()
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CategoryID, Name
            FROM Categories
            ORDER BY Name
            """;

        var categories = new List<Category>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            categories.Add(new Category
            {
                CategoryId = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return categories;
    }
}
