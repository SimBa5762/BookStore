using System.Windows;
using System.Windows.Controls;
using bookstore.Models;
using bookstore.ViewModels;

namespace bookstore.Views.Admin;

public partial class SalesShiftsView : UserControl
{
    private readonly SalesShiftsViewModel _viewModel = new();

    public SalesShiftsView()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void XReport_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SalesShiftRow shift }) return;
        var report = _viewModel.BuildReport(shift);
        var modal = new ShiftReportWindow(report) { Owner = Window.GetWindow(this) };
        modal.ShowDialog();
    }

    private void ZReport_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SalesShiftRow shift }) return;
        var report = _viewModel.BuildReport(shift);
        var modal = new ShiftReportWindow(report) { Owner = Window.GetWindow(this) };
        modal.ShowDialog();
    }

    private void ViewDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SalesOrderRow order }) return;
        var modal = new OrderDetailsWindow(order) { Owner = Window.GetWindow(this) };
        modal.ShowDialog();
    }
}
