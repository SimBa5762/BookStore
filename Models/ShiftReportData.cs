namespace bookstore.Models;

public class ShiftReportData
{
    public string ReportType { get; init; } = "X-Report";
    public int ShiftId { get; init; }
    public string CashierName { get; init; } = string.Empty;
    public decimal TotalCash { get; init; }
    public decimal TotalCard { get; init; }
    public int ReceiptsCount { get; init; }
    public int RefundsCount { get; init; }
}
