namespace KdbManager2.Services;

/// <summary>
/// 布局持久化服务接口
/// </summary>
public interface ILayoutService
{
    /// <summary>
    /// 保存布局配置
    /// </summary>
    /// <param name="layoutXml">布局XML字符串</param>
    /// <param name="layoutName">布局名称</param>
    Task SaveLayoutAsync(string layoutXml, string layoutName = "Default");

    /// <summary>
    /// 加载布局配置
    /// </summary>
    /// <param name="layoutName">布局名称</param>
    /// <returns>布局XML字符串，如果不存在则返回null</returns>
    Task<string?> LoadLayoutAsync(string layoutName = "Default");

    /// <summary>
    /// 获取所有可用的布局名称
    /// </summary>
    /// <returns>布局名称列表</returns>
    Task<List<string>> GetAvailableLayoutsAsync();

    /// <summary>
    /// 删除布局配置
    /// </summary>
    /// <param name="layoutName">布局名称</param>
    Task DeleteLayoutAsync(string layoutName);

    /// <summary>
    /// 检查布局是否存在
    /// </summary>
    /// <param name="layoutName">布局名称</param>
    /// <returns>布局是否存在</returns>
    Task<bool> LayoutExistsAsync(string layoutName);
}
