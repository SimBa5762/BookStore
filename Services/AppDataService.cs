using bookstore.DB;

namespace bookstore.Services;

public static class AppDataService
{
    public static void LoadFromDatabase()
    {
        RefreshUsersAndShiftsCache();
        RefreshOrdersCache();
        RefreshBooksCache();
        RefreshInventoryLogsCache();
        RefreshAuditLogsCache();
        AppDataStore.IsLoaded = true;
    }

    public static void RefreshUsersAndShiftsCache()
    {
        AppDataStore.Users = UserRepository.GetAll();
        AppDataStore.Shifts = ShiftRepository.GetAll();
        AppDataStore.IsLoaded = true;
    }

    public static void RefreshBooksCache()
    {
        AppDataStore.Books = BookRepository.GetAll();
        AppDataStore.IsLoaded = true;
    }

    public static void RefreshOrdersCache()
    {
        AppDataStore.Orders = OrderRepository.GetAll();
        AppDataStore.OrderItems = OrderRepository.GetAllItems();
        AppDataStore.IsLoaded = true;
    }

    public static void RefreshInventoryLogsCache()
    {
        AppDataStore.InventoryLogs = InventoryLogRepository.GetAll();
        AppDataStore.IsLoaded = true;
    }

    public static void RefreshAuditLogsCache()
    {
        AppDataStore.AuditLogs = AuditLogRepository.GetAll();
        AppDataStore.IsLoaded = true;
    }
}
