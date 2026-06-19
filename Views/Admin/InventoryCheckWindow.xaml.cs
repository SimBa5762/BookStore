using System.Collections.ObjectModel;
using System.Windows;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models;
using bookstore.Services;

namespace bookstore.Views.Admin;

public partial class InventoryCheckWindow : Window
{
    private readonly ObservableCollection<InventoryCheckRow> _rows = [];

    public InventoryCheckWindow()
    {
        InitializeComponent();
        InventoryCheckGrid.ItemsSource = _rows;
        LoadBooksFromDatabase();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var applied = InventoryOperationsRepository.ApplyInventoryAdjustments(_rows, CurrentUserId());
            if (applied > 0)
            {
                AuditLogService.Log(AuditCategories.Format(
                    AuditCategories.Warehouse,
                    $"Інвентаризація: застосовано {applied} коригувань"));
            }
            AppDataService.RefreshBooksCache();
            AppDataService.RefreshInventoryLogsCache();
            AppDataService.RefreshAuditLogsCache();
            MessageBox.Show($"Застосовано коригувань: {applied}.", "Інвентаризація",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void LoadBooksFromDatabase()
    {
        _rows.Clear();
        foreach (var book in BookRepository.GetAll().OrderBy(b => b.Title))
        {
            _rows.Add(new InventoryCheckRow
            {
                BookId = book.BookId,
                Title = book.Title,
                ExpectedQuantity = book.StockQuantity,
                ActualQuantity = book.StockQuantity
            });
        }
    }

    private static int CurrentUserId() => AppSession.CurrentUser?.UserId ?? 1;
}
