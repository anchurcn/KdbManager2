using System.Windows;

namespace KdbManager2.Services;

/// <summary>
/// 对话框服务实现
/// </summary>
public class DialogService : IDialogService
{
    public MessageBoxResult ShowMessageBox(string message, string title = "KDB Manager", 
        MessageBoxButton button = MessageBoxButton.OK, MessageBoxImage icon = MessageBoxImage.Information)
    {
        return MessageBox.Show(message, title, button, icon);
    }

    public bool ShowConfirmation(string message, string title = "Confirm")
    {
        var result = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public MessageBoxResult ShowSaveConfirmation(string fileName)
    {
        var message = $"The document '{fileName}' has unsaved changes.\n\nDo you want to save the changes?";
        return MessageBox.Show(message, "Save Changes", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
    }

    public void ShowError(string message, string title = "Error")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public void ShowWarning(string message, string title = "Warning")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public void ShowInformation(string message, string title = "Information")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
