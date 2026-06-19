using System.Globalization;
using System.Windows.Data;

namespace bookstore.Converters;

public class CurrencyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal d)
            return d.ToString("N2", culture) + " ₴";
        if (value is double db)
            return db.ToString("N2", culture) + " ₴";
        return "0,00 ₴";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
