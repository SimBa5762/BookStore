using System.Globalization;
using System.Windows;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore.Views.Admin;

public partial class ReceiveGoodsWindow : Window
{
    private readonly List<Book> _books;

    public ReceiveGoodsWindow()
    {
        InitializeComponent();
        _books = BookRepository.GetAll();
        BookComboBox.ItemsSource = _books;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Visibility = Visibility.Collapsed;
        var book = ResolveSelectedBook();
        if (book is null)
        {
            ShowError("Оберіть книгу зі списку.");
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text, out var quantity) || quantity <= 0)
        {
            ShowError("Вкажіть коректну кількість.");
            return;
        }

        decimal? newCostPrice = null;
        if (!string.IsNullOrWhiteSpace(NewCostPriceTextBox.Text))
        {
            if (!decimal.TryParse(NewCostPriceTextBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) &&
                !decimal.TryParse(NewCostPriceTextBox.Text, NumberStyles.Number, CultureInfo.GetCultureInfo("uk-UA"), out cost))
            {
                ShowError("Некоректна закупівельна ціна.");
                return;
            }
            newCostPrice = cost;
        }

        try
        {
            InventoryOperationsRepository.ReceiveGoods(book.BookId, quantity, newCostPrice, CurrentUserId());
            var costInfo = newCostPrice.HasValue ? $", нова закуп. ціна {newCostPrice.Value:N2} ₴" : string.Empty;
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Warehouse,
                $"Надходження «{book.Title}», +{quantity} од.{costInfo}"));
            AppDataService.RefreshBooksCache();
            AppDataService.RefreshInventoryLogsCache();
            AppDataService.RefreshAuditLogsCache();
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private Book? ResolveSelectedBook()
    {
        if (BookComboBox.SelectedItem is Book selected)
            return selected;

        var text = BookComboBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return null;

        return _books.FirstOrDefault(b => string.Equals(b.Title, text, StringComparison.OrdinalIgnoreCase));
    }

    private static int CurrentUserId() => AppSession.CurrentUser?.UserId ?? 1;

    private void ShowError(string message)
    {
        ErrorTextBlock.Text = message;
        ErrorTextBlock.Visibility = Visibility.Visible;
    }
}
