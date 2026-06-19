using bookstore.Models.Enums;

namespace bookstore.Models;

public class SalesShiftRow
{
    public int ShiftId { get; init; }
    public string CashierName { get; init; } = string.Empty;
    public DateTime OpenedAt { get; init; }
    public DateTime? ClosedAt { get; init; }
    public decimal StartingCash { get; init; }
    public decimal? EndingCash { get; init; }
    public ShiftStatus Status { get; init; }
}
