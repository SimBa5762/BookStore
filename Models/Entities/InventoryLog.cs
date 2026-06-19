using bookstore.Models.Enums;

namespace bookstore.Models.Entities;

public class InventoryLog
{
    public int LogId { get; set; }
    public int BookId { get; set; }
    public int UserId { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    public int QuantityChange { get; set; }
    public DateTime Date { get; set; }
    public string? Reason { get; set; }

    public Book? Book { get; set; }
    public User? User { get; set; }
}
