using System.Windows;

namespace KdbManager2.Services;

/// <summary>
/// 对话框服务接口
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// 显示消息框
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">标题</param>
    /// <param name="button">按钮类型</param>
    /// <param name="icon">图标类型</param>
    /// <returns>用户选择的结果</returns>
    MessageBoxResult ShowMessageBox(string message, string title = "KDB Manager", 
        MessageBoxButton button = MessageBoxButton.OK, MessageBoxImage icon = MessageBoxImage.Information);

    /// <summary>
    /// 显示确认对话框
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">标题</param>
    /// <returns>用户是否确认</returns>
    bool ShowConfirmation(string message, string title = "Confirm");

    /// <summary>
    /// 显示保存确认对话框
    /// </summary>
    /// <param name="fileName">文件名</param>
    /// <returns>保存结果：Yes=保存，No=不保存，Cancel=取消</returns>
    MessageBoxResult ShowSaveConfirmation(string fileName);

    /// <summary>
    /// 显示错误消息
    /// </summary>
    /// <param name="message">错误消息</param>
    /// <param name="title">标题</param>
    void ShowError(string message, string title = "Error");

    /// <summary>
    /// 显示警告消息
    /// </summary>
    /// <param name="message">警告消息</param>
    /// <param name="title">标题</param>
    void ShowWarning(string message, string title = "Warning");

    /// <summary>
    /// 显示信息消息
    /// </summary>
    /// <param name="message">信息消息</param>
    /// <param name="title">标题</param>
    void ShowInformation(string message, string title = "Information");
}
