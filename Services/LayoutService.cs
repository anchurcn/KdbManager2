using System.IO;
using System.Text.Json;

namespace KdbManager2.Services;

/// <summary>
/// 布局持久化服务实现
/// </summary>
public class LayoutService : ILayoutService
{
    private readonly string _dataDirectory;
    private readonly string _layoutsDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    public LayoutService()
    {
        _dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KdbManager2");
        _layoutsDirectory = Path.Combine(_dataDirectory, "Layouts");
        
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        EnsureDirectoriesExist();
    }

    public async Task SaveLayoutAsync(string layoutXml, string layoutName = "Default")
    {
        try
        {
            var layoutData = new LayoutData
            {
                Name = layoutName,
                LayoutXml = layoutXml,
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };

            var filePath = GetLayoutFilePath(layoutName);
            var json = JsonSerializer.Serialize(layoutData, _jsonOptions);
            await File.WriteAllTextAsync(filePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving layout: {ex.Message}");
            throw;
        }
    }

    public async Task<string?> LoadLayoutAsync(string layoutName = "Default")
    {
        try
        {
            var filePath = GetLayoutFilePath(layoutName);
            if (!File.Exists(filePath))
                return null;

            var json = await File.ReadAllTextAsync(filePath);
            var layoutData = JsonSerializer.Deserialize<LayoutData>(json, _jsonOptions);
            
            return layoutData?.LayoutXml;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading layout: {ex.Message}");
            return null;
        }
    }

    public async Task<List<string>> GetAvailableLayoutsAsync()
    {
        try
        {
            if (!Directory.Exists(_layoutsDirectory))
                return new List<string>();

            var layoutFiles = Directory.GetFiles(_layoutsDirectory, "*.json");
            var layouts = new List<string>();

            foreach (var file in layoutFiles)
            {
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var layoutData = JsonSerializer.Deserialize<LayoutData>(json, _jsonOptions);
                    if (layoutData != null && !string.IsNullOrEmpty(layoutData.Name))
                    {
                        layouts.Add(layoutData.Name);
                    }
                }
                catch
                {
                    // Skip invalid layout files
                }
            }

            return layouts;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting available layouts: {ex.Message}");
            return new List<string>();
        }
    }

    public async Task DeleteLayoutAsync(string layoutName)
    {
        try
        {
            var filePath = GetLayoutFilePath(layoutName);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting layout: {ex.Message}");
            throw;
        }
        await Task.CompletedTask;
    }

    public Task<bool> LayoutExistsAsync(string layoutName)
    {
        var filePath = GetLayoutFilePath(layoutName);
        return Task.FromResult(File.Exists(filePath));
    }

    private string GetLayoutFilePath(string layoutName)
    {
        var safeFileName = string.Join("_", layoutName.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_layoutsDirectory, $"{safeFileName}.json");
    }

    private void EnsureDirectoriesExist()
    {
        if (!Directory.Exists(_dataDirectory))
        {
            Directory.CreateDirectory(_dataDirectory);
        }

        if (!Directory.Exists(_layoutsDirectory))
        {
            Directory.CreateDirectory(_layoutsDirectory);
        }
    }

    private class LayoutData
    {
        public string Name { get; set; } = string.Empty;
        public string LayoutXml { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ModifiedAt { get; set; }
    }
}
