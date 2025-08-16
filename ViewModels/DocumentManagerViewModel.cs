using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KdbManager2.Models;
using KdbManager2.Services;

namespace KdbManager2.ViewModels;

/// <summary>
/// 文档管理器视图模型
/// </summary>
public partial class DocumentManagerViewModel : ObservableObject
{
    private readonly IFileService _fileService;
    private readonly IConnectionService _connectionService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private QueryDocumentViewModel? activeDocument;

    [ObservableProperty]
    private ObservableCollection<QueryDocumentViewModel> documents = new();

    [ObservableProperty]
    private ObservableCollection<string> recentFiles = new();

    [ObservableProperty]
    private bool isExecutingQuery;

    public DocumentManagerViewModel(IFileService fileService, IConnectionService connectionService, IDialogService dialogService)
    {
        _fileService = fileService;
        _connectionService = connectionService;
        _dialogService = dialogService;

        // Initialize commands
        NewDocumentCommand = new RelayCommand(NewDocument);
        OpenDocumentCommand = new AsyncRelayCommand(OpenDocumentAsync);
        SaveDocumentCommand = new AsyncRelayCommand(SaveDocumentAsync, CanSaveDocument);
        SaveAsDocumentCommand = new AsyncRelayCommand(SaveAsDocumentAsync, CanSaveAsDocument);
        SaveAllDocumentsCommand = new AsyncRelayCommand(SaveAllDocumentsAsync, CanSaveAllDocuments);
        CloseDocumentCommand = new AsyncRelayCommand<QueryDocumentViewModel>(CloseDocumentAsync);
        CloseAllDocumentsCommand = new AsyncRelayCommand(CloseAllDocumentsAsync);
        OpenRecentFileCommand = new AsyncRelayCommand<string>(OpenRecentFileAsync);
        ClearRecentFilesCommand = new AsyncRelayCommand(ClearRecentFilesAsync);

        // Load recent files
        _ = LoadRecentFilesAsync();

        // Create initial document
        NewDocument();
    }

    public ICommand NewDocumentCommand { get; }
    public ICommand OpenDocumentCommand { get; }
    public ICommand SaveDocumentCommand { get; }
    public ICommand SaveAsDocumentCommand { get; }
    public ICommand SaveAllDocumentsCommand { get; }
    public ICommand CloseDocumentCommand { get; }
    public ICommand CloseAllDocumentsCommand { get; }
    public ICommand OpenRecentFileCommand { get; }
    public ICommand ClearRecentFilesCommand { get; }

    /// <summary>
    /// 是否有活动文档
    /// </summary>
    public bool HasActiveDocument => ActiveDocument != null;

    /// <summary>
    /// 是否有未保存的文档
    /// </summary>
    public bool HasUnsavedDocuments => Documents.Any(d => d.IsDirty);

    partial void OnActiveDocumentChanged(QueryDocumentViewModel? value)
    {
        // Update command states
        ((AsyncRelayCommand)SaveDocumentCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)SaveAsDocumentCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)SaveAllDocumentsCommand).NotifyCanExecuteChanged();

        OnPropertyChanged(nameof(HasActiveDocument));
    }

    private void NewDocument()
    {
        var document = new QueryDocument();
        document.MarkAsNew($"Query{Documents.Count + 1}");
        
        var documentViewModel = new QueryDocumentViewModel(document);
        Documents.Add(documentViewModel);
        ActiveDocument = documentViewModel;
    }

    private async Task OpenDocumentAsync()
    {
        try
        {
            var filePath = await _fileService.ShowOpenFileDialogAsync();
            if (string.IsNullOrEmpty(filePath))
                return;

            await OpenDocumentAsync(filePath);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Failed to open file:\n{ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Error opening document: {ex.Message}");
        }
    }

    private async Task OpenDocumentAsync(string filePath)
    {
        // Check if document is already open
        var existingDoc = Documents.FirstOrDefault(d => 
            string.Equals(d.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
        
        if (existingDoc != null)
        {
            ActiveDocument = existingDoc;
            return;
        }

        try
        {
            var document = await _fileService.LoadDocumentAsync(filePath);
            var documentViewModel = new QueryDocumentViewModel(document);
            
            Documents.Add(documentViewModel);
            ActiveDocument = documentViewModel;

            await LoadRecentFilesAsync();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Failed to open file:\n{ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Error opening document: {ex.Message}");
        }
    }

    private bool CanSaveDocument()
    {
        return ActiveDocument?.IsDirty == true;
    }

    private async Task SaveDocumentAsync()
    {
        if (ActiveDocument == null)
            return;

        try
        {
            if (ActiveDocument.IsNew)
            {
                await SaveAsDocumentAsync();
            }
            else
            {
                await _fileService.SaveDocumentAsync(ActiveDocument.Document, ActiveDocument.FilePath);
                ((AsyncRelayCommand)SaveDocumentCommand).NotifyCanExecuteChanged();
                ((AsyncRelayCommand)SaveAllDocumentsCommand).NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(HasUnsavedDocuments));
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Failed to save file:\n{ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Error saving document: {ex.Message}");
        }
    }

    private bool CanSaveAsDocument()
    {
        return ActiveDocument != null;
    }

    private async Task SaveAsDocumentAsync()
    {
        if (ActiveDocument == null)
            return;

        try
        {
            var defaultName = ActiveDocument.IsNew ? ActiveDocument.Document.FileName + ".q" : ActiveDocument.Document.FileName;
            var filePath = await _fileService.ShowSaveFileDialogAsync(defaultName);
            
            if (string.IsNullOrEmpty(filePath))
                return;

            await _fileService.SaveDocumentAsync(ActiveDocument.Document, filePath);
            
            ((AsyncRelayCommand)SaveDocumentCommand).NotifyCanExecuteChanged();
            ((AsyncRelayCommand)SaveAllDocumentsCommand).NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(HasUnsavedDocuments));
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Failed to save file:\n{ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Error saving document: {ex.Message}");
        }
    }

    private bool CanSaveAllDocuments()
    {
        return HasUnsavedDocuments;
    }

    private async Task SaveAllDocumentsAsync()
    {
        var unsavedDocs = Documents.Where(d => d.IsDirty).ToList();
        
        foreach (var doc in unsavedDocs)
        {
            var previousActive = ActiveDocument;
            ActiveDocument = doc;
            
            if (doc.IsNew)
            {
                await SaveAsDocumentAsync();
            }
            else
            {
                await SaveDocumentAsync();
            }
            
            ActiveDocument = previousActive;
        }
    }

    private async Task CloseDocumentAsync(QueryDocumentViewModel? document)
    {
        if (document == null)
            return;

        // Check if document has unsaved changes and prompt user
        if (document.IsDirty)
        {
            var result = _dialogService.ShowSaveConfirmation(document.DisplayName);

            switch (result)
            {
                case System.Windows.MessageBoxResult.Yes:
                    // Save the document
                    var previousActive = ActiveDocument;
                    ActiveDocument = document;

                    if (document.IsNew)
                    {
                        await SaveAsDocumentAsync();
                    }
                    else
                    {
                        await SaveDocumentAsync();
                    }

                    ActiveDocument = previousActive;

                    // If save failed (user cancelled save dialog), don't close
                    if (document.IsDirty)
                        return;
                    break;

                case System.Windows.MessageBoxResult.No:
                    // Don't save, just close
                    break;

                case System.Windows.MessageBoxResult.Cancel:
                    // Cancel closing
                    return;
            }
        }

        Documents.Remove(document);

        if (ActiveDocument == document)
        {
            ActiveDocument = Documents.LastOrDefault();
        }

        // If no documents left, create a new one
        if (!Documents.Any())
        {
            NewDocument();
        }
    }

    private async Task CloseAllDocumentsAsync()
    {
        // TODO: Check for unsaved changes
        Documents.Clear();
        ActiveDocument = null;
        NewDocument();
        await Task.CompletedTask;
    }

    private async Task OpenRecentFileAsync(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return;

        if (!_fileService.FileExists(filePath))
        {
            // Remove from recent files if file no longer exists
            await LoadRecentFilesAsync();
            return;
        }

        await OpenDocumentAsync(filePath);
    }

    private async Task ClearRecentFilesAsync()
    {
        await _fileService.ClearRecentFilesAsync();
        await LoadRecentFilesAsync();
    }

    private async Task LoadRecentFilesAsync()
    {
        try
        {
            var recentFiles = await _fileService.GetRecentFilesAsync();
            RecentFiles.Clear();
            foreach (var file in recentFiles)
            {
                RecentFiles.Add(file);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading recent files: {ex.Message}");
        }
    }
}
