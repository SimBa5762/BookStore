using System.Windows;
using System.Windows.Controls;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore.Views.Admin;

public partial class WriteOffWindow : Window
{
    private readonly List<Book> _books;

    public WriteOffWindow()
    {
        InitializeComponent();
        _books = BookRepository.GetAll();
        BookComboBox.ItemsSource = _books;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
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

        var reason = (ReasonComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
        if (string.IsNullOrWhiteSpace(reason))
        {
            ShowError("Оберіть причину списання.");
            return;
        }

        try
        {
            InventoryOperationsRepository.WriteOff(book.BookId, quantity, reason, CurrentUserId());
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Warehouse,
                $"Списання «{book.Title}», -{quantity} од. Причина: {reason}"));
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
