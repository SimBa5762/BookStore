using bookstore.Models.Entities;
using Microsoft.Data.Sqlite;

namespace bookstore.DB;

public static class BookRepository
{
    public static List<Book> GetForCatalog(string? titleFilter = null)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT b.BookID, b.CategoryID, b.ISBN, b.Title, b.Author, b.Publisher, b.PublishYear,
                   b.CostPrice, b.RetailPrice, b.WholesalePrice, b.StockQuantity, b.IsActive,
                   c.Name
            FROM Books b
            LEFT JOIN Categories c ON c.CategoryID = b.CategoryID
            WHERE (@titleFilter IS NULL OR b.Title LIKE '%' || @titleFilter || '%')
            ORDER BY b.Title
            """;
        command.Parameters.AddWithValue("@titleFilter",
            string.IsNullOrWhiteSpace(titleFilter) ? DBNull.Value : titleFilter.Trim());

        var books = new List<Book>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            books.Add(MapBook(reader));

        return books;
    }

    public static Book? FindForPos(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return null;

        var trimmed = query.Trim();

        if (int.TryParse(trimmed, out var bookId))
        {
            var byId = FindById(bookId);
            if (byId is not null && byId.IsActive)
                return byId;
        }

        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT b.BookID, b.CategoryID, b.ISBN, b.Title, b.Author, b.Publisher, b.PublishYear,
                   b.CostPrice, b.RetailPrice, b.WholesalePrice, b.StockQuantity, b.IsActive,
                   c.Name
            FROM Books b
            LEFT JOIN Categories c ON c.CategoryID = b.CategoryID
            WHERE b.IsActive = 1
              AND (b.ISBN = @exact OR b.Title = @exact OR CAST(b.BookID AS TEXT) = @exact)
            LIMIT 1
            """;
        command.Parameters.AddWithValue("@exact", trimmed);

        using var exactReader = command.ExecuteReader();
        if (exactReader.Read())
            return MapBook(exactReader);

        using var likeCommand = connection.CreateCommand();
        likeCommand.CommandText = """
            SELECT b.BookID, b.CategoryID, b.ISBN, b.Title, b.Author, b.Publisher, b.PublishYear,
                   b.CostPrice, b.RetailPrice, b.WholesalePrice, b.StockQuantity, b.IsActive,
                   c.Name
            FROM Books b
            LEFT JOIN Categories c ON c.CategoryID = b.CategoryID
            WHERE b.IsActive = 1
              AND (b.ISBN LIKE '%' || @like || '%' OR b.Title LIKE '%' || @like || '%')
            ORDER BY b.Title
            LIMIT 1
            """;
        likeCommand.Parameters.AddWithValue("@like", trimmed);

        using var likeReader = likeCommand.ExecuteReader();
        return likeReader.Read() ? MapBook(likeReader) : null;
    }

    private static Book? FindById(int bookId)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT b.BookID, b.CategoryID, b.ISBN, b.Title, b.Author, b.Publisher, b.PublishYear,
                   b.CostPrice, b.RetailPrice, b.WholesalePrice, b.StockQuantity, b.IsActive,
                   c.Name
            FROM Books b
            LEFT JOIN Categories c ON c.CategoryID = b.CategoryID
            WHERE b.BookID = @bookId
            """;
        command.Parameters.AddWithValue("@bookId", bookId);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapBook(reader) : null;
    }

    public static Book? FindByIdForPos(int bookId) => FindById(bookId);

    public static List<Book> GetAll()
    {
        return GetForCatalog();
    }

    public static int Add(Book book)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Books (CategoryID, ISBN, Title, Author, Publisher, PublishYear,
                               CostPrice, RetailPrice, WholesalePrice, StockQuantity, IsActive)
            VALUES (@categoryId, @isbn, @title, @author, @publisher, @publishYear,
                    @costPrice, @retailPrice, @wholesalePrice, @stockQuantity, @isActive);
            SELECT last_insert_rowid();
            """;
        FillBookParameters(command, book);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public static void Update(Book book)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Books
            SET CategoryID = @categoryId,
                ISBN = @isbn,
                Title = @title,
                Author = @author,
                Publisher = @publisher,
                PublishYear = @publishYear,
                CostPrice = @costPrice,
                RetailPrice = @retailPrice,
                WholesalePrice = @wholesalePrice,
                StockQuantity = @stockQuantity,
                IsActive = @isActive
            WHERE BookID = @bookId
            """;
        FillBookParameters(command, book);
        command.Parameters.AddWithValue("@bookId", book.BookId);
        command.ExecuteNonQuery();
    }

    public static void Delete(int bookId)
    {
        using var connection = DbManager.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Books WHERE BookID = @bookId";
        command.Parameters.AddWithValue("@bookId", bookId);
        command.ExecuteNonQuery();
    }

    private static void FillBookParameters(SqliteCommand command, Book book)
    {
        command.Parameters.AddWithValue("@categoryId", (object?)book.CategoryId ?? DBNull.Value);
        command.Parameters.AddWithValue("@isbn", (object?)book.Isbn ?? DBNull.Value);
        command.Parameters.AddWithValue("@title", book.Title.Trim());
        command.Parameters.AddWithValue("@author", (object?)book.Author ?? DBNull.Value);
        command.Parameters.AddWithValue("@publisher", (object?)book.Publisher ?? DBNull.Value);
        command.Parameters.AddWithValue("@publishYear", (object?)book.PublishYear ?? DBNull.Value);
        command.Parameters.AddWithValue("@costPrice", book.CostPrice);
        command.Parameters.AddWithValue("@retailPrice", book.RetailPrice);
        command.Parameters.AddWithValue("@wholesalePrice", book.WholesalePrice);
        command.Parameters.AddWithValue("@stockQuantity", book.StockQuantity);
        command.Parameters.AddWithValue("@isActive", book.IsActive ? 1 : 0);
    }

    private static Book MapBook(SqliteDataReader reader) => new()
    {
        BookId = reader.GetInt32(0),
        CategoryId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
        Isbn = reader.IsDBNull(2) ? null : reader.GetString(2),
        Title = reader.GetString(3),
        Author = reader.IsDBNull(4) ? null : reader.GetString(4),
        Publisher = reader.IsDBNull(5) ? null : reader.GetString(5),
        PublishYear = reader.IsDBNull(6) ? null : reader.GetInt32(6),
        CostPrice = reader.GetDecimal(7),
        RetailPrice = reader.GetDecimal(8),
        WholesalePrice = reader.GetDecimal(9),
        StockQuantity = reader.GetInt32(10),
        IsActive = reader.GetInt32(11) == 1,
        Category = reader.IsDBNull(12)
            ? null
            : new Category
            {
                CategoryId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                Name = reader.GetString(12)
            }
    };
}
