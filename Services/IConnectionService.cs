using KdbManager2.Models;

namespace KdbManager2.Services;

/// <summary>
/// Interface for KDB+/Q connection management
/// </summary>
public interface IConnectionService
{
    /// <summary>
    /// Event raised when connection status changes
    /// </summary>
    event EventHandler<ConnectionStatusChangedEventArgs>? ConnectionStatusChanged;

    /// <summary>
    /// Gets the currently active connection
    /// </summary>
    ConnectionInfo? ActiveConnection { get; }

    /// <summary>
    /// Tests a connection without establishing it
    /// </summary>
    Task<ConnectionTestResult> TestConnectionAsync(ConnectionInfo connectionInfo);

    /// <summary>
    /// Establishes a connection to KDB+/Q
    /// </summary>
    Task<bool> ConnectAsync(ConnectionInfo connectionInfo);

    /// <summary>
    /// Disconnects from the current connection
    /// </summary>
    Task DisconnectAsync();

    /// <summary>
    /// Executes a Q query
    /// </summary>
    Task<QueryResult> ExecuteQueryAsync(string query);

    /// <summary>
    /// Gets database objects from the connected instance
    /// </summary>
    Task<IEnumerable<DatabaseObject>> GetDatabaseObjectsAsync();

    /// <summary>
    /// Gets table information
    /// </summary>
    Task<TableObject?> GetTableInfoAsync(string tableName);

    /// <summary>
    /// Gets function information
    /// </summary>
    Task<FunctionObject?> GetFunctionInfoAsync(string functionName);

    /// <summary>
    /// Gets namespace contents
    /// </summary>
    Task<NamespaceObject?> GetNamespaceInfoAsync(string namespaceName);

    /// <summary>
    /// Checks if currently connected
    /// </summary>
    bool IsConnected { get; }
}

/// <summary>
/// Connection test result
/// </summary>
public class ConnectionTestResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan ResponseTime { get; set; }
    public string? ServerVersion { get; set; }
    public string? ServerInfo { get; set; }

    public static ConnectionTestResult Success(TimeSpan responseTime, string? serverVersion = null, string? serverInfo = null)
    {
        return new ConnectionTestResult
        {
            IsSuccess = true,
            ResponseTime = responseTime,
            ServerVersion = serverVersion,
            ServerInfo = serverInfo
        };
    }

    public static ConnectionTestResult Failure(string errorMessage)
    {
        return new ConnectionTestResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
    }
}

/// <summary>
/// Connection status changed event arguments
/// </summary>
public class ConnectionStatusChangedEventArgs : EventArgs
{
    public ConnectionInfo? Connection { get; set; }
    public ConnectionStatus OldStatus { get; set; }
    public ConnectionStatus NewStatus { get; set; }
    public string? Message { get; set; }
}
