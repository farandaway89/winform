using FileDownloader.Models;
using FileDownloader.Services;
using FileDownloader.UI;

namespace FileDownloader;

public partial class MainForm : Form
{
    private readonly DownloadService _downloadService;
    private readonly UserDataService _userDataService;
    private readonly ClipboardMonitor _clipboardMonitor;
    private readonly List<DownloadItem> _downloadItems;
    private readonly List<DownloadProgressControl> _progressControls;
    private string _currentSavePath;
    private readonly HashSet<string> _recentClipboardUrls;

    public MainForm()
    {
        InitializeComponent();
        _downloadService = new DownloadService();
        _userDataService = new UserDataService();
        _clipboardMonitor = new ClipboardMonitor();
        _downloadItems = new List<DownloadItem>();
        _progressControls = new List<DownloadProgressControl>();
        _currentSavePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        _recentClipboardUrls = new HashSet<string>();

        _downloadService.ProgressChanged += OnDownloadProgressChanged;
        _downloadService.DownloadCompleted += OnDownloadCompleted;
        _userDataService.FavoritesChanged += OnFavoritesChanged;
        _userDataService.HistoryChanged += OnHistoryChanged;
        _clipboardMonitor.UrlDetected += OnClipboardUrlDetected;

        UpdateStatus();
        StartClipboardMonitoring();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "File Downloader - WinForm 다운로드 매니저";
        Size = new Size(950, 700);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 500);

        // Main Panel
        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };

        // Top Panel for URL input
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 120,
            BackColor = Color.FromArgb(240, 248, 255)
        };

        // URL Input Label
        var urlLabel = new Label
        {
            Text = "다운로드 URL:",
            Location = new Point(10, 50),
            Size = new Size(120, 22),
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        // URL TextBox
        var urlTextBox = new TextBox
        {
            Name = "urlTextBox",
            Location = new Point(10, 75),
            Size = new Size(580, 26),
            Font = new Font("Segoe UI", 10F),
            PlaceholderText = "https://example.com/file.zip (또는 URL을 드래그하세요)",
            AllowDrop = true
        };

        // 드래그 앤 드롭 이벤트 설정
        urlTextBox.DragEnter += OnUrlTextBoxDragEnter;
        urlTextBox.DragDrop += OnUrlTextBoxDragDrop;

        // Add Button
        var addButton = new Button
        {
            Text = "추가",
            Location = new Point(600, 74),
            Size = new Size(70, 28),
            Font = new Font("Segoe UI", 9F),
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            AutoSize = false
        };
        addButton.Click += OnAddButtonClick;

        // Start All Button
        var startAllButton = new Button
        {
            Text = "모든 다운로드 시작",
            Location = new Point(680, 74),
            Size = new Size(160, 28),
            Font = new Font("Segoe UI", 8F),
            BackColor = Color.FromArgb(16, 124, 16),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            AutoSize = false
        };
        startAllButton.Click += OnStartAllButtonClick;

        // Path Panel
        var pathPanel = new Panel
        {
            Location = new Point(10, 10),
            Size = new Size(950, 30)
        };

        var pathLabel = new Label
        {
            Text = "저장 경로:",
            Location = new Point(0, 6),
            Size = new Size(80, 20),
            Font = new Font("Segoe UI", 9F),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var pathTextBox = new TextBox
        {
            Name = "pathTextBox",
            Text = _currentSavePath,
            Location = new Point(85, 4),
            Size = new Size(500, 23),
            Font = new Font("Segoe UI", 9F),
            ReadOnly = true
        };

        var browseButton = new Button
        {
            Text = "저장 폴더 변경",
            Location = new Point(590, 3),
            Size = new Size(120, 25),
            Font = new Font("Segoe UI", 8F),
            UseVisualStyleBackColor = true,
            AutoSize = false
        };
        browseButton.Click += OnBrowseButtonClick;

        var openFolderButton = new Button
        {
            Text = "저장 폴더 보기",
            Location = new Point(715, 3),
            Size = new Size(120, 25),
            Font = new Font("Segoe UI", 8F),
            UseVisualStyleBackColor = true,
            AutoSize = false
        };
        openFolderButton.Click += OnOpenFolderButtonClick;

        pathPanel.Controls.AddRange(new Control[] { pathLabel, pathTextBox, browseButton, openFolderButton });
        topPanel.Controls.AddRange(new Control[] { pathPanel, urlLabel, urlTextBox, addButton, startAllButton });

        // Downloads Panel (Scrollable)
        var downloadsPanel = new Panel
        {
            Name = "downloadsPanel",
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        // Bottom Status Panel
        var statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 30,
            BackColor = Color.FromArgb(240, 240, 240)
        };

        var statusStrip = new StatusStrip
        {
            Name = "statusStrip",
            Dock = DockStyle.Fill
        };

        var statusLabel = new ToolStripStatusLabel
        {
            Name = "statusLabel",
            Text = "준비",
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var downloadCountLabel = new ToolStripStatusLabel
        {
            Name = "downloadCountLabel",
            Text = "다운로드: 0개",
            Width = 100
        };

        var speedLabel = new ToolStripStatusLabel
        {
            Name = "speedLabel",
            Text = "전체 속도: 0 B/s",
            Width = 120
        };

        statusStrip.Items.AddRange(new ToolStripItem[] { statusLabel, downloadCountLabel, speedLabel });
        statusPanel.Controls.Add(statusStrip);

        mainPanel.Controls.AddRange(new Control[] { downloadsPanel, topPanel });
        Controls.AddRange(new Control[] { mainPanel, statusPanel });

        // Set up preset URLs for testing
        SetupPresetUrls(urlTextBox);

        ResumeLayout(false);
        PerformLayout();
    }

    private void SetupPresetUrls(TextBox urlTextBox)
    {
        var contextMenu = new ContextMenuStrip();

        // 즐겨찾기 섹션
        var favoritesMenu = new ToolStripMenuItem("⭐ 즐겨찾기");
        contextMenu.Items.Add(favoritesMenu);

        // 최근 사용 섹션
        var recentMenu = new ToolStripMenuItem("🕒 최근 사용");
        contextMenu.Items.Add(recentMenu);

        // 구분선
        contextMenu.Items.Add(new ToolStripSeparator());

        // 샘플 URL 섹션
        var sampleMenu = new ToolStripMenuItem("📋 샘플 URL");
        var presetUrls = new Dictionary<string, string>
        {
            ["고해상도 이미지 (1920x1080)"] = "https://picsum.photos/1920/1080.jpg",
            ["웹 접근성 PDF 가이드"] = "https://www.w3.org/WAI/WCAG21/wcag-2.1.pdf",
            ["소설 원문 텍스트"] = "https://www.gutenberg.org/files/1342/1342-0.txt",
            ["JSON 샘플 데이터"] = "https://jsonplaceholder.typicode.com/posts",
            ["샘플 ZIP 파일"] = "https://github.com/microsoft/vscode/archive/refs/heads/main.zip"
        };

        foreach (var preset in presetUrls)
        {
            var menuItem = new ToolStripMenuItem(preset.Key);
            menuItem.Click += (s, e) => {
                urlTextBox.Text = preset.Value;
                _userDataService.UseFavorite(preset.Value); // 사용 횟수 증가
            };
            sampleMenu.DropDownItems.Add(menuItem);
        }
        contextMenu.Items.Add(sampleMenu);

        // 구분선
        contextMenu.Items.Add(new ToolStripSeparator());

        // 관리 메뉴
        var addFavoriteItem = new ToolStripMenuItem("⭐ 즐겨찾기에 추가");
        addFavoriteItem.Click += (s, e) => AddCurrentUrlToFavorites(urlTextBox.Text);
        contextMenu.Items.Add(addFavoriteItem);

        var manageFavoritesItem = new ToolStripMenuItem("🔧 즐겨찾기 관리");
        manageFavoritesItem.Click += (s, e) => ShowFavoritesManager();
        contextMenu.Items.Add(manageFavoritesItem);

        // 컨텍스트 메뉴가 열릴 때마다 동적으로 업데이트
        contextMenu.Opening += (s, e) => UpdateContextMenu(contextMenu, urlTextBox);

        urlTextBox.ContextMenuStrip = contextMenu;
    }

    private void OnAddButtonClick(object? sender, EventArgs e)
    {
        var urlTextBox = Controls.Find("urlTextBox", true).FirstOrDefault() as TextBox;
        var url = urlTextBox?.Text.Trim();

        if (string.IsNullOrEmpty(url))
        {
            MessageBox.Show("URL을 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            MessageBox.Show("유효한 URL을 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var downloadItem = new DownloadItem
        {
            Url = url,
            Status = "대기중"
        };

        _downloadItems.Add(downloadItem);
        AddDownloadToUI(downloadItem);

        urlTextBox.Clear();
        UpdateStatus();
    }

    private void AddDownloadToUI(DownloadItem downloadItem)
    {
        var progressControl = new DownloadProgressControl
        {
            DownloadItem = downloadItem,
            Dock = DockStyle.Top
        };

        progressControl.CancelRequested += OnCancelRequested;
        progressControl.PauseRequested += OnPauseRequested;
        progressControl.ResumeRequested += OnResumeRequested;

        var downloadsPanel = Controls.Find("downloadsPanel", true).FirstOrDefault() as Panel;
        downloadsPanel?.Controls.Add(progressControl);
        progressControl.BringToFront();

        _progressControls.Add(progressControl);
    }

    private async void OnStartAllButtonClick(object? sender, EventArgs e)
    {
        var pendingItems = _downloadItems.Where(item => item.Status == "대기중").ToList();

        if (!pendingItems.Any())
        {
            MessageBox.Show("시작할 다운로드가 없습니다.", "정보", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        foreach (var item in pendingItems)
        {
            _ = Task.Run(async () =>
            {
                await _downloadService.StartDownloadAsync(item, _currentSavePath);
            });

            // 동시 다운로드 제한을 위한 짧은 지연
            await Task.Delay(100);
        }
    }

    private void OnBrowseButtonClick(object? sender, EventArgs e)
    {
        using var folderDialog = new FolderBrowserDialog
        {
            Description = "다운로드할 파일들을 저장할 폴더를 선택하세요.\n현재 저장 경로를 다른 폴더로 변경할 수 있습니다.",
            SelectedPath = _currentSavePath,
            UseDescriptionForTitle = true
        };

        if (folderDialog.ShowDialog() == DialogResult.OK)
        {
            _currentSavePath = folderDialog.SelectedPath;
            var pathTextBox = Controls.Find("pathTextBox", true).FirstOrDefault() as TextBox;
            if (pathTextBox != null)
                pathTextBox.Text = _currentSavePath;
        }
    }

    private void OnOpenFolderButtonClick(object? sender, EventArgs e)
    {
        try
        {
            if (Directory.Exists(_currentSavePath))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _currentSavePath,
                    UseShellExecute = true,
                    Verb = "open"
                });
            }
            else
            {
                MessageBox.Show(
                    $"폴더가 존재하지 않습니다: {_currentSavePath}",
                    "오류",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"폴더를 열 수 없습니다: {ex.Message}",
                "오류",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void OnCancelRequested(object? sender, DownloadItem downloadItem)
    {
        _downloadService.CancelDownload(downloadItem);
    }

    private void OnPauseRequested(object? sender, DownloadItem downloadItem)
    {
        _downloadService.CancelDownload(downloadItem);
        downloadItem.Status = "일시정지";
    }

    private void OnResumeRequested(object? sender, DownloadItem downloadItem)
    {
        downloadItem.Status = "대기중";
        _ = Task.Run(async () =>
        {
            await _downloadService.StartDownloadAsync(downloadItem, _currentSavePath);
        });
    }

    private void OnDownloadProgressChanged(object? sender, DownloadProgressEventArgs e)
    {
        if (InvokeRequired)
        {
            Invoke(() => UpdateStatus());
        }
        else
        {
            UpdateStatus();
        }
    }

    private void OnDownloadCompleted(object? sender, DownloadCompletedEventArgs e)
    {
        if (InvokeRequired)
        {
            Invoke(() =>
            {
                UpdateStatus();
                HandleDownloadCompletion(e);
            });
        }
        else
        {
            UpdateStatus();
            HandleDownloadCompletion(e);
        }
    }

    private void HandleDownloadCompletion(DownloadCompletedEventArgs e)
    {
        // 히스토리에 추가
        _userDataService.AddToHistory(
            e.DownloadItem!.Url,
            e.DownloadItem.FileName,
            e.DownloadItem.TotalBytes,
            e.Success,
            e.DownloadItem.FilePath
        );

        if (e.Success)
        {
            ShowCompletionNotification(e.DownloadItem!);
        }
    }

    private void ShowCompletionNotification(DownloadItem downloadItem)
    {
        var result = MessageBox.Show(
            $"다운로드가 완료되었습니다.\n\n파일: {downloadItem.FileName}\n경로: {downloadItem.FilePath}\n\n파일을 열어보시겠습니까?",
            "다운로드 완료",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Information);

        if (result == DialogResult.Yes && File.Exists(downloadItem.FilePath))
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = downloadItem.FilePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"파일을 열 수 없습니다: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        else if (result == DialogResult.No)
        {
            // 폴더 열기 옵션
            var folderResult = MessageBox.Show(
                "파일이 저장된 폴더를 열어보시겠습니까?",
                "폴더 열기",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (folderResult == DialogResult.Yes)
            {
                try
                {
                    var folderPath = Path.GetDirectoryName(downloadItem.FilePath);
                    if (!string.IsNullOrEmpty(folderPath) && Directory.Exists(folderPath))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "explorer.exe",
                            Arguments = $"/select,\"{downloadItem.FilePath}\"",
                            UseShellExecute = true
                        });
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"폴더를 열 수 없습니다: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    private void UpdateStatus()
    {
        var statusStrip = Controls.Find("statusStrip", true).FirstOrDefault() as StatusStrip;
        var statusLabel = statusStrip?.Items["statusLabel"] as ToolStripStatusLabel;
        var downloadCountLabel = statusStrip?.Items["downloadCountLabel"] as ToolStripStatusLabel;
        var speedLabel = statusStrip?.Items["speedLabel"] as ToolStripStatusLabel;

        var totalDownloads = _downloadItems.Count;
        var activeDownloads = _downloadItems.Count(item => item.Status == "다운로드 중...");
        var completedDownloads = _downloadItems.Count(item => item.Status == "완료");
        var totalSpeed = _downloadItems.Where(item => item.Status == "다운로드 중...").Sum(item => item.Speed);

        if (statusLabel != null)
        {
            statusLabel.Text = totalDownloads == 0 ? "준비" :
                              activeDownloads > 0 ? $"다운로드 중 ({activeDownloads}개)" :
                              $"완료 ({completedDownloads}/{totalDownloads})";
        }

        if (downloadCountLabel != null)
            downloadCountLabel.Text = $"다운로드: {totalDownloads}개";

        if (speedLabel != null)
            speedLabel.Text = $"전체 속도: {FormatSpeed(totalSpeed)}";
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

    #region Advanced URL Management

    private void UpdateContextMenu(ContextMenuStrip contextMenu, TextBox urlTextBox)
    {
        // 즐겨찾기 업데이트
        var favoritesMenu = contextMenu.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Text == "⭐ 즐겨찾기") as ToolStripMenuItem;
        if (favoritesMenu != null)
        {
            favoritesMenu.DropDownItems.Clear();
            var favorites = _userDataService.GetMostUsedFavorites(10);
            if (favorites.Any())
            {
                foreach (var favorite in favorites)
                {
                    var menuItem = new ToolStripMenuItem(favorite.DisplayText)
                    {
                        ToolTipText = favorite.ToolTipText
                    };
                    menuItem.Click += (s, e) => {
                        urlTextBox.Text = favorite.Url;
                        _userDataService.UseFavorite(favorite.Url);
                    };
                    favoritesMenu.DropDownItems.Add(menuItem);
                }
            }
            else
            {
                favoritesMenu.DropDownItems.Add(new ToolStripMenuItem("즐겨찾기가 없습니다") { Enabled = false });
            }
        }

        // 최근 사용 업데이트
        var recentMenu = contextMenu.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Text == "🕒 최근 사용") as ToolStripMenuItem;
        if (recentMenu != null)
        {
            recentMenu.DropDownItems.Clear();
            var recentHistory = _userDataService.GetRecentHistory(10);
            if (recentHistory.Any())
            {
                foreach (var history in recentHistory)
                {
                    var menuItem = new ToolStripMenuItem(history.DisplayText)
                    {
                        ToolTipText = history.ToolTipText
                    };
                    menuItem.Click += (s, e) => urlTextBox.Text = history.Url;
                    recentMenu.DropDownItems.Add(menuItem);
                }
            }
            else
            {
                recentMenu.DropDownItems.Add(new ToolStripMenuItem("최근 기록이 없습니다") { Enabled = false });
            }
        }

        // "즐겨찾기에 추가" 버튼 활성화 상태 업데이트
        var addFavoriteItem = contextMenu.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Text == "⭐ 즐겨찾기에 추가");
        if (addFavoriteItem != null)
        {
            var url = urlTextBox.Text.Trim();
            addFavoriteItem.Enabled = !string.IsNullOrEmpty(url) && Uri.TryCreate(url, UriKind.Absolute, out _);
        }
    }

    private void AddCurrentUrlToFavorites(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            MessageBox.Show("URL을 입력하세요.", "즐겨찾기 추가", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            MessageBox.Show("유효한 URL을 입력하세요.", "즐겨찾기 추가", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 간단한 입력 대화상자
        var name = InputDialog.ShowDialog(
            "즐겨찾기 추가",
            "즐겨찾기 이름을 입력하세요:",
            GetDefaultNameFromUrl(url),
            this);

        if (string.IsNullOrWhiteSpace(name)) return;

        var category = InputDialog.ShowDialog(
            "즐겨찾기 추가",
            "카테고리를 입력하세요:",
            "일반",
            this);

        if (string.IsNullOrWhiteSpace(category)) category = "일반";

        if (_userDataService.AddFavorite(name, url, category))
        {
            MessageBox.Show("즐겨찾기에 추가되었습니다.", "즐겨찾기 추가", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show("이미 즐겨찾기에 등록된 URL입니다.", "즐겨찾기 추가", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string GetDefaultNameFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var fileName = Path.GetFileNameWithoutExtension(uri.LocalPath);
            if (!string.IsNullOrEmpty(fileName) && fileName != "/")
            {
                return Uri.UnescapeDataString(fileName);
            }
            return uri.Host;
        }
        catch
        {
            return "새 즐겨찾기";
        }
    }

    private void ShowFavoritesManager()
    {
        MessageBox.Show("즐겨찾기 관리 창이 곧 추가될 예정입니다.", "개발 중", MessageBoxButtons.OK, MessageBoxIcon.Information);
        // TODO: 즐겨찾기 관리 창 구현
    }

    private void OnFavoritesChanged(object? sender, EventArgs e)
    {
        // 즐겨찾기가 변경되면 필요한 UI 업데이트 수행
    }

    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        // 히스토리가 변경되면 필요한 UI 업데이트 수행
    }

    #endregion

    #region Drag & Drop Support

    private void OnUrlTextBoxDragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data != null && e.Data.GetDataPresent(DataFormats.Text))
        {
            var data = e.Data.GetData(DataFormats.Text)?.ToString();
            if (!string.IsNullOrEmpty(data) && IsValidUrl(data))
            {
                e.Effect = DragDropEffects.Copy;
                return;
            }
        }

        // HTML 링크에서 드래그한 경우
        if (e.Data != null && e.Data.GetDataPresent("text/x-moz-url"))
        {
            e.Effect = DragDropEffects.Copy;
            return;
        }

        // 기타 URL 형식
        if (e.Data != null && (e.Data.GetDataPresent("UniformResourceLocator") ||
                               e.Data.GetDataPresent("text/uri-list")))
        {
            e.Effect = DragDropEffects.Copy;
            return;
        }

        e.Effect = DragDropEffects.None;
    }

    private void OnUrlTextBoxDragDrop(object? sender, DragEventArgs e)
    {
        string? url = null;

        // 일반 텍스트에서 URL 추출
        if (e.Data != null && e.Data.GetDataPresent(DataFormats.Text))
        {
            url = e.Data.GetData(DataFormats.Text)?.ToString();
        }
        // Mozilla/Firefox URL 형식
        else if (e.Data != null && e.Data.GetDataPresent("text/x-moz-url"))
        {
            var mozUrl = e.Data.GetData("text/x-moz-url")?.ToString();
            if (!string.IsNullOrEmpty(mozUrl))
            {
                // Mozilla URL 형식: "URL\nTitle"
                var parts = mozUrl.Split('\n');
                url = parts.Length > 0 ? parts[0] : mozUrl;
            }
        }
        // Windows URL 바로가기
        else if (e.Data != null && e.Data.GetDataPresent("UniformResourceLocator"))
        {
            url = e.Data.GetData("UniformResourceLocator")?.ToString();
        }
        // URI 목록
        else if (e.Data != null && e.Data.GetDataPresent("text/uri-list"))
        {
            var uriList = e.Data.GetData("text/uri-list")?.ToString();
            if (!string.IsNullOrEmpty(uriList))
            {
                var urls = uriList.Split('\n').Where(u => !string.IsNullOrWhiteSpace(u)).ToArray();
                url = urls.Length > 0 ? urls[0].Trim() : null;
            }
        }

        if (!string.IsNullOrEmpty(url) && IsValidUrl(url))
        {
            var urlTextBox = sender as TextBox;
            if (urlTextBox != null)
            {
                urlTextBox.Text = url;

                // 드래그된 URL이 여러 개인 경우 알림
                if (e.Data != null && e.Data.GetDataPresent("text/uri-list"))
                {
                    var uriList = e.Data.GetData("text/uri-list")?.ToString();
                    var urls = uriList?.Split('\n').Where(u => !string.IsNullOrWhiteSpace(u) && IsValidUrl(u.Trim())).ToArray();
                    if (urls != null && urls.Length > 1)
                    {
                        var result = MessageBox.Show(
                            $"여러 개의 URL이 감지되었습니다 ({urls.Length}개).\n\n모든 URL을 다운로드 목록에 추가하시겠습니까?",
                            "다중 URL 감지",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);

                        if (result == DialogResult.Yes)
                        {
                            AddMultipleUrls(urls);
                        }
                    }
                }

                ShowDragDropSuccessMessage();
            }
        }
        else
        {
            MessageBox.Show("올바른 URL 형식이 아닙니다.", "드래그 앤 드롭 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static bool IsValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? result) &&
               (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps);
    }

    private void AddMultipleUrls(string[] urls)
    {
        foreach (var url in urls)
        {
            var trimmedUrl = url.Trim();
            if (IsValidUrl(trimmedUrl))
            {
                var downloadItem = new DownloadItem
                {
                    Url = trimmedUrl,
                    Status = "대기중"
                };

                _downloadItems.Add(downloadItem);
                AddDownloadToUI(downloadItem);
            }
        }
        UpdateStatus();
    }

    private void ShowDragDropSuccessMessage()
    {
        // 임시 알림 레이블 생성
        var notification = new Label
        {
            Text = "✓ URL이 추가되었습니다!",
            BackColor = Color.LightGreen,
            ForeColor = Color.DarkGreen,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            Location = new Point(10, 105),
            Size = new Size(200, 20),
            BorderStyle = BorderStyle.FixedSingle
        };

        var topPanel = Controls.OfType<Panel>().FirstOrDefault();
        if (topPanel != null)
        {
            topPanel.Controls.Add(notification);
            notification.BringToFront();

            // 2초 후 자동 제거
            var timer = new System.Windows.Forms.Timer { Interval = 2000 };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                timer.Dispose();
                if (topPanel.Controls.Contains(notification))
                {
                    topPanel.Controls.Remove(notification);
                    notification.Dispose();
                }
            };
            timer.Start();
        }
    }

    #endregion

    #region Clipboard Monitoring

    private void StartClipboardMonitoring()
    {
        _clipboardMonitor.StartMonitoring();
    }

    private void OnClipboardUrlDetected(object? sender, string url)
    {
        if (InvokeRequired)
        {
            Invoke(() => HandleClipboardUrl(url));
        }
        else
        {
            HandleClipboardUrl(url);
        }
    }

    private void HandleClipboardUrl(string url)
    {
        // 중복 알림 방지
        if (_recentClipboardUrls.Contains(url))
            return;

        _recentClipboardUrls.Add(url);

        // 최근 URL 목록 정리 (최대 10개)
        if (_recentClipboardUrls.Count > 10)
        {
            var oldest = _recentClipboardUrls.First();
            _recentClipboardUrls.Remove(oldest);
        }

        // 클립보드 URL 알림 표시
        ShowClipboardUrlNotification(url);
    }

    private void ShowClipboardUrlNotification(string url)
    {
        var fileName = GetFileNameFromUrl(url);
        var message = $"다운로드 가능한 URL이 감지되었습니다:\n\n{fileName}\n{url}\n\n다운로드 목록에 추가하시겠습니까?";

        var result = MessageBox.Show(
            message,
            "클립보드 URL 감지",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button1);

        if (result == DialogResult.Yes)
        {
            // URL 텍스트박스에 설정하고 자동으로 추가
            var urlTextBox = Controls.Find("urlTextBox", true).FirstOrDefault() as TextBox;
            if (urlTextBox != null)
            {
                urlTextBox.Text = url;

                // 자동으로 다운로드 목록에 추가
                var downloadItem = new DownloadItem
                {
                    Url = url,
                    Status = "대기중"
                };

                _downloadItems.Add(downloadItem);
                AddDownloadToUI(downloadItem);
                UpdateStatus();

                ShowClipboardAddedNotification(fileName);
            }
        }
    }

    private void ShowClipboardAddedNotification(string fileName)
    {
        var notification = new Label
        {
            Text = $"📋 클립보드에서 추가됨: {fileName}",
            BackColor = Color.LightBlue,
            ForeColor = Color.DarkBlue,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            Location = new Point(250, 105),
            Size = new Size(300, 20),
            BorderStyle = BorderStyle.FixedSingle
        };

        var topPanel = Controls.OfType<Panel>().FirstOrDefault();
        if (topPanel != null)
        {
            topPanel.Controls.Add(notification);
            notification.BringToFront();

            // 3초 후 자동 제거
            var timer = new System.Windows.Forms.Timer { Interval = 3000 };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                timer.Dispose();
                if (topPanel.Controls.Contains(notification))
                {
                    topPanel.Controls.Remove(notification);
                    notification.Dispose();
                }
            };
            timer.Start();
        }
    }

    private static string GetFileNameFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var fileName = Path.GetFileNameWithoutExtension(uri.LocalPath);
            if (!string.IsNullOrEmpty(fileName) && fileName != "/")
            {
                return Uri.UnescapeDataString(fileName);
            }
            return uri.Host;
        }
        catch
        {
            return "Unknown File";
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _downloadService?.Dispose();
            _clipboardMonitor?.Dispose();
            foreach (var control in _progressControls)
            {
                control.Dispose();
            }
        }
        base.Dispose(disposing);
    }
}