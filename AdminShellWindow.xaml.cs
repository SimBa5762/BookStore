using System.Windows;
using System.Windows.Controls;
using bookstore.Models;
using bookstore.Services;
using bookstore.ViewModels;

namespace bookstore;

public partial class AdminShellWindow : Window
{
    private readonly AdminShellViewModel _viewModel;
    private bool _isNavigating;

    public AdminShellWindow()
    {
        InitializeComponent();
        _viewModel = new AdminShellViewModel();
        DataContext = _viewModel;

        Loaded += (_, _) =>
        {
            if (NavListBox.Items.Count > 0)
                NavListBox.SelectedIndex = 0;
        };
    }

    // ROUTING: обробник кліку в бічному меню
    private void NavListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isNavigating || NavListBox.SelectedItem is not AdminNavItem item)
            return;

        _viewModel.NavigateTo(item.Module);
    }

    private void OpenPos_Click(object sender, RoutedEventArgs e)
    {
        var pos = new MainWindow();
        pos.Show();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        AppSession.Clear();
        var login = new LoginWindow();
        login.Show();
        Close();
    }
}
