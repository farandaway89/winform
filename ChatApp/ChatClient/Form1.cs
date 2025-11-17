using System.Net.Sockets;
using System.Text;

namespace ChatClient;

public partial class Form1 : Form
{
    private TcpClient? client;
    private NetworkStream? stream;
    private Thread? receiveThread;
    private bool isConnected = false;

    public Form1()
    {
        InitializeComponent();
        CheckForIllegalCrossThreadCalls = false; // UI 스레드 간 호출 허용
    }

    private void btnConnect_Click(object sender, EventArgs e)
    {
        if (!isConnected)
        {
            ConnectToServer();
        }
        else
        {
            Disconnect();
        }
    }

    private void ConnectToServer()
    {
        try
        {
            string serverIP = txtServerIP.Text.Trim();
            int port = int.Parse(txtPort.Text);

            client = new TcpClient();
            client.Connect(serverIP, port);
            stream = client.GetStream();
            isConnected = true;

            btnConnect.Text = "연결 해제";
            lblStatus.Text = $"상태: 서버에 연결됨 ({serverIP}:{port})";
            LogMessage($"서버에 연결되었습니다. ({serverIP}:{port})");

            // 메시지 수신 스레드 시작
            receiveThread = new Thread(ReceiveMessages);
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"서버 연결 오류: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Disconnect();
        }
    }

    private void ReceiveMessages()
    {
        try
        {
            byte[] buffer = new byte[1024];

            while (isConnected && client != null && stream != null)
            {
                int bytesRead = stream.Read(buffer, 0, buffer.Length);

                if (bytesRead > 0)
                {
                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    LogMessage($"서버: {message}");
                }
                else
                {
                    break; // 연결 종료
                }
            }
        }
        catch (Exception ex)
        {
            if (isConnected)
            {
                LogMessage($"메시지 수신 오류: {ex.Message}");
            }
        }
        finally
        {
            if (isConnected)
            {
                LogMessage("서버와의 연결이 끊어졌습니다.");
                lblStatus.Text = "상태: 연결 끊김";
                btnConnect.Text = "연결";
                isConnected = false;
            }
        }
    }

    private void btnSend_Click(object sender, EventArgs e)
    {
        SendMessage();
    }

    private void SendMessage()
    {
        if (!isConnected || stream == null || client?.Connected != true)
        {
            MessageBox.Show("서버에 연결되지 않았습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            LogMessage($"나: {message}");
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

    private void Disconnect()
    {
        isConnected = false;

        try
        {
            stream?.Close();
            client?.Close();

            btnConnect.Text = "연결";
            lblStatus.Text = "상태: 연결 해제됨";
            LogMessage("서버와의 연결을 해제했습니다.");
        }
        catch (Exception ex)
        {
            LogMessage($"연결 해제 오류: {ex.Message}");
        }
    }

    private void Form1_FormClosing(object sender, FormClosingEventArgs e)
    {
        Disconnect();
    }
}
