namespace ChatClient;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        txtLog = new TextBox();
        txtMessage = new TextBox();
        btnSend = new Button();
        btnConnect = new Button();
        lblStatus = new Label();
        txtServerIP = new TextBox();
        lblServerIP = new Label();
        txtPort = new TextBox();
        lblPort = new Label();
        SuspendLayout();
        //
        // txtLog
        //
        txtLog.Location = new Point(12, 70);
        txtLog.Multiline = true;
        txtLog.Name = "txtLog";
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.Size = new Size(776, 300);
        txtLog.TabIndex = 0;
        //
        // txtMessage
        //
        txtMessage.Location = new Point(12, 376);
        txtMessage.Name = "txtMessage";
        txtMessage.Size = new Size(675, 23);
        txtMessage.TabIndex = 1;
        //
        // btnSend
        //
        btnSend.Location = new Point(693, 376);
        btnSend.Name = "btnSend";
        btnSend.Size = new Size(95, 23);
        btnSend.TabIndex = 2;
        btnSend.Text = "전송";
        btnSend.UseVisualStyleBackColor = true;
        btnSend.Click += btnSend_Click;
        //
        // btnConnect
        //
        btnConnect.Location = new Point(693, 12);
        btnConnect.Name = "btnConnect";
        btnConnect.Size = new Size(95, 23);
        btnConnect.TabIndex = 3;
        btnConnect.Text = "연결";
        btnConnect.UseVisualStyleBackColor = true;
        btnConnect.Click += btnConnect_Click;
        //
        // lblStatus
        //
        lblStatus.AutoSize = true;
        lblStatus.Location = new Point(12, 45);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(78, 15);
        lblStatus.TabIndex = 4;
        lblStatus.Text = "상태: 연결 안됨";
        //
        // txtServerIP
        //
        txtServerIP.Location = new Point(95, 12);
        txtServerIP.Name = "txtServerIP";
        txtServerIP.Size = new Size(120, 23);
        txtServerIP.TabIndex = 5;
        txtServerIP.Text = "127.0.0.1";
        //
        // lblServerIP
        //
        lblServerIP.AutoSize = true;
        lblServerIP.Location = new Point(12, 15);
        lblServerIP.Name = "lblServerIP";
        lblServerIP.Size = new Size(59, 15);
        lblServerIP.TabIndex = 6;
        lblServerIP.Text = "서버 IP:";
        //
        // txtPort
        //
        txtPort.Location = new Point(257, 12);
        txtPort.Name = "txtPort";
        txtPort.Size = new Size(80, 23);
        txtPort.TabIndex = 7;
        txtPort.Text = "9000";
        //
        // lblPort
        //
        lblPort.AutoSize = true;
        lblPort.Location = new Point(221, 15);
        lblPort.Name = "lblPort";
        lblPort.Size = new Size(35, 15);
        lblPort.TabIndex = 8;
        lblPort.Text = "Port:";
        //
        // Form1
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(800, 411);
        Controls.Add(lblPort);
        Controls.Add(txtPort);
        Controls.Add(lblServerIP);
        Controls.Add(txtServerIP);
        Controls.Add(lblStatus);
        Controls.Add(btnConnect);
        Controls.Add(btnSend);
        Controls.Add(txtMessage);
        Controls.Add(txtLog);
        Name = "Form1";
        Text = "채팅 클라이언트";
        FormClosing += Form1_FormClosing;
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TextBox txtLog;
    private TextBox txtMessage;
    private Button btnSend;
    private Button btnConnect;
    private Label lblStatus;
    private TextBox txtServerIP;
    private Label lblServerIP;
    private TextBox txtPort;
    private Label lblPort;
}
