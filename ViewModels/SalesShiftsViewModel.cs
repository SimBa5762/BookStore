using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using bookstore.Models;
using bookstore.Models.Enums;
using bookstore.Services;

namespace bookstore.ViewModels;

public class SalesShiftsViewModel : INotifyPropertyChanged
{
    private DateTime _shiftsFrom = DateTime.Today.AddDays(-7);
    private DateTime _shiftsTo = DateTime.Today;
    private string _selectedCashier = "Усі касири";
    private string _orderIdSearch = string.Empty;
    private DateTime _ordersFrom = DateTime.Today.AddDays(-7);
    private DateTime _ordersTo = DateTime.Today;
    private string _selectedOrderStatus = "Усі";
    private string _selectedPaymentMethod = "Усі";

    public ObservableCollection<SalesShiftRow> AllShifts { get; } = [];
    public ObservableCollection<SalesOrderRow> AllOrders { get; } = [];

    public ObservableCollection<string> Cashiers { get; } = ["Усі касири"];
    public ObservableCollection<string> OrderStatuses { get; } = ["Усі", "Completed", "Cancelled", "Refunded", "PartiallyRefunded"];
    public ObservableCollection<string> PaymentMethods { get; } = ["Усі", "Cash", "Card"];

    public ICollectionView ShiftsView { get; }
    public ICollectionView OrdersView { get; }

    public DateTime ShiftsFrom
    {
        get => _shiftsFrom;
        set { _shiftsFrom = value; OnPropertyChanged(); ShiftsView.Refresh(); }
    }

    public DateTime ShiftsTo
    {
        get => _shiftsTo;
        set { _shiftsTo = value; OnPropertyChanged(); ShiftsView.Refresh(); }
    }

    public string SelectedCashier
    {
        get => _selectedCashier;
        set { _selectedCashier = value; OnPropertyChanged(); ShiftsView.Refresh(); }
    }

    public string OrderIdSearch
    {
        get => _orderIdSearch;
        set { _orderIdSearch = value; OnPropertyChanged(); OrdersView.Refresh(); }
    }

    public DateTime OrdersFrom
    {
        get => _ordersFrom;
        set { _ordersFrom = value; OnPropertyChanged(); OrdersView.Refresh(); }
    }

    public DateTime OrdersTo
    {
        get => _ordersTo;
        set { _ordersTo = value; OnPropertyChanged(); OrdersView.Refresh(); }
    }

    public string SelectedOrderStatus
    {
        get => _selectedOrderStatus;
        set { _selectedOrderStatus = value; OnPropertyChanged(); OrdersView.Refresh(); }
    }

    public string SelectedPaymentMethod
    {
        get => _selectedPaymentMethod;
        set { _selectedPaymentMethod = value; OnPropertyChanged(); OrdersView.Refresh(); }
    }

    public SalesShiftsViewModel()
    {
        ShiftsView = CollectionViewSource.GetDefaultView(AllShifts);
        OrdersView = CollectionViewSource.GetDefaultView(AllOrders);
        ShiftsView.Filter = FilterShift;
        OrdersView.Filter = FilterOrder;
        ReloadFromCache();
    }

    public void ReloadFromCache()
    {
        var userById = AppDataStore.Users.ToDictionary(u => u.UserId, u => u);
        var bookById = AppDataStore.Books.ToDictionary(b => b.BookId, b => b);
        var orderItemsByOrder = AppDataStore.OrderItems
            .GroupBy(i => i.OrderId)
            .ToDictionary(g => g.Key, g => g.ToList());

        AllShifts.Clear();
        foreach (var shift in AppDataStore.Shifts.OrderByDescending(s => s.OpenedAt))
        {
            var cashierName = userById.TryGetValue(shift.UserId, out var user)
                ? user.FullName
                : $"User #{shift.UserId}";

            AllShifts.Add(new SalesShiftRow
            {
                ShiftId = shift.ShiftId,
                CashierName = cashierName,
                OpenedAt = shift.OpenedAt,
                ClosedAt = shift.ClosedAt,
                StartingCash = shift.StartingCash,
                EndingCash = shift.EndingCash,
                Status = shift.Status
            });
        }

        AllOrders.Clear();
        foreach (var order in AppDataStore.Orders.OrderByDescending(o => o.OrderDate))
        {
            var items = orderItemsByOrder.TryGetValue(order.OrderId, out var rawItems)
                ? rawItems.Select(i => new SalesOrderItemRow
                {
                    BookTitle = bookById.TryGetValue(i.BookId, out var b) ? b.Title : $"Book #{i.BookId}",
                    Quantity = i.Quantity,
                    PriceAtSale = i.PriceAtSale,
                    Subtotal = i.Subtotal
                }).ToList()
                : [];

            AllOrders.Add(new SalesOrderRow
            {
                OrderId = order.OrderId,
                DateTime = order.OrderDate,
                ShiftId = order.ShiftId,
                TotalAmount = order.TotalAmount,
                PaymentMethod = order.PaymentMethod,
                Status = order.Status,
                Items = items
            });
        }

        Cashiers.Clear();
        Cashiers.Add("Усі касири");
        foreach (var name in AllShifts.Select(s => s.CashierName).Distinct().OrderBy(n => n))
            Cashiers.Add(name);

        if (!Cashiers.Contains(SelectedCashier))
            SelectedCashier = "Усі касири";

        ShiftsView.Refresh();
        OrdersView.Refresh();
    }

    private bool FilterShift(object obj)
    {
        if (obj is not SalesShiftRow row) return false;
        if (row.OpenedAt.Date < ShiftsFrom.Date || row.OpenedAt.Date > ShiftsTo.Date) return false;
        if (SelectedCashier != "Усі касири" && !string.Equals(row.CashierName, SelectedCashier, StringComparison.OrdinalIgnoreCase))
            return false;
        return true;
    }

    private bool FilterOrder(object obj)
    {
        if (obj is not SalesOrderRow row) return false;
        if (row.DateTime.Date < OrdersFrom.Date || row.DateTime.Date > OrdersTo.Date) return false;
        if (!string.IsNullOrWhiteSpace(OrderIdSearch) && !row.OrderId.ToString().Contains(OrderIdSearch.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        if (SelectedOrderStatus != "Усі" && !string.Equals(row.Status.ToString(), SelectedOrderStatus, StringComparison.OrdinalIgnoreCase))
            return false;
        if (SelectedPaymentMethod != "Усі" && !string.Equals(row.PaymentMethod.ToString(), SelectedPaymentMethod, StringComparison.OrdinalIgnoreCase))
            return false;
        return true;
    }

    public ShiftReportData BuildReport(SalesShiftRow shift)
    {
        var orderIds = AllOrders.Where(o => o.ShiftId == shift.ShiftId).ToList();
        return new ShiftReportData
        {
            ReportType = shift.Status == ShiftStatus.Open ? "X-Report" : "Z-Report",
            ShiftId = shift.ShiftId,
            CashierName = shift.CashierName,
            TotalCash = orderIds.Where(o => o.PaymentMethod == PaymentMethod.Cash).Sum(o => o.TotalAmount),
            TotalCard = orderIds.Where(o => o.PaymentMethod == PaymentMethod.Card).Sum(o => o.TotalAmount),
            ReceiptsCount = orderIds.Count,
            RefundsCount = orderIds.Count(o => o.Status == OrderStatus.Refunded)
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
