using System.ComponentModel;

namespace FileDownloader.Models;

public class DownloadItem : INotifyPropertyChanged
{
    private string _url = string.Empty;
    private string _fileName = string.Empty;
    private string _filePath = string.Empty;
    private long _totalBytes;
    private long _downloadedBytes;
    private double _progress;
    private string _status = "대기중";
    private double _speed; // bytes per second
    private TimeSpan _remainingTime;
    private CancellationTokenSource? _cancellationTokenSource;

    public string Url
    {
        get => _url;
        set { _url = value; OnPropertyChanged(); }
    }

    public string FileName
    {
        get => _fileName;
        set { _fileName = value; OnPropertyChanged(); }
    }

    public string FilePath
    {
        get => _filePath;
        set { _filePath = value; OnPropertyChanged(); }
    }

    public long TotalBytes
    {
        get => _totalBytes;
        set { _totalBytes = value; OnPropertyChanged(); }
    }

    public long DownloadedBytes
    {
        get => _downloadedBytes;
        set
        {
            _downloadedBytes = value;
            OnPropertyChanged();
            Progress = TotalBytes > 0 ? (double)_downloadedBytes / TotalBytes * 100 : 0;
        }
    }

    public double Progress
    {
        get => _progress;
        private set { _progress = value; OnPropertyChanged(); }
    }

    public string Status
    {
        get => _status;
        set { _status = value; OnPropertyChanged(); }
    }

    public double Speed
    {
        get => _speed;
        set { _speed = value; OnPropertyChanged(); }
    }

    public TimeSpan RemainingTime
    {
        get => _remainingTime;
        set { _remainingTime = value; OnPropertyChanged(); }
    }

    public CancellationTokenSource? CancellationTokenSource
    {
        get => _cancellationTokenSource;
        set => _cancellationTokenSource = value;
    }

    public string SpeedText => FormatSpeed(Speed);
    public string SizeText => $"{FormatBytes(DownloadedBytes)} / {FormatBytes(TotalBytes)}";
    public string RemainingTimeText => RemainingTime.TotalSeconds > 0 ?
        $"{RemainingTime.Hours:00}:{RemainingTime.Minutes:00}:{RemainingTime.Seconds:00}" : "--:--:--";

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static string FormatBytes(long bytes)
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

    private static string FormatSpeed(double bytesPerSecond)
    {
        if (bytesPerSecond == 0) return "0 B/s";

        string[] suffixes = { "B/s", "KB/s", "MB/s", "GB/s" };
        int suffixIndex = 0;
        double speed = bytesPerSecond;

        while (speed >= 1024 && suffixIndex < suffixes.Length - 1)
        {
            speed /= 1024;
            suffixIndex++;
        }

        return $"{speed:F1} {suffixes[suffixIndex]}";
    }
}