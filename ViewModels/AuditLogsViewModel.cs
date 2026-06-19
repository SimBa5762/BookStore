using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using bookstore.Helpers;
using bookstore.Models;
using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore.ViewModels;

public class AuditLogsViewModel : INotifyPropertyChanged
{
    private const string AllEmployeesLabel = "Усі працівники";

    private DateTime _dateFrom = DateTime.Today;
    private DateTime _dateTo = DateTime.Today;
    private string _selectedEmployee = AllEmployeesLabel;
    private string _selectedEventType = AuditCategories.AllEventsLabel;
    private int _pageSize = 20;
    private int _currentPage = 1;
    private int _totalPages = 1;
    private int _totalFilteredCount;
    private int _rangeFrom;
    private int _rangeTo;

    public ObservableCollection<string> Employees { get; } = [];
    public ObservableCollection<string> EventTypes { get; } = new(AuditCategories.FilterOptions);
    public ObservableCollection<int> PageSizeOptions { get; } = [20, 50, 100];
    public ObservableCollection<AuditLogRow> AllLogs { get; } = [];
    public ObservableCollection<AuditLogRow> PagedLogs { get; } = [];

    public ICollectionView FilteredLogsView { get; }

    public DateTime DateFrom
    {
        get => _dateFrom;
        set { _dateFrom = value; OnPropertyChanged(); Refresh(); }
    }

    public DateTime DateTo
    {
        get => _dateTo;
        set { _dateTo = value; OnPropertyChanged(); Refresh(); }
    }

    public string SelectedEmployee
    {
        get => _selectedEmployee;
        set { _selectedEmployee = value; OnPropertyChanged(); Refresh(); }
    }

    public string SelectedEventType
    {
        get => _selectedEventType;
        set { _selectedEventType = value; OnPropertyChanged(); Refresh(); }
    }

    public int PageSize
    {
        get => _pageSize;
        set { _pageSize = value; OnPropertyChanged(); GoToPage(1); }
    }

    public int CurrentPage
    {
        get => _currentPage;
        private set
        {
            _currentPage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PageIndicator));
        }
    }

    public int TotalPages
    {
        get => _totalPages;
        private set
        {
            _totalPages = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PageIndicator));
        }
    }

    public bool CanGoPrevious => CurrentPage > 1;
    public bool CanGoNext => CurrentPage < TotalPages;

    public string PaginationSummary =>
        _totalFilteredCount == 0
            ? "Записів не знайдено"
            : $"Показано {_rangeFrom}–{_rangeTo} з {_totalFilteredCount} записів";

    public string PageIndicator => $"Стор. {CurrentPage} / {TotalPages}";

    public AuditLogsViewModel()
    {
        FilteredLogsView = CollectionViewSource.GetDefaultView(AllLogs);
        FilteredLogsView.Filter = FilterLog;
        LoadEmployees();
        LoadLogsFromStore();
        Refresh();
    }

    public void ReloadFromStore()
    {
        AppDataService.RefreshAuditLogsCache();
        LoadEmployees();
        LoadLogsFromStore();
        Refresh();
    }

    private void LoadLogsFromStore()
    {
        AllLogs.Clear();
        foreach (var log in AppDataStore.AuditLogs)
        {
            AllLogs.Add(MapRow(log));
        }
    }

    private static AuditLogRow MapRow(AuditLog log) => new()
    {
        Timestamp = log.CreatedAt,
        EmployeeName = log.User?.FullName ?? $"User #{log.UserId}",
        EmployeeRole = log.User?.Role?.Name ?? string.Empty,
        ActionCategory = AuditCategories.ExtractCategory(log.Action),
        Action = log.Action
    };

    private void LoadEmployees()
    {
        var previousSelection = SelectedEmployee;

        Employees.Clear();
        Employees.Add(AllEmployeesLabel);

        foreach (var name in AppDataStore.Users
                     .Where(u => u.IsActive)
                     .OrderBy(u => u.FullName)
                     .Select(u => u.FullName)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
            Employees.Add(name);

        SelectedEmployee = Employees.Contains(previousSelection)
            ? previousSelection
            : AllEmployeesLabel;
    }

    public void GoToPage(int page)
    {
        CurrentPage = Math.Clamp(page, 1, Math.Max(TotalPages, 1));
        UpdatePagedLogs();
    }

    public void GoPrevious() => GoToPage(CurrentPage - 1);
    public void GoNext() => GoToPage(CurrentPage + 1);

    private void Refresh()
    {
        FilteredLogsView.Refresh();
        _totalFilteredCount = FilteredLogsView.Cast<AuditLogRow>().Count();
        TotalPages = Math.Max(1, (int)Math.Ceiling(_totalFilteredCount / (double)PageSize));
        if (CurrentPage > TotalPages)
            CurrentPage = TotalPages;
        UpdatePagedLogs();
    }

    private void UpdatePagedLogs()
    {
        PagedLogs.Clear();
        var items = FilteredLogsView.Cast<AuditLogRow>().ToList();
        var skip = (CurrentPage - 1) * PageSize;
        var pageItems = items.Skip(skip).Take(PageSize).ToList();

        foreach (var item in pageItems)
            PagedLogs.Add(item);

        _rangeFrom = _totalFilteredCount == 0 ? 0 : skip + 1;
        _rangeTo = skip + pageItems.Count;

        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(PaginationSummary));
        OnPropertyChanged(nameof(PageIndicator));
    }

    private bool FilterLog(object obj)
    {
        if (obj is not AuditLogRow row) return false;

        if (row.Timestamp.Date < DateFrom.Date || row.Timestamp.Date > DateTo.Date)
            return false;

        if (SelectedEmployee != AllEmployeesLabel &&
            !string.Equals(row.EmployeeName, SelectedEmployee, StringComparison.OrdinalIgnoreCase))
            return false;

        if (SelectedEventType != AuditCategories.AllEventsLabel &&
            !string.Equals(row.ActionCategory, SelectedEventType, StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
