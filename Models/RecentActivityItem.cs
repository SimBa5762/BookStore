namespace bookstore.Models;

public class RecentActivityItem
{
    public DateTime Timestamp { get; init; }
    public string Action { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
}
