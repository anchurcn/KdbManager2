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
    private DocumentManagerViewModel documentManager;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [ObservableProperty]
    private string connectionStatus = "Disconnected";

    [ObservableProperty]
    private string executionTime = "";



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

    public MainWindowViewModel(ConnectionManagerViewModel connectionManager, IConnectionService connectionService, DocumentManagerViewModel documentManager)
    {
        ConnectionManager = connectionManager;
        DatabaseObjects = new DatabaseObjectsViewModel(connectionService);
        DocumentManager = documentManager;
        _connectionService = connectionService;

        // Initialize commands
        ExecuteQueryCommand = new AsyncRelayCommand(ExecuteQueryAsync, CanExecuteQuery);
        ExecuteCurrentLineCommand = new AsyncRelayCommand(ExecuteCurrentLineAsync, CanExecuteQuery);
        ClearQueryCommand = new RelayCommand(ClearQuery);
        ClearMessagesCommand = new RelayCommand(ClearMessages);
        AbortQueryCommand = new AsyncRelayCommand(AbortQueryAsync, () => IsExecutingQuery);


        // Subscribe to connection service events
        _connectionService.ConnectionStatusChanged += OnConnectionStatusChanged;

        // Subscribe to document manager events
        DocumentManager.PropertyChanged += OnDocumentManagerPropertyChanged;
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
            var activeDoc = DocumentManager.ActiveDocument;
            if (activeDoc == null)
                return "Execute (F5)";

            return !string.IsNullOrWhiteSpace(activeDoc.SelectedText)
                ? "Execute Selection (F5)"
                : "Execute All (F5)";
        }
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
        var activeDoc = DocumentManager.ActiveDocument;
        return IsConnected && !IsExecutingQuery && activeDoc != null &&
               (!string.IsNullOrWhiteSpace(activeDoc.Content) || !string.IsNullOrWhiteSpace(activeDoc.SelectedText));
    }

    private async Task ExecuteQueryAsync()
    {
        var activeDoc = DocumentManager.ActiveDocument;
        if (activeDoc == null)
        {
            AddMessage("No active document to execute", "Warning");
            return;
        }

        var queryToExecute = activeDoc.GetQueryToExecute();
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
        var activeDoc = DocumentManager.ActiveDocument;
        if (activeDoc == null)
        {
            AddMessage("No active document to execute", "Warning");
            return;
        }

        var currentLine = activeDoc.GetCurrentLine();
        if (!string.IsNullOrWhiteSpace(currentLine))
        {
            await ExecuteQueryAsync(currentLine);
        }
        else
        {
            AddMessage("No query on current line to execute", "Warning");
        }
    }



    private void ClearQuery()
    {
        var activeDoc = DocumentManager.ActiveDocument;
        if (activeDoc != null)
        {
            activeDoc.Content = "";
        }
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

    private void OnDocumentManagerPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentManagerViewModel.ActiveDocument))
        {
            // Update command states
            ((AsyncRelayCommand)ExecuteQueryCommand).NotifyCanExecuteChanged();
            ((AsyncRelayCommand)ExecuteCurrentLineCommand).NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(ExecuteButtonText));

            // Subscribe to new active document property changes
            if (sender is DocumentManagerViewModel docManager && docManager.ActiveDocument != null)
            {
                docManager.ActiveDocument.PropertyChanged += OnActiveDocumentPropertyChanged;
            }
        }
    }

    private void OnActiveDocumentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(QueryDocumentViewModel.SelectedText) ||
            e.PropertyName == nameof(QueryDocumentViewModel.Content))
        {
            ((AsyncRelayCommand)ExecuteQueryCommand).NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(ExecuteButtonText));
        }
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
