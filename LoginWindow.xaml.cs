using System.Windows;
using System.Windows.Input;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        LoadLogins();
        LoginComboBox.Focus();
    }

    private void LoadLogins()
    {
        try
        {
            LoginComboBox.ItemsSource = UserRepository.GetActiveLogins();
        }
        catch (Exception ex)
        {
            ShowError($"Не вдалося завантажити список користувачів: {ex.Message}");
        }
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        AttemptLogin();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            AttemptLogin();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void AttemptLogin()
    {
        ErrorTextBlock.Visibility = Visibility.Collapsed;

        var login = LoginComboBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            ShowError("Введіть логін і пароль.");
            return;
        }

        User? user;
        try
        {
            user = UserRepository.Authenticate(login, password);
        }
        catch (Exception ex)
        {
            ShowError($"Помилка з'єднання з базою даних: {ex.Message}");
            return;
        }

        if (user is null)
        {
            ShowError("Невірний логін або пароль.");
            PasswordBox.Clear();
            PasswordBox.Focus();
            return;
        }

        AppSession.CurrentUser = user;
        AuditLogService.Log(
            AuditCategories.Format(AuditCategories.System, $"Вхід у систему ({user.Login})"),
            user.UserId);

        Window nextWindow = AuthRouting.IsAdminUser(user)
            ? new AdminShellWindow()
            : new MainWindow();

        nextWindow.Show();
        Close();
    }

    private void ShowError(string message)
    {
        ErrorTextBlock.Text = message;
        ErrorTextBlock.Visibility = Visibility.Visible;
    }
}
