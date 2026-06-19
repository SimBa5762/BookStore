namespace bookstore.Models;

public class AuditLogRow
{
    public DateTime Timestamp { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public string EmployeeRole { get; init; } = string.Empty;
    public string ActionCategory { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
}
