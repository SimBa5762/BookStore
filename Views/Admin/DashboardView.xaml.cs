using System.Windows.Controls;
using bookstore.ViewModels;

namespace bookstore.Views.Admin;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        DataContext = new DashboardViewModel();
    }
}
