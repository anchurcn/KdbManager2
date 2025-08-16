using KdbManager2.Models;

namespace KdbManager2.Services;

/// <summary>
/// Interface for connection storage and management
/// </summary>
public interface IConnectionStorageService
{
    /// <summary>
    /// Loads all connection groups and connections from storage
    /// </summary>
    Task<IEnumerable<ConnectionGroup>> LoadConnectionGroupsAsync();

    /// <summary>
    /// Saves all connection groups and connections to storage
    /// </summary>
    Task SaveConnectionGroupsAsync(IEnumerable<ConnectionGroup> groups);

    /// <summary>
    /// Loads all connections (flattened) from storage
    /// </summary>
    Task<IEnumerable<ConnectionInfo>> LoadConnectionsAsync();

    /// <summary>
    /// Saves a single connection to storage
    /// </summary>
    Task SaveConnectionAsync(ConnectionInfo connection);

    /// <summary>
    /// Deletes a connection from storage
    /// </summary>
    Task DeleteConnectionAsync(string connectionId);

    /// <summary>
    /// Creates a backup of the current connections
    /// </summary>
    Task<string> CreateBackupAsync();

    /// <summary>
    /// Restores connections from a backup file
    /// </summary>
    Task RestoreFromBackupAsync(string backupFilePath);

    /// <summary>
    /// Exports connections to a file
    /// </summary>
    Task ExportConnectionsAsync(string filePath, IEnumerable<ConnectionInfo> connections);

    /// <summary>
    /// Imports connections from a file
    /// </summary>
    Task<IEnumerable<ConnectionInfo>> ImportConnectionsAsync(string filePath);
}
