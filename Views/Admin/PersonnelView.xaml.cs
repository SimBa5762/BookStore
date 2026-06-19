using System.Windows;
using System.Windows.Controls;
using bookstore.DB;
using bookstore.Helpers;
using bookstore.Models;
using bookstore.Services;
using bookstore.ViewModels;
using bookstore.Views.Admin;

namespace bookstore.Views.Admin;

public partial class PersonnelView : UserControl
{
    private readonly PersonnelViewModel _viewModel = new();

    public PersonnelView()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += (_, _) => Reload();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => Reload();

    private void RoleFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => Reload();

    private void AddPersonnel_Click(object sender, RoutedEventArgs e)
    {
        var editor = new EmployeeEditorWindow { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true) return;

        try
        {
            UserRepository.Add(editor.ResultUser, editor.NewPassword!);
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Personnel,
                $"Додано користувача «{editor.ResultUser.FullName}» ({editor.ResultUser.Role?.Name})"));
            RefreshPersonnelCaches();
            Reload();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося додати користувача: {ex.Message}", "Персонал",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void EditPersonnel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PersonnelRow row }) return;

        var user = UserRepository.GetById(row.UserId);
        if (user is null)
        {
            MessageBox.Show("Користувача не знайдено.", "Персонал", MessageBoxButton.OK, MessageBoxImage.Warning);
            Reload();
            return;
        }

        if (string.Equals(user.Role?.Name, RoleNames.Owner, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Редагування облікового запису власника недоступне.", "Персонал",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new EmployeeEditorWindow(user) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true) return;

        try
        {
            UserRepository.Update(editor.ResultUser, editor.NewPassword);
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Personnel,
                $"Оновлено користувача «{editor.ResultUser.FullName}»"));
            RefreshPersonnelCaches();
            Reload();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося оновити користувача: {ex.Message}", "Персонал",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DeactivatePersonnel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PersonnelRow row }) return;

        var user = UserRepository.GetById(row.UserId);
        if (user is null)
        {
            MessageBox.Show("Користувача не знайдено.", "Персонал", MessageBoxButton.OK, MessageBoxImage.Warning);
            Reload();
            return;
        }

        if (string.Equals(user.Role?.Name, RoleNames.Owner, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Неможливо деактивувати обліковий запис власника.", "Персонал",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (AppSession.CurrentUser?.UserId == row.UserId)
        {
            MessageBox.Show("Неможливо деактивувати власний обліковий запис.", "Персонал",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!row.IsActive)
        {
            var activate = MessageBox.Show(
                $"Активувати користувача «{row.FullName}»?",
                "Персонал",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (activate != MessageBoxResult.Yes) return;

            try
            {
                UserRepository.SetActive(row.UserId, true);
                AuditLogService.Log(AuditCategories.Format(
                    AuditCategories.Personnel,
                    $"Активовано користувача «{row.FullName}»"));
                RefreshPersonnelCaches();
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не вдалося активувати користувача: {ex.Message}", "Персонал",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return;
        }

        var confirm = MessageBox.Show(
            $"Деактивувати користувача «{row.FullName}»?",
            "Персонал",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            UserRepository.SetActive(row.UserId, false);
            AuditLogService.Log(AuditCategories.Format(
                AuditCategories.Personnel,
                $"Деактивовано користувача «{row.FullName}»"));
            RefreshPersonnelCaches();
            Reload();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося деактивувати користувача: {ex.Message}", "Персонал",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Reload()
    {
        var roleFilter = RoleFilterComboBox.SelectedItem as string ?? "Усі ролі";
        _viewModel.ReloadFromStore(SearchTextBox.Text, roleFilter);
    }

    private static void RefreshPersonnelCaches()
    {
        AppDataService.RefreshUsersAndShiftsCache();
        AppDataService.RefreshAuditLogsCache();
    }
}
