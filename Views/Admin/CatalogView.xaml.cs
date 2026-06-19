using System.Windows;
using System.Windows.Controls;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models.Entities;
using bookstore.Services;
using bookstore.ViewModels;

namespace bookstore.Views.Admin;

public partial class CatalogView : UserControl
{
    private readonly CatalogViewModel _viewModel = new();

    public CatalogView()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += (_, _) => Reload();
    }

    private void SearchTitleTextBox_TextChanged(object sender, TextChangedEventArgs e) =>
        Reload(SearchTitleTextBox.Text);

    private void AddBook_Click(object sender, RoutedEventArgs e)
    {
        var editor = new BookEditorWindow { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true) return;

        try
        {
            BookRepository.Add(editor.ResultBook);
            CatalogAuditLogger.LogBookAdded(editor.ResultBook);
            RefreshCaches();
            Reload(SearchTitleTextBox.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося додати книгу: {ex.Message}", "Каталог", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void EditBook_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Book book }) return;

        var editor = new BookEditorWindow(book) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true) return;

        try
        {
            BookRepository.Update(editor.ResultBook);
            CatalogAuditLogger.LogBookUpdated(book, editor.ResultBook);
            RefreshCaches();
            Reload(SearchTitleTextBox.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося оновити книгу: {ex.Message}", "Каталог", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DeleteBook_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Book book }) return;

        var confirm = MessageBox.Show(
            $"Видалити книгу «{book.Title}»?",
            "Підтвердження",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            BookRepository.Delete(book.BookId);
            CatalogAuditLogger.LogBookDeleted(book);
            RefreshCaches();
            Reload(SearchTitleTextBox.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося видалити книгу: {ex.Message}", "Каталог", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void RefreshCaches()
    {
        AppDataService.RefreshBooksCache();
        AppDataService.RefreshAuditLogsCache();
    }

    private void Reload(string? titleFilter = null) => _viewModel.LoadBooks(titleFilter);
}
