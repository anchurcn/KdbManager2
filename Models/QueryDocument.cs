using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KdbManager2.Models;

/// <summary>
/// 查询文档模型
/// </summary>
public partial class QueryDocument : ObservableObject
{
    [ObservableProperty]
    private string filePath = string.Empty;

    [ObservableProperty]
    private string content = string.Empty;

    [ObservableProperty]
    private bool isDirty = false;

    [ObservableProperty]
    private bool isNew = true;

    [ObservableProperty]
    private string fileName = "New Query";

    /// <summary>
    /// 显示名称（包含未保存标记）
    /// </summary>
    public string DisplayName => IsDirty ? $"{FileName}*" : FileName;

    /// <summary>
    /// 文件扩展名
    /// </summary>
    public string Extension => Path.GetExtension(FilePath).ToLowerInvariant();

    /// <summary>
    /// 是否为Q文件
    /// </summary>
    public bool IsQFile => Extension == ".q" || Extension == ".kdb";

    partial void OnFilePathChanged(string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            FileName = Path.GetFileName(value);
            IsNew = false;
        }
        OnPropertyChanged(nameof(DisplayName));
    }

    partial void OnFileNameChanged(string value)
    {
        OnPropertyChanged(nameof(DisplayName));
    }

    partial void OnIsDirtyChanged(bool value)
    {
        OnPropertyChanged(nameof(DisplayName));
    }

    partial void OnContentChanged(string value)
    {
        if (!IsNew || !string.IsNullOrEmpty(FilePath))
        {
            IsDirty = true;
        }
    }

    /// <summary>
    /// 标记为已保存
    /// </summary>
    public void MarkAsSaved()
    {
        IsDirty = false;
    }

    /// <summary>
    /// 标记为新文件
    /// </summary>
    public void MarkAsNew(string defaultName = "New Query")
    {
        IsNew = true;
        IsDirty = false;
        FilePath = string.Empty;
        FileName = defaultName;
        Content = string.Empty;
    }
}
