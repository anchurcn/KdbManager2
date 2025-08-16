using System.ComponentModel;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KdbManager2.Models;

/// <summary>
/// Represents a KDB+/Q connection configuration
/// </summary>
public partial class ConnectionInfo : ObservableObject
{
    [ObservableProperty]
    private string id = Guid.NewGuid().ToString();

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string host = "localhost";

    [ObservableProperty]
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
    private ConnectionStatus status = ConnectionStatus.Disconnected;

    [ObservableProperty]
    private DateTime? lastConnected;

    [ObservableProperty]
    private string? connectionString;

    /// <summary>
    /// Gets the display name for the connection
    /// </summary>
    public string DisplayName => !string.IsNullOrEmpty(Name) ? Name : $"{Host}:{Port}";

    /// <summary>
    /// Gets the connection string in KDB format
    /// </summary>
    public string GetConnectionString()
    {
        if (!string.IsNullOrEmpty(ConnectionString))
        {
            return ConnectionString;
        }

        var parts = new List<string> { Host, Port.ToString() };
        
        if (!string.IsNullOrEmpty(Username))
        {
            parts.Add(Username);
            if (!string.IsNullOrEmpty(Password))
            {
                parts.Add(Password);
            }
        }

        return string.Join(":", parts);
    }

    /// <summary>
    /// Parses a connection string and updates the connection properties
    /// </summary>
    /// <param name="connectionString">Connection string in format "host:port:user:password" or "Host=?;Port=?"</param>
    public void ParseConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        ConnectionString = connectionString;

        // Check if it's key-value format (Host=?;Port=?)
        if (connectionString.Contains('='))
        {
            ParseKeyValueConnectionString(connectionString);
        }
        else
        {
            ParseColonSeparatedConnectionString(connectionString);
        }
    }

    private void ParseKeyValueConnectionString(string connectionString)
    {
        var pairs = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var pair in pairs)
        {
            var keyValue = pair.Split('=', 2);
            if (keyValue.Length != 2) continue;

            var key = keyValue[0].Trim().ToLowerInvariant();
            var value = keyValue[1].Trim();

            switch (key)
            {
                case "host":
                case "server":
                    Host = value;
                    break;
                case "port":
                    if (int.TryParse(value, out var port))
                        Port = port;
                    break;
                case "user":
                case "username":
                case "uid":
                    Username = value;
                    break;
                case "password":
                case "pwd":
                    Password = value;
                    break;
                case "database":
                case "db":
                    Database = value;
                    break;
            }
        }
    }

    private void ParseColonSeparatedConnectionString(string connectionString)
    {
        var parts = connectionString.Split(':');
        
        if (parts.Length >= 1 && !string.IsNullOrWhiteSpace(parts[0]))
            Host = parts[0];
        
        if (parts.Length >= 2 && int.TryParse(parts[1], out var port))
            Port = port;
        
        if (parts.Length >= 3 && !string.IsNullOrWhiteSpace(parts[2]))
            Username = parts[2];
        
        if (parts.Length >= 4 && !string.IsNullOrWhiteSpace(parts[3]))
            Password = parts[3];
    }

    public ConnectionInfo Clone()
    {
        return new ConnectionInfo
        {
            Id = Guid.NewGuid().ToString(), // New ID for clone
            Name = Name + " (Copy)",
            Host = Host,
            Port = Port,
            Username = Username,
            Password = Password,
            Database = Database,
            GroupName = GroupName,
            ConnectionString = ConnectionString
        };
    }
}

/// <summary>
/// Connection status enumeration
/// </summary>
public enum ConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Error
}
