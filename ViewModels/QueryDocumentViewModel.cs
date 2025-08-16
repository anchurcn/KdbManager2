using System.IO;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KdbManager2.Models;

namespace KdbManager2.ViewModels;

/// <summary>
/// 查询文档视图模型
/// </summary>
public partial class QueryDocumentViewModel : ObservableObject
{
    [ObservableProperty]
    private QueryDocument document;

    [ObservableProperty]
    private int caretIndex = 0;

    [ObservableProperty]
    private string selectedText = string.Empty;

    [ObservableProperty]
    private bool isActive = false;

    public QueryDocumentViewModel(QueryDocument document)
    {
        Document = document;
        
        // Initialize commands
        SaveCommand = new AsyncRelayCommand(SaveAsync, CanSave);
        SaveAsCommand = new AsyncRelayCommand(SaveAsAsync);
        CloseCommand = new AsyncRelayCommand<bool?>(CloseAsync);
        
        // Subscribe to document changes
        Document.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(QueryDocument.IsDirty))
            {
                ((AsyncRelayCommand)SaveCommand).NotifyCanExecuteChanged();
            }
        };
    }

    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand CloseCommand { get; }

    /// <summary>
    /// 文档内容（双向绑定到编辑器）
    /// </summary>
    public string Content
    {
        get => Document.Content;
        set
        {
            if (Document.Content != value)
            {
                Document.Content = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// 显示名称
    /// </summary>
    public string DisplayName => Document.DisplayName;

    /// <summary>
    /// 文件路径
    /// </summary>
    public string FilePath => Document.FilePath;

    /// <summary>
    /// 是否为新文件
    /// </summary>
    public bool IsNew => Document.IsNew;

    /// <summary>
    /// 是否有未保存的更改
    /// </summary>
    public bool IsDirty => Document.IsDirty;

    private bool CanSave()
    {
        return Document.IsDirty;
    }

    private async Task SaveAsync()
    {
        if (Document.IsNew)
        {
            await SaveAsAsync();
        }
        else
        {
            await SaveToFileAsync(Document.FilePath);
        }
    }

    private Task SaveAsAsync()
    {
        // This will be implemented with file dialog
        // For now, just mark as saved
        // TODO: Show SaveFileDialog and save to selected path
        return Task.CompletedTask;
    }

    private Task<bool?> CloseAsync(bool? forceClose = null)
    {
        if (Document.IsDirty && forceClose != true)
        {
            // TODO: Show save confirmation dialog
            // For now, just return false to prevent closing
            return Task.FromResult<bool?>(false);
        }

        return Task.FromResult<bool?>(true);
    }

    private async Task SaveToFileAsync(string filePath)
    {
        try
        {
            await File.WriteAllTextAsync(filePath, Document.Content);
            Document.FilePath = filePath;
            Document.MarkAsSaved();
        }
        catch (Exception ex)
        {
            // TODO: Show error message
            throw new InvalidOperationException($"Failed to save file: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 从文件加载内容
    /// </summary>
    public async Task LoadFromFileAsync(string filePath)
    {
        try
        {
            var content = await File.ReadAllTextAsync(filePath);
            Document.FilePath = filePath;
            Document.Content = content;
            Document.MarkAsSaved();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to load file: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 获取当前行文本
    /// </summary>
    public string GetCurrentLine()
    {
        if (string.IsNullOrEmpty(Content))
            return string.Empty;

        var text = Content;
        var caretIndex = Math.Min(CaretIndex, text.Length);

        // Find the start of the current line
        var lineStart = text.LastIndexOf('\n', caretIndex - 1) + 1;

        // Find the end of the current line
        var lineEnd = text.IndexOf('\n', caretIndex);
        if (lineEnd == -1) lineEnd = text.Length;

        return text.Substring(lineStart, lineEnd - lineStart).Trim();
    }

    /// <summary>
    /// 获取要执行的查询文本
    /// </summary>
    public string GetQueryToExecute()
    {
        return !string.IsNullOrWhiteSpace(SelectedText) ? SelectedText : Content;
    }
}
