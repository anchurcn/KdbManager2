using System.Collections;
using System.Data;
using System.Text.Json;
using KdbSharp.Types;
using KdbSharp.Extensions;

namespace KdbManager2.Services;

/// <summary>
/// 查询结果格式化服务实现
/// </summary>
public class ResultFormatterService : IResultFormatterService
{
    private readonly JsonSerializerOptions _jsonOptions;

    public ResultFormatterService()
    {
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false, // 紧凑格式
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    public FormattedResult FormatResult(object? result)
    {
        if (result == null)
        {
            return new FormattedResult
            {
                Type = ResultType.Empty,
                TextContent = "null",
                Summary = "Empty result"
            };
        }

        try
        {
            // 检查是否为KdbSharp表格类型 - 优先处理，因为它们可能也实现IEnumerable
            if (result is KTable kTable)
            {
                return FormatKTable(kTable);
            }

            if (result is KKeyedTable kKeyedTable)
            {
                return FormatKKeyedTable(kKeyedTable);
            }

            if (result is KSimpleDictionary simpleDictionary)
            {
                return FormatSimpleDictionary(simpleDictionary);
            }

            // 检查是否为DataTable
            if (result is DataTable dataTable)
            {
                return FormatDataTable(dataTable);
            }

            // 检查是否为数组或集合
            if (IsArrayOrCollection(result))
            {
                return FormatArrayOrCollection(result);
            }

            // 检查是否为其他KdbSharp特定类型
            if (IsKdbType(result))
            {
                return FormatKdbType(result);
            }

            // 默认文本格式
            return FormatAsText(result);
        }
        catch (Exception ex)
        {
            return new FormattedResult
            {
                Type = ResultType.Error,
                TextContent = $"Error formatting result: {ex.Message}",
                Summary = "Formatting error",
                RawResult = result
            };
        }
    }

    private FormattedResult FormatDataTable(DataTable dataTable)
    {
        return new FormattedResult
        {
            Type = ResultType.Table,
            TableData = dataTable,
            Summary = $"Table: {dataTable.Rows.Count} rows, {dataTable.Columns.Count} columns",
            RawResult = dataTable
        };
    }

    private FormattedResult FormatKTable(KTable kTable)
    {
        try
        {
            var dataTable = kTable.ToDataTable(options: new DataTableConversionOptions() { ForDisplay = true});
            return new FormattedResult
            {
                Type = ResultType.Table,
                TableData = dataTable,
                Summary = $"KTable: {kTable.RowCount} rows, {kTable.ColumnCount} columns",
                RawResult = kTable
            };
        }
        catch (Exception ex)
        {
            return new FormattedResult
            {
                Type = ResultType.Error,
                TextContent = $"Error converting KTable to DataTable: {ex.Message}",
                Summary = "KTable conversion error",
                RawResult = kTable
            };
        }
    }

    private FormattedResult FormatKKeyedTable(KKeyedTable kKeyedTable)
    {
        try
        {
            var dataTable = kKeyedTable.ToDataTable(options: new DataTableConversionOptions() { ForDisplay = true });
            return new FormattedResult
            {
                Type = ResultType.Table,
                TableData = dataTable,
                Summary = $"KKeyedTable: {kKeyedTable.RowCount} rows, {kKeyedTable.ColumnCount} columns",
                RawResult = kKeyedTable
            };
        }
        catch (Exception ex)
        {
            return new FormattedResult
            {
                Type = ResultType.Error,
                TextContent = $"Error converting KKeyedTable to DataTable: {ex.Message}",
                Summary = "KKeyedTable conversion error",
                RawResult = kKeyedTable
            };
        }
    }

    private FormattedResult FormatSimpleDictionary(KSimpleDictionary simpleDictionary)
    {
        try
        {
            var dataTable = SimpleDictionaryToDataTable(simpleDictionary);
            return new FormattedResult
            {
                Type = ResultType.Table,
                TableData = dataTable,
                Summary = $"SimpleDictionary: {simpleDictionary.Count()} items",
                RawResult = simpleDictionary
            };
        }
        catch (Exception ex)
        {
            return new FormattedResult
            {
                Type = ResultType.Error,
                TextContent = $"Error converting SimpleDictionary to DataTable: {ex.Message}",
                Summary = "SimpleDictionary conversion error",
                RawResult = simpleDictionary
            };
        }
    }

    private FormattedResult FormatArrayOrCollection(object result)
    {
        var enumerable = (IEnumerable)result;
        var items = new List<object>();
        int count = 0;

        foreach (var item in enumerable)
        {
            items.Add(item ?? "null");
            count++;
            
            // 限制显示的项目数量以避免性能问题
            if (count >= 1000)
            {
                items.Add("... (truncated)");
                break;
            }
        }

        // 使用System.Text.Json格式化为紧凑JSON
        string jsonContent;
        try
        {
            jsonContent = JsonSerializer.Serialize(items, _jsonOptions);
        }
        catch (Exception)
        {
            // 如果JSON序列化失败，回退到字符串表示
            jsonContent = $"[{string.Join(", ", items.Select(i => i?.ToString() ?? "null"))}]";
        }

        return new FormattedResult
        {
            Type = ResultType.JsonArray,
            TextContent = jsonContent,
            Summary = count >= 1000 ? $"Array: {count}+ items (truncated)" : $"Array: {count} items",
            RawResult = result
        };
    }

    private FormattedResult FormatKdbType(object result)
    {
        // 处理KdbSharp特定类型
        var resultType = result.GetType();
        
        // 检查是否为KdbSharp的数组类型
        if (resultType.IsArray || typeof(IEnumerable).IsAssignableFrom(resultType))
        {
            return FormatArrayOrCollection(result);
        }

        // 其他KdbSharp类型作为文本处理
        return FormatAsText(result);
    }

    private FormattedResult FormatAsText(object result)
    {
        var textContent = result.ToString() ?? "null";
        
        return new FormattedResult
        {
            Type = ResultType.Text,
            TextContent = textContent,
            Summary = $"Value: {result.GetType().Name}",
            RawResult = result
        };
    }

    private static bool IsArrayOrCollection(object result)
    {
        var type = result.GetType();
        
        // 检查是否为数组
        if (type.IsArray)
            return true;

        // 检查是否为集合（但排除字符串）
        if (result is string)
            return false;

        return result is IEnumerable;
    }

    private static bool IsKdbType(object result)
    {
        var type = result.GetType();
        var namespaceName = type.Namespace;

        return namespaceName != null && namespaceName.StartsWith("KdbSharp");
    }

    /// <summary>
    /// 将 SimpleDictionary 转换为 DataTable
    /// </summary>
    /// <param name="simpleDictionary">要转换的 SimpleDictionary</param>
    /// <returns>转换后的 DataTable</returns>
    private static DataTable SimpleDictionaryToDataTable(KSimpleDictionary simpleDictionary)
    {
        return simpleDictionary.ToDataTable();
    }
}
