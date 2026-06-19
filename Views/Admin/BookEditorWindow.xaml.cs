using System.Globalization;
using System.Windows;
using bookstore.DB;
using bookstore.Models.Entities;

namespace bookstore.Views.Admin;

public partial class BookEditorWindow : Window
{
    private readonly Book? _sourceBook;
    private readonly List<Category> _categories;

    public Book ResultBook { get; private set; } = new();

    public BookEditorWindow(Book? sourceBook = null)
    {
        InitializeComponent();
        _sourceBook = sourceBook;
        _categories = CategoryRepository.GetAll();
        CategoryComboBox.ItemsSource = _categories;

        if (_sourceBook is null) return;

        HeaderText.Text = "Редагувати книгу";
        TitleTextBox.Text = _sourceBook.Title;
        CategoryComboBox.SelectedItem = _categories.FirstOrDefault(c => c.CategoryId == _sourceBook.CategoryId);
        IsbnTextBox.Text = _sourceBook.Isbn;
        PublishYearTextBox.Text = _sourceBook.PublishYear?.ToString();
        AuthorTextBox.Text = _sourceBook.Author;
        CostPriceTextBox.Text = _sourceBook.CostPrice.ToString(CultureInfo.InvariantCulture);
        RetailPriceTextBox.Text = _sourceBook.RetailPrice.ToString(CultureInfo.InvariantCulture);
        WholesalePriceTextBox.Text = _sourceBook.WholesalePrice.ToString(CultureInfo.InvariantCulture);
        StockTextBox.Text = _sourceBook.StockQuantity.ToString(CultureInfo.InvariantCulture);
        IsActiveCheckBox.IsChecked = _sourceBook.IsActive;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Visibility = Visibility.Collapsed;

        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            ShowError("Вкажіть назву книги.");
            return;
        }

        if (CategoryComboBox.SelectedItem is not Category selectedCategory)
        {
            ShowError("Оберіть категорію.");
            return;
        }

        if (!TryParseDecimal(CostPriceTextBox.Text, out var costPrice) ||
            !TryParseDecimal(RetailPriceTextBox.Text, out var retailPrice) ||
            !TryParseDecimal(WholesalePriceTextBox.Text, out var wholesalePrice))
        {
            ShowError("Ціни мають бути числом (наприклад 120.50).");
            return;
        }

        if (!TryParseIntOrEmpty(PublishYearTextBox.Text, out var publishYear))
        {
            ShowError("Рік має бути цілим числом.");
            return;
        }

        if (!TryParseIntOrEmpty(StockTextBox.Text, out var stockQuantity))
        {
            ShowError("Кількість має бути цілим числом.");
            return;
        }

        ResultBook = new Book
        {
            BookId = _sourceBook?.BookId ?? 0,
            CategoryId = selectedCategory.CategoryId,
            Isbn = string.IsNullOrWhiteSpace(IsbnTextBox.Text) ? null : IsbnTextBox.Text.Trim(),
            Title = TitleTextBox.Text.Trim(),
            Author = string.IsNullOrWhiteSpace(AuthorTextBox.Text) ? null : AuthorTextBox.Text.Trim(),
            Publisher = _sourceBook?.Publisher,
            PublishYear = publishYear,
            CostPrice = costPrice,
            RetailPrice = retailPrice,
            WholesalePrice = wholesalePrice,
            StockQuantity = stockQuantity ?? 0,
            IsActive = IsActiveCheckBox.IsChecked ?? true,
            Category = selectedCategory
        };

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private static bool TryParseDecimal(string value, out decimal result) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result) ||
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("uk-UA"), out result);

    private static bool TryParseIntOrEmpty(string value, out int? result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = null;
            return true;
        }

        if (int.TryParse(value, out var parsed))
        {
            result = parsed;
            return true;
        }

        result = null;
        return false;
    }

    private void ShowError(string message)
    {
        ErrorTextBlock.Text = message;
        ErrorTextBlock.Visibility = Visibility.Visible;
    }
}
