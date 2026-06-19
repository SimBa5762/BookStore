using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace bookstore.Models;

public class InventoryCheckRow : INotifyPropertyChanged
{
    private int _actualQuantity;

    public int BookId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int ExpectedQuantity { get; init; }

    public int ActualQuantity
    {
        get => _actualQuantity;
        set
        {
            if (_actualQuantity == value) return;
            _actualQuantity = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Difference));
        }
    }

    public int Difference => ActualQuantity - ExpectedQuantity;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
