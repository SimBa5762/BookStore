using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using bookstore.DB;
using bookstore.Models.Entities;
using bookstore.Models.Enums;

namespace bookstore.Views.Pos;

public partial class PosReceiptSearchWindow : Window
{
    private readonly List<ReceiptRow> _allRows = [];

    public Order? SelectedOrder { get; private set; }

    public PosReceiptSearchWindow()
    {
        InitializeComponent();
        LoadReceipts();
    }

    private void LoadReceipts(string? filter = null)
    {
        _allRows.Clear();
        var orders = OrderRepository.GetAll()
            .Where(o => o.Status is not OrderStatus.Cancelled)
            .OrderByDescending(o => o.OrderDate);

        foreach (var order in orders)
        {
            if (!string.IsNullOrWhiteSpace(filter))
            {
                var f = filter.Trim();
                if (!order.OrderId.ToString().Contains(f, StringComparison.OrdinalIgnoreCase)
                    && !order.OrderDate.ToString("dd.MM.yyyy").Contains(f, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            _allRows.Add(new ReceiptRow(order));
        }

        ReceiptsGrid.ItemsSource = null;
        ReceiptsGrid.ItemsSource = _allRows;
    }

    private void Search_Click(object sender, RoutedEventArgs e) =>
        LoadReceipts(SearchTextBox.Text);

    private void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            LoadReceipts(SearchTextBox.Text);
        }
    }

    private void Select_Click(object sender, RoutedEventArgs e) => TrySelect();

    private void ReceiptsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e) => TrySelect();

    private void TrySelect()
    {
        if (ReceiptsGrid.SelectedItem is not ReceiptRow row)
        {
            MessageBox.Show("Оберіть чек зі списку.", "Пошук чека", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SelectedOrder = OrderRepository.GetById(row.OrderId);
        if (SelectedOrder is null)
        {
            MessageBox.Show("Чек не знайдено.", "Пошук чека", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static Order? PickReceipt(Window owner)
    {
        var dialog = new PosReceiptSearchWindow { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.SelectedOrder : null;
    }

    private sealed class ReceiptRow
    {
        public ReceiptRow(Order order)
        {
            OrderId = order.OrderId;
            OrderDate = order.OrderDate;
            TotalAmount = order.TotalAmount;
            PaymentLabel = order.PaymentMethod == PaymentMethod.Cash ? "Готівка" : "Картка";
            StatusLabel = order.Status switch
            {
                OrderStatus.Completed => "Завершено",
                OrderStatus.PartiallyRefunded => "Часткове повернення",
                OrderStatus.Refunded => "Повернено",
                OrderStatus.Cancelled => "Скасовано",
                _ => order.Status.ToString()
            };
        }

        public int OrderId { get; }
        public DateTime OrderDate { get; }
        public decimal TotalAmount { get; }
        public string PaymentLabel { get; }
        public string StatusLabel { get; }
    }
}
