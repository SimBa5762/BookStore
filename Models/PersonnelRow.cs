namespace bookstore.Models;

public class PersonnelRow
{
    public int UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Login { get; init; } = string.Empty;
    public string RoleName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}
