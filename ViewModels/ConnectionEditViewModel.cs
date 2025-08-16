using System.ComponentModel.DataAnnotations;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KdbManager2.Models;
using KdbManager2.Services;

namespace KdbManager2.ViewModels;

/// <summary>
/// ViewModel for editing connection properties
/// </summary>
public partial class ConnectionEditViewModel : ObservableValidator
{
    private readonly IConnectionStorageService _storageService;
    private readonly ConnectionInfo _originalConnection;

    [ObservableProperty]
    [Required(ErrorMessage = "Connection name is required")]
    [MinLength(1, ErrorMessage = "Connection name cannot be empty")]
    private string name = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Host is required")]
    private string host = "localhost";

    [ObservableProperty]
    [Range(1, 65535, ErrorMessage = "Port must be between 1 and 65535")]
    private int port = 5000;

    [ObservableProperty]
    private string? username;

    [ObservableProperty]
    private string? password;

    [ObservableProperty]
    private string? database;

    [ObservableProperty]
    private string? groupName;

    [ObservableProperty]
    private string? connectionString;

    [ObservableProperty]
    private bool useConnectionString;

    [ObservableProperty]
    private bool isTestingConnection;

    [ObservableProperty]
    private string? testResult;

    [ObservableProperty]
    private bool testSuccessful;

    public ConnectionEditViewModel(ConnectionInfo connection, IConnectionStorageService storageService)
    {
        _originalConnection = connection;
        _storageService = storageService;

        // Copy properties from the connection
        Name = connection.Name;
        Host = connection.Host;
        Port = connection.Port;
        Username = connection.Username;
        Password = connection.Password;
        Database = connection.Database;
        GroupName = connection.GroupName;
        ConnectionString = connection.ConnectionString;
        UseConnectionString = !string.IsNullOrEmpty(connection.ConnectionString);

        SaveCommand = new AsyncRelayCommand(SaveAsync, CanSave);
        CancelCommand = new RelayCommand(Cancel);
        TestConnectionCommand = new AsyncRelayCommand(TestConnectionAsync);
        ParseConnectionStringCommand = new RelayCommand(ParseConnectionString);
        GenerateConnectionStringCommand = new RelayCommand(GenerateConnectionString);

        // Validate on property changes
        PropertyChanged += (s, e) => 
        {
            ValidateAllProperties();
            ((AsyncRelayCommand)SaveCommand).NotifyCanExecuteChanged();
        };
    }

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand TestConnectionCommand { get; }
    public ICommand ParseConnectionStringCommand { get; }
    public ICommand GenerateConnectionStringCommand { get; }

    public bool DialogResult { get; private set; }

    /// <summary>
    /// Available connection groups for selection
    /// </summary>
    public IEnumerable<string> AvailableGroups { get; set; } = new[] { "Default", "Development", "Production", "Testing" };

    private bool CanSave()
    {
        return !HasErrors && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Host) && Port > 0;
    }

    private async Task SaveAsync()
    {
        try
        {
            ValidateAllProperties();
            if (HasErrors) return;

            // Update the original connection with new values
            _originalConnection.Name = Name;
            _originalConnection.Host = Host;
            _originalConnection.Port = Port;
            _originalConnection.Username = Username;
            _originalConnection.Password = Password;
            _originalConnection.Database = Database;
            _originalConnection.GroupName = GroupName;
            
            if (UseConnectionString && !string.IsNullOrWhiteSpace(ConnectionString))
            {
                _originalConnection.ConnectionString = ConnectionString;
                _originalConnection.ParseConnectionString(ConnectionString);
            }
            else
            {
                _originalConnection.ConnectionString = null;
            }

            await _storageService.SaveConnectionAsync(_originalConnection);
            
            DialogResult = true;
            CloseDialog?.Invoke();
        }
        catch (Exception ex)
        {
            TestResult = $"Error saving connection: {ex.Message}";
            TestSuccessful = false;
        }
    }

    private void Cancel()
    {
        DialogResult = false;
        CloseDialog?.Invoke();
    }

    private async Task TestConnectionAsync()
    {
        try
        {
            IsTestingConnection = true;
            TestResult = "Testing connection...";

            // Create a temporary connection for testing
            var testConnection = new ConnectionInfo
            {
                Name = Name,
                Host = Host,
                Port = Port,
                Username = Username,
                Password = Password,
                Database = Database
            };

            if (UseConnectionString && !string.IsNullOrWhiteSpace(ConnectionString))
            {
                testConnection.ParseConnectionString(ConnectionString);
            }

            // This would require injecting IConnectionService
            // For now, we'll simulate the test
            await Task.Delay(1000); // Simulate network delay

            // Placeholder test logic
            if (string.IsNullOrWhiteSpace(Host) || Port <= 0)
            {
                TestResult = "Invalid host or port";
                TestSuccessful = false;
            }
            else
            {
                TestResult = $"Connection test successful (simulated)";
                TestSuccessful = true;
            }
        }
        catch (Exception ex)
        {
            TestResult = $"Connection test failed: {ex.Message}";
            TestSuccessful = false;
        }
        finally
        {
            IsTestingConnection = false;
        }
    }

    private void ParseConnectionString()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;

        try
        {
            var tempConnection = new ConnectionInfo();
            tempConnection.ParseConnectionString(ConnectionString);

            Host = tempConnection.Host;
            Port = tempConnection.Port;
            Username = tempConnection.Username;
            Password = tempConnection.Password;
            Database = tempConnection.Database;

            TestResult = "Connection string parsed successfully";
            TestSuccessful = true;
        }
        catch (Exception ex)
        {
            TestResult = $"Error parsing connection string: {ex.Message}";
            TestSuccessful = false;
        }
    }

    private void GenerateConnectionString()
    {
        try
        {
            var tempConnection = new ConnectionInfo
            {
                Host = Host,
                Port = Port,
                Username = Username,
                Password = Password
            };

            ConnectionString = tempConnection.GetConnectionString();
            TestResult = "Connection string generated successfully";
            TestSuccessful = true;
        }
        catch (Exception ex)
        {
            TestResult = $"Error generating connection string: {ex.Message}";
            TestSuccessful = false;
        }
    }

    partial void OnUseConnectionStringChanged(bool value)
    {
        if (value && string.IsNullOrWhiteSpace(ConnectionString))
        {
            GenerateConnectionString();
        }
    }

    // Event to close the dialog (would be handled by the view)
    public Action? CloseDialog { get; set; }
}
