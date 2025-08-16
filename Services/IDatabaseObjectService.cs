using KdbManager2.Models;

namespace KdbManager2.Services;

/// <summary>
/// Interface for database object discovery and management
/// </summary>
public interface IDatabaseObjectService
{
    /// <summary>
    /// Event raised when database objects are refreshed
    /// </summary>
    event EventHandler<DatabaseObjectsChangedEventArgs>? DatabaseObjectsChanged;

    /// <summary>
    /// Gets all database objects in a hierarchical structure
    /// </summary>
    Task<IEnumerable<DatabaseObject>> GetDatabaseObjectsAsync();

    /// <summary>
    /// Refreshes the database object cache
    /// </summary>
    Task RefreshDatabaseObjectsAsync();

    /// <summary>
    /// Gets detailed information about a specific table
    /// </summary>
    Task<TableObject?> GetTableDetailsAsync(string tableName);

    /// <summary>
    /// Gets sample data from a table
    /// </summary>
    Task<QueryResult> GetTableSampleDataAsync(string tableName, int maxRows = 100);

    /// <summary>
    /// Gets detailed information about a specific function
    /// </summary>
    Task<FunctionObject?> GetFunctionDetailsAsync(string functionName);

    /// <summary>
    /// Gets all objects in a specific namespace
    /// </summary>
    Task<NamespaceObject?> GetNamespaceDetailsAsync(string namespaceName);

    /// <summary>
    /// Gets detailed information about a dictionary
    /// </summary>
    Task<DictionaryObject?> GetDictionaryDetailsAsync(string dictionaryName);

    /// <summary>
    /// Gets detailed information about a variable
    /// </summary>
    Task<VariableObject?> GetVariableDetailsAsync(string variableName);

    /// <summary>
    /// Searches for database objects by name or type
    /// </summary>
    Task<IEnumerable<DatabaseObject>> SearchObjectsAsync(string searchTerm, DatabaseObjectType? objectType = null);

    /// <summary>
    /// Gets the schema information for all tables
    /// </summary>
    Task<IEnumerable<TableObject>> GetAllTablesAsync();

    /// <summary>
    /// Gets all user-defined functions
    /// </summary>
    Task<IEnumerable<FunctionObject>> GetUserFunctionsAsync();

    /// <summary>
    /// Gets all built-in functions
    /// </summary>
    Task<IEnumerable<FunctionObject>> GetBuiltInFunctionsAsync();

    /// <summary>
    /// Gets all namespaces
    /// </summary>
    Task<IEnumerable<NamespaceObject>> GetNamespacesAsync();

    /// <summary>
    /// Gets all global variables
    /// </summary>
    Task<IEnumerable<VariableObject>> GetVariablesAsync();
}

/// <summary>
/// Event arguments for database objects changed event
/// </summary>
public class DatabaseObjectsChangedEventArgs : EventArgs
{
    public IEnumerable<DatabaseObject> Objects { get; set; } = Enumerable.Empty<DatabaseObject>();
    public string? Message { get; set; }
    public bool IsError { get; set; }
}
