using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using bookstore.Helpers;
using bookstore.Models;
using bookstore.Models.Enums;
using bookstore.Services;
using bookstore.Views.Admin;

namespace bookstore.ViewModels;

public class AdminShellViewModel : INotifyPropertyChanged
{
    private AdminModule _currentModule = AdminModule.Dashboard;
    private string _breadcrumb = "Головна / Dashboard";
    private UserControl? _currentView;

    private static readonly AdminNavItem[] AllNavItems =
    [
        new() { Module = AdminModule.Dashboard, Icon = "\uE9D2", Title = "Dashboard", Breadcrumb = "Головна / Dashboard" },
        new() { Module = AdminModule.Catalog, Icon = "\uE82D", Title = "Каталог", Breadcrumb = "Каталог / Книги та ціни" },
        new() { Module = AdminModule.Inventory, Icon = "\uE7B8", Title = "Склад", Breadcrumb = "Склад / Залишки та надходження" },
        new() { Module = AdminModule.Sales, Icon = "\uE719", Title = "Продажі та зміни", Breadcrumb = "Продажі / Чеки та зміни" },
        new() { Module = AdminModule.Analytics, Icon = "\uE9D9", Title = "Аналітика", Breadcrumb = "Аналітика / Звіти" },
        new() { Module = AdminModule.Personnel, Icon = "\uE77B", Title = "Персонал", Breadcrumb = "Персонал / Користувачі", OwnerOnly = true },
        new() { Module = AdminModule.AuditLogs, Icon = "\uE81C", Title = "Журнал подій", Breadcrumb = "Аудит / Журнал системи", OwnerOnly = true }
    ];

    public ObservableCollection<AdminNavItem> VisibleNavItems { get; } = [];

    public string UserDisplayName => AppSession.CurrentUser?.FullName ?? "Test User";

    public string EffectiveRoleName => AppSession.CurrentUser?.Role?.Name ?? RoleNames.Owner;

    public string UserRoleName => EffectiveRoleName;

    public bool IsOwner => string.Equals(EffectiveRoleName, RoleNames.Owner, StringComparison.OrdinalIgnoreCase);

    public bool CanOpenPos => !IsOwner;

    public string Breadcrumb
    {
        get => _breadcrumb;
        set { _breadcrumb = value; OnPropertyChanged(); }
    }

    public AdminModule CurrentModule
    {
        get => _currentModule;
        set { _currentModule = value; OnPropertyChanged(); }
    }

    public UserControl? CurrentView
    {
        get => _currentView;
        set { _currentView = value; OnPropertyChanged(); }
    }

    public AdminShellViewModel()
    {
        RefreshVisibleNavItems();
        NavigateTo(AdminModule.Dashboard);
    }

    public void RefreshVisibleNavItems()
    {
        VisibleNavItems.Clear();
        foreach (var item in AllNavItems.Where(i => CanAccessNavItem(i)))
            VisibleNavItems.Add(item);

        OnPropertyChanged(nameof(VisibleNavItems));
    }

    public void NavigateTo(AdminModule module)
    {
        if (!CanAccessModule(module))
            module = AdminModule.Dashboard;

        CurrentModule = module;
        var nav = AllNavItems.FirstOrDefault(n => n.Module == module);
        Breadcrumb = nav?.Breadcrumb ?? "Головна";

        CurrentView = module switch
        {
            AdminModule.Dashboard => new DashboardView(),
            AdminModule.Catalog => new CatalogView(),
            AdminModule.Inventory => new InventoryView(),
            AdminModule.Sales => new SalesShiftsView(),
            AdminModule.Analytics => new AnalyticsView(),
            AdminModule.Personnel => new PersonnelView(),
            AdminModule.AuditLogs => new AuditLogsView(),
            _ => new ModulePlaceholderView(module, nav?.Title ?? module.ToString())
        };
    }

    private bool CanAccessNavItem(AdminNavItem item) => !item.OwnerOnly || IsOwner;

    private bool CanAccessModule(AdminModule module)
    {
        var item = AllNavItems.FirstOrDefault(n => n.Module == module);
        return item is not null && CanAccessNavItem(item);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
