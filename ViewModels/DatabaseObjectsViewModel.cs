using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KdbManager2.Models;
using KdbManager2.Services;

namespace KdbManager2.ViewModels;

/// <summary>
/// ViewModel for database objects tree view
/// </summary>
public partial class DatabaseObjectsViewModel : ObservableObject
{
    private readonly IConnectionService _connectionService;

    [ObservableProperty]
    private ObservableCollection<DatabaseObjectTreeNode> rootNodes = new();

    [ObservableProperty]
    private DatabaseObjectTreeNode? selectedNode;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string statusMessage = "Not connected";

    [ObservableProperty]
    private bool isConnected;

    public DatabaseObjectsViewModel(IConnectionService connectionService)
    {
        _connectionService = connectionService;
        
        // Initialize commands
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => IsConnected);
        ExpandAllCommand = new RelayCommand(ExpandAll);
        CollapseAllCommand = new RelayCommand(CollapseAll);
        
        // Subscribe to connection events
        _connectionService.ConnectionStatusChanged += OnConnectionStatusChanged;
        
        InitializeTree();
    }

    public ICommand RefreshCommand { get; }
    public ICommand ExpandAllCommand { get; }
    public ICommand CollapseAllCommand { get; }

    partial void OnIsConnectedChanged(bool value)
    {
        ((AsyncRelayCommand)RefreshCommand).NotifyCanExecuteChanged();
        
        if (!value)
        {
            ClearTree();
            StatusMessage = "Not connected";
        }
    }

    private void InitializeTree()
    {
        RootNodes.Clear();
        
        // Create root categories
        var tablesNode = new DatabaseObjectTreeNode
        {
            Name = "Tables",
            Type = DatabaseObjectType.Table,
            IsCategory = true,
            IsExpanded = true
        };
        
        var functionsNode = new DatabaseObjectTreeNode
        {
            Name = "Functions", 
            Type = DatabaseObjectType.Function,
            IsCategory = true,
            IsExpanded = true
        };
        
        var variablesNode = new DatabaseObjectTreeNode
        {
            Name = "Variables",
            Type = DatabaseObjectType.Variable,
            IsCategory = true,
            IsExpanded = true
        };
        
        var namespacesNode = new DatabaseObjectTreeNode
        {
            Name = "Namespaces",
            Type = DatabaseObjectType.Namespace,
            IsCategory = true,
            IsExpanded = true
        };
        
        RootNodes.Add(tablesNode);
        RootNodes.Add(functionsNode);
        RootNodes.Add(variablesNode);
        RootNodes.Add(namespacesNode);
    }

    private async Task RefreshAsync()
    {
        if (!IsConnected)
            return;

        try
        {
            IsLoading = true;
            StatusMessage = "Loading database objects...";
            
            var objects = await _connectionService.GetDatabaseObjectsAsync();
            
            // Clear existing children
            foreach (var rootNode in RootNodes)
            {
                rootNode.Children.Clear();
            }
            
            // Group objects by type and add to appropriate root nodes
            var tables = objects.Where(o => o.ObjectType == DatabaseObjectType.Table).ToList();
            var functions = objects.Where(o => o.ObjectType == DatabaseObjectType.Function).ToList();
            var variables = objects.Where(o => o.ObjectType == DatabaseObjectType.Variable).ToList();
            var namespaces = objects.Where(o => o.ObjectType == DatabaseObjectType.Namespace).ToList();
            
            // Add tables
            var tablesRoot = RootNodes.First(n => n.Type == DatabaseObjectType.Table);
            tablesRoot.Name = $"Tables ({tables.Count})";
            foreach (var table in tables)
            {
                var tableNode = new DatabaseObjectTreeNode
                {
                    Name = table.Name,
                    Type = table.ObjectType,
                    DatabaseObject = table,
                    Parent = tablesRoot
                };
                tablesRoot.Children.Add(tableNode);
            }
            
            // Add functions
            var functionsRoot = RootNodes.First(n => n.Type == DatabaseObjectType.Function);
            functionsRoot.Name = $"Functions ({functions.Count})";
            foreach (var function in functions)
            {
                var functionNode = new DatabaseObjectTreeNode
                {
                    Name = function.Name,
                    Type = function.ObjectType,
                    DatabaseObject = function,
                    Parent = functionsRoot
                };
                functionsRoot.Children.Add(functionNode);
            }
            
            // Add variables
            var variablesRoot = RootNodes.First(n => n.Type == DatabaseObjectType.Variable);
            variablesRoot.Name = $"Variables ({variables.Count})";
            foreach (var variable in variables)
            {
                var variableNode = new DatabaseObjectTreeNode
                {
                    Name = variable.Name,
                    Type = variable.ObjectType,
                    DatabaseObject = variable,
                    Parent = variablesRoot
                };
                variablesRoot.Children.Add(variableNode);
            }
            
            // Add namespaces
            var namespacesRoot = RootNodes.First(n => n.Type == DatabaseObjectType.Namespace);
            namespacesRoot.Name = $"Namespaces ({namespaces.Count})";
            foreach (var ns in namespaces)
            {
                var nsNode = new DatabaseObjectTreeNode
                {
                    Name = ns.Name,
                    Type = ns.ObjectType,
                    DatabaseObject = ns,
                    Parent = namespacesRoot
                };
                namespacesRoot.Children.Add(nsNode);
            }
            
            StatusMessage = $"Loaded {objects.Count()} database objects";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading objects: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ExpandAll()
    {
        foreach (var node in RootNodes)
        {
            ExpandNodeRecursively(node);
        }
    }

    private void CollapseAll()
    {
        foreach (var node in RootNodes)
        {
            CollapseNodeRecursively(node);
        }
    }

    private void ExpandNodeRecursively(DatabaseObjectTreeNode node)
    {
        node.IsExpanded = true;
        foreach (var child in node.Children)
        {
            ExpandNodeRecursively(child);
        }
    }

    private void CollapseNodeRecursively(DatabaseObjectTreeNode node)
    {
        node.IsExpanded = false;
        foreach (var child in node.Children)
        {
            CollapseNodeRecursively(child);
        }
    }

    private void ClearTree()
    {
        foreach (var rootNode in RootNodes)
        {
            rootNode.Children.Clear();
            rootNode.Name = rootNode.Type switch
            {
                DatabaseObjectType.Table => "Tables",
                DatabaseObjectType.Function => "Functions", 
                DatabaseObjectType.Variable => "Variables",
                DatabaseObjectType.Namespace => "Namespaces",
                _ => rootNode.Name
            };
        }
    }

    private void OnConnectionStatusChanged(object? sender, ConnectionStatusChangedEventArgs e)
    {
        IsConnected = e.NewStatus == ConnectionStatus.Connected;
        
        if (IsConnected)
        {
            _ = RefreshAsync();
        }
    }
}

/// <summary>
/// Tree node for database objects
/// </summary>
public partial class DatabaseObjectTreeNode : ObservableObject
{
    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private DatabaseObjectType type;

    [ObservableProperty]
    private bool isCategory;

    [ObservableProperty]
    private bool isExpanded;

    [ObservableProperty]
    private bool isSelected;

    [ObservableProperty]
    private DatabaseObject? databaseObject;

    public DatabaseObjectTreeNode? Parent { get; set; }
    
    public ObservableCollection<DatabaseObjectTreeNode> Children { get; } = new();

    public string Icon => Type switch
    {
        DatabaseObjectType.Table => IsCategory ? "📋" : "📊",
        DatabaseObjectType.Function => IsCategory ? "⚙️" : "🔧",
        DatabaseObjectType.Variable => IsCategory ? "📊" : "📈",
        DatabaseObjectType.Namespace => IsCategory ? "📁" : "📂",
        _ => "❓"
    };

    public string DisplayName => IsCategory ? Name : DatabaseObject?.DisplayName ?? Name;
}
