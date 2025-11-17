using FileDownloader.Models;
using Newtonsoft.Json;

namespace FileDownloader.Services;

public class UserDataService
{
    private readonly string _dataFolder;
    private readonly string _favoritesFile;
    private readonly string _historyFile;
    private readonly string _settingsFile;

    private List<FavoriteUrl> _favorites = new();
    private List<DownloadHistory> _history = new();

    public event EventHandler? FavoritesChanged;
    public event EventHandler? HistoryChanged;

    public UserDataService()
    {
        _dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileDownloader");
        _favoritesFile = Path.Combine(_dataFolder, "favorites.json");
        _historyFile = Path.Combine(_dataFolder, "history.json");
        _settingsFile = Path.Combine(_dataFolder, "settings.json");

        Directory.CreateDirectory(_dataFolder);
        LoadData();
    }

    #region Favorites Management

    public IReadOnlyList<FavoriteUrl> GetFavorites() => _favorites.AsReadOnly();

    public IReadOnlyList<FavoriteUrl> GetFavoritesByCategory(string category) =>
        _favorites.Where(f => f.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList().AsReadOnly();

    public IReadOnlyList<string> GetCategories() =>
        _favorites.Select(f => f.Category).Distinct().OrderBy(c => c).ToList().AsReadOnly();

    public bool AddFavorite(string name, string url, string category = "일반")
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url))
            return false;

        if (_favorites.Any(f => f.Url.Equals(url, StringComparison.OrdinalIgnoreCase)))
            return false; // URL already exists

        var favorite = new FavoriteUrl
        {
            Name = name.Trim(),
            Url = url.Trim(),
            Category = category.Trim(),
            CreatedAt = DateTime.Now
        };

        _favorites.Add(favorite);
        _favorites = _favorites.OrderBy(f => f.Category).ThenBy(f => f.Name).ToList();
        SaveFavorites();
        FavoritesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool RemoveFavorite(string url)
    {
        var favorite = _favorites.FirstOrDefault(f => f.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
        if (favorite == null) return false;

        _favorites.Remove(favorite);
        SaveFavorites();
        FavoritesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool UpdateFavorite(string oldUrl, string name, string url, string category = "일반")
    {
        var favorite = _favorites.FirstOrDefault(f => f.Url.Equals(oldUrl, StringComparison.OrdinalIgnoreCase));
        if (favorite == null) return false;

        favorite.Name = name.Trim();
        favorite.Url = url.Trim();
        favorite.Category = category.Trim();

        _favorites = _favorites.OrderBy(f => f.Category).ThenBy(f => f.Name).ToList();
        SaveFavorites();
        FavoritesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void UseFavorite(string url)
    {
        var favorite = _favorites.FirstOrDefault(f => f.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
        if (favorite == null) return;

        favorite.UseCount++;
        favorite.LastUsed = DateTime.Now;
        SaveFavorites();
    }

    public IReadOnlyList<FavoriteUrl> GetMostUsedFavorites(int count = 5) =>
        _favorites.Where(f => f.UseCount > 0).OrderByDescending(f => f.UseCount).ThenByDescending(f => f.LastUsed).Take(count).ToList().AsReadOnly();

    #endregion

    #region History Management

    public IReadOnlyList<DownloadHistory> GetHistory() => _history.AsReadOnly();

    public IReadOnlyList<DownloadHistory> GetRecentHistory(int count = 10) =>
        _history.OrderByDescending(h => h.DownloadedAt).Take(count).ToList().AsReadOnly();

    public IReadOnlyList<DownloadHistory> GetHistoryByDate(DateTime date) =>
        _history.Where(h => h.DownloadedAt.Date == date.Date).OrderByDescending(h => h.DownloadedAt).ToList().AsReadOnly();

    public void AddToHistory(string url, string fileName, long fileSize, bool success, string savePath)
    {
        // Remove duplicate URLs (keep only the latest)
        _history.RemoveAll(h => h.Url.Equals(url, StringComparison.OrdinalIgnoreCase));

        var historyItem = new DownloadHistory
        {
            Url = url,
            FileName = fileName,
            FileSize = fileSize,
            Success = success,
            SavePath = savePath,
            DownloadedAt = DateTime.Now
        };

        _history.Insert(0, historyItem);

        // Keep only last 100 items
        if (_history.Count > 100)
        {
            _history = _history.Take(100).ToList();
        }

        SaveHistory();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool RemoveFromHistory(string url)
    {
        var historyItem = _history.FirstOrDefault(h => h.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
        if (historyItem == null) return false;

        _history.Remove(historyItem);
        SaveHistory();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void ClearHistory()
    {
        _history.Clear();
        SaveHistory();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<string> GetFrequentUrls(int count = 5)
    {
        return _history
            .Where(h => h.Success)
            .GroupBy(h => h.Url, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .Take(count)
            .Select(g => g.Key)
            .ToList()
            .AsReadOnly();
    }

    #endregion

    #region Data Persistence

    private void LoadData()
    {
        LoadFavorites();
        LoadHistory();
    }

    private void LoadFavorites()
    {
        try
        {
            if (File.Exists(_favoritesFile))
            {
                var json = File.ReadAllText(_favoritesFile);
                _favorites = JsonConvert.DeserializeObject<List<FavoriteUrl>>(json) ?? new List<FavoriteUrl>();
            }
        }
        catch (Exception ex)
        {
            ErrorHandler.LogError(ex, "Loading favorites");
            _favorites = new List<FavoriteUrl>();
        }
    }

    private void LoadHistory()
    {
        try
        {
            if (File.Exists(_historyFile))
            {
                var json = File.ReadAllText(_historyFile);
                _history = JsonConvert.DeserializeObject<List<DownloadHistory>>(json) ?? new List<DownloadHistory>();
            }
        }
        catch (Exception ex)
        {
            ErrorHandler.LogError(ex, "Loading history");
            _history = new List<DownloadHistory>();
        }
    }

    private void SaveFavorites()
    {
        try
        {
            var json = JsonConvert.SerializeObject(_favorites, Formatting.Indented);
            File.WriteAllText(_favoritesFile, json);
        }
        catch (Exception ex)
        {
            ErrorHandler.LogError(ex, "Saving favorites");
        }
    }

    private void SaveHistory()
    {
        try
        {
            var json = JsonConvert.SerializeObject(_history, Formatting.Indented);
            File.WriteAllText(_historyFile, json);
        }
        catch (Exception ex)
        {
            ErrorHandler.LogError(ex, "Saving history");
        }
    }

    #endregion

    #region Statistics

    public (int TotalDownloads, long TotalBytes, int SuccessfulDownloads) GetStatistics()
    {
        var totalDownloads = _history.Count;
        var totalBytes = _history.Where(h => h.Success).Sum(h => h.FileSize);
        var successfulDownloads = _history.Count(h => h.Success);

        return (totalDownloads, totalBytes, successfulDownloads);
    }

    public Dictionary<string, int> GetDownloadsByCategory()
    {
        return _history
            .Where(h => h.Success)
            .GroupBy(h => GetFileCategory(h.FileName))
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static string GetFileCategory(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" => "이미지",
            ".pdf" or ".doc" or ".docx" or ".txt" or ".rtf" => "문서",
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "압축파일",
            ".mp3" or ".wav" or ".flac" or ".aac" => "오디오",
            ".mp4" or ".avi" or ".mkv" or ".mov" or ".wmv" => "비디오",
            ".exe" or ".msi" or ".deb" or ".dmg" => "소프트웨어",
            _ => "기타"
        };
    }

    #endregion
}