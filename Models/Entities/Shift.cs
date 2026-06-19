using bookstore.Models.Enums;

namespace bookstore.Models.Entities;

public class Shift
{
    public int ShiftId { get; set; }
    public int UserId { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal StartingCash { get; set; }
    public decimal? EndingCash { get; set; }
    public ShiftStatus Status { get; set; } = ShiftStatus.Open;

    public User? User { get; set; }
}
