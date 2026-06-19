using System.Globalization;
using bookstore.Helpers;
using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore.Helpers;

public static class CatalogAuditLogger
{
    private static readonly CultureInfo Ua = CultureInfo.GetCultureInfo("uk-UA");

    public static void LogBookAdded(Book book) =>
        AuditLogService.Log(AuditCategories.Format(
            AuditCategories.Catalog,
            $"Додано книгу «{book.Title}»"));

    public static void LogBookDeleted(Book book) =>
        AuditLogService.Log(AuditCategories.Format(
            AuditCategories.Catalog,
            $"Видалено книгу «{book.Title}»"));

    public static void LogBookUpdated(Book oldBook, Book newBook)
    {
        if (oldBook.RetailPrice != newBook.RetailPrice)
        {
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Catalog,
                $"Змінено роздрібну ціну «{newBook.Title}» з {FormatMoney(oldBook.RetailPrice)} на {FormatMoney(newBook.RetailPrice)}"));
        }

        if (oldBook.CostPrice != newBook.CostPrice)
        {
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Catalog,
                $"Змінено закупівельну ціну «{newBook.Title}» з {FormatMoney(oldBook.CostPrice)} на {FormatMoney(newBook.CostPrice)}"));
        }

        if (oldBook.WholesalePrice != newBook.WholesalePrice)
        {
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Catalog,
                $"Змінено оптову ціну «{newBook.Title}» з {FormatMoney(oldBook.WholesalePrice)} на {FormatMoney(newBook.WholesalePrice)}"));
        }

        if (HasNonPriceChanges(oldBook, newBook))
        {
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Catalog,
                $"Оновлено книгу «{newBook.Title}»"));
        }
    }

    private static bool HasNonPriceChanges(Book oldBook, Book newBook) =>
        oldBook.Title != newBook.Title ||
        oldBook.CategoryId != newBook.CategoryId ||
        oldBook.Isbn != newBook.Isbn ||
        oldBook.Author != newBook.Author ||
        oldBook.Publisher != newBook.Publisher ||
        oldBook.PublishYear != newBook.PublishYear ||
        oldBook.StockQuantity != newBook.StockQuantity ||
        oldBook.IsActive != newBook.IsActive;

    private static string FormatMoney(decimal amount) => $"{amount.ToString("N2", Ua)} ₴";
}
