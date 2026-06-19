namespace bookstore.Models;

public class KpiCard
{
    public string Title { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public bool IsAlert { get; init; }
}
