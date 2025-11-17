using System.Runtime.InteropServices;

namespace FileDownloader.Services;

public class ClipboardMonitor : Form
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private bool _monitoring = false;

    public event EventHandler<string>? UrlDetected;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

    public ClipboardMonitor()
    {
        // 숨겨진 폼으로 생성
        WindowState = FormWindowState.Minimized;
        ShowInTaskbar = false;
        Visible = false;
        CreateHandle();
    }

    public void StartMonitoring()
    {
        if (!_monitoring && IsHandleCreated)
        {
            _monitoring = AddClipboardFormatListener(Handle);
        }
    }

    public void StopMonitoring()
    {
        if (_monitoring && IsHandleCreated)
        {
            RemoveClipboardFormatListener(Handle);
            _monitoring = false;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_CLIPBOARDUPDATE && _monitoring)
        {
            try
            {
                CheckClipboardForUrl();
            }
            catch (Exception ex)
            {
                ErrorHandler.LogError(ex, "Clipboard monitoring");
            }
        }

        base.WndProc(ref m);
    }

    private void CheckClipboardForUrl()
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                var clipboardText = Clipboard.GetText().Trim();
                if (IsValidDownloadUrl(clipboardText))
                {
                    UrlDetected?.Invoke(this, clipboardText);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorHandler.LogError(ex, "Reading clipboard");
        }
    }

    private static bool IsValidDownloadUrl(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 2048)
            return false;

        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? uri))
            return false;

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return false;

        // 일반적인 다운로드 가능한 파일 확장자 체크
        var path = uri.LocalPath.ToLowerInvariant();
        var downloadableExtensions = new[]
        {
            ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2",
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".svg",
            ".mp3", ".wav", ".flac", ".aac", ".mp4", ".avi", ".mkv", ".mov",
            ".exe", ".msi", ".deb", ".dmg", ".pkg",
            ".json", ".xml", ".csv", ".txt", ".log"
        };

        // 파일 확장자가 있는 경우 체크
        if (Path.HasExtension(path))
        {
            var extension = Path.GetExtension(path);
            return downloadableExtensions.Contains(extension);
        }

        // 특정 도메인은 허용 (예: GitHub releases, direct downloads)
        var allowedDomains = new[]
        {
            "github.com", "gitlab.com", "bitbucket.org",
            "sourceforge.net", "archive.org",
            "dropbox.com", "drive.google.com", "onedrive.com",
            "mega.nz", "mediafire.com"
        };

        if (allowedDomains.Any(domain => uri.Host.EndsWith(domain, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        // API 엔드포인트나 직접 다운로드 링크 패턴 체크
        var downloadPatterns = new[]
        {
            "/download", "/api/", "/files/", "/attachments/",
            "?download", "&download", "dl=1"
        };

        return downloadPatterns.Any(pattern =>
            uri.PathAndQuery.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopMonitoring();
        }
        base.Dispose(disposing);
    }

    protected override void SetVisibleCore(bool value)
    {
        // 폼을 화면에 표시하지 않음
        base.SetVisibleCore(false);
    }
}