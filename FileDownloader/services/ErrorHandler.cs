using System.Net;

namespace FileDownloader.Services;

public static class ErrorHandler
{
    public static string GetUserFriendlyErrorMessage(Exception exception)
    {
        return exception switch
        {
            HttpRequestException httpEx => HandleHttpException(httpEx),
            TaskCanceledException => "다운로드가 취소되었거나 시간이 초과되었습니다.",
            UnauthorizedAccessException => "파일 저장 권한이 없습니다. 다른 폴더를 선택하거나 관리자 권한으로 실행해주세요.",
            DirectoryNotFoundException => "저장 폴더가 존재하지 않습니다.",
            DriveNotFoundException => "저장 드라이브를 찾을 수 없습니다.",
            PathTooLongException => "파일 경로가 너무 깁니다.",
            IOException ioEx => HandleIOException(ioEx),
            NotSupportedException => "지원되지 않는 작업입니다.",
            ArgumentException => "잘못된 URL 형식입니다.",
            UriFormatException => "URL 형식이 올바르지 않습니다.",
            WebException webEx => HandleWebException(webEx),
            _ => $"알 수 없는 오류: {exception.Message}"
        };
    }

    private static string HandleHttpException(HttpRequestException httpEx)
    {
        var message = httpEx.Message.ToLower();

        return message switch
        {
            _ when message.Contains("404") => "파일을 찾을 수 없습니다. (404 Not Found)",
            _ when message.Contains("403") => "접근이 거부되었습니다. (403 Forbidden)",
            _ when message.Contains("401") => "인증이 필요합니다. (401 Unauthorized)",
            _ when message.Contains("500") => "서버 내부 오류입니다. (500 Internal Server Error)",
            _ when message.Contains("502") => "게이트웨이 오류입니다. (502 Bad Gateway)",
            _ when message.Contains("503") => "서비스를 사용할 수 없습니다. (503 Service Unavailable)",
            _ when message.Contains("timeout") => "서버 응답 시간이 초과되었습니다.",
            _ when message.Contains("ssl") || message.Contains("certificate") => "SSL 인증서 오류입니다.",
            _ when message.Contains("dns") || message.Contains("host") => "서버를 찾을 수 없습니다. 인터넷 연결을 확인해주세요.",
            _ => $"네트워크 오류: {httpEx.Message}"
        };
    }

    private static string HandleIOException(IOException ioEx)
    {
        var message = ioEx.Message.ToLower();

        return message switch
        {
            _ when message.Contains("disk") || message.Contains("space") => "디스크 공간이 부족합니다.",
            _ when message.Contains("access") || message.Contains("denied") => "파일에 액세스할 수 없습니다. 파일이 사용 중이거나 권한이 없습니다.",
            _ when message.Contains("read") => "파일을 읽을 수 없습니다.",
            _ when message.Contains("write") => "파일을 쓸 수 없습니다.",
            _ when message.Contains("network") => "네트워크 연결이 끊어졌습니다.",
            _ => $"파일 입출력 오류: {ioEx.Message}"
        };
    }

    private static string HandleWebException(WebException webEx)
    {
        return webEx.Status switch
        {
            WebExceptionStatus.NameResolutionFailure => "서버 이름을 찾을 수 없습니다. 인터넷 연결을 확인해주세요.",
            WebExceptionStatus.ConnectFailure => "서버에 연결할 수 없습니다.",
            WebExceptionStatus.Timeout => "연결 시간이 초과되었습니다.",
            WebExceptionStatus.ProtocolError => GetProtocolErrorMessage(webEx),
            WebExceptionStatus.TrustFailure => "SSL 인증서를 신뢰할 수 없습니다.",
            WebExceptionStatus.SecureChannelFailure => "보안 연결을 설정할 수 없습니다.",
            WebExceptionStatus.ProxyNameResolutionFailure => "프록시 서버를 찾을 수 없습니다.",
            WebExceptionStatus.RequestCanceled => "요청이 취소되었습니다.",
            _ => $"웹 요청 오류: {webEx.Message}"
        };
    }

    private static string GetProtocolErrorMessage(WebException webEx)
    {
        if (webEx.Response is HttpWebResponse response)
        {
            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => "파일을 찾을 수 없습니다. (404)",
                HttpStatusCode.Forbidden => "접근이 거부되었습니다. (403)",
                HttpStatusCode.Unauthorized => "인증이 필요합니다. (401)",
                HttpStatusCode.InternalServerError => "서버 내부 오류입니다. (500)",
                HttpStatusCode.BadGateway => "게이트웨이 오류입니다. (502)",
                HttpStatusCode.ServiceUnavailable => "서비스를 사용할 수 없습니다. (503)",
                HttpStatusCode.RequestTimeout => "요청 시간이 초과되었습니다. (408)",
                _ => $"HTTP 오류: {(int)response.StatusCode} {response.StatusDescription}"
            };
        }

        return "프로토콜 오류가 발생했습니다.";
    }

    public static bool IsRetryableError(Exception exception)
    {
        return exception switch
        {
            HttpRequestException httpEx => IsRetryableHttpError(httpEx),
            TaskCanceledException => false, // 사용자가 취소한 경우는 재시도하지 않음
            IOException => true, // 대부분의 IO 오류는 재시도 가능
            WebException webEx => IsRetryableWebError(webEx),
            _ => false
        };
    }

    private static bool IsRetryableHttpError(HttpRequestException httpEx)
    {
        var message = httpEx.Message.ToLower();

        // 재시도 가능한 오류들
        return message.Contains("timeout") ||
               message.Contains("502") ||
               message.Contains("503") ||
               message.Contains("504") ||
               message.Contains("connection");
    }

    private static bool IsRetryableWebError(WebException webEx)
    {
        return webEx.Status switch
        {
            WebExceptionStatus.ConnectFailure => true,
            WebExceptionStatus.Timeout => true,
            WebExceptionStatus.NameResolutionFailure => false, // DNS 문제는 즉시 재시도해도 의미 없음
            WebExceptionStatus.ProtocolError when webEx.Response is HttpWebResponse response =>
                response.StatusCode == HttpStatusCode.BadGateway ||
                response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                response.StatusCode == HttpStatusCode.GatewayTimeout,
            _ => false
        };
    }

    public static async Task<T> RetryAsync<T>(Func<Task<T>> operation, int maxRetries = 3, TimeSpan? delay = null)
    {
        delay ??= TimeSpan.FromSeconds(1);
        var currentDelay = delay.Value;

        for (int i = 0; i <= maxRetries; i++)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex) when (i < maxRetries && IsRetryableError(ex))
            {
                await Task.Delay(currentDelay);
                currentDelay = TimeSpan.FromMilliseconds(currentDelay.TotalMilliseconds * 2); // 지수 백오프
            }
        }

        // 모든 재시도가 실패한 경우, 마지막으로 한 번 더 시도하고 예외를 던짐
        return await operation();
    }

    public static void LogError(Exception exception, string context = "")
    {
        var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR";
        if (!string.IsNullOrEmpty(context))
            logMessage += $" ({context})";
        logMessage += $": {exception.Message}\n{exception.StackTrace}\n";

        try
        {
            var logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FileDownloader",
                "logs"
            );

            Directory.CreateDirectory(logPath);

            var logFile = Path.Combine(logPath, $"error_{DateTime.Now:yyyyMMdd}.log");
            File.AppendAllText(logFile, logMessage);
        }
        catch
        {
            // 로그 저장에 실패해도 애플리케이션 중단하지 않음
        }
    }
}