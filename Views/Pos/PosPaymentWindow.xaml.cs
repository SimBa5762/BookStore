using System.Globalization;
using System.Windows;
using bookstore.Models.Enums;

namespace bookstore.Views.Pos;

public partial class PosPaymentWindow : Window
{
    public PaymentMethod? SelectedMethod { get; private set; }

    public PosPaymentWindow(decimal totalAmount)
    {
        InitializeComponent();
        AmountTextBlock.Text = totalAmount.ToString("N2", new CultureInfo("uk-UA")) + " грн";
    }

    private void Cash_Click(object sender, RoutedEventArgs e) => CloseWith(PaymentMethod.Cash);

    private void Card_Click(object sender, RoutedEventArgs e) => CloseWith(PaymentMethod.Card);

    private void CloseWith(PaymentMethod method)
    {
        SelectedMethod = method;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static PaymentMethod? Choose(Window owner, decimal totalAmount)
    {
        var dialog = new PosPaymentWindow(totalAmount) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.SelectedMethod : null;
    }
}
