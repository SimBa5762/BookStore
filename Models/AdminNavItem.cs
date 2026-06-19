using bookstore.Models.Enums;

namespace bookstore.Models;

public class AdminNavItem
{
    public AdminModule Module { get; init; }
    public string Icon { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Breadcrumb { get; init; } = string.Empty;
    public bool OwnerOnly { get; init; }
}
