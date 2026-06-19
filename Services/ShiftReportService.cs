using bookstore.Models;
using bookstore.Models.Enums;
using bookstore.Services;

namespace bookstore.Services;

public static class ShiftReportService
{
    public static ShiftReportData BuildZReport(int shiftId, string cashierName)
    {
        var orders = AppDataStore.Orders
            .Where(o => o.ShiftId == shiftId && o.Status != OrderStatus.Cancelled)
            .ToList();

        return new ShiftReportData
        {
            ReportType = "Z-звіт",
            ShiftId = shiftId,
            CashierName = cashierName,
            TotalCash = orders.Where(o => o.PaymentMethod == PaymentMethod.Cash).Sum(o => o.TotalAmount),
            TotalCard = orders.Where(o => o.PaymentMethod == PaymentMethod.Card).Sum(o => o.TotalAmount),
            ReceiptsCount = orders.Count,
            RefundsCount = orders.Count(o => o.Status is OrderStatus.Refunded or OrderStatus.PartiallyRefunded)
        };
    }
}
