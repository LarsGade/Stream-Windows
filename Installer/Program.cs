using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;

namespace StreetStreamInstaller;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var form = new InstallerForm();
        Application.Run(form);
    }
}

internal sealed class InstallerForm : Form
{
    private readonly RadioButton _danish = new() { Text = "Dansk", Checked = true, AutoSize = true };
    private readonly RadioButton _english = new() { Text = "English", AutoSize = true };
    private readonly TextBox _installPath = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right };
    private readonly CheckBox _desktopIcon = new() { AutoSize = true };
    private readonly CheckBox _startMenuIcon = new() { AutoSize = true, Checked = true };
    private readonly Button _browseButton = new() { AutoSize = true };
    private readonly Button _installButton = new() { AutoSize = true };
    private readonly Button _cancelButton = new() { AutoSize = true };
    private readonly Label _heading = new() { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont, FontStyle.Bold) };
    private readonly Label _languageLabel = new() { AutoSize = true };
    private readonly Label _pathLabel = new() { AutoSize = true };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Style = ProgressBarStyle.Continuous };
    private readonly Label _status = new() { AutoSize = true };
    private readonly PictureBox _splash = new() { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 30, 30) };

    public InstallerForm()
    {
        Text = "StreetStream Setup";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 470);
        Size = new Size(820, 520);
        Font = SystemFonts.MessageBoxFont;
        Icon = TryLoadIcon();
        _installPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "StreetStream");
        _splash.Image = TryLoadSplashImage();

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(14) };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.Controls.Add(_splash, 0, 0);
        main.SetRowSpan(_splash, 6);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 8, Padding = new Padding(14, 0, 0, 0) };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        main.Controls.Add(content, 1, 0);

        var languages = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Dock = DockStyle.Fill };
        languages.Controls.Add(_danish);
        languages.Controls.Add(_english);

        content.Controls.Add(_heading, 0, 0);
        content.SetColumnSpan(_heading, 3);
        content.Controls.Add(_languageLabel, 0, 1);
        content.Controls.Add(languages, 1, 1);
        content.SetColumnSpan(languages, 2);
        content.Controls.Add(_pathLabel, 0, 2);
        content.Controls.Add(_installPath, 1, 2);
        content.Controls.Add(_browseButton, 2, 2);
        content.Controls.Add(_desktopIcon, 1, 3);
        content.SetColumnSpan(_desktopIcon, 2);
        content.Controls.Add(_startMenuIcon, 1, 4);
        content.SetColumnSpan(_startMenuIcon, 2);
        content.Controls.Add(_progress, 0, 6);
        content.SetColumnSpan(_progress, 3);
        content.Controls.Add(_status, 0, 7);
        content.SetColumnSpan(_status, 3);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(14) };
        buttons.Controls.Add(_installButton);
        buttons.Controls.Add(_cancelButton);

        Controls.Add(main);
        Controls.Add(buttons);

        _danish.CheckedChanged += (_, _) => ApplyLanguage();
        _english.CheckedChanged += (_, _) => ApplyLanguage();
        _browseButton.Click += (_, _) => ChooseFolder();
        _cancelButton.Click += (_, _) => Close();
        _installButton.Click += async (_, _) => await InstallAsync();
        ApplyLanguage();
    }

    private bool IsEnglish => _english.Checked;
    private string T(string da, string en) => IsEnglish ? en : da;

    private void ApplyLanguage()
    {
        _heading.Text = T("Installer StreetStream", "Install StreetStream");
        _languageLabel.Text = T("Sprog:", "Language:");
        _pathLabel.Text = T("Installér i:", "Install to:");
        _browseButton.Text = T("Gennemse...", "Browse...");
        _desktopIcon.Text = T("Opret skrivebordsikon", "Create desktop icon");
        _startMenuIcon.Text = T("Opret Startmenu-ikon", "Create Start Menu icon");
        _installButton.Text = T("Installér", "Install");
        _cancelButton.Text = T("Annuller", "Cancel");
        _status.Text = T("Klar til installation.", "Ready to install.");
    }

    private void ChooseFolder()
    {
        using var dialog = new FolderBrowserDialog { SelectedPath = _installPath.Text, Description = T("Vælg installationsmappe", "Choose installation folder") };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _installPath.Text = dialog.SelectedPath;
        }
    }

    private async Task InstallAsync()
    {
        ToggleUi(false);
        try
        {
            _status.Text = T("Pakker appen ud...", "Extracting app...");
            _progress.Value = 15;
            var target = _installPath.Text.Trim();
            Directory.CreateDirectory(target);
            var tempZip = Path.Combine(Path.GetTempPath(), "StreetStreamPayload-" + Guid.NewGuid().ToString("N") + ".zip");
            await using (var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("StreetStreamPayload.zip")
                ?? throw new InvalidOperationException(T("Setup-filen mangler app-pakken.", "The setup file is missing the app payload.")))
            await using (var output = File.Create(tempZip))
            {
                await resource.CopyToAsync(output);
            }

            ZipFile.ExtractToDirectory(tempZip, target, overwriteFiles: true);
            File.Delete(tempZip);
            _progress.Value = 70;
            _status.Text = T("Opretter genveje...", "Creating shortcuts...");
            if (_desktopIcon.Checked)
            {
                CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "StreetStream.lnk"), target);
            }
            if (_startMenuIcon.Checked)
            {
                var startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "StreetStream");
                Directory.CreateDirectory(startMenuDir);
                CreateShortcut(Path.Combine(startMenuDir, "StreetStream.lnk"), target);
            }

            _progress.Value = 100;
            _status.Text = T("Installationen er færdig.", "Installation complete.");
            if (MessageBox.Show(this, T("StreetStream er installeret. Vil du starte appen nu?", "StreetStream is installed. Do you want to launch it now?"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo(Path.Combine(target, "StreetStream.exe")) { WorkingDirectory = target, UseShellExecute = true });
            }
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, T($"Installationen fejlede:\n\n{ex.Message}", $"Installation failed:\n\n{ex.Message}"), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            ToggleUi(true);
        }
    }

    private void ToggleUi(bool enabled)
    {
        foreach (Control control in Controls)
        {
            control.Enabled = enabled;
        }
        _progress.Enabled = true;
        _status.Enabled = true;
    }

    private static void CreateShortcut(string shortcutPath, string installDir)
    {
        var exePath = Path.Combine(installDir, "StreetStream.exe");
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell is not available.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = exePath;
        shortcut.WorkingDirectory = installDir;
        shortcut.IconLocation = exePath;
        shortcut.Save();
        Marshal.FinalReleaseComObject(shortcut);
        Marshal.FinalReleaseComObject(shell);
    }

    private static Icon? TryLoadIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "ikon.ico");
        return File.Exists(iconPath) ? new Icon(iconPath) : null;
    }

    private static Image TryLoadSplashImage()
    {
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("opstart.png");
        if (resource is not null)
        {
            using var copy = new MemoryStream();
            resource.CopyTo(copy);
            copy.Position = 0;
            return Image.FromStream(copy);
        }

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "opstart.png"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "opstart.png")
        };
        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return Image.FromFile(candidate);
            }
        }

        var bitmap = new Bitmap(164, 314);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.FromArgb(30, 30, 30));
        var baseFont = SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont;
        using var font = new Font(baseFont.FontFamily, 16, FontStyle.Bold);
        TextRenderer.DrawText(graphics, "StreetStream", font, new Rectangle(0, 0, bitmap.Width, bitmap.Height), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        return bitmap;
    }
}
