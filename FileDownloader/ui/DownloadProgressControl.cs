using FileDownloader.Models;

namespace FileDownloader.UI;

public partial class DownloadProgressControl : UserControl
{
    private DownloadItem? _downloadItem;
    private readonly System.Windows.Forms.Timer _updateTimer;

    public DownloadItem? DownloadItem
    {
        get => _downloadItem;
        set
        {
            if (_downloadItem != null)
            {
                _downloadItem.PropertyChanged -= OnDownloadItemPropertyChanged;
            }

            _downloadItem = value;

            if (_downloadItem != null)
            {
                _downloadItem.PropertyChanged += OnDownloadItemPropertyChanged;
                UpdateUI();
            }
        }
    }

    public event EventHandler<DownloadItem>? CancelRequested;
    public event EventHandler<DownloadItem>? PauseRequested;
    public event EventHandler<DownloadItem>? ResumeRequested;

    public DownloadProgressControl()
    {
        InitializeComponent();
        _updateTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _updateTimer.Tick += (s, e) => UpdateUI();
        _updateTimer.Start();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // Main panel
        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(5),
            Height = 120
        };

        // URL Label
        var urlLabel = new Label
        {
            Name = "urlLabel",
            Text = "대기중...",
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 9F, FontStyle.Regular),
            Height = 25,
            ForeColor = Color.DarkBlue,
            AutoEllipsis = true
        };

        // Progress Bar
        var progressBar = new ProgressBar
        {
            Name = "progressBar",
            Dock = DockStyle.Top,
            Height = 25,
            Margin = new Padding(0, 3, 0, 3)
        };

        // Info Panel
        var infoPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 30
        };

        // Status Label
        var statusLabel = new Label
        {
            Name = "statusLabel",
            Text = "대기중",
            Dock = DockStyle.Left,
            Width = 100,
            Font = new Font("Segoe UI", 9F),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false
        };

        // Size Label
        var sizeLabel = new Label
        {
            Name = "sizeLabel",
            Text = "0 B / 0 B",
            Dock = DockStyle.Left,
            Width = 150,
            Font = new Font("Segoe UI", 9F),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false
        };

        // Speed Label
        var speedLabel = new Label
        {
            Name = "speedLabel",
            Text = "0 B/s",
            Dock = DockStyle.Left,
            Width = 100,
            Font = new Font("Segoe UI", 9F),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false
        };

        // Time Label
        var timeLabel = new Label
        {
            Name = "timeLabel",
            Text = "--:--:--",
            Dock = DockStyle.Left,
            Width = 80,
            Font = new Font("Segoe UI", 9F),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false
        };

        // Button Panel
        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 160, // 버튼들을 위한 공간을 조금 늘립니다.
            FlowDirection = FlowDirection.RightToLeft, // 버튼을 오른쪽부터 채웁니다.
            WrapContents = false,
            Padding = new Padding(0, 1, 0, 0) // 버튼 세로 위치를 미세 조정합니다.
        };

        // Cancel Button
        var cancelButton = new Button
        {
            Name = "cancelButton",
            Text = "취소",
            Font = new Font("Segoe UI", 8F),
            UseVisualStyleBackColor = true,
            AutoSize = true, // 텍스트 길이에 맞게 자동 크기 조절
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(3, 0, 3, 0), // 버튼 사이 간격
            Height = 25 // 버튼 높이를 통일합니다.
        };
        cancelButton.Click += (s, e) => CancelRequested?.Invoke(this, DownloadItem!);

        // Pause/Resume Button
        var pauseButton = new Button
        {
            Name = "pauseButton",
            Text = "일시정지",
            Font = new Font("Segoe UI", 8F),
            UseVisualStyleBackColor = true,
            AutoSize = true, // 텍스트 길이에 맞게 자동 크기 조절
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(3, 0, 3, 0), // 버튼 사이 간격
            Height = 25 // 버튼 높이를 통일합니다.
        };
        pauseButton.Click += OnPauseButtonClick;

        // Add controls (오른쪽 정렬을 위해 역순으로 추가)
        buttonPanel.Controls.AddRange(new Control[] { cancelButton, pauseButton });
        infoPanel.Controls.AddRange(new Control[] { statusLabel, sizeLabel, speedLabel, timeLabel, buttonPanel });
        mainPanel.Controls.AddRange(new Control[] { infoPanel, progressBar, urlLabel });
        Controls.Add(mainPanel);

        // Set properties
        Name = "DownloadProgressControl";
        Size = new Size(700, 120);
        BorderStyle = BorderStyle.FixedSingle;
        BackColor = Color.White;

        ResumeLayout(false);
    }

    private void OnPauseButtonClick(object? sender, EventArgs e)
    {
        if (_downloadItem == null) return;

        var button = sender as Button;
        if (button?.Text == "일시정지")
        {
            PauseRequested?.Invoke(this, _downloadItem!);
            button.Text = "재시작";
        }
        else
        {
            ResumeRequested?.Invoke(this, _downloadItem!);
            button.Text = "일시정지";
        }
    }

    private void OnDownloadItemPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            Invoke(() => UpdateUI());
        }
        else
        {
            UpdateUI();
        }
    }

    private void UpdateUI()
    {
        if (_downloadItem == null) return;

        var urlLabel = Controls.Find("urlLabel", true).FirstOrDefault() as Label;
        var progressBar = Controls.Find("progressBar", true).FirstOrDefault() as ProgressBar;
        var statusLabel = Controls.Find("statusLabel", true).FirstOrDefault() as Label;
        var sizeLabel = Controls.Find("sizeLabel", true).FirstOrDefault() as Label;
        var speedLabel = Controls.Find("speedLabel", true).FirstOrDefault() as Label;
        var timeLabel = Controls.Find("timeLabel", true).FirstOrDefault() as Label;

        if (urlLabel != null)
        {
            var displayUrl = _downloadItem.Url.Length > 90 ? _downloadItem.Url[..87] + "..." : _downloadItem.Url;
            urlLabel.Text = displayUrl;
        }

        if (progressBar != null)
        {
            progressBar.Value = Math.Max(0, Math.Min(100, (int)_downloadItem.Progress));
        }

        if (statusLabel != null)
        {
            statusLabel.Text = _downloadItem.Status;
            statusLabel.ForeColor = GetStatusColor(_downloadItem.Status);
        }

        if (sizeLabel != null)
            sizeLabel.Text = _downloadItem.SizeText;

        if (speedLabel != null)
            speedLabel.Text = _downloadItem.SpeedText;

        if (timeLabel != null)
            timeLabel.Text = _downloadItem.RemainingTimeText;
    }

    private static Color GetStatusColor(string status)
    {
        return status switch
        {
            "완료" => Color.Green,
            "취소됨" or "취소 중..." => Color.Orange,
            var s when s.StartsWith("오류") => Color.Red,
            "다운로드 중..." => Color.Blue,
            _ => Color.Black
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _updateTimer?.Dispose();
            if (_downloadItem != null)
            {
                _downloadItem.PropertyChanged -= OnDownloadItemPropertyChanged;
            }
        }
        base.Dispose(disposing);
    }
}