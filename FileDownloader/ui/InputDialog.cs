namespace FileDownloader.UI;

public partial class InputDialog : Form
{
    public string InputText { get; private set; } = string.Empty;

    public InputDialog(string title, string prompt, string defaultValue = "")
    {
        InitializeComponent(title, prompt, defaultValue);
    }

    private void InitializeComponent(string title, string prompt, string defaultValue)
    {
        SuspendLayout();

        // Form properties
        Text = title;
        Size = new Size(400, 180);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowIcon = false;

        // Prompt Label
        var lblPrompt = new Label
        {
            Text = prompt,
            Location = new Point(15, 20),
            Size = new Size(360, 40),
            Font = new Font("Segoe UI", 9F),
            AutoSize = false
        };

        // Input TextBox
        var txtInput = new TextBox
        {
            Text = defaultValue,
            Location = new Point(15, 65),
            Size = new Size(360, 23),
            Font = new Font("Segoe UI", 9F)
        };
        txtInput.SelectAll();

        // OK Button
        var btnOK = new Button
        {
            Text = "확인",
            Location = new Point(220, 105),
            Size = new Size(75, 25),
            DialogResult = DialogResult.OK,
            UseVisualStyleBackColor = true
        };
        btnOK.Click += (s, e) => { InputText = txtInput.Text; Close(); };

        // Cancel Button
        var btnCancel = new Button
        {
            Text = "취소",
            Location = new Point(305, 105),
            Size = new Size(75, 25),
            DialogResult = DialogResult.Cancel,
            UseVisualStyleBackColor = true
        };
        btnCancel.Click += (s, e) => Close();

        // Add controls
        Controls.AddRange(new Control[] { lblPrompt, txtInput, btnOK, btnCancel });

        // Set default button and accept button
        AcceptButton = btnOK;
        CancelButton = btnCancel;

        ResumeLayout(false);
    }

    public static string? ShowDialog(string title, string prompt, string defaultValue = "", IWin32Window? owner = null)
    {
        using var dialog = new InputDialog(title, prompt, defaultValue);
        var result = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return result == DialogResult.OK ? dialog.InputText : null;
    }
}