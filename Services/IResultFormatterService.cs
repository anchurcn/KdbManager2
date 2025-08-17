namespace KdbManager2.Services;

/// <summary>
/// 查询结果格式化服务接口
/// </summary>
public interface IResultFormatterService
{
    /// <summary>
    /// 格式化查询结果
    /// </summary>
    /// <param name="result">查询结果对象</param>
    /// <returns>格式化后的结果信息</returns>
    FormattedResult FormatResult(object? result);
}

/// <summary>
/// 格式化结果信息
/// </summary>
public class FormattedResult
{
    /// <summary>
    /// 结果类型
    /// </summary>
    public ResultType Type { get; set; }

    /// <summary>
    /// 格式化后的文本内容
    /// </summary>
    public string? TextContent { get; set; }

    /// <summary>
    /// 表格数据（如果适用）
    /// </summary>
    public object? TableData { get; set; }

    /// <summary>
    /// 原始结果对象
    /// </summary>
    public object? RawResult { get; set; }

    /// <summary>
    /// 结果摘要信息
    /// </summary>
    public string? Summary { get; set; }
}

/// <summary>
/// 结果类型枚举
/// </summary>
public enum ResultType
{
    /// <summary>
    /// 文本结果
    /// </summary>
    Text,

    /// <summary>
    /// 表格结果
    /// </summary>
    Table,

    /// <summary>
    /// JSON数组结果
    /// </summary>
    JsonArray,

    /// <summary>
    /// 错误结果
    /// </summary>
    Error,

    /// <summary>
    /// 空结果
    /// </summary>
    Empty
}
