namespace bookstore.Helpers;

public static class AuditCategories
{
    public const string Catalog = "Каталог";
    public const string Warehouse = "Склад";
    public const string Personnel = "Персонал";
    public const string System = "Система";

    public const string AllEventsLabel = "Усі події";

    public static readonly string[] FilterOptions =
    [
        AllEventsLabel,
        Catalog,
        Warehouse,
        Personnel,
        System
    ];

    public static string Format(string category, string description) => $"{category}: {description}";

    public static string ExtractCategory(string action)
    {
        var separator = action.IndexOf(':');
        return separator > 0 ? action[..separator].Trim() : string.Empty;
    }
}
