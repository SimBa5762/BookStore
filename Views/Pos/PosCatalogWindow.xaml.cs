using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore.Views.Pos;

public partial class PosCatalogWindow : Window
{
    public Book? SelectedBook { get; private set; }

    public PosCatalogWindow()
    {
        InitializeComponent();
        LoadCatalog();
    }

    private void LoadCatalog()
    {
        CatalogTreeView.Items.Clear();

        var books = AppDataStore.Books
            .Where(b => b.IsActive && b.StockQuantity > 0)
            .OrderBy(b => b.Title)
            .ToList();

        var byCategory = books.GroupBy(b => b.Category?.Name ?? "Без категорії")
            .OrderBy(g => g.Key);

        foreach (var group in byCategory)
        {
            var categoryNode = new TreeViewItem
            {
                Header = $"{group.Key} ({group.Count()})",
                IsExpanded = true
            };

            foreach (var book in group)
            {
                var label = $"{book.Title} — {book.RetailPrice:N2} грн (залишок: {book.StockQuantity})";
                var bookNode = new TreeViewItem
                {
                    Header = label,
                    Tag = book
                };
                categoryNode.Items.Add(bookNode);
            }

            CatalogTreeView.Items.Add(categoryNode);
        }
    }

    private Book? GetSelectedBook()
    {
        if (CatalogTreeView.SelectedItem is TreeViewItem { Tag: Book book })
            return book;
        return null;
    }

    private void AddSelected_Click(object sender, RoutedEventArgs e)
    {
        var book = GetSelectedBook();
        if (book is null)
        {
            MessageBox.Show("Оберіть товар у каталозі.", "Каталог", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SelectedBook = book;
        DialogResult = true;
        Close();
    }

    private void CatalogTreeView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var book = GetSelectedBook();
        if (book is null) return;

        SelectedBook = book;
        DialogResult = true;
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static Book? PickBook(Window owner)
    {
        var dialog = new PosCatalogWindow { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.SelectedBook : null;
    }
}
