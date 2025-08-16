using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using KdbManager2.ViewModels;
using KdbManager2.Services;
using KdbSharp.Types;
using KdbSharp.Extensions;

namespace KdbManager2;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IConnectionService _connectionService;

    public MainWindow()
    {
        InitializeComponent();

        // Initialize services (this will be improved with DI container later)
        var storageService = new JsonConnectionStorageService();
        _connectionService = new KdbConnectionService();

        // Initialize ViewModels
        var connectionManagerViewModel = new ConnectionManagerViewModel(storageService, _connectionService);
        _viewModel = new MainWindowViewModel(connectionManagerViewModel, _connectionService);

        // Set DataContext
        DataContext = _viewModel;
        ConnectionManagerView.DataContext = connectionManagerViewModel;
        DatabaseObjectsView.DataContext = _viewModel.DatabaseObjects;

        // Subscribe to events
        _connectionService.ConnectionStatusChanged += OnConnectionStatusChanged;
        _viewModel.QueryResultReceived += OnQueryResultReceived;

        // Initialize UI
        InitializeUI();
    }

    private void InitializeUI()
    {
        // Set initial status
        UpdateStatusMessage("Ready");
        UpdateConnectionStatus("Disconnected");

        // Add initial message
        AddMessage("Application started", MessageType.Info);

        // Set focus to query editor
        QueryEditor.Focus();
    }

    #region Event Handlers

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }



    private void ClearMessages_Click(object sender, RoutedEventArgs e)
    {
        MessagesListBox.Items.Clear();
        AddMessage("Messages cleared", MessageType.Info);
    }

    private void QueryEditor_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && _viewModel != null)
        {
            _viewModel.CaretIndex = textBox.CaretIndex;
            _viewModel.SelectedText = textBox.SelectedText;
        }
    }

    private void QueryEditor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox && _viewModel != null)
        {
            _viewModel.CaretIndex = textBox.CaretIndex;
            _viewModel.SelectedText = textBox.SelectedText;
        }
    }

    private void OnConnectionStatusChanged(object? sender, ConnectionStatusChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            var statusText = e.NewStatus == Models.ConnectionStatus.Connected
                ? $"Connected to {e.Connection?.DisplayName ?? "Unknown"}"
                : e.NewStatus.ToString();

            UpdateConnectionStatus(statusText);
            AddMessage($"Connection status changed: {e.NewStatus} - {e.Connection?.DisplayName ?? "Unknown"}", MessageType.Info);

            // Database objects will be handled by DatabaseObjectsViewModel
        });
    }

    private void OnQueryResultReceived(object? sender, Models.QueryResult result)
    {
        Dispatcher.Invoke(() =>
        {
            ShowQueryResult(result);
        });
    }

    #endregion

    #region Helper Methods



    private void ShowQueryResult(Models.QueryResult result)
    {
        try
        {
            DataTable? dataTable = null;

            // Handle different KdbSharp result types
            if (result.Result is KTable kTable)
            {
                dataTable = kTable.ToDataTable();
                AddMessage($"Query returned KTable with {kTable.RowCount} rows and {kTable.ColumnCount} columns", MessageType.Info);
            }
            else if (result.Result is KKeyedTable kKeyedTable)
            {
                dataTable = kKeyedTable.ToDataTable();
                AddMessage($"Query returned KKeyedTable with {kKeyedTable.RowCount} rows and {kKeyedTable.ColumnCount} columns", MessageType.Info);
            }
            else if (result.Result is DataTable existingDataTable)
            {
                dataTable = existingDataTable;
                AddMessage($"Query returned DataTable with {existingDataTable.Rows.Count} rows and {existingDataTable.Columns.Count} columns", MessageType.Info);
            }

            if (dataTable != null)
            {
                // Show DataGrid for table results
                ResultsDataGrid.ItemsSource = dataTable.DefaultView;
                ResultsDataGrid.Visibility = Visibility.Visible;
                ResultsTextBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Show text for other results
                ShowTextResult(result.Result?.ToString() ?? "null");
            }
        }
        catch (Exception ex)
        {
            AddMessage($"Error displaying query result: {ex.Message}", MessageType.Error);
            ShowTextResult($"Error displaying result: {ex.Message}\n\nRaw result: {result.Result?.ToString() ?? "null"}");
        }
    }

    private void ShowTextResult(string text)
    {
        ResultsTextBox.Text = text;
        ResultsTextBox.Visibility = Visibility.Visible;
        ResultsDataGrid.Visibility = Visibility.Collapsed;
    }



    private void UpdateStatusMessage(string message)
    {
        StatusMessage.Text = message;
    }

    private void UpdateConnectionStatus(string status)
    {
        ConnectionStatus.Text = status;
        ConnectionStatus.Foreground = status.StartsWith("Connected") ? Brushes.Green : Brushes.Red;
    }

    private void UpdateExecutionTime(string time)
    {
        ExecutionTime.Text = time;
    }

    private void AddMessage(string message, MessageType type)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var prefix = type switch
        {
            MessageType.Info => "[INFO]",
            MessageType.Warning => "[WARN]",
            MessageType.Error => "[ERROR]",
            MessageType.Success => "[SUCCESS]",
            _ => "[INFO]"
        };

        var listBoxItem = new ListBoxItem
        {
            Content = $"{timestamp} {prefix} {message}",
            Foreground = type switch
            {
                MessageType.Error => Brushes.Red,
                MessageType.Warning => Brushes.Orange,
                MessageType.Success => Brushes.Green,
                _ => Brushes.Black
            }
        };

        MessagesListBox.Items.Add(listBoxItem);
        MessagesListBox.ScrollIntoView(listBoxItem);

        // Keep only last 1000 messages
        while (MessagesListBox.Items.Count > 1000)
        {
            MessagesListBox.Items.RemoveAt(0);
        }
    }

    #endregion

    protected override void OnClosed(EventArgs e)
    {
        if (_connectionService is IDisposable disposable)
        {
            disposable.Dispose();
        }
        base.OnClosed(e);
    }
}

public enum MessageType
{
    Info,
    Warning,
    Error,
    Success
}