using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using KdbManager2.Models;

namespace KdbManager2.Services;

/// <summary>
/// 文件操作服务实现
/// </summary>
public class FileService : IFileService
{
    private readonly string _dataDirectory;
    private readonly string _recentFilesPath;
    private readonly JsonSerializerOptions _jsonOptions;
    private const int MaxRecentFiles = 10;

    public FileService()
    {
        _dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KdbManager2");
        _recentFilesPath = Path.Combine(_dataDirectory, "recent-files.json");
        
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        EnsureDataDirectoryExists();
    }

    public async Task<string?> ShowOpenFileDialogAsync()
    {
        return await Task.Run(() =>
        {
            var dialog = new OpenFileDialog
            {
                Title = "Open Query File",
                Filter = "Q Files (*.q)|*.q|KDB Files (*.kdb)|*.kdb|All Files (*.*)|*.*",
                FilterIndex = 1,
                CheckFileExists = true,
                CheckPathExists = true
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        });
    }

    public async Task<string?> ShowSaveFileDialogAsync(string? defaultFileName = null)
    {
        return await Task.Run(() =>
        {
            var dialog = new SaveFileDialog
            {
                Title = "Save Query File",
                Filter = "Q Files (*.q)|*.q|KDB Files (*.kdb)|*.kdb|All Files (*.*)|*.*",
                FilterIndex = 1,
                FileName = defaultFileName ?? "NewQuery.q",
                DefaultExt = "q",
                AddExtension = true
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        });
    }

    public async Task<QueryDocument> LoadDocumentAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}");

        var content = await File.ReadAllTextAsync(filePath);
        var document = new QueryDocument
        {
            FilePath = filePath,
            Content = content,
            FileName = Path.GetFileName(filePath),
            IsNew = false,
            IsDirty = false
        };

        await AddToRecentFilesAsync(filePath);
        return document;
    }

    public async Task SaveDocumentAsync(QueryDocument document, string filePath)
    {
        try
        {
            await File.WriteAllTextAsync(filePath, document.Content);
            document.FilePath = filePath;
            document.FileName = Path.GetFileName(filePath);
            document.IsNew = false;
            document.MarkAsSaved();

            await AddToRecentFilesAsync(filePath);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to save file: {ex.Message}", ex);
        }
    }

    public async Task<List<string>> GetRecentFilesAsync()
    {
        try
        {
            if (!File.Exists(_recentFilesPath))
                return new List<string>();

            var json = await File.ReadAllTextAsync(_recentFilesPath);
            var recentFiles = JsonSerializer.Deserialize<List<string>>(json, _jsonOptions) ?? new List<string>();

            // Filter out files that no longer exist
            return recentFiles.Where(File.Exists).ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading recent files: {ex.Message}");
            return new List<string>();
        }
    }

    public async Task AddToRecentFilesAsync(string filePath)
    {
        try
        {
            var recentFiles = await GetRecentFilesAsync();
            
            // Remove if already exists
            recentFiles.Remove(filePath);
            
            // Add to beginning
            recentFiles.Insert(0, filePath);
            
            // Keep only the most recent files
            if (recentFiles.Count > MaxRecentFiles)
            {
                recentFiles = recentFiles.Take(MaxRecentFiles).ToList();
            }

            var json = JsonSerializer.Serialize(recentFiles, _jsonOptions);
            await File.WriteAllTextAsync(_recentFilesPath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving recent files: {ex.Message}");
        }
    }

    public async Task ClearRecentFilesAsync()
    {
        try
        {
            if (File.Exists(_recentFilesPath))
            {
                File.Delete(_recentFilesPath);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error clearing recent files: {ex.Message}");
        }
        await Task.CompletedTask;
    }

    public bool FileExists(string filePath)
    {
        return File.Exists(filePath);
    }

    public string GetDisplayName(string filePath)
    {
        return Path.GetFileName(filePath);
    }

    private void EnsureDataDirectoryExists()
    {
        if (!Directory.Exists(_dataDirectory))
        {
            Directory.CreateDirectory(_dataDirectory);
        }
    }
}
