using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IPTVPlayer;

public sealed class MainForm : Form
{
    private readonly Label _activeListLabel = new();
    private readonly ComboBox _playlistSelector = new();
    private readonly Button _editCredentialsButton = new();
    private readonly Button _refreshButton = new();
    private readonly CheckBox _darkModeCheckBox = new();

    private readonly Panel _credentialsPanel = new();
    private readonly TextBox _listNameTextBox = new();
    private readonly TextBox _serverUrlTextBox = new();
    private readonly TextBox _usernameTextBox = new();
    private readonly TextBox _passwordTextBox = new();
    private readonly Button _saveCredentialsButton = new();

    private readonly TabControl _tabControl = new();
    private readonly ListBox _channelsList = new();
    private readonly ListBox _moviesList = new();
    private readonly ListBox _seriesList = new();
    private readonly ListBox _favoritesList = new();

    private readonly Button _playButton = new();
    private readonly Button _favoriteButton = new();
    private readonly Button _downloadButton = new();
    private readonly Label _statusLabel = new();
    private readonly VideoView _videoView = new();
    private readonly Panel _videoHostPanel = new();
    private readonly Button _videoFullscreenButton = new();
    private readonly SplitContainer _contentSplitContainer = new();

    private readonly LibVLC _libVlc;
    private readonly MediaPlayer _mediaPlayer;

    private readonly List<PlaylistProfile> _profiles = [];
    private readonly List<PlaylistItem> _favorites = [];

    private bool _isFullscreen;
    private Form? _videoFullscreenForm;
    private Control? _videoOriginalParent;
    private bool _splitConfigured;

    public MainForm()
    {
        Text = "IPTV Player";
        Width = 1280;
        Height = 800;
        MinimumSize = new Size(1000, 650);

        Core.Initialize();
        _libVlc = new LibVLC();
        _mediaPlayer = new MediaPlayer(_libVlc);

        BuildLayout();
        ApplyTheme(false);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(10)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        BuildTopBar(root);
        BuildCredentialsPanel(root);
        BuildContent(root);

        Controls.Add(root);
    }

    private void BuildTopBar(TableLayoutPanel root)
    {
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

        _activeListLabel.Text = "Liste:";
        _activeListLabel.TextAlign = ContentAlignment.MiddleLeft;
        _activeListLabel.Dock = DockStyle.Fill;

        _playlistSelector.Dock = DockStyle.Fill;
        _playlistSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _playlistSelector.SelectedIndexChanged += (_, _) => OnProfileSelected();

        _editCredentialsButton.Text = "Rediger";
        _editCredentialsButton.Dock = DockStyle.Fill;
        _editCredentialsButton.Click += (_, _) => ToggleCredentialsVisibility();

        _refreshButton.Text = "Refresh";
        _refreshButton.Dock = DockStyle.Fill;
        _refreshButton.Click += async (_, _) => await RefreshActiveProfileAsync();

        _favoriteButton.Text = "Favorit";
        _favoriteButton.Dock = DockStyle.Fill;
        _favoriteButton.Click += (_, _) => AddSelectedToFavorites();

        _downloadButton.Text = "Download";
        _downloadButton.Dock = DockStyle.Fill;
        _downloadButton.Click += async (_, _) => await DownloadSelectedAsync();

        var rightPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        _darkModeCheckBox.Text = "Dark mode";
        _darkModeCheckBox.AutoSize = true;
        _darkModeCheckBox.CheckedChanged += (_, _) => ApplyTheme(_darkModeCheckBox.Checked);
        rightPanel.Controls.Add(_darkModeCheckBox);

        top.Controls.Add(_activeListLabel, 0, 0);
        top.Controls.Add(_playlistSelector, 1, 0);
        top.Controls.Add(_editCredentialsButton, 2, 0);
        top.Controls.Add(_refreshButton, 3, 0);
        top.Controls.Add(_favoriteButton, 4, 0);
        top.Controls.Add(_downloadButton, 5, 0);
        top.Controls.Add(rightPanel, 6, 0);

        root.Controls.Add(top, 0, 0);
    }

    private void BuildCredentialsPanel(TableLayoutPanel root)
    {
        _credentialsPanel.Dock = DockStyle.Fill;

        var cred = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 2 };
        cred.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        cred.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        cred.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        cred.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        cred.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        cred.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        cred.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        cred.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        _listNameTextBox.PlaceholderText = "Navn på liste (fx Stue)";
        _serverUrlTextBox.PlaceholderText = "http://server:port";
        _usernameTextBox.PlaceholderText = "Username";
        _passwordTextBox.PlaceholderText = "Password";
        _passwordTextBox.UseSystemPasswordChar = true;

        _saveCredentialsButton.Text = "Gem liste";
        _saveCredentialsButton.Dock = DockStyle.Fill;
        _saveCredentialsButton.Click += async (_, _) => await SaveOrUpdateProfileAsync();

        cred.Controls.Add(new Label { Text = "Listenavn:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 0);
        cred.Controls.Add(_listNameTextBox, 1, 0);
        cred.Controls.Add(new Label { Text = "Server URL:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 2, 0);
        cred.Controls.Add(_serverUrlTextBox, 3, 0);
        cred.Controls.Add(new Label { Text = "Username:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 4, 0);
        cred.Controls.Add(_usernameTextBox, 5, 0);

        cred.Controls.Add(new Label { Text = "Password:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 1);
        cred.Controls.Add(_passwordTextBox, 1, 1);
        cred.Controls.Add(_saveCredentialsButton, 5, 1);

        _credentialsPanel.Controls.Add(cred);
        root.Controls.Add(_credentialsPanel, 0, 1);
    }

    private void BuildContent(TableLayoutPanel root)
    {
        _contentSplitContainer.Dock = DockStyle.Fill;
        _contentSplitContainer.Panel1MinSize = 0;
        _contentSplitContainer.Panel2MinSize = 0;

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

        _tabControl.Dock = DockStyle.Fill;
        _tabControl.TabPages.Add(CreatePage("Kanaler", _channelsList));
        _tabControl.TabPages.Add(CreatePage("Film", _moviesList));
        _tabControl.TabPages.Add(CreatePage("Serier", _seriesList));
        _tabControl.TabPages.Add(CreatePage("Favoritter", _favoritesList));

        foreach (var list in new[] { _channelsList, _moviesList, _seriesList, _favoritesList })
        {
            list.Dock = DockStyle.Fill;
            list.Font = new Font(Font.FontFamily, 10);
            list.DoubleClick += async (_, _) => await PlaySelectedAsync();
        }

        _playButton.Text = "Afspil valgt";
        _playButton.Dock = DockStyle.Right;
        _playButton.Click += async (_, _) => await PlaySelectedAsync();

        _statusLabel.Text = "Tilføj en Xtream-liste for at starte.";
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Dock = DockStyle.Fill;

        var actionRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        actionRow.Controls.Add(_statusLabel, 0, 0);
        actionRow.Controls.Add(_playButton, 1, 0);

        left.Controls.Add(_tabControl, 0, 0);
        left.Controls.Add(actionRow, 0, 1);

        _videoHostPanel.Dock = DockStyle.Fill;
        _videoHostPanel.BackColor = Color.Black;

        _videoView.Dock = DockStyle.Fill;
        _videoView.BackColor = Color.Black;
        _videoView.MediaPlayer = _mediaPlayer;
        _videoView.MouseEnter += (_, _) => _videoFullscreenButton.Visible = true;
        _videoView.MouseLeave += (_, _) => _videoFullscreenButton.Visible = false;
        _videoView.DoubleClick += (_, _) => ToggleVideoFullscreen();

        _videoFullscreenButton.Text = "⛶";
        _videoFullscreenButton.Width = 38;
        _videoFullscreenButton.Height = 30;
        _videoFullscreenButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _videoFullscreenButton.Location = new Point(_videoHostPanel.Width - _videoFullscreenButton.Width - 8, 8);
        _videoFullscreenButton.Visible = false;
        _videoFullscreenButton.Click += (_, _) => ToggleVideoFullscreen();
        _videoFullscreenButton.MouseEnter += (_, _) => _videoFullscreenButton.Visible = true;
        _videoFullscreenButton.MouseLeave += (_, _) => _videoFullscreenButton.Visible = false;
        _videoHostPanel.Resize += (_, _) =>
        {
            _videoFullscreenButton.Location = new Point(_videoHostPanel.Width - _videoFullscreenButton.Width - 8, 8);
        };
        _videoHostPanel.MouseEnter += (_, _) => _videoFullscreenButton.Visible = true;
        _videoHostPanel.MouseLeave += (_, _) => _videoFullscreenButton.Visible = false;
        _videoHostPanel.Controls.Add(_videoView);
        _videoHostPanel.Controls.Add(_videoFullscreenButton);

        _contentSplitContainer.Panel1.Controls.Add(left);
        _contentSplitContainer.Panel2.Controls.Add(_videoHostPanel);

        root.Controls.Add(_contentSplitContainer, 0, 2);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ConfigureSplitContainerLayout();
    }

    private void ConfigureSplitContainerLayout()
    {
        if (_splitConfigured)
        {
            return;
        }

        _contentSplitContainer.Panel1MinSize = 300;
        _contentSplitContainer.Panel2MinSize = 420;

        var desiredLeft = 380;
        var maxLeft = _contentSplitContainer.Width - _contentSplitContainer.Panel2MinSize;
        var safeLeft = Math.Max(_contentSplitContainer.Panel1MinSize, Math.Min(desiredLeft, maxLeft));

        if (safeLeft >= _contentSplitContainer.Panel1MinSize)
        {
            _contentSplitContainer.SplitterDistance = safeLeft;
            _splitConfigured = true;
        }
    }

    private static TabPage CreatePage(string title, ListBox list)
    {
        var page = new TabPage(title);
        page.Controls.Add(list);
        return page;
    }

    private async Task SaveOrUpdateProfileAsync()
    {
        var name = _listNameTextBox.Text.Trim();
        var server = _serverUrlTextBox.Text.Trim();
        var user = _usernameTextBox.Text.Trim();
        var pass = _passwordTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Du skal angive et navn på listen.");
            return;
        }

        if (!Uri.TryCreate(server, UriKind.Absolute, out _))
        {
            MessageBox.Show("Server URL er ugyldig.");
            return;
        }

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            MessageBox.Show("Username og password skal udfyldes.");
            return;
        }

        var existing = _profiles.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            existing = new PlaylistProfile(name, server, user, pass);
            _profiles.Add(existing);
            _playlistSelector.Items.Add(existing);
        }
        else
        {
            existing.ServerUrl = server;
            existing.Username = user;
            existing.Password = pass;
        }

        _playlistSelector.SelectedItem = existing;
        _credentialsPanel.Visible = false;
        await RefreshActiveProfileAsync();
    }

    private void OnProfileSelected()
    {
        if (_playlistSelector.SelectedItem is not PlaylistProfile profile)
        {
            return;
        }

        _activeListLabel.Text = $"Liste: {profile.Name}";
    }

    private async Task RefreshActiveProfileAsync()
    {
        if (_playlistSelector.SelectedItem is not PlaylistProfile profile)
        {
            MessageBox.Show("Tilføj eller vælg først en liste.");
            return;
        }

        try
        {
            ToggleLoading(true);
            _statusLabel.Text = "Henter kanaler, film og serier...";

            var catalog = await XtreamClient.LoadCatalogAsync(profile.ServerUrl, profile.Username, profile.Password);

            BindList(_channelsList, catalog.LiveChannels);
            BindList(_moviesList, catalog.Movies);
            BindList(_seriesList, catalog.Series);
            BindList(_favoritesList, _favorites);

            _statusLabel.Text = $"Opdateret: {catalog.LiveChannels.Count} kanaler, {catalog.Movies.Count} film, {catalog.Series.Count} serier.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "Fejl ved refresh.";
            MessageBox.Show($"Kunne ikke hente data fra Xtream API.\n\n{ex.Message}", "Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            ToggleLoading(false);
        }
    }

    private static void BindList(ListBox list, IReadOnlyList<PlaylistItem> data)
    {
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var item in data)
        {
            list.Items.Add(item);
        }
        list.EndUpdate();
    }

    private PlaylistItem? GetSelectedItem()
    {
        var source = _tabControl.SelectedTab?.Text switch
        {
            "Kanaler" => _channelsList.SelectedItem,
            "Film" => _moviesList.SelectedItem,
            "Serier" => _seriesList.SelectedItem,
            "Favoritter" => _favoritesList.SelectedItem,
            _ => null
        };

        return source as PlaylistItem;
    }

    private async Task PlaySelectedAsync()
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        if (_playlistSelector.SelectedItem is not PlaylistProfile profile)
        {
            MessageBox.Show("Vælg en liste først.");
            return;
        }

        PlaylistItem? playable = selected;
        if (selected.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selected.Url))
        {
            _statusLabel.Text = "Henter første episode...";
            playable = await XtreamClient.ResolveFirstSeriesEpisodeAsync(profile.ServerUrl, profile.Username, profile.Password, selected);
            if (playable is null)
            {
                MessageBox.Show("Kunne ikke finde episode til serien.");
                return;
            }
        }

        try
        {
            using var media = new Media(_libVlc, new Uri(playable.Url));
            _mediaPlayer.Play(media);
            _statusLabel.Text = $"Afspiller: {playable.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Kunne ikke afspille element.\n\n{ex.Message}", "Afspilningsfejl", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddSelectedToFavorites()
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        if (_favorites.Any(f => f.ItemType == selected.ItemType && f.ItemId == selected.ItemId && f.Name == selected.Name))
        {
            return;
        }

        _favorites.Add(selected with { ItemType = PlaylistItemType.Favorite });
        BindList(_favoritesList, _favorites);
        _statusLabel.Text = $"Tilføjet til favoritter: {selected.Name}";
    }

    private async Task DownloadSelectedAsync()
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        if (_playlistSelector.SelectedItem is not PlaylistProfile profile)
        {
            MessageBox.Show("Vælg en liste først.");
            return;
        }

        PlaylistItem? downloadItem = selected;
        if (selected.ItemType == PlaylistItemType.Live)
        {
            MessageBox.Show("Download understøttes kun for film og serier.");
            return;
        }

        if (selected.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selected.Url))
        {
            downloadItem = await XtreamClient.ResolveFirstSeriesEpisodeAsync(profile.ServerUrl, profile.Username, profile.Password, selected);
            if (downloadItem is null)
            {
                MessageBox.Show("Kunne ikke finde en episode til serien.");
                return;
            }
        }

        var extension = downloadItem.ContainerExtension ?? "mp4";
        using var dialog = new SaveFileDialog
        {
            Title = "Gem fil",
            FileName = SanitizeFileName(downloadItem.Name) + "." + extension,
            Filter = "Video files|*.mp4;*.mkv;*.avi;*.ts|All files|*.*"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        try
        {
            ToggleLoading(true);
            _statusLabel.Text = "Downloader...";

            using var client = new HttpClient();
            await using var input = await client.GetStreamAsync(downloadItem.Url);
            await using var output = File.Create(dialog.FileName);
            await input.CopyToAsync(output);

            _statusLabel.Text = $"Download færdig: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "Download fejlede.";
            MessageBox.Show($"Kunne ikke downloade filen.\n\n{ex.Message}", "Download fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            ToggleLoading(false);
        }
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return string.IsNullOrWhiteSpace(name) ? "video" : name;
    }

    private void ToggleCredentialsVisibility()
    {
        var visible = !_credentialsPanel.Visible;
        _credentialsPanel.Visible = visible;

        if (!visible)
        {
            return;
        }

        if (_playlistSelector.SelectedItem is PlaylistProfile profile)
        {
            _listNameTextBox.Text = profile.Name;
            _serverUrlTextBox.Text = profile.ServerUrl;
            _usernameTextBox.Text = profile.Username;
            _passwordTextBox.Text = profile.Password;
        }
    }

    private void ToggleVideoFullscreen()
    {
        if (!_isFullscreen)
        {
            _videoOriginalParent = _videoView.Parent;
            var fullscreenHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
            fullscreenHost.Controls.Add(_videoView);
            _videoView.Dock = DockStyle.Fill;

            _videoFullscreenForm = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                WindowState = FormWindowState.Maximized,
                BackColor = Color.Black,
                TopMost = true,
                KeyPreview = true
            };
            _videoFullscreenForm.Controls.Add(fullscreenHost);
            _videoFullscreenForm.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    ToggleVideoFullscreen();
                }
            };
            _videoFullscreenForm.DoubleClick += (_, _) => ToggleVideoFullscreen();
            _videoFullscreenForm.FormClosed += (_, _) =>
            {
                if (_isFullscreen && _videoOriginalParent is not null)
                {
                    _videoOriginalParent.Controls.Add(_videoView);
                    _videoView.Dock = DockStyle.Fill;
                    _isFullscreen = false;
                }
            };
            _videoFullscreenForm.Show();
            _isFullscreen = true;
        }
        else
        {
            if (_videoOriginalParent is not null)
            {
                _videoOriginalParent.Controls.Add(_videoView);
                _videoView.Dock = DockStyle.Fill;
            }

            if (_videoFullscreenForm is not null)
            {
                var form = _videoFullscreenForm;
                _videoFullscreenForm = null;
                _isFullscreen = false;
                form.Close();
                form.Dispose();
            }
        }
    }

    private void ApplyTheme(bool dark)
    {
        var back = dark ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
        var fore = dark ? Color.WhiteSmoke : SystemColors.ControlText;

        BackColor = back;
        ForeColor = fore;
        ApplyThemeToControlTree(this, back, fore, dark);
    }

    private static void ApplyThemeToControlTree(Control parent, Color back, Color fore, bool dark)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is VideoView)
            {
                continue;
            }

            if (control is Button button)
            {
                button.UseVisualStyleBackColor = false;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = dark ? Color.FromArgb(85, 85, 85) : Color.Silver;
                button.BackColor = dark ? Color.FromArgb(60, 60, 60) : SystemColors.ControlLight;
                button.ForeColor = fore;
            }
            else if (control is TextBox or ListBox or ComboBox or TabPage)
            {
                control.BackColor = dark ? Color.FromArgb(45, 45, 45) : Color.White;
                control.ForeColor = fore;
            }
            else
            {
                control.BackColor = back;
                control.ForeColor = fore;
            }

            ApplyThemeToControlTree(control, back, fore, dark);
        }
    }

    private void ToggleLoading(bool isLoading)
    {
        _saveCredentialsButton.Enabled = !isLoading;
        _refreshButton.Enabled = !isLoading;
        _playButton.Enabled = !isLoading;
        _favoriteButton.Enabled = !isLoading;
        _downloadButton.Enabled = !isLoading;
        Cursor = isLoading ? Cursors.WaitCursor : Cursors.Default;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mediaPlayer.Dispose();
            _libVlc.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed class PlaylistProfile
    {
        public PlaylistProfile(string name, string serverUrl, string username, string password)
        {
            Name = name;
            ServerUrl = serverUrl;
            Username = username;
            Password = password;
        }

        public string Name { get; }
        public string ServerUrl { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public override string ToString() => Name;
    }
}
