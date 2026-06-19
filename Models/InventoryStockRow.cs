namespace bookstore.Models;

public class InventoryStockRow
{
    public int BookId { get; init; }
    public string Isbn { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal RetailPrice { get; init; }
    public int StockQuantity { get; init; }
    public string Author { get; init; } = string.Empty;
}
