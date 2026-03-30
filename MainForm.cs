using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IPTVPlayer;

public sealed class MainForm : Form
{
    private readonly TextBox _serverUrlTextBox = new();
    private readonly TextBox _usernameTextBox = new();
    private readonly TextBox _passwordTextBox = new();
    private readonly Button _loadButton = new();
    private readonly ListBox _channelList = new();
    private readonly Label _statusLabel = new();
    private readonly VideoView _videoView = new();
    private readonly SplitContainer _contentSplitContainer = new();

    private readonly LibVLC _libVlc;
    private readonly MediaPlayer _mediaPlayer;

    private IReadOnlyList<PlaylistItem> _channels = Array.Empty<PlaylistItem>();

    public MainForm()
    {
        Text = "IPTV Player";
        Width = 1200;
        Height = 760;
        MinimumSize = new Size(900, 600);

        Core.Initialize();
        _libVlc = new LibVLC();
        _mediaPlayer = new MediaPlayer(_libVlc);

        BuildLayout();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(10)
        };

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 4,
            Padding = new Padding(0)
        };

        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));

        topPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        topPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        topPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        topPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        var serverLabel = new Label { Text = "Server URL:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var usernameLabel = new Label { Text = "Username:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var passwordLabel = new Label { Text = "Password:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

        _serverUrlTextBox.Dock = DockStyle.Fill;
        _serverUrlTextBox.PlaceholderText = "f.eks. http://example.com:8080";

        _usernameTextBox.Dock = DockStyle.Fill;
        _usernameTextBox.PlaceholderText = "Xtream username";

        _passwordTextBox.Dock = DockStyle.Fill;
        _passwordTextBox.PlaceholderText = "Xtream password";
        _passwordTextBox.UseSystemPasswordChar = true;

        _loadButton.Dock = DockStyle.Fill;
        _loadButton.Text = "Hent kanaler";
        _loadButton.Click += async (_, _) => await LoadChannelsAsync();

        var hint = new Label
        {
            Text = "Tip: Dobbeltklik på en kanal for at starte afspilning.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Text = "Klar";

        topPanel.Controls.Add(serverLabel, 0, 0);
        topPanel.Controls.Add(_serverUrlTextBox, 1, 0);
        topPanel.SetColumnSpan(_serverUrlTextBox, 3);

        topPanel.Controls.Add(usernameLabel, 0, 1);
        topPanel.Controls.Add(_usernameTextBox, 1, 1);

        topPanel.Controls.Add(passwordLabel, 0, 2);
        topPanel.Controls.Add(_passwordTextBox, 1, 2);
        topPanel.Controls.Add(_loadButton, 2, 1);
        topPanel.SetRowSpan(_loadButton, 2);
        topPanel.Controls.Add(hint, 3, 1);
        topPanel.SetRowSpan(hint, 2);

        topPanel.SetColumnSpan(_statusLabel, 4);
        topPanel.Controls.Add(_statusLabel, 0, 3);

        _contentSplitContainer.Dock = DockStyle.Fill;
        _contentSplitContainer.IsSplitterFixed = false;
        _contentSplitContainer.Panel1MinSize = 0;
        _contentSplitContainer.Panel2MinSize = 0;

        _channelList.Dock = DockStyle.Fill;
        _channelList.Font = new Font(Font.FontFamily, 10);
        _channelList.DoubleClick += (_, _) => PlaySelectedChannel();

        _videoView.Dock = DockStyle.Fill;
        _videoView.BackColor = Color.Black;
        _videoView.MediaPlayer = _mediaPlayer;

        _contentSplitContainer.Panel1.Controls.Add(_channelList);
        _contentSplitContainer.Panel2.Controls.Add(_videoView);

        root.Controls.Add(topPanel, 0, 0);
        root.Controls.Add(_contentSplitContainer, 0, 1);

        Controls.Add(root);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ConfigureSplitContainerLayout();
    }

    private void ConfigureSplitContainerLayout()
    {
        _contentSplitContainer.Panel1MinSize = 250;
        _contentSplitContainer.Panel2MinSize = 400;

        var desiredLeftWidth = 320;
        var maxLeftWidth = _contentSplitContainer.Width - _contentSplitContainer.Panel2MinSize;
        var safeLeftWidth = Math.Max(_contentSplitContainer.Panel1MinSize, Math.Min(desiredLeftWidth, maxLeftWidth));

        if (safeLeftWidth >= _contentSplitContainer.Panel1MinSize)
        {
            _contentSplitContainer.SplitterDistance = safeLeftWidth;
        }
    }

    private async Task LoadChannelsAsync()
    {
        var serverUrl = _serverUrlTextBox.Text.Trim();
        var username = _usernameTextBox.Text.Trim();
        var password = _passwordTextBox.Text.Trim();

        if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out _))
        {
            MessageBox.Show("Indtast en gyldig server URL.", "Ugyldig URL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Indtast både username og password.", "Manglende credentials", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            ToggleLoading(true);
            _statusLabel.Text = "Henter kanaler fra Xtream API...";

            _channels = await XtreamClient.LoadLiveChannelsAsync(serverUrl, username, password);

            _channelList.BeginUpdate();
            _channelList.Items.Clear();
            foreach (var channel in _channels)
            {
                _channelList.Items.Add(channel);
            }
            _channelList.EndUpdate();

            _statusLabel.Text = $"Hentet {_channels.Count} kanaler.";

            if (_channels.Count == 0)
            {
                MessageBox.Show("Ingen live-kanaler fundet for de credentials.", "Ingen kanaler", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "Fejl ved hentning.";
            MessageBox.Show($"Kunne ikke hente kanaler fra Xtream API.\n\n{ex.Message}", "Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            ToggleLoading(false);
        }
    }

    private void PlaySelectedChannel()
    {
        if (_channelList.SelectedItem is not PlaylistItem channel)
        {
            return;
        }

        try
        {
            using var media = new Media(_libVlc, new Uri(channel.Url));
            _mediaPlayer.Play(media);
            _statusLabel.Text = $"Afspiller: {channel.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Kunne ikke afspille kanal.\n\n{ex.Message}", "Afspilningsfejl", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ToggleLoading(bool isLoading)
    {
        _loadButton.Enabled = !isLoading;
        _serverUrlTextBox.Enabled = !isLoading;
        _usernameTextBox.Enabled = !isLoading;
        _passwordTextBox.Enabled = !isLoading;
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
}
