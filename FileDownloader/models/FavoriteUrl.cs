namespace FileDownloader.Models;

public class FavoriteUrl
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Category { get; set; } = "일반";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int UseCount { get; set; } = 0;
    public DateTime LastUsed { get; set; } = DateTime.MinValue;

    public string DisplayText => $"{Name} ({GetDomainFromUrl(Url)})";
    public string ToolTipText => $"{Name}\n{Url}\n마지막 사용: {(LastUsed == DateTime.MinValue ? "사용 안함" : LastUsed.ToString("yyyy-MM-dd"))}";

    private static string GetDomainFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Host;
        }
        catch
        {
            return "알 수 없음";
        }
    }
}

public class DownloadHistory
{
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime DownloadedAt { get; set; } = DateTime.Now;
    public bool Success { get; set; } = true;
    public string SavePath { get; set; } = string.Empty;

    public string DisplayText => $"{FileName} ({FormatFileSize(FileSize)}) - {DownloadedAt:MM/dd HH:mm}";
    public string ToolTipText => $"파일: {FileName}\nURL: {Url}\n크기: {FormatFileSize(FileSize)}\n날짜: {DownloadedAt:yyyy-MM-dd HH:mm:ss}";

    private static string FormatFileSize(long bytes)
    {
        if (bytes == 0) return "0 B";
        string[] suffixes = { "B", "KB", "MB", "GB" };
        int suffixIndex = 0;
        double size = bytes;
        while (size >= 1024 && suffixIndex < suffixes.Length - 1)
        {
            size /= 1024;
            suffixIndex++;
        }
        return $"{size:F1} {suffixes[suffixIndex]}";
    }
}