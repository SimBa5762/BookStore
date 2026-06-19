using System.Windows.Controls;
using bookstore.Models.Enums;

namespace bookstore.Views.Admin;

public partial class ModulePlaceholderView : UserControl
{
    public ModulePlaceholderView(AdminModule module, string title)
    {
        InitializeComponent();
        ModuleTitleText.Text = title;
    }
}
