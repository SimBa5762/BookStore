using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using bookstore.Models;
using bookstore.Services;

namespace bookstore.ViewModels;

public class InventoryViewModel : INotifyPropertyChanged
{
    private string _searchText = string.Empty;
    private string _selectedCategory = "Усі категорії";
    private bool _showLowStockOnly;

    public ObservableCollection<string> Categories { get; } = ["Усі категорії"];

    public ObservableCollection<InventoryStockRow> AllStockItems { get; } = [];

    public ICollectionView StockItemsView { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value) return;
            _searchText = value;
            OnPropertyChanged();
            StockItemsView.Refresh();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (_selectedCategory == value) return;
            _selectedCategory = value;
            OnPropertyChanged();
            StockItemsView.Refresh();
        }
    }

    public bool ShowLowStockOnly
    {
        get => _showLowStockOnly;
        set
        {
            if (_showLowStockOnly == value) return;
            _showLowStockOnly = value;
            OnPropertyChanged();
            StockItemsView.Refresh();
        }
    }

    public InventoryViewModel()
    {
        StockItemsView = CollectionViewSource.GetDefaultView(AllStockItems);
        StockItemsView.Filter = FilterStockRow;
        ReloadFromStore();
    }

    public void ReloadFromStore()
    {
        AllStockItems.Clear();

        foreach (var book in AppDataStore.Books.OrderBy(b => b.Title))
        {
            AllStockItems.Add(new InventoryStockRow
            {
                BookId = book.BookId,
                Isbn = book.Isbn ?? string.Empty,
                Title = book.Title,
                Category = book.Category?.Name ?? "Без категорії",
                RetailPrice = book.RetailPrice,
                StockQuantity = book.StockQuantity,
                Author = book.Author ?? string.Empty
            });
        }

        Categories.Clear();
        Categories.Add("Усі категорії");
        foreach (var category in AllStockItems
                     .Select(i => i.Category)
                     .Where(c => !string.IsNullOrWhiteSpace(c))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(c => c))
        {
            Categories.Add(category);
        }

        // Після будь-якого збереження (оприбуткування/списання/інвентаризація)
        // повертаємо фільтр категорій у дефолтний стан.
        SelectedCategory = "Усі категорії";
        StockItemsView.Refresh();
    }

    private bool FilterStockRow(object obj)
    {
        if (obj is not InventoryStockRow row) return false;

        if (ShowLowStockOnly && row.StockQuantity >= 5)
            return false;

        if (SelectedCategory != "Усі категорії" &&
            !string.Equals(row.Category, SelectedCategory, StringComparison.OrdinalIgnoreCase))
            return false;

        if (string.IsNullOrWhiteSpace(SearchText))
            return true;

        var q = SearchText.Trim();
        return row.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
               || row.Isbn.Contains(q, StringComparison.OrdinalIgnoreCase)
               || row.Author.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
