using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChatServer;

public partial class Form1 : Form
{
    private TcpListener? server;
    private TcpClient? client;
    private NetworkStream? stream;
    private Thread? receiveThread;
    private bool isRunning = false;

    public Form1()
    {
        InitializeComponent();
        CheckForIllegalCrossThreadCalls = false; // UI 스레드 간 호출 허용
    }

    private void btnStart_Click(object sender, EventArgs e)
    {
        if (!isRunning)
        {
            StartServer();
        }
        else
        {
            StopServer();
        }
    }

    private void StartServer()
    {
        try
        {
            int port = int.Parse(txtPort.Text);
            server = new TcpListener(IPAddress.Any, port);
            server.Start();
            isRunning = true;

            btnStart.Text = "서버 중지";
            lblStatus.Text = $"상태: 서버 시작됨 (포트: {port})";
            LogMessage($"서버가 포트 {port}에서 시작되었습니다.");

            // 클라이언트 연결 대기 스레드
            Thread acceptThread = new Thread(AcceptClient);
            acceptThread.IsBackground = true;
            acceptThread.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"서버 시작 오류: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AcceptClient()
    {
        try
        {
            LogMessage("클라이언트 연결 대기 중...");
            client = server?.AcceptTcpClient();

            if (client != null)
            {
                stream = client.GetStream();
                lblStatus.Text = "상태: 클라이언트 연결됨";
                LogMessage("클라이언트가 연결되었습니다.");

                // 메시지 수신 스레드 시작
                receiveThread = new Thread(ReceiveMessages);
                receiveThread.IsBackground = true;
                receiveThread.Start();
            }
        }
        catch (Exception ex)
        {
            if (isRunning)
            {
                LogMessage($"클라이언트 연결 오류: {ex.Message}");
            }
        }
    }

    private void ReceiveMessages()
    {
        try
        {
            byte[] buffer = new byte[1024];

            while (isRunning && client != null && stream != null)
            {
                int bytesRead = stream.Read(buffer, 0, buffer.Length);

                if (bytesRead > 0)
                {
                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    LogMessage($"클라이언트: {message}");
                }
                else
                {
                    break; // 연결 종료
                }
            }
        }
        catch (Exception ex)
        {
            if (isRunning)
            {
                LogMessage($"메시지 수신 오류: {ex.Message}");
            }
        }
        finally
        {
            if (isRunning)
            {
                LogMessage("클라이언트 연결이 끊어졌습니다.");
                lblStatus.Text = "상태: 클라이언트 연결 끊김";
            }
        }
    }

    private void btnSend_Click(object sender, EventArgs e)
    {
        SendMessage();
    }

    private void SendMessage()
    {
        if (stream == null || !client?.Connected == true)
        {
            MessageBox.Show("클라이언트가 연결되지 않았습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string message = txtMessage.Text.Trim();

        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        try
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            stream.Write(data, 0, data.Length);
            LogMessage($"서버: {message}");
            txtMessage.Clear();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"메시지 전송 오류: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LogMessage(string message)
    {
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}" + Environment.NewLine);
    }

    private void StopServer()
    {
        isRunning = false;

        try
        {
            stream?.Close();
            client?.Close();
            server?.Stop();

            btnStart.Text = "서버 시작";
            lblStatus.Text = "상태: 서버 중지됨";
            LogMessage("서버가 중지되었습니다.");
        }
        catch (Exception ex)
        {
            LogMessage($"서버 중지 오류: {ex.Message}");
        }
    }

    private void Form1_FormClosing(object sender, FormClosingEventArgs e)
    {
        StopServer();
    }
}
