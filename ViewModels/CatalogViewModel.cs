using System.Collections.ObjectModel;
using bookstore.DB;
using bookstore.Models.Entities;

namespace bookstore.ViewModels;

public class CatalogViewModel
{
    public ObservableCollection<Book> Books { get; } = [];

    public void LoadBooks(string? titleFilter = null)
    {
        Books.Clear();
        foreach (var book in BookRepository.GetForCatalog(titleFilter))
            Books.Add(book);
    }
}
