using System.Windows;
using System.Windows.Input;
using bookstore.Services;

namespace bookstore.Views.Pos;

public partial class PosManagerPasswordWindow : Window
{
    public PosManagerPasswordWindow()
    {
        InitializeComponent();
        LoginTextBox.Focus();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => TryConfirm();

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            TryConfirm();
        }
    }

    private void TryConfirm()
    {
        var login = LoginTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (PosAuthService.VerifyManagerCredentials(login, password))
        {
            DialogResult = true;
            Close();
            return;
        }

        ErrorTextBlock.Text = "Невірний логін або пароль менеджера.";
        ErrorTextBlock.Visibility = Visibility.Visible;
        PasswordBox.Clear();
        PasswordBox.Focus();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static bool Confirm(Window owner)
    {
        var dialog = new PosManagerPasswordWindow { Owner = owner };
        return dialog.ShowDialog() == true;
    }
}
