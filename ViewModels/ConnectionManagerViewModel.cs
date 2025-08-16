using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KdbManager2.Models;
using KdbManager2.Services;

namespace KdbManager2.ViewModels;

/// <summary>
/// ViewModel for managing KDB+/Q connections
/// </summary>
public partial class ConnectionManagerViewModel : ObservableObject
{
    private readonly IConnectionStorageService _storageService;
    private readonly IConnectionService _connectionService;

    [ObservableProperty]
    private ObservableCollection<ConnectionGroup> connectionGroups = new();

    [ObservableProperty]
    private ConnectionInfo? selectedConnection;

    [ObservableProperty]
    private ConnectionGroup? selectedGroup;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string searchText = string.Empty;

    public ConnectionManagerViewModel(IConnectionStorageService storageService, IConnectionService connectionService)
    {
        _storageService = storageService;
        _connectionService = connectionService;
        
        _connectionService.ConnectionStatusChanged += OnConnectionStatusChanged;
        
        LoadConnectionsCommand = new AsyncRelayCommand(LoadConnectionsAsync);
        AddConnectionCommand = new RelayCommand(AddConnection);
        EditConnectionCommand = new RelayCommand(EditConnection, () => SelectedConnection != null);
        DeleteConnectionCommand = new AsyncRelayCommand(DeleteConnectionAsync, () => SelectedConnection != null);
        ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => SelectedConnection != null);
        DisconnectCommand = new AsyncRelayCommand(DisconnectAsync, () => _connectionService.IsConnected);
        TestConnectionCommand = new AsyncRelayCommand(TestConnectionAsync, () => SelectedConnection != null);
        CloneConnectionCommand = new RelayCommand(CloneConnection, () => SelectedConnection != null);
        AddGroupCommand = new RelayCommand(AddGroup);
        DeleteGroupCommand = new RelayCommand(DeleteGroup, () => SelectedGroup != null);
        
        // Load connections on startup
        _ = LoadConnectionsAsync();
    }

    public ICommand LoadConnectionsCommand { get; }
    public ICommand AddConnectionCommand { get; }
    public ICommand EditConnectionCommand { get; }
    public ICommand DeleteConnectionCommand { get; }
    public ICommand ConnectCommand { get; }
    public ICommand DisconnectCommand { get; }
    public ICommand TestConnectionCommand { get; }
    public ICommand CloneConnectionCommand { get; }
    public ICommand AddGroupCommand { get; }
    public ICommand DeleteGroupCommand { get; }

    /// <summary>
    /// Gets filtered connections based on search text
    /// </summary>
    public IEnumerable<ConnectionInfo> FilteredConnections
    {
        get
        {
            var allConnections = ConnectionGroups.SelectMany(g => g.AllConnections);
            
            if (string.IsNullOrWhiteSpace(SearchText))
                return allConnections;

            var searchLower = SearchText.ToLowerInvariant();
            return allConnections.Where(c => 
                c.Name.ToLowerInvariant().Contains(searchLower) ||
                c.Host.ToLowerInvariant().Contains(searchLower) ||
                c.DisplayName.ToLowerInvariant().Contains(searchLower));
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(FilteredConnections));
    }

    partial void OnSelectedConnectionChanged(ConnectionInfo? value)
    {
        ((RelayCommand)EditConnectionCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)DeleteConnectionCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)ConnectCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)TestConnectionCommand).NotifyCanExecuteChanged();
        ((RelayCommand)CloneConnectionCommand).NotifyCanExecuteChanged();
    }

    private async Task LoadConnectionsAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Loading connections...";

            var groups = await _storageService.LoadConnectionGroupsAsync();
            
            ConnectionGroups.Clear();
            foreach (var group in groups)
            {
                ConnectionGroups.Add(group);
            }

            // Notify UI that connections have changed
            OnPropertyChanged(nameof(FilteredConnections));

            StatusMessage = $"Loaded {ConnectionGroups.SelectMany(g => g.AllConnections).Count()} connections";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading connections: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void AddConnection()
    {
        var newConnection = new ConnectionInfo
        {
            Name = "New Connection",
            GroupName = SelectedGroup?.Name ?? "Default"
        };

        // Open connection edit dialog
        var editViewModel = new ConnectionEditViewModel(newConnection, _storageService);
        if (ShowConnectionEditDialog(editViewModel))
        {
            AddConnectionToGroup(newConnection);
        }
    }

    private void EditConnection()
    {
        if (SelectedConnection == null) return;

        var editViewModel = new ConnectionEditViewModel(SelectedConnection, _storageService);
        ShowConnectionEditDialog(editViewModel);
    }

    private async Task DeleteConnectionAsync()
    {
        if (SelectedConnection == null) return;

        // Show confirmation dialog
        if (ShowConfirmationDialog($"Are you sure you want to delete connection '{SelectedConnection.DisplayName}'?"))
        {
            try
            {
                await _storageService.DeleteConnectionAsync(SelectedConnection.Id);
                RemoveConnectionFromGroups(SelectedConnection);
                await _storageService.SaveConnectionGroupsAsync(ConnectionGroups);
                StatusMessage = $"Deleted connection '{SelectedConnection.DisplayName}'";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error deleting connection: {ex.Message}";
            }
        }
    }

    private async Task ConnectAsync()
    {
        if (SelectedConnection == null) return;

        try
        {
            StatusMessage = $"Connecting to {SelectedConnection.DisplayName}...";
            var success = await _connectionService.ConnectAsync(SelectedConnection);
            
            if (success)
            {
                StatusMessage = $"Connected to {SelectedConnection.DisplayName}";
                ((AsyncRelayCommand)DisconnectCommand).NotifyCanExecuteChanged();
            }
            else
            {
                StatusMessage = $"Failed to connect to {SelectedConnection.DisplayName}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Connection error: {ex.Message}";
        }
    }

    private async Task DisconnectAsync()
    {
        try
        {
            await _connectionService.DisconnectAsync();
            StatusMessage = "Disconnected";
            ((AsyncRelayCommand)DisconnectCommand).NotifyCanExecuteChanged();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Disconnect error: {ex.Message}";
        }
    }

    private async Task TestConnectionAsync()
    {
        if (SelectedConnection == null) return;

        try
        {
            StatusMessage = $"Testing connection to {SelectedConnection.DisplayName}...";
            var result = await _connectionService.TestConnectionAsync(SelectedConnection);
            
            if (result.IsSuccess)
            {
                StatusMessage = $"Connection test successful ({result.FormattedResponseTime})";
            }
            else
            {
                StatusMessage = $"Connection test failed: {result.ErrorMessage}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Connection test error: {ex.Message}";
        }
    }

    private void CloneConnection()
    {
        if (SelectedConnection == null) return;

        var clonedConnection = SelectedConnection.Clone();
        var editViewModel = new ConnectionEditViewModel(clonedConnection, _storageService);
        
        if (ShowConnectionEditDialog(editViewModel))
        {
            AddConnectionToGroup(clonedConnection);
        }
    }

    private void AddGroup()
    {
        var newGroup = new ConnectionGroup
        {
            Name = "New Group",
            Parent = SelectedGroup
        };

        // Show group edit dialog
        if (ShowGroupEditDialog(newGroup))
        {
            if (newGroup.Parent != null)
            {
                newGroup.Parent.AddSubGroup(newGroup);
            }
            else
            {
                ConnectionGroups.Add(newGroup);
            }
        }
    }

    private void DeleteGroup()
    {
        if (SelectedGroup == null) return;

        if (SelectedGroup.Connections.Any() || SelectedGroup.SubGroups.Any())
        {
            StatusMessage = "Cannot delete group that contains connections or subgroups";
            return;
        }

        if (ShowConfirmationDialog($"Are you sure you want to delete group '{SelectedGroup.Name}'?"))
        {
            if (SelectedGroup.Parent != null)
            {
                SelectedGroup.Parent.RemoveSubGroup(SelectedGroup);
            }
            else
            {
                ConnectionGroups.Remove(SelectedGroup);
            }
        }
    }

    private void AddConnectionToGroup(ConnectionInfo connection)
    {
        var groupName = connection.GroupName ?? "Default";
        var group = FindOrCreateGroup(groupName);
        group.AddConnection(connection);

        // Notify UI that connections have changed
        OnPropertyChanged(nameof(FilteredConnections));

        // Save both connection and groups
        _ = _storageService.SaveConnectionAsync(connection);
        _ = _storageService.SaveConnectionGroupsAsync(ConnectionGroups);
    }

    private void RemoveConnectionFromGroups(ConnectionInfo connection)
    {
        foreach (var group in ConnectionGroups)
        {
            if (group.RemoveConnection(connection))
            {
                // Notify UI that connections have changed
                OnPropertyChanged(nameof(FilteredConnections));
                break;
            }

            foreach (var subGroup in group.SubGroups)
            {
                if (subGroup.RemoveConnection(connection))
                {
                    // Notify UI that connections have changed
                    OnPropertyChanged(nameof(FilteredConnections));
                    break;
                }
            }
        }
    }

    private ConnectionGroup FindOrCreateGroup(string groupName)
    {
        var group = ConnectionGroups.FirstOrDefault(g => g.Name == groupName);
        if (group == null)
        {
            group = new ConnectionGroup { Name = groupName };
            ConnectionGroups.Add(group);
        }
        return group;
    }

    private void OnConnectionStatusChanged(object? sender, ConnectionStatusChangedEventArgs e)
    {
        StatusMessage = e.Message ?? $"Connection status: {e.NewStatus}";
        ((AsyncRelayCommand)DisconnectCommand).NotifyCanExecuteChanged();
    }

    // Dialog methods
    private bool ShowConnectionEditDialog(ConnectionEditViewModel viewModel)
    {
        var result = Views.ConnectionEditDialog.ShowDialog(System.Windows.Application.Current.MainWindow, viewModel);
        return result == true;
    }

    private bool ShowGroupEditDialog(ConnectionGroup group) => true; // TODO: Implement group edit dialog

    private bool ShowConfirmationDialog(string message)
    {
        var result = System.Windows.MessageBox.Show(
            message,
            "Confirmation",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);
        return result == System.Windows.MessageBoxResult.Yes;
    }
}

/// <summary>
/// Extension methods for ConnectionTestResult
/// </summary>
public static class ConnectionTestResultExtensions
{
    public static string FormattedResponseTime(this ConnectionTestResult result)
    {
        return $"{result.ResponseTime.TotalMilliseconds:F2} ms";
    }
}
