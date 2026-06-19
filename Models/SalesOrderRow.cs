using bookstore.Models.Enums;

namespace bookstore.Models;

public class SalesOrderRow
{
    public int OrderId { get; init; }
    public DateTime DateTime { get; init; }
    public int ShiftId { get; init; }
    public decimal TotalAmount { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public OrderStatus Status { get; init; }
    public List<SalesOrderItemRow> Items { get; init; } = [];
}
