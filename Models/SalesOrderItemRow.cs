namespace bookstore.Models;

public class SalesOrderItemRow
{
    public string BookTitle { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal PriceAtSale { get; init; }
    public decimal Subtotal { get; init; }
}
