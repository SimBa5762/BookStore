using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace bookstore.Models;

public class CartItem : INotifyPropertyChanged
{
    private int _quantity = 1;

    public int BookId { get; set; }
    public int? OrderItemId { get; set; }
    public int RowNumber { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public decimal CostPrice { get; set; }

    private decimal _unitPrice;
    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (_unitPrice == value) return;
            _unitPrice = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Subtotal));
        }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            var clamped = value < 1 ? 1 : value;
            if (_quantity == clamped) return;
            _quantity = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Subtotal));
        }
    }

    public decimal Subtotal => UnitPrice * Quantity;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
