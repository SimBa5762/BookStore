namespace bookstore.Models;

public class AbcAnalysisRow
{
    public string BookTitle { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public int CurrentStock { get; init; }
    public int UnitsSold { get; init; }
    public decimal RevenueGenerated { get; init; }
    public decimal RevenuePercent { get; init; }
    public decimal CumulativePercent { get; init; }
    public string AbcClass { get; init; } = "C";
}
