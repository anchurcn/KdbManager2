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
using KdbManager2.Views;
using KdbSharp.Types;
using KdbSharp.Extensions;
using System.Linq;


namespace KdbManager2;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IConnectionService _connectionService;
    private readonly IResultFormatterService _resultFormatterService;

    public MainWindow()
    {
        InitializeComponent();

        // Initialize services (this will be improved with DI container later)
        var storageService = new JsonConnectionStorageService();
        _connectionService = new KdbConnectionService();
        var fileService = new FileService();
        var dialogService = new DialogService();
        _resultFormatterService = new ResultFormatterService();

        // Initialize ViewModels
        var connectionManagerViewModel = new ConnectionManagerViewModel(storageService, _connectionService);
        var documentManagerViewModel = new DocumentManagerViewModel(fileService, _connectionService, dialogService);
        _viewModel = new MainWindowViewModel(connectionManagerViewModel, _connectionService, documentManagerViewModel);

        // Set DataContext
        DataContext = _viewModel;
        ConnectionManagerView.DataContext = connectionManagerViewModel;
        DatabaseObjectsView.DataContext = _viewModel.DatabaseObjects;

        // Subscribe to events
        _connectionService.ConnectionStatusChanged += OnConnectionStatusChanged;
        _viewModel.QueryResultReceived += OnQueryResultReceived;
        _viewModel.DocumentManager.PropertyChanged += OnDocumentManagerPropertyChanged;

        // Initialize UI
        InitializeUI();

        // Initialize AvalonDock
        InitializeAvalonDock();

        // Initialize recent files menu
        UpdateRecentFilesMenu();
    }

    private void InitializeUI()
    {
        // Set initial status
        UpdateStatusMessage("Ready");
        UpdateConnectionStatus("Disconnected");

        // Add initial message
        AddMessage("Application started", MessageType.Info);

        // Set focus to query editor
        // TODO: Focus will be handled by document management
        // QueryEditor.Focus();
    }

    private void InitializeAvalonDock()
    {
        // Configure AvalonDock to always show headers for single panels
        DockManager.AllowMixedOrientation = true;

        // The key properties are already set in XAML:
        // - CanMove="True"
        // - CanFloat="True"
        // - CanAutoHide="True"
        // These ensure panels remain draggable even when alone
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

    private void OnDocumentManagerPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentManagerViewModel.RecentFiles))
        {
            Dispatcher.Invoke(UpdateRecentFilesMenu);
        }
    }

    private void UpdateRecentFilesMenu()
    {
        // Clear existing recent file menu items (except the "Clear Recent Files" item)
        var itemsToRemove = RecentFilesMenuItem.Items.Cast<MenuItem>()
            .Where(item => item.Header.ToString() != "Clear Recent Files")
            .ToList();

        foreach (var item in itemsToRemove)
        {
            RecentFilesMenuItem.Items.Remove(item);
        }

        // Add recent files
        var recentFiles = _viewModel.DocumentManager.RecentFiles.ToList();
        if (recentFiles.Any())
        {
            // Insert separator before "Clear Recent Files" if there are recent files
            if (RecentFilesMenuItem.Items.Count > 0)
            {
                RecentFilesMenuItem.Items.Insert(0, new Separator());
            }

            // Add recent files in reverse order (most recent first)
            for (int i = recentFiles.Count - 1; i >= 0; i--)
            {
                var filePath = recentFiles[i];
                var fileName = System.IO.Path.GetFileName(filePath);
                var menuItem = new MenuItem
                {
                    Header = $"_{i + 1} {fileName}",
                    ToolTip = filePath,
                    Command = _viewModel.DocumentManager.OpenRecentFileCommand,
                    CommandParameter = filePath
                };
                RecentFilesMenuItem.Items.Insert(0, menuItem);
            }
        }
    }

    #endregion

    #region Helper Methods



    private void ShowQueryResult(Models.QueryResult result)
    {
        try
        {
            // Use the result formatter service to format the result
            var formattedResult = _resultFormatterService.FormatResult(result.Result);

            // Add summary message
            AddMessage($"Query result: {formattedResult.Summary}", MessageType.Info);

            // Display based on result type
            switch (formattedResult.Type)
            {
                case ResultType.Table:
                    if (formattedResult.TableData is DataTable dataTable)
                    {
                        ShowTableResult(dataTable);
                    }
                    break;

                case ResultType.JsonArray:
                    // Show JSON array with special formatting
                    ShowJsonResult(formattedResult.TextContent ?? "null");
                    break;

                case ResultType.Text:
                case ResultType.Empty:
                case ResultType.Error:
                default:
                    ShowTextResult(formattedResult.TextContent ?? "null");
                    break;
            }

            // Show raw result in debug tab if available
            if (formattedResult.RawResult != null)
            {
                RawResultTextBox.Text = formattedResult.RawResult.ToString() ?? "null";
                RawResultTab.Visibility = Visibility.Visible;
            }
            else
            {
                RawResultTab.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            AddMessage($"Error displaying query result: {ex.Message}", MessageType.Error);
            ShowTextResult($"Error displaying result: {ex.Message}\n\nRaw result: {result.Result?.ToString() ?? "null"}");
        }
    }

    private void ShowTableResult(DataTable dataTable)
    {
        ResultsDataGrid.ItemsSource = dataTable.DefaultView;
        ResultsDataGrid.Visibility = Visibility.Visible;
        ResultsScrollViewer.Visibility = Visibility.Collapsed;
    }

    private void ShowTextResult(string text)
    {
        ResultsTextBox.Text = text;
        ResultsTextBox.Background = new SolidColorBrush(Color.FromRgb(248, 248, 248)); // Light gray
        ResultsDataGrid.Visibility = Visibility.Collapsed;
        ResultsScrollViewer.Visibility = Visibility.Visible;
    }

    private void ShowJsonResult(string jsonText)
    {
        ResultsTextBox.Text = jsonText;
        ResultsTextBox.Background = new SolidColorBrush(Color.FromRgb(240, 255, 240)); // Light green for JSON
        ResultsDataGrid.Visibility = Visibility.Collapsed;
        ResultsScrollViewer.Visibility = Visibility.Visible;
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