using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KdbManager2.Models;

/// <summary>
/// Base class for all database objects
/// </summary>
public abstract partial class DatabaseObject : ObservableObject
{
    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string? description;

    [ObservableProperty]
    private DatabaseObjectType objectType;

    [ObservableProperty]
    private string? namespaceName;

    public abstract string DisplayName { get; }
    public abstract string Icon { get; }
}

/// <summary>
/// Represents a KDB+/Q table
/// </summary>
public partial class TableObject : DatabaseObject
{
    [ObservableProperty]
    private long rowCount;

    [ObservableProperty]
    private bool isKeyed;

    public ObservableCollection<ColumnInfo> Columns { get; } = new();

    public override string DisplayName => $"{Name} ({RowCount} rows)";
    public override string Icon => IsKeyed ? "🔑" : "📋";

    /// <summary>
    /// Gets the table schema as a formatted string
    /// </summary>
    public string Schema => string.Join(", ", Columns.Select(c => $"{c.Name}:{c.DataType}"));
}

/// <summary>
/// Represents a column in a KDB+/Q table
/// </summary>
public partial class ColumnInfo : ObservableObject
{
    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string dataType = string.Empty;

    [ObservableProperty]
    private bool isKey;

    [ObservableProperty]
    private bool isNullable;

    [ObservableProperty]
    private string? description;

    public string DisplayName => IsKey ? $"🔑 {Name}" : Name;
}

/// <summary>
/// Represents a KDB+/Q function
/// </summary>
public partial class FunctionObject : DatabaseObject
{
    [ObservableProperty]
    private string code = string.Empty;

    [ObservableProperty]
    private string parameters = string.Empty;

    [ObservableProperty]
    private bool isBuiltIn;

    [ObservableProperty]
    private string? returnType;

    [ObservableProperty]
    private string? usage;

    public override string DisplayName => $"{Name}({Parameters})";
    public override string Icon => IsBuiltIn ? "⚙️" : "🔧";
}

/// <summary>
/// Represents a KDB+/Q namespace
/// </summary>
public partial class NamespaceObject : DatabaseObject
{
    public ObservableCollection<DatabaseObject> Children { get; } = new();

    public override string DisplayName => Name;
    public override string Icon => "📁";

    /// <summary>
    /// Gets the count of objects in this namespace
    /// </summary>
    public int ObjectCount => Children.Count;
}

/// <summary>
/// Represents a KDB+/Q dictionary
/// </summary>
public partial class DictionaryObject : DatabaseObject
{
    [ObservableProperty]
    private string keyType = string.Empty;

    [ObservableProperty]
    private string valueType = string.Empty;

    [ObservableProperty]
    private int itemCount;

    public ObservableCollection<KeyValuePair<string, string>> Items { get; } = new();

    public override string DisplayName => $"{Name} ({ItemCount} items)";
    public override string Icon => "📖";
}

/// <summary>
/// Represents a KDB+/Q variable
/// </summary>
public partial class VariableObject : DatabaseObject
{
    [ObservableProperty]
    private string dataType = string.Empty;

    [ObservableProperty]
    private string value = string.Empty;

    [ObservableProperty]
    private bool isGlobal;

    public override string DisplayName => $"{Name}: {DataType}";
    public override string Icon => IsGlobal ? "🌐" : "📊";
}

/// <summary>
/// Database object types
/// </summary>
public enum DatabaseObjectType
{
    Table,
    Function,
    Namespace,
    Dictionary,
    Variable,
    View
}

/// <summary>
/// Represents the result of a query execution
/// </summary>
public partial class QueryResult : ObservableObject
{
    [ObservableProperty]
    private string query = string.Empty;

    [ObservableProperty]
    private object? result;

    [ObservableProperty]
    private string? error;

    [ObservableProperty]
    private TimeSpan executionTime;

    [ObservableProperty]
    private DateTime executedAt = DateTime.Now;

    [ObservableProperty]
    private QueryResultType resultType;

    public bool IsSuccess => string.IsNullOrEmpty(Error);
    public string FormattedExecutionTime => $"{ExecutionTime.TotalMilliseconds:F2} ms";
}

/// <summary>
/// Query result types
/// </summary>
public enum QueryResultType
{
    Table,
    Scalar,
    List,
    Dictionary,
    Error
}
