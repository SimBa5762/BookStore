using System.Collections.ObjectModel;
using System.Globalization;
using bookstore.Models;
using bookstore.Models.Enums;
using bookstore.Services;

namespace bookstore.ViewModels;

public class DashboardViewModel
{
    private static readonly OrderStatus[] RevenueStatuses =
        [OrderStatus.Completed, OrderStatus.PartiallyRefunded];

    public ObservableCollection<KpiCard> KpiCards { get; } = [];
    public ObservableCollection<RevenueTrendPoint> MonthlySalesTrend { get; } = [];

    public DashboardViewModel()
    {
        CalculateFromStore();
    }

    private void CalculateFromStore()
    {
        if (!AppDataStore.IsLoaded)
            return;

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthName = CultureInfo.GetCultureInfo("uk-UA").DateTimeFormat.GetMonthName(today.Month);

        var revenueOrders = AppDataStore.Orders
            .Where(o => RevenueStatuses.Contains(o.Status))
            .ToList();

        var todayOrders = revenueOrders
            .Where(o => o.OrderDate.Date == today)
            .ToList();

        var monthOrders = revenueOrders
            .Where(o => o.OrderDate >= monthStart)
            .ToList();

        var monthOrderIds = monthOrders.Select(o => o.OrderId).ToHashSet();

        var revenueToday = todayOrders.Sum(o => o.TotalAmount);
        var revenueMonth = monthOrders.Sum(o => o.TotalAmount);

        var profitMonth = AppDataStore.OrderItems
            .Where(i => monthOrderIds.Contains(i.OrderId))
            .Sum(i => i.Subtotal - i.CostAtSale * i.Quantity);

        var marginPercent = revenueMonth > 0
            ? profitMonth / revenueMonth * 100
            : 0;

        var outOfStock = AppDataStore.Books
            .Count(b => b.IsActive && b.StockQuantity <= 0);

        KpiCards.Clear();
        KpiCards.Add(new KpiCard
        {
            Title = "Виручка сьогодні",
            Value = FormatMoney(revenueToday),
            Subtitle = $"{todayOrders.Count} {(todayOrders.Count == 1 ? "чек" : "чеків")}"
        });
        KpiCards.Add(new KpiCard
        {
            Title = "Виручка за місяць",
            Value = FormatMoney(revenueMonth),
            Subtitle = $"{char.ToUpper(monthName[0])}{monthName[1..]} {today.Year}"
        });
        KpiCards.Add(new KpiCard
        {
            Title = "Чистий прибуток",
            Value = FormatMoney(profitMonth),
            Subtitle = revenueMonth > 0
                ? $"Маржа {marginPercent:N1}% (за місяць)"
                : "За поточний місяць"
        });
        KpiCards.Add(new KpiCard
        {
            Title = "Немає на складі",
            Value = outOfStock.ToString(),
            Subtitle = outOfStock > 0 ? "Потрібне поповнення" : "Усі позиції в наявності",
            IsAlert = outOfStock > 0
        });

        BuildMonthlySalesTrend(revenueOrders, monthStart, today);
    }

    private static string FormatMoney(decimal amount) =>
        amount.ToString("N0", CultureInfo.GetCultureInfo("uk-UA")) + " ₴";

    private void BuildMonthlySalesTrend(List<Models.Entities.Order> revenueOrders, DateTime monthStart, DateTime today)
    {
        MonthlySalesTrend.Clear();

        var days = Enumerable.Range(0, (today.Date - monthStart.Date).Days + 1)
            .Select(offset => monthStart.Date.AddDays(offset))
            .ToList();

        var revenueByDay = days.ToDictionary(d => d, _ => 0m);
        foreach (var order in revenueOrders.Where(o => o.OrderDate.Date >= monthStart.Date && o.OrderDate.Date <= today.Date))
            revenueByDay[order.OrderDate.Date] += order.TotalAmount;

        var maxRevenue = revenueByDay.Values.DefaultIfEmpty(0m).Max();
        foreach (var day in days)
        {
            var dayRevenue = revenueByDay[day];
            MonthlySalesTrend.Add(new RevenueTrendPoint
            {
                Label = day.ToString("dd.MM"),
                Revenue = dayRevenue,
                HeightPx = maxRevenue <= 0 ? 4 : (double)(dayRevenue / maxRevenue * 170m)
            });
        }
    }
}
