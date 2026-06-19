using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models;
using bookstore.Models.Entities;
using bookstore.Models.Enums;
using bookstore.Services;
using bookstore.ViewModels;
using bookstore.Views.Admin;
using bookstore.Views.Pos;

namespace bookstore;

public partial class MainWindow : Window
{
    private readonly PosViewModel _viewModel;
    private readonly DispatcherTimer _clockTimer;
    private bool _isLocked;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new PosViewModel();
        if (AppSession.CurrentUser is not null)
        {
            _viewModel.CashierName = AppSession.CurrentUser.FullName;
            _viewModel.InitializeShiftState(AppSession.CurrentUser.UserId);
        }
        DataContext = _viewModel;

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        BarcodeSearchBox.Focus();
        Keyboard.Focus(BarcodeSearchBox);
    }

    private void UpdateClock() =>
        _viewModel.CurrentDateTime = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");

    private void RefocusBarcodeInput()
    {
        _viewModel.SearchText = string.Empty;
        BarcodeSearchBox.Focus();
    }

    private bool EnsureShiftOpen()
    {
        if (_viewModel.IsShiftOpen)
            return true;

        MessageBox.Show("Спочатку відкрийте зміну.", "Каса", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    private bool RequireManagerApproval()
    {
        if (PosManagerPasswordWindow.Confirm(this))
            return true;

        return false;
    }

    private void BarcodeSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        TryAddFromSearch();
    }

    private void AddItem_Click(object sender, RoutedEventArgs e) => TryAddFromSearch();

    private void TryAddFromSearch()
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        var query = _viewModel.SearchText.Trim();
        if (string.IsNullOrEmpty(query))
            return;

        var book = BookRepository.FindForPos(query);
        if (book is null || !_viewModel.TryAddBook(book))
        {
            _viewModel.SearchText = string.Empty;
            BarcodeSearchBox.Focus();
            return;
        }

        RefocusBarcodeInput();
    }

    private void CatalogButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        var book = PosCatalogWindow.PickBook(this);
        if (book is null) return;

        if (!_viewModel.TryAddBook(book))
            MessageBox.Show("Неможливо додати товар (немає на складі).", "Каталог", MessageBoxButton.OK, MessageBoxImage.Warning);

        RefocusBarcodeInput();
    }

    private void Refund_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        if (_viewModel.CartItems.Count > 0)
        {
            if (MessageBox.Show("Очистити поточний кошик і відкрити пошук чека?", "Повернення",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
        }

        var order = PosReceiptSearchWindow.PickReceipt(this);
        if (order is null) return;

        _viewModel.LoadOrderIntoCart(order);
        RefocusBarcodeInput();
    }

    private void ShiftToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked) return;

        if (_viewModel.IsShiftOpen)
            CloseCurrentShift();
        else
            OpenNewShift();
    }

    private void OpenNewShift()
    {
        if (AppSession.CurrentUser is null) return;

        var openedAt = DateTime.Now;
        var existing = ShiftRepository.GetOpenShiftForUser(AppSession.CurrentUser.UserId);

        if (existing is not null)
        {
            ShiftRepository.UpdateOpenedAt(existing.ShiftId, openedAt);
            _viewModel.OpenShift(existing.ShiftId, openedAt);
        }
        else
        {
            var shift = ShiftRepository.OpenShift(AppSession.CurrentUser.UserId);
            _viewModel.OpenShift(shift.ShiftId, shift.OpenedAt);
        }

        AppDataService.RefreshUsersAndShiftsCache();
    }

    private void CloseCurrentShift()
    {
        if (_viewModel.CurrentShiftId is not int shiftId) return;

        if (_viewModel.CartItems.Count > 0)
        {
            MessageBox.Show("Очистіть кошик перед закриттям зміни.", "Закриття зміни",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var report = ShiftReportService.BuildZReport(shiftId, _viewModel.CashierName);
        if (!ShiftReportWindow.ConfirmClose(this, report))
            return;

        var startingCash = AppDataStore.Shifts
            .FirstOrDefault(s => s.ShiftId == shiftId)?.StartingCash ?? 0;

        ShiftRepository.CloseShift(shiftId, startingCash + report.TotalCash);
        _viewModel.CloseShift();
        AppDataService.RefreshUsersAndShiftsCache();

        AuditLogService.Log(
            AuditCategories.Format(AuditCategories.System, $"Закриття зміни №{shiftId}"),
            AppSession.CurrentUser?.UserId);

        _clockTimer.Stop();
        AppSession.Clear();

        var login = new LoginWindow();
        login.Show();
        Close();
    }

    private void LockScreen_Click(object sender, RoutedEventArgs e)
    {
        _isLocked = true;
        LockOverlay.Visibility = Visibility.Visible;
        UnlockPasswordBox.Clear();
        UnlockErrorText.Visibility = Visibility.Collapsed;
        UnlockPasswordBox.Focus();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e) => TryUnlock();

    private void UnlockPasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            TryUnlock();
        }
    }

    private void TryUnlock()
    {
        if (PosAuthService.VerifyUnlockPassword(UnlockPasswordBox.Password))
        {
            _isLocked = false;
            LockOverlay.Visibility = Visibility.Collapsed;
            RefocusBarcodeInput();
            return;
        }

        UnlockErrorText.Text = "Невірний пароль.";
        UnlockErrorText.Visibility = Visibility.Visible;
        UnlockPasswordBox.Clear();
        UnlockPasswordBox.Focus();
    }

    private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        if (sender is Button { Tag: CartItem item })
        {
            var book = BookRepository.FindByIdForPos(item.BookId);
            if (book is not null && item.Quantity >= book.StockQuantity)
            {
                MessageBox.Show("Недостатній залишок на складі.", "Каса", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            item.Quantity++;
            _viewModel.RefreshTotals();
        }
    }

    private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        if (sender is not Button { Tag: CartItem item })
            return;

        if (item.Quantity <= 1)
        {
            DeleteRow_Click(sender, e);
            return;
        }

        if (!RequireManagerApproval())
            return;

        item.Quantity--;
        _viewModel.RefreshTotals();
    }

    private void DeleteRow_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        if (sender is not Button { Tag: CartItem item })
            return;

        if (!RequireManagerApproval())
            return;

        _viewModel.CartItems.Remove(item);
        _viewModel.RefreshRowNumbers();
        _viewModel.RefreshTotals();
        RefocusBarcodeInput();
    }

    private void QuantityTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox || textBox.DataContext is not CartItem item)
            return;

        if (!int.TryParse(textBox.Text, out var newQty) || newQty < 1)
        {
            textBox.Text = item.Quantity.ToString();
            return;
        }

        if (newQty < item.Quantity && !RequireManagerApproval())
        {
            textBox.Text = item.Quantity.ToString();
            return;
        }

        if (newQty > item.Quantity)
        {
            var book = BookRepository.FindByIdForPos(item.BookId);
            if (book is not null && newQty > book.StockQuantity)
            {
                MessageBox.Show("Недостатній залишок на складі.", "Каса", MessageBoxButton.OK, MessageBoxImage.Warning);
                textBox.Text = item.Quantity.ToString();
                return;
            }
        }

        item.Quantity = newQty;
        _viewModel.RefreshTotals();
    }

    private void CartDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _viewModel.RefreshTotals();
            RefocusBarcodeInput();
        });
    }

    private void ClearCart_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        if (_viewModel.CartItems.Count == 0) return;

        if (!RequireManagerApproval())
            return;

        _viewModel.ClearCart();
        RefocusBarcodeInput();
    }

    private void PrimaryAction_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked || !EnsureShiftOpen()) return;

        if (_viewModel.CartItems.Count == 0)
        {
            MessageBox.Show("Кошик порожній.", "Каса", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (_viewModel.IsRefundMode)
            SaveRefundChanges();
        else
            ProcessPayment();
    }

    private void ProcessPayment()
    {
        if (_viewModel.CurrentShiftId is not int shiftId || AppSession.CurrentUser is null)
            return;

        var method = PosPaymentWindow.Choose(this, _viewModel.TotalPayable);
        if (method is null) return;

        try
        {
            var orderId = PosSaleService.CompleteSale(
                shiftId,
                method.Value,
                _viewModel.CartItems,
                AppSession.CurrentUser.UserId);

            _viewModel.ClearCart();
            MessageBox.Show($"Оплату завершено. Чек №{orderId}.", "Каса", MessageBoxButton.OK, MessageBoxImage.Information);
            RefocusBarcodeInput();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка оплати", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveRefundChanges()
    {
        if (_viewModel.EditingOrderId is not int orderId || AppSession.CurrentUser is null)
            return;

        if (!RequireManagerApproval())
            return;

        try
        {
            OrderRepository.ReviseOrder(orderId, _viewModel.CartItems.ToList(), AppSession.CurrentUser.UserId);
            _viewModel.ClearCart();
            MessageBox.Show($"Чек №{orderId} оновлено.", "Повернення", MessageBoxButton.OK, MessageBoxImage.Information);
            RefocusBarcodeInput();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка збереження", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_isLocked) return;

        if (e.Key == Key.F2 && _viewModel.IsShiftOpen)
        {
            e.Handled = true;
            PrimaryAction_Click(sender, e);
        }
    }
}
