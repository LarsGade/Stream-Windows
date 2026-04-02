using IPTVPlayer;
using System.Collections.ObjectModel;

namespace IPTVPlayer.Android;

public partial class MainPage : ContentPage
{
    private readonly ObservableCollection<PlaylistItem> _channels = [];
    private readonly ObservableCollection<PlaylistItem> _movies = [];
    private readonly ObservableCollection<PlaylistItem> _series = [];
    private CancellationTokenSource? _loadCancellation;

    public MainPage()
    {
        InitializeComponent();
        ChannelsView.ItemsSource = _channels;
        MoviesView.ItemsSource = _movies;
        SeriesView.ItemsSource = _series;
        RestoreCredentials();
    }

    private async void OnLoadClicked(object? sender, EventArgs e)
    {
        var server = ServerEntry.Text?.Trim();
        var username = UsernameEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Manglende data", "Du skal udfylde server, brugernavn og password.", "OK");
            return;
        }

        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();

        StatusLabel.Text = "Henter playliste...";

        try
        {
            SaveCredentials(server, username, password);
            var catalog = await XtreamClient.LoadCatalogAsync(server, username, password, _loadCancellation.Token);

            Rebind(_channels, catalog.LiveChannels);
            Rebind(_movies, catalog.Movies);
            Rebind(_series, catalog.Series);

            StatusLabel.Text = $"Klar: {_channels.Count} kanaler, {_movies.Count} film, {_series.Count} serier.";
        }
        catch (OperationCanceledException)
        {
            StatusLabel.Text = "Indlæsning stoppet.";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Fejl: {ex.Message}";
        }
    }

    private void OnStopClicked(object? sender, EventArgs e)
    {
        _loadCancellation?.Cancel();
        VideoPlayer.Source = null;
        StatusLabel.Text = "Afspilning stoppet.";
    }

    private void OnChannelSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PlaylistItem item)
        {
            return;
        }

        PlayItem(item);
    }

    private async void OnSeriesSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PlaylistItem seriesItem)
        {
            return;
        }

        var server = ServerEntry.Text?.Trim();
        var username = UsernameEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        try
        {
            StatusLabel.Text = "Finder første episode...";
            var episode = await XtreamClient.ResolveFirstSeriesEpisodeAsync(server, username, password, seriesItem);
            if (episode is null)
            {
                StatusLabel.Text = "Ingen episode fundet for serien.";
                return;
            }

            PlayItem(episode);
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Fejl ved serie-afspilning: {ex.Message}";
        }
    }

    private void PlayItem(PlaylistItem item)
    {
        VideoPlayer.Source = item.Url;
        StatusLabel.Text = $"Afspiller: {item.Name}";
    }

    private static void Rebind(ObservableCollection<PlaylistItem> target, IReadOnlyList<PlaylistItem> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }

    private void SaveCredentials(string server, string username, string password)
    {
        Preferences.Set("server", server);
        Preferences.Set("username", username);
        Preferences.Set("password", password);
    }

    private void RestoreCredentials()
    {
        ServerEntry.Text = Preferences.Get("server", string.Empty);
        UsernameEntry.Text = Preferences.Get("username", string.Empty);
        PasswordEntry.Text = Preferences.Get("password", string.Empty);
    }
}
