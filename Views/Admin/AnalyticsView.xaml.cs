using System.Windows;
using System.Windows.Controls;
using bookstore.ViewModels;

namespace bookstore.Views.Admin;

public partial class AnalyticsView : UserControl
{
    public AnalyticsView()
    {
        InitializeComponent();
        DataContext = new AnalyticsViewModel();
    }

    private void ExportAbc_Click(object sender, RoutedEventArgs e)
    {
        // TODO: implement CSV/Excel export service
        MessageBox.Show("Експорт ABC-аналізу буде додано тут.", "Export", MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
