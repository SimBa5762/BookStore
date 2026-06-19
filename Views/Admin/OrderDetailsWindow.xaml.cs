using System.Windows;
using bookstore.Models;

namespace bookstore.Views.Admin;

public partial class OrderDetailsWindow : Window
{
    public OrderDetailsWindow(SalesOrderRow order)
    {
        InitializeComponent();
        DataContext = order;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
