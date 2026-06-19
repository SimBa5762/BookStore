using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using bookstore.Models;
using bookstore.Models.Entities;
using bookstore.Models.Enums;
using bookstore.Services;

namespace bookstore.ViewModels;

public class AnalyticsViewModel : INotifyPropertyChanged
{
    private DateTime _dateFrom = DateTime.Today.AddDays(-6);
    private DateTime _dateTo = DateTime.Today;
    private string _selectedPreset = "Останні 7 днів";

    public ObservableCollection<string> DatePresets { get; } =
    [
        "Останні 7 днів",
        "Цей місяць",
        "З початку року"
    ];

    public DateTime DateFrom
    {
        get => _dateFrom;
        set
        {
            _dateFrom = value;
            OnPropertyChanged();
            Recalculate();
        }
    }

    public DateTime DateTo
    {
        get => _dateTo;
        set
        {
            _dateTo = value;
            OnPropertyChanged();
            Recalculate();
        }
    }

    public string SelectedPreset
    {
        get => _selectedPreset;
        set
        {
            if (_selectedPreset == value) return;
            _selectedPreset = value;
            OnPropertyChanged();
            ApplyPreset(value);
        }
    }

    public ObservableCollection<AnalyticsSummaryCard> SalesSummaryCards { get; } = [];
    public ObservableCollection<RevenueTrendPoint> RevenueTrend { get; } = [];
    public ObservableCollection<AnalyticsSummaryCard> ProfitabilityCards { get; } = [];
    public ObservableCollection<ProfitabilityRow> ProfitabilityRows { get; } = [];
    public ObservableCollection<AbcAnalysisRow> AbcRows { get; } = [];

    public AnalyticsViewModel()
    {
        Recalculate();
    }

    private void ApplyPreset(string preset)
    {
        var today = DateTime.Today;
        switch (preset)
        {
            case "Цей місяць":
                DateFrom = new DateTime(today.Year, today.Month, 1);
                DateTo = today;
                break;
            case "З початку року":
                DateFrom = new DateTime(today.Year, 1, 1);
                DateTo = today;
                break;
            default:
                DateFrom = today.AddDays(-6);
                DateTo = today;
                break;
        }
    }

    private void Recalculate()
    {
        var periodOrders = AppDataStore.Orders
            .Where(o => o.OrderDate.Date >= DateFrom.Date && o.OrderDate.Date <= DateTo.Date)
            .ToList();

        var periodOrderIds = periodOrders.Select(o => o.OrderId).ToHashSet();
        var periodItems = AppDataStore.OrderItems
            .Where(i => periodOrderIds.Contains(i.OrderId))
            .ToList();
        var books = AppDataStore.Books.ToDictionary(b => b.BookId, b => b);
        var ordersById = periodOrders.ToDictionary(o => o.OrderId, o => o);

        var revenue = periodOrders.Sum(SignedOrderRevenue);
        var receiptsCount = periodOrders.Count(o => o.Status != OrderStatus.Cancelled);
        var soldBooks = periodItems.Sum(i => SignedItemQty(i, ordersById));
        var avgReceipt = receiptsCount > 0 ? revenue / receiptsCount : 0m;

        SalesSummaryCards.Clear();
        SalesSummaryCards.Add(new AnalyticsSummaryCard { Title = "Загальна виручка", Value = FormatMoney(revenue), Subtitle = "За обраний період" });
        SalesSummaryCards.Add(new AnalyticsSummaryCard { Title = "Продано книг", Value = soldBooks.ToString("N0", Ua), Subtitle = "Штук" });
        SalesSummaryCards.Add(new AnalyticsSummaryCard { Title = "Середній чек", Value = FormatMoney(avgReceipt), Subtitle = "На один чек" });

        BuildRevenueTrend(periodOrders);
        BuildProfitability(periodItems, ordersById, books);
        BuildAbc(periodItems, ordersById, books);
    }

    private void BuildRevenueTrend(List<Order> orders)
    {
        RevenueTrend.Clear();
        var days = Enumerable.Range(0, (DateTo.Date - DateFrom.Date).Days + 1)
            .Select(offset => DateFrom.Date.AddDays(offset))
            .ToList();

        var revenueByDay = days.ToDictionary(d => d, _ => 0m);
        foreach (var order in orders)
            revenueByDay[order.OrderDate.Date] += SignedOrderRevenue(order);

        var max = revenueByDay.Values.DefaultIfEmpty(0m).Max();
        foreach (var day in days)
        {
            var dayRevenue = revenueByDay[day];
            RevenueTrend.Add(new RevenueTrendPoint
            {
                Label = day.ToString("dd.MM"),
                Revenue = dayRevenue,
                HeightPx = max <= 0 ? 4 : (double)(dayRevenue / max * 150m)
            });
        }
    }

    private void BuildProfitability(List<OrderItem> items, Dictionary<int, Order> ordersById, Dictionary<int, Book> books)
    {
        ProfitabilityRows.Clear();

        var rows = items
            .GroupBy(i => i.BookId)
            .Select(g =>
            {
                var revenue = g.Sum(i => i.PriceAtSale * SignedItemQty(i, ordersById));
                var cost = g.Sum(i => i.CostAtSale * SignedItemQty(i, ordersById));
                var units = g.Sum(i => SignedItemQty(i, ordersById));
                var profit = revenue - cost;
                var margin = revenue != 0 ? profit / revenue * 100m : 0m;
                var book = books.TryGetValue(g.Key, out var b) ? b : null;
                return new ProfitabilityRow
                {
                    BookTitle = book?.Title ?? $"Book #{g.Key}",
                    Category = book?.Category?.Name ?? "Без категорії",
                    UnitsSold = units,
                    TotalRevenue = revenue,
                    TotalCost = cost,
                    NetProfit = profit,
                    MarginPercent = margin
                };
            })
            .Where(r => r.UnitsSold != 0 || r.TotalRevenue != 0 || r.TotalCost != 0)
            .OrderByDescending(r => r.TotalRevenue)
            .ToList();

        foreach (var row in rows)
            ProfitabilityRows.Add(row);

        var grossRevenue = rows.Sum(r => r.TotalRevenue);
        var totalCost = rows.Sum(r => r.TotalCost);
        var netProfit = rows.Sum(r => r.NetProfit);
        var avgMargin = grossRevenue != 0 ? netProfit / grossRevenue * 100m : 0m;

        ProfitabilityCards.Clear();
        ProfitabilityCards.Add(new AnalyticsSummaryCard { Title = "Валовий дохід", Value = FormatMoney(grossRevenue), Subtitle = "Виручка" });
        ProfitabilityCards.Add(new AnalyticsSummaryCard { Title = "Собівартість", Value = FormatMoney(totalCost), Subtitle = "Закупівельна вартість проданого" });
        ProfitabilityCards.Add(new AnalyticsSummaryCard { Title = "Чистий прибуток", Value = FormatMoney(netProfit), Subtitle = "Дохід - собівартість" });
        ProfitabilityCards.Add(new AnalyticsSummaryCard { Title = "Середня маржа", Value = $"{avgMargin:N1}%", Subtitle = "За період" });
    }

    private void BuildAbc(List<OrderItem> items, Dictionary<int, Order> ordersById, Dictionary<int, Book> books)
    {
        AbcRows.Clear();

        var bookStats = items
            .GroupBy(i => i.BookId)
            .Select(g =>
            {
                var revenue = g.Sum(i => i.PriceAtSale * SignedItemQty(i, ordersById));
                var units = g.Sum(i => SignedItemQty(i, ordersById));
                return new { BookId = g.Key, Revenue = Math.Max(revenue, 0), Units = Math.Max(units, 0) };
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();

        var totalRevenue = bookStats.Sum(x => x.Revenue);
        decimal cumulative = 0m;
        foreach (var stat in bookStats)
        {
            var revenuePercent = totalRevenue == 0 ? 0 : stat.Revenue / totalRevenue * 100m;
            cumulative += revenuePercent;

            var abc = cumulative <= 80m ? "A" : cumulative <= 95m ? "B" : "C";
            var book = books.TryGetValue(stat.BookId, out var b) ? b : null;
            AbcRows.Add(new AbcAnalysisRow
            {
                BookTitle = book?.Title ?? $"Book #{stat.BookId}",
                Category = book?.Category?.Name ?? "Без категорії",
                CurrentStock = book?.StockQuantity ?? 0,
                UnitsSold = stat.Units,
                RevenueGenerated = stat.Revenue,
                RevenuePercent = revenuePercent,
                CumulativePercent = cumulative,
                AbcClass = abc
            });
        }
    }

    private static int SignedItemQty(OrderItem item, Dictionary<int, Order> ordersById)
    {
        if (!ordersById.TryGetValue(item.OrderId, out var order))
            return 0;
        return StatusSign(order.Status) * item.Quantity;
    }

    private static decimal SignedOrderRevenue(Order order) => StatusSign(order.Status) * order.TotalAmount;

    private static int StatusSign(OrderStatus status) => status switch
    {
        OrderStatus.Completed => 1,
        OrderStatus.PartiallyRefunded => 1,
        OrderStatus.Refunded => -1,
        _ => 0
    };

    private static readonly CultureInfo Ua = CultureInfo.GetCultureInfo("uk-UA");
    private static string FormatMoney(decimal amount) => $"{amount.ToString("N0", Ua)} ₴";

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
