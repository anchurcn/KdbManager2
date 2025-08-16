using System.Windows;
using System.Windows.Controls;
using KdbManager2.ViewModels;

namespace KdbManager2.Views;

/// <summary>
/// Interaction logic for DatabaseObjectsView.xaml
/// </summary>
public partial class DatabaseObjectsView : UserControl
{
    public DatabaseObjectsView()
    {
        InitializeComponent();
    }

    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is DatabaseObjectsViewModel viewModel && e.NewValue is DatabaseObjectTreeNode node)
        {
            viewModel.SelectedNode = node;
        }
    }

    private void CopyName_Click(object sender, RoutedEventArgs e)
    {
        if (DatabaseObjectsTreeView.SelectedItem is DatabaseObjectTreeNode node && !node.IsCategory)
        {
            Clipboard.SetText(node.Name);
        }
    }

    private void GenerateQuery_Click(object sender, RoutedEventArgs e)
    {
        if (DatabaseObjectsTreeView.SelectedItem is DatabaseObjectTreeNode node && !node.IsCategory)
        {
            string query = node.Type switch
            {
                Models.DatabaseObjectType.Table => $"select from {node.Name}",
                Models.DatabaseObjectType.Function => $"{node.Name}[]",
                Models.DatabaseObjectType.Variable => node.Name,
                _ => node.Name
            };
            
            Clipboard.SetText(query);
            
            // Optionally, you could raise an event or use a messenger to send the query to the query editor
            // For now, we'll just copy to clipboard
        }
    }
}

/// <summary>
/// Converter to convert string to visibility
/// </summary>
public class StringToVisibilityConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
