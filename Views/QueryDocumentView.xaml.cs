using System.Windows;
using System.Windows.Controls;
using KdbManager2.ViewModels;

namespace KdbManager2.Views;

/// <summary>
/// Interaction logic for QueryDocumentView.xaml
/// </summary>
public partial class QueryDocumentView : UserControl
{
    public QueryDocumentView()
    {
        InitializeComponent();
    }

    private void QueryEditor_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && DataContext is QueryDocumentViewModel viewModel)
        {
            viewModel.CaretIndex = textBox.CaretIndex;
            viewModel.SelectedText = textBox.SelectedText;
        }
    }

    private void QueryEditor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox && DataContext is QueryDocumentViewModel viewModel)
        {
            viewModel.CaretIndex = textBox.CaretIndex;
            viewModel.SelectedText = textBox.SelectedText;
        }
    }

    /// <summary>
    /// 获取编辑器焦点
    /// </summary>
    public void FocusEditor()
    {
        QueryEditor.Focus();
    }

    /// <summary>
    /// 设置光标位置
    /// </summary>
    public void SetCaretIndex(int index)
    {
        QueryEditor.CaretIndex = Math.Max(0, Math.Min(index, QueryEditor.Text.Length));
    }
}
