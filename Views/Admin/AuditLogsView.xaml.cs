using System.Windows.Controls;
using bookstore.ViewModels;

namespace bookstore.Views.Admin;

public partial class AuditLogsView : UserControl
{
    private readonly AuditLogsViewModel _viewModel = new();

    public AuditLogsView()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += (_, _) => _viewModel.ReloadFromStore();
    }

    private void PrevPage_Click(object sender, System.Windows.RoutedEventArgs e) => _viewModel.GoPrevious();

    private void NextPage_Click(object sender, System.Windows.RoutedEventArgs e) => _viewModel.GoNext();
}
