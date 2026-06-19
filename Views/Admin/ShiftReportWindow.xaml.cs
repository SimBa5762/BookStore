using System.Windows;
using bookstore.Models;

namespace bookstore.Views.Admin;

public partial class ShiftReportWindow : Window
{
    private readonly bool _requireConfirmation;

    public ShiftReportWindow(ShiftReportData report, bool requireConfirmation = false)
    {
        InitializeComponent();
        DataContext = report;
        _requireConfirmation = requireConfirmation;

        if (requireConfirmation)
        {
            Title = report.ReportType;
            CloseButton.Visibility = Visibility.Collapsed;
            CancelButton.Visibility = Visibility.Visible;
            ConfirmButton.Visibility = Visibility.Visible;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    public static bool ConfirmClose(Window owner, ShiftReportData report)
    {
        var dialog = new ShiftReportWindow(report, requireConfirmation: true) { Owner = owner };
        return dialog.ShowDialog() == true;
    }
}
