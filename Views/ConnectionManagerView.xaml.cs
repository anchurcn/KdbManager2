using System.Windows.Controls;
using KdbManager2.ViewModels;

namespace KdbManager2.Views;

/// <summary>
/// Interaction logic for ConnectionManagerView.xaml
/// </summary>
public partial class ConnectionManagerView : UserControl
{
    public ConnectionManagerView()
    {
        InitializeComponent();
    }

    public ConnectionManagerView(ConnectionManagerViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}
