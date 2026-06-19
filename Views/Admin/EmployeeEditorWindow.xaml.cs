using System.Windows;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models.Entities;

namespace bookstore.Views.Admin;

public partial class EmployeeEditorWindow : Window
{
    private readonly User? _sourceUser;
    private readonly List<Role> _roles;

    public User ResultUser { get; private set; } = new();
    public string? NewPassword { get; private set; }

    public EmployeeEditorWindow(User? sourceUser = null)
    {
        InitializeComponent();
        _sourceUser = sourceUser;
        _roles = RoleRepository.GetAssignableRoles();
        RoleComboBox.ItemsSource = _roles;

        if (_roles.Count == 0)
        {
            ShowError("У базі даних не знайдено ролей «Менеджер» або «Продавець».");
            return;
        }

        if (_sourceUser is null)
        {
            RoleComboBox.SelectedIndex = 0;
            return;
        }

        HeaderText.Text = "Редагувати користувача";
        PasswordLabel.Text = "Новий пароль (необов'язково)";
        FullNameTextBox.Text = _sourceUser.FullName;
        LoginTextBox.Text = _sourceUser.Login;

        RoleComboBox.SelectedItem =
            _roles.FirstOrDefault(r => r.RoleId == _sourceUser.RoleId) ?? _roles[0];
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Visibility = Visibility.Collapsed;

        if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
        {
            ShowError("Вкажіть ПІБ користувача.");
            return;
        }

        if (string.IsNullOrWhiteSpace(LoginTextBox.Text))
        {
            ShowError("Вкажіть логін.");
            return;
        }

        var password = PasswordBox.Password;
        if (_sourceUser is null && string.IsNullOrEmpty(password))
        {
            ShowError("Вкажіть пароль для нового користувача.");
            return;
        }

        if (password.Length > 0 && password.Length < 4)
        {
            ShowError("Пароль має містити щонайменше 4 символи.");
            return;
        }

        if (RoleComboBox.SelectedItem is not Role selectedRole)
        {
            ShowError("Оберіть роль.");
            return;
        }

        var login = LoginTextBox.Text.Trim();
        if (UserRepository.LoginExists(login, _sourceUser?.UserId))
        {
            ShowError("Користувач з таким логіном уже існує.");
            return;
        }

        ResultUser = new User
        {
            UserId = _sourceUser?.UserId ?? 0,
            RoleId = selectedRole.RoleId,
            FullName = FullNameTextBox.Text.Trim(),
            Login = login,
            PasswordHash = _sourceUser?.PasswordHash ?? string.Empty,
            IsActive = _sourceUser?.IsActive ?? true,
            Role = selectedRole
        };

        NewPassword = string.IsNullOrEmpty(password) ? null : password;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void ShowError(string message)
    {
        ErrorTextBlock.Text = message;
        ErrorTextBlock.Visibility = Visibility.Visible;
    }
}
