using FileDownloader.Models;
using System.Diagnostics;

namespace FileDownloader.Services;

public class DownloadService
{
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _semaphore;
    private readonly int _maxConcurrentDownloads = 3;

    public event EventHandler<DownloadProgressEventArgs>? ProgressChanged;
    public event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;

    public DownloadService()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromMinutes(30);
        _semaphore = new SemaphoreSlim(_maxConcurrentDownloads, _maxConcurrentDownloads);
    }

    public async Task<bool> StartDownloadAsync(DownloadItem downloadItem, string savePath)
    {
        await _semaphore.WaitAsync();

        try
        {
            downloadItem.Status = "연결중...";
            downloadItem.CancellationTokenSource = new CancellationTokenSource();

            // URL 유효성 검사
            if (!Uri.TryCreate(downloadItem.Url, UriKind.Absolute, out Uri? uri))
            {
                downloadItem.Status = "오류: 잘못된 URL";
                return false;
            }

            // HEAD 요청으로 파일 크기 확인
            using var headResponse = await _httpClient.SendAsync(
                new HttpRequestMessage(HttpMethod.Head, uri),
                downloadItem.CancellationTokenSource.Token);

            if (!headResponse.IsSuccessStatusCode)
            {
                downloadItem.Status = $"오류: {headResponse.StatusCode}";
                return false;
            }

            downloadItem.TotalBytes = headResponse.Content.Headers.ContentLength ?? 0;

            // 파일명 결정
            if (string.IsNullOrEmpty(downloadItem.FileName))
            {
                downloadItem.FileName = GetFileNameFromUrl(downloadItem.Url) ?? $"download_{DateTime.Now:yyyyMMdd_HHmmss}";
            }

            downloadItem.FilePath = Path.Combine(savePath, downloadItem.FileName);

            // 실제 다운로드 시작
            await PerformDownloadAsync(downloadItem);
            return true;
        }
        catch (OperationCanceledException)
        {
            downloadItem.Status = "취소됨";
            return false;
        }
        catch (Exception ex)
        {
            ErrorHandler.LogError(ex, $"Download failed for URL: {downloadItem.Url}");
            var friendlyMessage = ErrorHandler.GetUserFriendlyErrorMessage(ex);
            downloadItem.Status = $"오류: {friendlyMessage}";

            // 재시도 가능한 오류인 경우 상태 표시
            if (ErrorHandler.IsRetryableError(ex))
            {
                downloadItem.Status += " (재시도 가능)";
            }

            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task PerformDownloadAsync(DownloadItem downloadItem)
    {
        downloadItem.Status = "다운로드 중...";
        var stopwatch = Stopwatch.StartNew();
        var lastProgressUpdate = DateTime.Now;
        var lastDownloadedBytes = 0L;

        using var response = await _httpClient.GetAsync(downloadItem.Url,
            HttpCompletionOption.ResponseHeadersRead,
            downloadItem.CancellationTokenSource!.Token);

        response.EnsureSuccessStatusCode();

        using var contentStream = await response.Content.ReadAsStreamAsync();
        using var fileStream = new FileStream(downloadItem.FilePath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

        var buffer = new byte[8192];
        int bytesRead;
        var totalBytesRead = 0L;

        while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, downloadItem.CancellationTokenSource.Token)) > 0)
        {
            await fileStream.WriteAsync(buffer, 0, bytesRead, downloadItem.CancellationTokenSource.Token);
            totalBytesRead += bytesRead;
            downloadItem.DownloadedBytes = totalBytesRead;

            // 속도 계산 (1초마다)
            var now = DateTime.Now;
            var timeDiff = now - lastProgressUpdate;
            if (timeDiff.TotalSeconds >= 1.0)
            {
                var bytesDiff = totalBytesRead - lastDownloadedBytes;
                downloadItem.Speed = bytesDiff / timeDiff.TotalSeconds;

                // 남은 시간 계산
                if (downloadItem.Speed > 0)
                {
                    var remainingBytes = downloadItem.TotalBytes - downloadItem.DownloadedBytes;
                    var remainingSeconds = remainingBytes / downloadItem.Speed;
                    downloadItem.RemainingTime = TimeSpan.FromSeconds(remainingSeconds);
                }

                lastProgressUpdate = now;
                lastDownloadedBytes = totalBytesRead;

                // 진행률 이벤트 발생
                ProgressChanged?.Invoke(this, new DownloadProgressEventArgs(downloadItem));
            }
        }

        stopwatch.Stop();
        downloadItem.Status = "완료";
        downloadItem.Speed = 0;
        downloadItem.RemainingTime = TimeSpan.Zero;

        // 완료 이벤트 발생
        DownloadCompleted?.Invoke(this, new DownloadCompletedEventArgs(downloadItem, true, null));
    }

    public void CancelDownload(DownloadItem downloadItem)
    {
        downloadItem.CancellationTokenSource?.Cancel();
        downloadItem.Status = "취소 중...";
    }

    private static string? GetFileNameFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var fileName = Path.GetFileName(uri.LocalPath);

            if (string.IsNullOrEmpty(fileName) || fileName == "/")
            {
                return null;
            }

            // URL 디코딩
            fileName = Uri.UnescapeDataString(fileName);

            // 파일 확장자가 없으면 추가 시도
            if (!Path.HasExtension(fileName))
            {
                var contentType = GetContentTypeFromUrl(url);
                var extension = GetExtensionFromContentType(contentType);
                if (!string.IsNullOrEmpty(extension))
                {
                    fileName += extension;
                }
            }

            return fileName;
        }
        catch
        {
            return null;
        }
    }

    private static string GetContentTypeFromUrl(string url)
    {
        try
        {
            var extension = Path.GetExtension(new Uri(url).LocalPath).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".pdf" => "application/pdf",
                ".zip" => "application/zip",
                ".txt" => "text/plain",
                ".mp4" => "video/mp4",
                ".mp3" => "audio/mpeg",
                _ => "application/octet-stream"
            };
        }
        catch
        {
            return "application/octet-stream";
        }
    }

    private static string GetExtensionFromContentType(string contentType)
    {
        return contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "application/pdf" => ".pdf",
            "application/zip" => ".zip",
            "text/plain" => ".txt",
            "video/mp4" => ".mp4",
            "audio/mpeg" => ".mp3",
            _ => ""
        };
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
        _semaphore?.Dispose();
    }
}

public class DownloadProgressEventArgs : EventArgs
{
    public DownloadItem DownloadItem { get; }

    public DownloadProgressEventArgs(DownloadItem downloadItem)
    {
        DownloadItem = downloadItem;
    }
}

public class DownloadCompletedEventArgs : EventArgs
{
    public DownloadItem DownloadItem { get; }
    public bool Success { get; }
    public Exception? Error { get; }

    public DownloadCompletedEventArgs(DownloadItem downloadItem, bool success, Exception? error)
    {
        DownloadItem = downloadItem;
        Success = success;
        Error = error;
    }
}