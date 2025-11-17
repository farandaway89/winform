using System.Net;
using System.Net.NetworkInformation;

namespace FileDownloader.Services;

public static class ValidationService
{
    private static readonly HashSet<string> SupportedSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "http", "https", "ftp", "ftps"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        // 이미지
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".svg",
        // 문서
        ".pdf", ".doc", ".docx", ".txt", ".rtf", ".xls", ".xlsx", ".ppt", ".pptx",
        // 압축
        ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2",
        // 미디어
        ".mp3", ".mp4", ".avi", ".mkv", ".mov", ".wav", ".flac",
        // 소프트웨어
        ".exe", ".msi", ".dmg", ".deb", ".rpm", ".pkg",
        // 개발
        ".json", ".xml", ".csv", ".sql", ".js", ".css", ".html",
        // 기타
        ".iso", ".img", ".bin", ".dat"
    };

    public static ValidationResult ValidateUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return ValidationResult.Failure("URL을 입력해주세요.");
        }

        // URL 형식 검증
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            return ValidationResult.Failure("올바른 URL 형식이 아닙니다.");
        }

        // 지원되는 스키마 검증
        if (!SupportedSchemes.Contains(uri.Scheme))
        {
            return ValidationResult.Failure($"지원되지 않는 프로토콜입니다. 지원 프로토콜: {string.Join(", ", SupportedSchemes)}");
        }

        // 호스트 검증
        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            return ValidationResult.Failure("올바른 호스트 이름이 아닙니다.");
        }

        // 로컬 호스트 경고
        if (IsLocalhost(uri.Host))
        {
            return ValidationResult.Success("로컬 호스트에서 다운로드합니다.", true);
        }

        // 파일 확장자 검증 (경로가 있는 경우에만)
        if (!string.IsNullOrEmpty(uri.LocalPath) && uri.LocalPath != "/")
        {
            var extension = Path.GetExtension(uri.LocalPath);
            if (!string.IsNullOrEmpty(extension) && !AllowedExtensions.Contains(extension))
            {
                return ValidationResult.Success($"'{extension}' 확장자는 일반적이지 않습니다. 계속하시겠습니까?", true);
            }
        }

        return ValidationResult.Success();
    }

    public static ValidationResult ValidateSavePath(string savePath)
    {
        if (string.IsNullOrWhiteSpace(savePath))
        {
            return ValidationResult.Failure("저장 경로를 입력해주세요.");
        }

        try
        {
            var fullPath = Path.GetFullPath(savePath);

            // 경로 존재 여부 확인
            if (!Directory.Exists(fullPath))
            {
                return ValidationResult.Failure("저장 경로가 존재하지 않습니다.");
            }

            // 쓰기 권한 확인
            var testFile = Path.Combine(fullPath, $"test_{Guid.NewGuid()}.tmp");
            try
            {
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);
            }
            catch (UnauthorizedAccessException)
            {
                return ValidationResult.Failure("저장 경로에 쓰기 권한이 없습니다.");
            }
            catch (IOException)
            {
                return ValidationResult.Failure("저장 경로에 파일을 생성할 수 없습니다.");
            }

            // 디스크 공간 확인 (최소 100MB)
            var drive = new DriveInfo(Path.GetPathRoot(fullPath)!);
            if (drive.AvailableFreeSpace < 100 * 1024 * 1024) // 100MB
            {
                return ValidationResult.Success("디스크 여유 공간이 부족할 수 있습니다.", true);
            }

            return ValidationResult.Success();
        }
        catch (Exception ex)
        {
            return ValidationResult.Failure($"저장 경로 검증 오류: {ex.Message}");
        }
    }

    public static ValidationResult ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return ValidationResult.Failure("파일 이름을 입력해주세요.");
        }

        // Windows에서 금지된 문자 확인
        var invalidChars = Path.GetInvalidFileNameChars();
        if (fileName.Any(c => invalidChars.Contains(c)))
        {
            return ValidationResult.Failure($"파일 이름에 사용할 수 없는 문자가 포함되어 있습니다: {string.Join(", ", invalidChars)}");
        }

        // 예약된 파일 이름 확인
        var reservedNames = new[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
        var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        if (reservedNames.Contains(nameWithoutExtension.ToUpperInvariant()))
        {
            return ValidationResult.Failure($"'{nameWithoutExtension}'은 Windows에서 예약된 파일 이름입니다.");
        }

        // 파일 이름 길이 확인
        if (fileName.Length > 255)
        {
            return ValidationResult.Failure("파일 이름이 너무 깁니다. (최대 255자)");
        }

        // 파일 이름이 점으로 끝나는지 확인
        if (fileName.EndsWith("."))
        {
            return ValidationResult.Failure("파일 이름이 점(.)으로 끝날 수 없습니다.");
        }

        return ValidationResult.Success();
    }

    public static async Task<ValidationResult> ValidateNetworkConnectivity()
    {
        try
        {
            // 인터넷 연결 상태 확인
            if (!NetworkInterface.GetIsNetworkAvailable())
            {
                return ValidationResult.Failure("네트워크 연결을 확인해주세요.");
            }

            // DNS 해결 테스트
            using var ping = new Ping();
            var reply = await ping.SendPingAsync("8.8.8.8", 5000); // Google DNS
            if (reply.Status != IPStatus.Success)
            {
                return ValidationResult.Success("인터넷 연결이 불안정할 수 있습니다.", true);
            }

            return ValidationResult.Success();
        }
        catch (Exception ex)
        {
            return ValidationResult.Failure($"네트워크 연결 확인 실패: {ex.Message}");
        }
    }

    public static ValidationResult ValidateFileSize(long fileSize)
    {
        const long MaxFileSize = 10L * 1024 * 1024 * 1024; // 10GB
        const long LargeFileSize = 1L * 1024 * 1024 * 1024; // 1GB

        if (fileSize < 0)
        {
            return ValidationResult.Failure("파일 크기를 확인할 수 없습니다.");
        }

        if (fileSize == 0)
        {
            return ValidationResult.Success("파일 크기가 0입니다. 빈 파일일 수 있습니다.", true);
        }

        if (fileSize > MaxFileSize)
        {
            return ValidationResult.Failure($"파일이 너무 큽니다. (최대 {FormatBytes(MaxFileSize)})");
        }

        if (fileSize > LargeFileSize)
        {
            return ValidationResult.Success($"큰 파일입니다. ({FormatBytes(fileSize)}) 다운로드에 시간이 오래 걸릴 수 있습니다.", true);
        }

        return ValidationResult.Success();
    }

    private static bool IsLocalhost(string host)
    {
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
               host.Equals("127.0.0.1") ||
               host.Equals("::1") ||
               host.StartsWith("192.168.") ||
               host.StartsWith("10.") ||
               (host.StartsWith("172.") && IsPrivateIpRange(host));
    }

    private static bool IsPrivateIpRange(string host)
    {
        if (IPAddress.TryParse(host, out IPAddress? ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var bytes = ip.GetAddressBytes();
            return bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31;
        }
        return false;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes == 0) return "0 B";

        string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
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

public class ValidationResult
{
    public bool IsValid { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public bool IsWarning { get; private set; }

    private ValidationResult(bool isValid, string message = "", bool isWarning = false)
    {
        IsValid = isValid;
        Message = message;
        IsWarning = isWarning;
    }

    public static ValidationResult Success(string message = "", bool isWarning = false)
    {
        return new ValidationResult(true, message, isWarning);
    }

    public static ValidationResult Failure(string message)
    {
        return new ValidationResult(false, message);
    }
}