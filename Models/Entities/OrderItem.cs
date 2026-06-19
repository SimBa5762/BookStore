namespace bookstore.Models.Entities;

public class OrderItem
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int BookId { get; set; }
    public int Quantity { get; set; }
    public decimal PriceAtSale { get; set; }
    public decimal CostAtSale { get; set; }
    public decimal Subtotal { get; set; }

    public Order? Order { get; set; }
    public Book? Book { get; set; }
}
