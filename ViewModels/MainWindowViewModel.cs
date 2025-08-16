using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KdbManager2.Models;
using KdbManager2.Services;

namespace KdbManager2.ViewModels;

/// <summary>
/// Main window view model
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly IConnectionService _connectionService;

    [ObservableProperty]
    private ConnectionManagerViewModel connectionManager;

    [ObservableProperty]
    private DatabaseObjectsViewModel databaseObjects;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [ObservableProperty]
    private string connectionStatus = "Disconnected";

    [ObservableProperty]
    private string executionTime = "";

    [ObservableProperty]
    private string currentQuery = "// Enter your Q queries here\n// Example: select from trades where date=.z.d\n// Press F5 to execute query, Ctrl+F5 to execute current line\n\n";

    [ObservableProperty]
    private int caretIndex = 0;

    [ObservableProperty]
    private string selectedText = "";

    [ObservableProperty]
    private DatabaseObject? selectedDatabaseObject;

    [ObservableProperty]
    private QueryResult? lastQueryResult;

    [ObservableProperty]
    private ObservableCollection<string> messages = new();

    [ObservableProperty]
    private bool isConnected;

    [ObservableProperty]
    private bool isExecutingQuery;

    private CancellationTokenSource? _currentQueryCancellation;

    public event EventHandler<QueryResult>? QueryResultReceived;

    public MainWindowViewModel(ConnectionManagerViewModel connectionManager, IConnectionService connectionService)
    {
        ConnectionManager = connectionManager;
        DatabaseObjects = new DatabaseObjectsViewModel(connectionService);
        _connectionService = connectionService;

        // Initialize commands
        ExecuteQueryCommand = new AsyncRelayCommand(ExecuteQueryAsync, CanExecuteQuery);
        ExecuteCurrentLineCommand = new AsyncRelayCommand(ExecuteCurrentLineAsync, CanExecuteQuery);
        ClearQueryCommand = new RelayCommand(ClearQuery);
        ClearMessagesCommand = new RelayCommand(ClearMessages);
        AbortQueryCommand = new AsyncRelayCommand(AbortQueryAsync, () => IsExecutingQuery);


        // Subscribe to connection service events
        _connectionService.ConnectionStatusChanged += OnConnectionStatusChanged;
    }

    public ICommand ExecuteQueryCommand { get; }
    public ICommand ExecuteCurrentLineCommand { get; }
    public ICommand ClearQueryCommand { get; }
    public ICommand ClearMessagesCommand { get; }
    public ICommand AbortQueryCommand { get; }

    /// <summary>
    /// 动态显示执行按钮的文本，根据是否有选中文本
    /// </summary>
    public string ExecuteButtonText
    {
        get
        {
            return !string.IsNullOrWhiteSpace(SelectedText)
                ? "Execute Selection (F5)"
                : "Execute All (F5)";
        }
    }


    partial void OnCurrentQueryChanged(string value)
    {
        ((AsyncRelayCommand)ExecuteQueryCommand).NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ExecuteButtonText));
    }

    partial void OnSelectedTextChanged(string value)
    {
        ((AsyncRelayCommand)ExecuteQueryCommand).NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ExecuteButtonText));
    }

    partial void OnIsConnectedChanged(bool value)
    {
        ((AsyncRelayCommand)ExecuteQueryCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)ExecuteCurrentLineCommand).NotifyCanExecuteChanged();

        ConnectionStatus = value ? "Connected" : "Disconnected";
    }

    partial void OnIsExecutingQueryChanged(bool value)
    {
        ((AsyncRelayCommand)ExecuteQueryCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)ExecuteCurrentLineCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)AbortQueryCommand).NotifyCanExecuteChanged();
    }

    private bool CanExecuteQuery()
    {
        return IsConnected && !IsExecutingQuery && (!string.IsNullOrWhiteSpace(CurrentQuery) || !string.IsNullOrWhiteSpace(SelectedText));
    }

    private async Task ExecuteQueryAsync()
    {
        // If there's selected text, execute that; otherwise execute the entire query
        var queryToExecute = !string.IsNullOrWhiteSpace(SelectedText) ? SelectedText : CurrentQuery;
        await ExecuteQueryAsync(queryToExecute);
    }

    private async Task ExecuteQueryAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            AddMessage("No query to execute", "Warning");
            return;
        }

        // Prevent concurrent query execution
        if (IsExecutingQuery)
        {
            AddMessage("Another query is already executing. Please wait or abort the current query.", "Warning");
            return;
        }

        _currentQueryCancellation?.Cancel();
        _currentQueryCancellation = new CancellationTokenSource();

        try
        {
            IsExecutingQuery = true;
            StatusMessage = "Executing query...";
            AddMessage($"Executing: {query}", "Info");

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await _connectionService.ExecuteQueryAsync(query);
            stopwatch.Stop();

            // Check if query was cancelled
            if (_currentQueryCancellation.Token.IsCancellationRequested)
            {
                AddMessage("Query execution was cancelled", "Warning");
                StatusMessage = "Query cancelled";
                return;
            }

            ExecutionTime = $"Execution time: {stopwatch.ElapsedMilliseconds} ms";
            LastQueryResult = result;

            if (result.ResultType == QueryResultType.Error)
            {
                AddMessage($"Query error: {result.Error}", "Error");
            }
            else
            {
                AddMessage($"Query executed successfully ({stopwatch.ElapsedMilliseconds} ms)", "Success");
                QueryResultReceived?.Invoke(this, result);
            }

            StatusMessage = "Ready";
        }
        catch (OperationCanceledException)
        {
            AddMessage("Query execution was cancelled", "Warning");
            StatusMessage = "Query cancelled";
        }
        catch (Exception ex)
        {
            AddMessage($"Execution error: {ex.Message}", "Error");
            StatusMessage = "Error";
        }
        finally
        {
            IsExecutingQuery = false;
            _currentQueryCancellation?.Dispose();
            _currentQueryCancellation = null;
        }
    }

    private async Task ExecuteCurrentLineAsync()
    {
        var currentLine = GetCurrentLine();
        if (!string.IsNullOrWhiteSpace(currentLine))
        {
            await ExecuteQueryAsync(currentLine);
        }
        else
        {
            AddMessage("No query on current line to execute", "Warning");
        }
    }

    private string GetCurrentLine()
    {
        if (string.IsNullOrEmpty(CurrentQuery))
            return string.Empty;

        var text = CurrentQuery;
        var caretIndex = Math.Min(CaretIndex, text.Length);

        // Find the start of the current line
        var lineStart = text.LastIndexOf('\n', caretIndex - 1) + 1;

        // Find the end of the current line
        var lineEnd = text.IndexOf('\n', caretIndex);
        if (lineEnd == -1) lineEnd = text.Length;

        return text.Substring(lineStart, lineEnd - lineStart).Trim();
    }

    private void ClearQuery()
    {
        CurrentQuery = "";
    }

    private void ClearMessages()
    {
        Messages.Clear();
        AddMessage("Messages cleared", "Info");
    }

    private async Task AbortQueryAsync()
    {
        if (!IsExecutingQuery)
            return;

        try
        {
            StatusMessage = "Aborting query...";
            AddMessage("Aborting current query by reconnecting...", "Warning");

            // Cancel the current query token
            _currentQueryCancellation?.Cancel();

            // Get the current connection info before disconnecting
            var currentConnection = _connectionService.ActiveConnection;

            if (currentConnection != null)
            {
                // Disconnect and reconnect to abort the query
                await _connectionService.DisconnectAsync();

                // Small delay to ensure disconnection is complete
                await Task.Delay(100);

                // Reconnect
                var reconnected = await _connectionService.ConnectAsync(currentConnection);

                if (reconnected)
                {
                    AddMessage("Query aborted and connection restored", "Success");
                    StatusMessage = "Ready";
                }
                else
                {
                    AddMessage("Query aborted but failed to reconnect", "Error");
                    StatusMessage = "Disconnected";
                }
            }
            else
            {
                AddMessage("Query aborted", "Warning");
                StatusMessage = "Ready";
            }
        }
        catch (Exception ex)
        {
            AddMessage($"Error aborting query: {ex.Message}", "Error");
            StatusMessage = "Error";
        }
        finally
        {
            IsExecutingQuery = false;
        }
    }



    private void OnConnectionStatusChanged(object? sender, ConnectionStatusChangedEventArgs e)
    {
        IsConnected = e.NewStatus == Models.ConnectionStatus.Connected;
        AddMessage($"Connection status changed: {e.NewStatus}", "Info");

        // Database objects will be handled by DatabaseObjectsViewModel
    }

    private void AddMessage(string message, string type)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var formattedMessage = $"{timestamp} [{type.ToUpper()}] {message}";
        
        Messages.Add(formattedMessage);

        // Keep only last 1000 messages
        while (Messages.Count > 1000)
        {
            Messages.RemoveAt(0);
        }
    }
}
