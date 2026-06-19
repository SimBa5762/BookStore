using bookstore.Models.Enums;

namespace bookstore.Models.Entities;

public class Order
{
    public int OrderId { get; set; }
    public int ShiftId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Completed;

    public Shift? Shift { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}
