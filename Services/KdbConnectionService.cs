using System.Data;
using System.Diagnostics;
using KdbManager2.Models;
using KdbSharp;

namespace KdbManager2.Services;

/// <summary>
/// KDB+/Q connection service implementation using KdbSharp
/// </summary>
public class KdbConnectionService : IConnectionService, IDisposable
{
    private KdbConnection? _connection;
    private ConnectionInfo? _activeConnection;
    private readonly object _lockObject = new();
    private bool _isConnected = false;

    public event EventHandler<ConnectionStatusChangedEventArgs>? ConnectionStatusChanged;

    public ConnectionInfo? ActiveConnection => _activeConnection;

    public bool IsConnected => _isConnected;

    public async Task<ConnectionTestResult> TestConnectionAsync(ConnectionInfo connectionInfo)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var options = CreateConnectionOptions(connectionInfo);
            var testConnection = new KdbConnection(options);

            await testConnection.OpenAsync();

            // Try to get server information
            var versionResult = await testConnection.GetAsync<object>(".z.K");
            var serverVersion = versionResult?.ToString();

            var infoResult = await testConnection.GetAsync<object>(".z.h");
            var serverInfo = infoResult?.ToString();

            testConnection.Close();

            stopwatch.Stop();

            return ConnectionTestResult.Success(stopwatch.Elapsed, serverVersion, serverInfo);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return ConnectionTestResult.Failure(ex.Message);
        }
    }

    public async Task<bool> ConnectAsync(ConnectionInfo connectionInfo)
    {
        try
        {
            lock (_lockObject)
            {
                if (_isConnected && _connection != null && _activeConnection != null)
                {
                    // Disconnect from previous connection
                    _connection.Close();
                    _isConnected = false;

                    // Update previous connection status to disconnected
                    UpdateConnectionStatus(_activeConnection, ConnectionStatus.Disconnected, "Disconnected due to new connection");
                }

                UpdateConnectionStatus(connectionInfo, ConnectionStatus.Connecting);

                var options = CreateConnectionOptions(connectionInfo);
                _connection = new KdbConnection(options);
            }

            await _connection.OpenAsync();
            _isConnected = true;

            _activeConnection = connectionInfo;
            _activeConnection.LastConnected = DateTime.Now;

            UpdateConnectionStatus(connectionInfo, ConnectionStatus.Connected, "Connected successfully");

            return true;
        }
        catch (Exception ex)
        {
            _isConnected = false;
            UpdateConnectionStatus(connectionInfo, ConnectionStatus.Error, ex.Message);
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        if (_connection != null)
        {
            try
            {
                if (_isConnected)
                {
                    _connection.Close();
                    _isConnected = false;
                }

                if (_activeConnection != null)
                {
                    UpdateConnectionStatus(_activeConnection, ConnectionStatus.Disconnected, "Disconnected");
                }
            }
            catch (Exception ex)
            {
                if (_activeConnection != null)
                {
                    UpdateConnectionStatus(_activeConnection, ConnectionStatus.Error, ex.Message);
                }
            }
            finally
            {
                _connection = null;
                _activeConnection = null;
                _isConnected = false;
            }
        }

        await Task.CompletedTask;
    }

    public async Task<QueryResult> ExecuteQueryAsync(string query)
    {
        if (_connection == null || !_isConnected)
        {
            return new QueryResult
            {
                Query = query,
                Error = "Not connected to KDB+/Q server",
                ResultType = QueryResultType.Error
            };
        }

        var stopwatch = Stopwatch.StartNew();
        var result = new QueryResult { Query = query };

        try
        {
            var queryResult = await _connection.GetAsync<object>(query);
            stopwatch.Stop();

            result.Result = queryResult;
            result.ExecutionTime = stopwatch.Elapsed;
            result.ResultType = DetermineResultType(queryResult);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Error = ex.Message;
            result.ExecutionTime = stopwatch.Elapsed;
            result.ResultType = QueryResultType.Error;
        }

        return result;
    }

    public async Task<IEnumerable<DatabaseObject>> GetDatabaseObjectsAsync()
    {
        if (_connection == null || !_isConnected)
            return Enumerable.Empty<DatabaseObject>();

        var objects = new List<DatabaseObject>();

        try
        {
            // Get tables
            var tablesResult = await _connection.GetAsync<object>("tables[]");
            if (tablesResult is string[] tables)
            {
                foreach (var tableName in tables)
                {
                    var tableInfo = await GetTableInfoAsync(tableName);
                    if (tableInfo != null)
                        objects.Add(tableInfo);
                }
            }

            // Get functions
            var functionsResult = await _connection.GetAsync<object>("system \"f\"");
            if (functionsResult is string[] functions)
            {
                foreach (var functionName in functions)
                {
                    var functionInfo = await GetFunctionInfoAsync(functionName);
                    if (functionInfo != null)
                        objects.Add(functionInfo);
                }
            }

            // Get variables
            var variablesResult = await _connection.GetAsync<object>("system \"v\"");
            if (variablesResult is string[] variables)
            {
                foreach (var varName in variables)
                {
                    try
                    {
                        var typeResult = await _connection.GetAsync<object>($"type {varName}");
                        var valueResult = await _connection.GetAsync<object>($"string {varName}");

                        objects.Add(new VariableObject
                        {
                            Name = varName,
                            ObjectType = DatabaseObjectType.Variable,
                            DataType = typeResult?.ToString() ?? "unknown",
                            Value = valueResult?.ToString() ?? "",
                            IsGlobal = true
                        });
                    }
                    catch
                    {
                        // Skip variables that can't be accessed
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Log error but return partial results
            System.Diagnostics.Debug.WriteLine($"Error getting database objects: {ex.Message}");
        }

        return objects;
    }

    public async Task<TableObject?> GetTableInfoAsync(string tableName)
    {
        if (_connection == null || !_isConnected)
            return null;

        try
        {
            // Get table metadata
            var metaResult = await _connection.GetAsync<object>($"meta {tableName}");
            var countResult = await _connection.GetAsync<object>($"count {tableName}");

            var tableObject = new TableObject
            {
                Name = tableName,
                ObjectType = DatabaseObjectType.Table,
                RowCount = Convert.ToInt64(countResult ?? 0)
            };

            // Parse metadata if available - for now just create basic table info
            // TODO: Parse KDB+ meta result properly when we have sample data

            return tableObject;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting table info for {tableName}: {ex.Message}");
            return null;
        }
    }

    public async Task<FunctionObject?> GetFunctionInfoAsync(string functionName)
    {
        if (_connection == null || !_isConnected)
            return null;

        try
        {
            var codeResult = await _connection.GetAsync<object>($"string {functionName}");

            return new FunctionObject
            {
                Name = functionName,
                ObjectType = DatabaseObjectType.Function,
                Code = codeResult?.ToString() ?? "",
                IsBuiltIn = false
            };
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting function info for {functionName}: {ex.Message}");
            return null;
        }
    }

    public async Task<NamespaceObject?> GetNamespaceInfoAsync(string namespaceName)
    {
        if (_connection == null || !_isConnected)
            return null;

        try
        {
            var namespaceObject = new NamespaceObject
            {
                Name = namespaceName,
                ObjectType = DatabaseObjectType.Namespace
            };

            // Get namespace contents
            var contentsResult = await _connection.GetAsync<object>($"key {namespaceName}");
            // Implementation would depend on the specific namespace structure

            return namespaceObject;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting namespace info for {namespaceName}: {ex.Message}");
            return null;
        }
    }

    private void UpdateConnectionStatus(ConnectionInfo connection, ConnectionStatus newStatus, string? message = null)
    {
        var oldStatus = connection.Status;
        connection.Status = newStatus;
        
        ConnectionStatusChanged?.Invoke(this, new ConnectionStatusChangedEventArgs
        {
            Connection = connection,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Message = message
        });
    }

    private static QueryResultType DetermineResultType(object? result)
    {
        return result switch
        {
            DataTable => QueryResultType.Table,
            Array => QueryResultType.List,
            Dictionary<string, object> => QueryResultType.Dictionary,
            null => QueryResultType.Scalar,
            _ => QueryResultType.Scalar
        };
    }

    private KdbConnectionOptions CreateConnectionOptions(ConnectionInfo connectionInfo)
    {
        return new KdbConnectionOptions
        {
            Host = connectionInfo.Host,
            Port = connectionInfo.Port,
            Username = connectionInfo.Username,
            Password = connectionInfo.Password
        };
    }

    public void Dispose()
    {
        if (_connection != null)
        {
            try
            {
                if (_isConnected)
                {
                    _connection.Close();
                }
            }
            catch
            {
                // Ignore errors during disposal
            }
            finally
            {
                _connection = null;
                _isConnected = false;
            }
        }
        GC.SuppressFinalize(this);
    }
}
