using System.Windows;
using System.Windows.Controls;
using KdbManager2.ViewModels;

namespace KdbManager2.Views;

/// <summary>
/// Interaction logic for ConnectionEditDialog.xaml
/// </summary>
public partial class ConnectionEditDialog : Window
{
    public ConnectionEditDialog()
    {
        InitializeComponent();
    }

    public ConnectionEditDialog(ConnectionEditViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseDialog = () => 
        {
            DialogResult = viewModel.DialogResult;
            Close();
        };
        
        // Set the password if it exists
        if (!string.IsNullOrEmpty(viewModel.Password))
        {
            PasswordBox.Password = viewModel.Password;
        }
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is ConnectionEditViewModel viewModel)
        {
            viewModel.Password = PasswordBox.Password;
        }
    }

    public static bool? ShowDialog(Window owner, ConnectionEditViewModel viewModel)
    {
        var dialog = new ConnectionEditDialog(viewModel)
        {
            Owner = owner
        };
        
        return dialog.ShowDialog();
    }
}
