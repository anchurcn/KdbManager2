using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KdbManager2.Models;

/// <summary>
/// Represents a group of connections for hierarchical organization
/// </summary>
public partial class ConnectionGroup : ObservableObject
{
    [ObservableProperty]
    private string id = Guid.NewGuid().ToString();

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string? description;

    [ObservableProperty]
    private bool isExpanded = true;

    [ObservableProperty]
    private ConnectionGroup? parent;

    public ObservableCollection<ConnectionGroup> SubGroups { get; } = new();
    public ObservableCollection<ConnectionInfo> Connections { get; } = new();

    /// <summary>
    /// Gets all connections in this group and its subgroups
    /// </summary>
    public IEnumerable<ConnectionInfo> AllConnections
    {
        get
        {
            foreach (var connection in Connections)
                yield return connection;

            foreach (var subGroup in SubGroups)
            {
                foreach (var connection in subGroup.AllConnections)
                    yield return connection;
            }
        }
    }

    /// <summary>
    /// Gets the full path of this group
    /// </summary>
    public string FullPath
    {
        get
        {
            var path = new List<string>();
            var current = this;
            
            while (current != null)
            {
                path.Insert(0, current.Name);
                current = current.Parent;
            }
            
            return string.Join(" / ", path);
        }
    }

    /// <summary>
    /// Adds a connection to this group
    /// </summary>
    public void AddConnection(ConnectionInfo connection)
    {
        connection.GroupName = Name;
        Connections.Add(connection);
    }

    /// <summary>
    /// Removes a connection from this group
    /// </summary>
    public bool RemoveConnection(ConnectionInfo connection)
    {
        return Connections.Remove(connection);
    }

    /// <summary>
    /// Adds a subgroup to this group
    /// </summary>
    public void AddSubGroup(ConnectionGroup subGroup)
    {
        subGroup.Parent = this;
        SubGroups.Add(subGroup);
    }

    /// <summary>
    /// Removes a subgroup from this group
    /// </summary>
    public bool RemoveSubGroup(ConnectionGroup subGroup)
    {
        if (SubGroups.Remove(subGroup))
        {
            subGroup.Parent = null;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Finds a connection by ID in this group and its subgroups
    /// </summary>
    public ConnectionInfo? FindConnection(string connectionId)
    {
        var connection = Connections.FirstOrDefault(c => c.Id == connectionId);
        if (connection != null)
            return connection;

        foreach (var subGroup in SubGroups)
        {
            connection = subGroup.FindConnection(connectionId);
            if (connection != null)
                return connection;
        }

        return null;
    }

    /// <summary>
    /// Finds a subgroup by ID in this group and its subgroups
    /// </summary>
    public ConnectionGroup? FindSubGroup(string groupId)
    {
        if (Id == groupId)
            return this;

        foreach (var subGroup in SubGroups)
        {
            var found = subGroup.FindSubGroup(groupId);
            if (found != null)
                return found;
        }

        return null;
    }
}
