using KdbManager2.Models;

namespace KdbManager2.Services;

/// <summary>
/// 文件操作服务接口
/// </summary>
public interface IFileService
{
    /// <summary>
    /// 显示打开文件对话框
    /// </summary>
    /// <returns>选择的文件路径，如果取消则返回null</returns>
    Task<string?> ShowOpenFileDialogAsync();

    /// <summary>
    /// 显示保存文件对话框
    /// </summary>
    /// <param name="defaultFileName">默认文件名</param>
    /// <returns>选择的文件路径，如果取消则返回null</returns>
    Task<string?> ShowSaveFileDialogAsync(string? defaultFileName = null);

    /// <summary>
    /// 从文件加载查询文档
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>查询文档</returns>
    Task<QueryDocument> LoadDocumentAsync(string filePath);

    /// <summary>
    /// 保存查询文档到文件
    /// </summary>
    /// <param name="document">查询文档</param>
    /// <param name="filePath">文件路径</param>
    Task SaveDocumentAsync(QueryDocument document, string filePath);

    /// <summary>
    /// 获取最近打开的文件列表
    /// </summary>
    /// <returns>最近文件列表</returns>
    Task<List<string>> GetRecentFilesAsync();

    /// <summary>
    /// 添加文件到最近文件列表
    /// </summary>
    /// <param name="filePath">文件路径</param>
    Task AddToRecentFilesAsync(string filePath);

    /// <summary>
    /// 清除最近文件列表
    /// </summary>
    Task ClearRecentFilesAsync();

    /// <summary>
    /// 检查文件是否存在
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>文件是否存在</returns>
    bool FileExists(string filePath);

    /// <summary>
    /// 获取文件的显示名称
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>文件显示名称</returns>
    string GetDisplayName(string filePath);
}
