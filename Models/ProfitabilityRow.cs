namespace bookstore.Models;

public class ProfitabilityRow
{
    public string BookTitle { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public int UnitsSold { get; init; }
    public decimal TotalRevenue { get; init; }
    public decimal TotalCost { get; init; }
    public decimal NetProfit { get; init; }
    public decimal MarginPercent { get; init; }

    public bool IsNegative => NetProfit < 0;
    public bool IsLowMargin => MarginPercent < 15m;
}
