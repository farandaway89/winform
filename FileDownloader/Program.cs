using System;
using System.Windows.Forms;

namespace FileDownloader;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        // 전역 예외 처리
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        Application.Run(new MainForm());
    }

    private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        MessageBox.Show(
            $"예상치 못한 오류가 발생했습니다:\n\n{e.Exception.Message}\n\n상세 정보:\n{e.Exception}",
            "오류",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception;
        MessageBox.Show(
            $"치명적인 오류가 발생했습니다:\n\n{exception?.Message}\n\n상세 정보:\n{exception}",
            "치명적 오류",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}