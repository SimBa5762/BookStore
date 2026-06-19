using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using bookstore.DB;
using bookstore.Models;
using bookstore.Models.Entities;

namespace bookstore.ViewModels;

public class PosViewModel : INotifyPropertyChanged
{
    private string _cashierName = string.Empty;
    private string _currentDateTime = string.Empty;
    private string _shiftStatus = "Зміна закрита";
    private string _searchText = string.Empty;
    private bool _isRefundMode;
    private bool _isShiftOpen;
    private int? _currentShiftId;
    private int? _editingOrderId;

    public string CashierName
    {
        get => _cashierName;
        set { _cashierName = value; OnPropertyChanged(); }
    }

    public string CurrentDateTime
    {
        get => _currentDateTime;
        set { _currentDateTime = value; OnPropertyChanged(); }
    }

    public string ShiftStatus
    {
        get => _shiftStatus;
        set { _shiftStatus = value; OnPropertyChanged(); }
    }

    public string SearchText
    {
        get => _searchText;
        set { _searchText = value; OnPropertyChanged(); }
    }

    public bool IsRefundMode
    {
        get => _isRefundMode;
        set
        {
            if (_isRefundMode == value) return;
            _isRefundMode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSaleMode));
            OnPropertyChanged(nameof(PrimaryActionLabel));
        }
    }

    public bool IsSaleMode => !IsRefundMode;

    public string PrimaryActionLabel => IsRefundMode ? "Зберегти зміни" : "Оплатити";

    public bool IsShiftOpen
    {
        get => _isShiftOpen;
        set
        {
            if (_isShiftOpen == value) return;
            _isShiftOpen = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShiftToggleLabel));
            OnPropertyChanged(nameof(CanOperatePos));
        }
    }

    public string ShiftToggleLabel => IsShiftOpen ? "Закрити зміну" : "Відкрити зміну";

    public bool CanOperatePos => IsShiftOpen;

    public int? CurrentShiftId
    {
        get => _currentShiftId;
        set => _currentShiftId = value;
    }

    public int? EditingOrderId
    {
        get => _editingOrderId;
        set => _editingOrderId = value;
    }

    public ObservableCollection<CartItem> CartItems { get; } = new();

    public int TotalItems => CartItems.Sum(i => i.Quantity);

    public decimal TotalPayable => CartItems.Sum(i => i.Subtotal);

    public PosViewModel()
    {
        CartItems.CollectionChanged += (_, _) => RefreshTotals();
    }

    public void InitializeShiftState(int userId)
    {
        IsShiftOpen = false;
        CurrentShiftId = null;
        ShiftStatus = "Зміна закрита";
    }

    public void OpenShift(int shiftId, DateTime openedAt)
    {
        CurrentShiftId = shiftId;
        IsShiftOpen = true;
        ShiftStatus = $"Зміна відкрита: {openedAt:HH:mm}";
    }

    public void CloseShift()
    {
        CurrentShiftId = null;
        IsShiftOpen = false;
        ShiftStatus = "Зміна закрита";
    }

    public bool TryAddBook(Book book)
    {
        if (!book.IsActive || book.StockQuantity <= 0)
            return false;

        var existing = CartItems.FirstOrDefault(i => i.BookId == book.BookId);
        if (existing is not null)
        {
            if (existing.Quantity >= book.StockQuantity)
                return false;

            existing.Quantity++;
            RefreshTotals();
            return true;
        }

        var item = CreateCartItem(book, 1);
        HookCartItem(item);
        CartItems.Add(item);
        RefreshRowNumbers();
        RefreshTotals();
        return true;
    }

    public void LoadOrderIntoCart(Order order)
    {
        CartItems.Clear();
        EditingOrderId = order.OrderId;
        IsRefundMode = true;

        foreach (var orderItem in order.Items)
        {
            var book = orderItem.Book ?? BookRepository.FindByIdForPos(orderItem.BookId);
            if (book is null) continue;

            var item = new CartItem
            {
                BookId = orderItem.BookId,
                OrderItemId = orderItem.OrderItemId,
                Barcode = book.Isbn ?? book.BookId.ToString(),
                Isbn = book.Isbn ?? string.Empty,
                Title = book.Title,
                UnitPrice = orderItem.PriceAtSale,
                CostPrice = orderItem.CostAtSale,
                Quantity = orderItem.Quantity
            };
            HookCartItem(item);
            CartItems.Add(item);
        }

        RefreshRowNumbers();
        RefreshTotals();
    }

    public void ClearCart()
    {
        CartItems.Clear();
        EditingOrderId = null;
        IsRefundMode = false;
        RefreshTotals();
    }

    public static CartItem CreateCartItem(Book book, int quantity) => new()
    {
        BookId = book.BookId,
        Barcode = book.Isbn ?? book.BookId.ToString(),
        Isbn = book.Isbn ?? string.Empty,
        Title = book.Title,
        UnitPrice = book.RetailPrice,
        CostPrice = book.CostPrice,
        Quantity = quantity
    };

    public void HookCartItem(CartItem item)
    {
        item.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(CartItem.Quantity) or nameof(CartItem.UnitPrice) or nameof(CartItem.Subtotal))
                RefreshTotals();
        };
    }

    public void RefreshTotals()
    {
        OnPropertyChanged(nameof(TotalItems));
        OnPropertyChanged(nameof(TotalPayable));
    }

    public void RefreshRowNumbers()
    {
        for (var i = 0; i < CartItems.Count; i++)
            CartItems[i].RowNumber = i + 1;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
