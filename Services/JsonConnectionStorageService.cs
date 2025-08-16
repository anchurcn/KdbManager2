using System.IO;
using System.Text.Json;
using KdbManager2.Models;

namespace KdbManager2.Services;

/// <summary>
/// JSON-based connection storage service
/// </summary>
public class JsonConnectionStorageService : IConnectionStorageService
{
    private readonly string _dataDirectory;
    private readonly string _connectionsFile;
    private readonly string _groupsFile;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonConnectionStorageService()
    {
        _dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KdbManager2");
        _connectionsFile = Path.Combine(_dataDirectory, "connections.json");
        _groupsFile = Path.Combine(_dataDirectory, "groups.json");
        
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        EnsureDataDirectoryExists();
    }

    public async Task<IEnumerable<ConnectionGroup>> LoadConnectionGroupsAsync()
    {
        try
        {
            if (!File.Exists(_groupsFile))
                return new[] { CreateDefaultGroup() };

            var json = await File.ReadAllTextAsync(_groupsFile);
            var groups = JsonSerializer.Deserialize<List<ConnectionGroup>>(json, _jsonOptions);
            
            if (groups == null || !groups.Any())
                return new[] { CreateDefaultGroup() };

            // Load connections and assign them to groups
            var connections = await LoadConnectionsAsync();
            AssignConnectionsToGroups(groups, connections);

            return groups;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading connection groups: {ex.Message}");
            return new[] { CreateDefaultGroup() };
        }
    }

    public async Task SaveConnectionGroupsAsync(IEnumerable<ConnectionGroup> groups)
    {
        try
        {
            EnsureDataDirectoryExists();
            
            var json = JsonSerializer.Serialize(groups, _jsonOptions);
            await File.WriteAllTextAsync(_groupsFile, json);

            // Also save all connections
            var allConnections = groups.SelectMany(g => g.AllConnections);
            await SaveConnectionsAsync(allConnections);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving connection groups: {ex.Message}");
            throw;
        }
    }

    public async Task<IEnumerable<ConnectionInfo>> LoadConnectionsAsync()
    {
        try
        {
            if (!File.Exists(_connectionsFile))
                return Enumerable.Empty<ConnectionInfo>();

            var json = await File.ReadAllTextAsync(_connectionsFile);
            var connections = JsonSerializer.Deserialize<List<ConnectionInfo>>(json, _jsonOptions);
            
            return connections ?? Enumerable.Empty<ConnectionInfo>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading connections: {ex.Message}");
            return Enumerable.Empty<ConnectionInfo>();
        }
    }

    public async Task SaveConnectionAsync(ConnectionInfo connection)
    {
        var connections = (await LoadConnectionsAsync()).ToList();
        
        var existingIndex = connections.FindIndex(c => c.Id == connection.Id);
        if (existingIndex >= 0)
        {
            connections[existingIndex] = connection;
        }
        else
        {
            connections.Add(connection);
        }

        await SaveConnectionsAsync(connections);
    }

    public async Task DeleteConnectionAsync(string connectionId)
    {
        var connections = (await LoadConnectionsAsync()).ToList();
        connections.RemoveAll(c => c.Id == connectionId);
        await SaveConnectionsAsync(connections);
    }

    public async Task<string> CreateBackupAsync()
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var backupFileName = $"connections_backup_{timestamp}.json";
        var backupPath = Path.Combine(_dataDirectory, "Backups", backupFileName);
        
        Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);

        var connections = await LoadConnectionsAsync();
        var groups = await LoadConnectionGroupsAsync();
        
        var backup = new
        {
            CreatedAt = DateTime.Now,
            Connections = connections,
            Groups = groups
        };

        var json = JsonSerializer.Serialize(backup, _jsonOptions);
        await File.WriteAllTextAsync(backupPath, json);

        return backupPath;
    }

    public async Task RestoreFromBackupAsync(string backupFilePath)
    {
        if (!File.Exists(backupFilePath))
            throw new FileNotFoundException("Backup file not found", backupFilePath);

        var json = await File.ReadAllTextAsync(backupFilePath);
        using var document = JsonDocument.Parse(json);
        
        var root = document.RootElement;
        
        if (root.TryGetProperty("connections", out var connectionsElement))
        {
            var connections = JsonSerializer.Deserialize<List<ConnectionInfo>>(connectionsElement.GetRawText(), _jsonOptions);
            if (connections != null)
                await SaveConnectionsAsync(connections);
        }

        if (root.TryGetProperty("groups", out var groupsElement))
        {
            var groups = JsonSerializer.Deserialize<List<ConnectionGroup>>(groupsElement.GetRawText(), _jsonOptions);
            if (groups != null)
                await SaveConnectionGroupsAsync(groups);
        }
    }

    public async Task ExportConnectionsAsync(string filePath, IEnumerable<ConnectionInfo> connections)
    {
        var export = new
        {
            ExportedAt = DateTime.Now,
            Version = "1.0",
            Connections = connections
        };

        var json = JsonSerializer.Serialize(export, _jsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<IEnumerable<ConnectionInfo>> ImportConnectionsAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Import file not found", filePath);

        var json = await File.ReadAllTextAsync(filePath);
        using var document = JsonDocument.Parse(json);
        
        var root = document.RootElement;
        
        if (root.TryGetProperty("connections", out var connectionsElement))
        {
            var connections = JsonSerializer.Deserialize<List<ConnectionInfo>>(connectionsElement.GetRawText(), _jsonOptions);
            return connections ?? Enumerable.Empty<ConnectionInfo>();
        }

        // Try to deserialize as direct array of connections
        var directConnections = JsonSerializer.Deserialize<List<ConnectionInfo>>(json, _jsonOptions);
        return directConnections ?? Enumerable.Empty<ConnectionInfo>();
    }

    private async Task SaveConnectionsAsync(IEnumerable<ConnectionInfo> connections)
    {
        try
        {
            EnsureDataDirectoryExists();
            
            var json = JsonSerializer.Serialize(connections, _jsonOptions);
            await File.WriteAllTextAsync(_connectionsFile, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving connections: {ex.Message}");
            throw;
        }
    }

    private void EnsureDataDirectoryExists()
    {
        if (!Directory.Exists(_dataDirectory))
        {
            Directory.CreateDirectory(_dataDirectory);
        }
    }

    private static ConnectionGroup CreateDefaultGroup()
    {
        return new ConnectionGroup
        {
            Name = "Default",
            Description = "Default connection group"
        };
    }

    private static void AssignConnectionsToGroups(IEnumerable<ConnectionGroup> groups, IEnumerable<ConnectionInfo> connections)
    {
        var groupDict = groups.ToDictionary(g => g.Name, g => g);
        
        foreach (var connection in connections)
        {
            var groupName = connection.GroupName ?? "Default";
            if (groupDict.TryGetValue(groupName, out var group))
            {
                group.Connections.Add(connection);
            }
            else
            {
                // Create group if it doesn't exist
                var newGroup = new ConnectionGroup { Name = groupName };
                newGroup.Connections.Add(connection);
                groupDict[groupName] = newGroup;
            }
        }
    }
}
