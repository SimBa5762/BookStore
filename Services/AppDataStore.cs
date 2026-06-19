using bookstore.Models.Entities;

using bookstore.Models.Entities;

namespace bookstore.Services;

public static class AppDataStore
{
    public static List<User> Users { get; internal set; } = [];
    public static List<Shift> Shifts { get; internal set; } = [];
    public static List<Order> Orders { get; internal set; } = [];
    public static List<OrderItem> OrderItems { get; internal set; } = [];
    public static List<Book> Books { get; internal set; } = [];
    public static List<InventoryLog> InventoryLogs { get; internal set; } = [];
    public static List<AuditLog> AuditLogs { get; internal set; } = [];

    public static bool IsLoaded { get; internal set; }

    public static void Clear()
    {
        Users = [];
        Shifts = [];
        Orders = [];
        OrderItems = [];
        Books = [];
        InventoryLogs = [];
        AuditLogs = [];
        IsLoaded = false;
    }
}
