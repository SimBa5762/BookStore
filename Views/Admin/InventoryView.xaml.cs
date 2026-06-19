using System.Windows;
using System.Windows.Controls;
using bookstore.ViewModels;

namespace bookstore.Views.Admin;

public partial class InventoryView : UserControl
{
    private readonly InventoryViewModel _viewModel = new();

    public InventoryView()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void ReceiveGoods_Click(object sender, RoutedEventArgs e)
    {
        var modal = new ReceiveGoodsWindow { Owner = Window.GetWindow(this) };
        if (modal.ShowDialog() == true)
            _viewModel.ReloadFromStore();
    }

    private void WriteOff_Click(object sender, RoutedEventArgs e)
    {
        var modal = new WriteOffWindow { Owner = Window.GetWindow(this) };
        if (modal.ShowDialog() == true)
            _viewModel.ReloadFromStore();
    }

    private void InventoryCheck_Click(object sender, RoutedEventArgs e)
    {
        var modal = new InventoryCheckWindow { Owner = Window.GetWindow(this) };
        if (modal.ShowDialog() == true)
            _viewModel.ReloadFromStore();
    }

}
