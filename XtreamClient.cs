using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

public sealed record XtreamCatalog(
    IReadOnlyList<PlaylistItem> LiveChannels,
    IReadOnlyList<PlaylistItem> Movies,
    IReadOnlyList<PlaylistItem> Series);

public sealed record XtreamCategory(string Id, string Name);

public static class XtreamClient
{
    public static async Task<DateTimeOffset?> GetPlaylistExpiryAsync(
        string serverUrl,
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}";

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var response = await httpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var auth = JsonSerializer.Deserialize<AuthResponse>(json, JsonOptions);
        if (auth?.UserInfo?.ExpDate is null || !long.TryParse(auth.UserInfo.ExpDate, out var expUnix))
        {
            return null;
        }

        return DateTimeOffset.FromUnixTimeSeconds(expUnix);
    }

    public static async Task<XtreamCatalog> LoadCatalogAsync(
        string serverUrl,
        string username,
        string password,
        IReadOnlyCollection<string>? liveCategoryIds = null,
        IReadOnlyCollection<string>? movieCategoryIds = null,
        IReadOnlyCollection<string>? seriesCategoryIds = null,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

        var liveCategoriesTask = LoadCategoryMapAsync(httpClient, baseUrl, username, password, "get_live_categories", "category_id", "category_name", cancellationToken);
        var movieCategoriesTask = LoadCategoryMapAsync(httpClient, baseUrl, username, password, "get_vod_categories", "category_id", "category_name", cancellationToken);
        var seriesCategoriesTask = LoadCategoryMapAsync(httpClient, baseUrl, username, password, "get_series_categories", "category_id", "category_name", cancellationToken);
        await Task.WhenAll(liveCategoriesTask, movieCategoriesTask, seriesCategoriesTask);
        var liveCategories = liveCategoriesTask.Result;
        var movieCategories = movieCategoriesTask.Result;
        var seriesCategories = seriesCategoriesTask.Result;

        var liveTask = LoadLiveAsync(httpClient, baseUrl, username, password, liveCategories, cancellationToken);
        var moviesTask = LoadMoviesAsync(httpClient, baseUrl, username, password, movieCategories, cancellationToken);
        var seriesTask = LoadSeriesAsync(httpClient, baseUrl, username, password, seriesCategories, cancellationToken);
        await Task.WhenAll(liveTask, moviesTask, seriesTask);
        var live = liveTask.Result;
        live = FilterByCategories(live, liveCategoryIds);
        var movies = moviesTask.Result;
        movies = FilterByCategories(movies, movieCategoryIds);
        var series = seriesTask.Result;
        series = FilterByCategories(series, seriesCategoryIds);

        return new XtreamCatalog(live, movies, series);
    }

    
    public static async Task<(IReadOnlyList<XtreamCategory> Live, IReadOnlyList<XtreamCategory> Movies, IReadOnlyList<XtreamCategory> Series)> LoadCategoriesAsync(
        string serverUrl,
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var live = await LoadCategoryMapAsync(httpClient, baseUrl, username, password, "get_live_categories", "category_id", "category_name", cancellationToken);
        var movies = await LoadCategoryMapAsync(httpClient, baseUrl, username, password, "get_vod_categories", "category_id", "category_name", cancellationToken);
        var series = await LoadCategoryMapAsync(httpClient, baseUrl, username, password, "get_series_categories", "category_id", "category_name", cancellationToken);
        return (ToCategories(live), ToCategories(movies), ToCategories(series));
    }

    private static IReadOnlyList<XtreamCategory> ToCategories(IReadOnlyDictionary<string, string> map)
        => map.Select(x => new XtreamCategory(x.Key, x.Value)).OrderBy(x => x.Name).ToList();

    private static IReadOnlyList<PlaylistItem> FilterByCategories(IReadOnlyList<PlaylistItem> items, IReadOnlyCollection<string>? allowedCategoryIds)
    {
        if (allowedCategoryIds is null || allowedCategoryIds.Count == 0)
        {
            return items;
        }

        var allowed = new HashSet<string>(allowedCategoryIds.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (allowed.Count == 0)
        {
            return items;
        }

        return items.Where(x => !string.IsNullOrWhiteSpace(x.CategoryId) && allowed.Contains(x.CategoryId!)).ToList();
    }
public static async Task<PlaylistItem?> ResolveFirstSeriesEpisodeAsync(
        string serverUrl,
        string username,
        string password,
        PlaylistItem seriesItem,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_series_info&series_id={seriesItem.ItemId}";

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var response = await httpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var info = JsonSerializer.Deserialize<SeriesInfoResponse>(json, JsonOptions);
        if (info?.Episodes is null || info.Episodes.Count == 0)
        {
            return null;
        }

        var firstEpisode = info.Episodes
            .OrderBy(kvp => kvp.Key)
            .SelectMany(kvp => kvp.Value)
            .FirstOrDefault(e => e.Id > 0);

        if (firstEpisode is null)
        {
            return null;
        }

        var extension = string.IsNullOrWhiteSpace(firstEpisode.ContainerExtension) ? "mp4" : firstEpisode.ContainerExtension!;
        var episodeUrl = $"{baseUrl}/series/{username}/{password}/{firstEpisode.Id}.{extension}";

        return new PlaylistItem(
            $"{seriesItem.Name} - {firstEpisode.Title ?? "Episode"}",
            episodeUrl,
            PlaylistItemType.Series,
            firstEpisode.Id,
            extension);
    }

    public static async Task<IReadOnlyList<PlaylistItem>> ResolveSeriesEpisodesAsync(
        string serverUrl,
        string username,
        string password,
        PlaylistItem seriesItem,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_series_info&series_id={seriesItem.ItemId}";

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var response = await httpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var info = JsonSerializer.Deserialize<SeriesInfoResponse>(json, JsonOptions);
        if (info?.Episodes is null || info.Episodes.Count == 0)
        {
            return [];
        }

        return info.Episodes
            .OrderBy(kvp =>
            {
                return int.TryParse(kvp.Key, out var season) ? season : int.MaxValue;
            })
            .SelectMany(kvp => kvp.Value.Select((episode, index) => new { Season = kvp.Key, Episode = episode, Index = index }))
            .Where(x => x.Episode.Id > 0)
            .Select(x =>
            {
                var extension = string.IsNullOrWhiteSpace(x.Episode.ContainerExtension) ? "mp4" : x.Episode.ContainerExtension!;
                var code = $"S{x.Season}E{x.Index + 1:00}";
                var title = string.IsNullOrWhiteSpace(x.Episode.Title)
                    ? code
                    : $"{code} - {x.Episode.Title!}";
                return new PlaylistItem(
                    $"{seriesItem.Name} - {title}",
                    $"{baseUrl}/series/{username}/{password}/{x.Episode.Id}.{extension}",
                    PlaylistItemType.Series,
                    x.Episode.Id,
                    extension);
            })
            .ToList();
    }

    public static async Task<IReadOnlyDictionary<string, IReadOnlyList<PlaylistItem>>> ResolveSeriesSeasonsAsync(
        string serverUrl,
        string username,
        string password,
        PlaylistItem seriesItem,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_series_info&series_id={seriesItem.ItemId}";

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var response = await httpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var info = JsonSerializer.Deserialize<SeriesInfoResponse>(json, JsonOptions);
        if (info?.Episodes is null || info.Episodes.Count == 0)
        {
            return new Dictionary<string, IReadOnlyList<PlaylistItem>>();
        }

        var result = new Dictionary<string, IReadOnlyList<PlaylistItem>>();
        foreach (var pair in info.Episodes.OrderBy(x =>
                 int.TryParse(x.Key, out var seasonNumber) ? seasonNumber : int.MaxValue))
        {
            var seasonKey = int.TryParse(pair.Key, out var numericSeason) ? $"S{numericSeason:00}" : $"S{pair.Key}";
            var episodes = pair.Value
                .Where(x => x.Id > 0)
                .Select((episode, index) =>
                {
                    var extension = string.IsNullOrWhiteSpace(episode.ContainerExtension) ? "mp4" : episode.ContainerExtension!;
                    var code = $"{seasonKey}E{index + 1:00}";
                    var title = string.IsNullOrWhiteSpace(episode.Title) ? code : $"{code} - {episode.Title}";
                    return new PlaylistItem(
                        $"{seriesItem.Name} - {title}",
                        $"{baseUrl}/series/{username}/{password}/{episode.Id}.{extension}",
                        PlaylistItemType.Series,
                        episode.Id,
                        extension);
                })
                .ToList();
            result[seasonKey] = episodes;
        }

        return result;
    }

    private static async Task<IReadOnlyDictionary<string, string>> LoadCategoryMapAsync(
        HttpClient client,
        string baseUrl,
        string username,
        string password,
        string action,
        string idProperty,
        string nameProperty,
        CancellationToken ct)
    {
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action={action}";
        using var response = await client.GetAsync(apiUrl, ct);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(ct);

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty(idProperty, out var idEl))
            {
                continue;
            }

            var id = idEl.GetString();
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var name = item.TryGetProperty(nameProperty, out var nameEl)
                ? nameEl.GetString()
                : null;
            result[id] = string.IsNullOrWhiteSpace(name) ? "Ukendt" : name!;
        }

        return result;
    }

    private static async Task<IReadOnlyList<PlaylistItem>> LoadLiveAsync(HttpClient client, string baseUrl, string username, string password, IReadOnlyDictionary<string, string> categories, CancellationToken ct)
    {
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_live_streams";
        using var response = await client.GetAsync(apiUrl, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var streams = JsonSerializer.Deserialize<List<LiveDto>>(json, JsonOptions) ?? [];

        return streams
            .Where(s => s.StreamId > 0)
            .Select(s => new PlaylistItem(
                string.IsNullOrWhiteSpace(s.Name) ? $"Kanal {s.StreamId}" : s.Name!,
                $"{baseUrl}/live/{username}/{password}/{s.StreamId}.ts",
                PlaylistItemType.Live,
                s.StreamId,
                "ts",
                s.EpgChannelId,
                s.CategoryId,
                ResolveCategoryName(categories, s.CategoryId)))
            .OrderBy(s => s.Name)
            .ToList();
    }

    private static async Task<IReadOnlyList<PlaylistItem>> LoadMoviesAsync(HttpClient client, string baseUrl, string username, string password, IReadOnlyDictionary<string, string> categories, CancellationToken ct)
    {
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_vod_streams";
        using var response = await client.GetAsync(apiUrl, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var streams = JsonSerializer.Deserialize<List<MovieDto>>(json, JsonOptions) ?? [];

        return streams
            .Where(s => s.StreamId > 0)
            .Select(s =>
            {
                var ext = string.IsNullOrWhiteSpace(s.ContainerExtension) ? "mp4" : s.ContainerExtension!;
                return new PlaylistItem(
                    string.IsNullOrWhiteSpace(s.Name) ? $"Film {s.StreamId}" : s.Name!,
                    $"{baseUrl}/movie/{username}/{password}/{s.StreamId}.{ext}",
                    PlaylistItemType.Movie,
                    s.StreamId,
                    ext,
                    null,
                    s.CategoryId,
                    ResolveCategoryName(categories, s.CategoryId));
            })
            .OrderBy(s => s.Name)
            .ToList();
    }

    private static async Task<IReadOnlyList<PlaylistItem>> LoadSeriesAsync(HttpClient client, string baseUrl, string username, string password, IReadOnlyDictionary<string, string> categories, CancellationToken ct)
    {
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_series";
        using var response = await client.GetAsync(apiUrl, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var streams = JsonSerializer.Deserialize<List<SeriesDto>>(json, JsonOptions) ?? [];

        return streams
            .Where(s => s.SeriesId > 0)
            .Select(s => new PlaylistItem(
                string.IsNullOrWhiteSpace(s.Name) ? $"Serie {s.SeriesId}" : s.Name!,
                string.Empty,
                PlaylistItemType.Series,
                s.SeriesId,
                null,
                null,
                s.CategoryId,
                ResolveCategoryName(categories, s.CategoryId)))
            .OrderBy(s => s.Name)
            .ToList();
    }

    private static string ResolveCategoryName(IReadOnlyDictionary<string, string> categories, string? categoryId)
    {
        if (!string.IsNullOrWhiteSpace(categoryId) && categories.TryGetValue(categoryId, out var name) && !string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return "Ukendt";
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private sealed class LiveDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("stream_id")] public int StreamId { get; set; }
        [JsonPropertyName("epg_channel_id")] public string? EpgChannelId { get; set; }
        [JsonPropertyName("category_id")] public string? CategoryId { get; set; }
    }

    private sealed class MovieDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("stream_id")] public int StreamId { get; set; }
        [JsonPropertyName("container_extension")] public string? ContainerExtension { get; set; }
        [JsonPropertyName("category_id")] public string? CategoryId { get; set; }
    }

    private sealed class SeriesDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("series_id")] public int SeriesId { get; set; }
        [JsonPropertyName("category_id")] public string? CategoryId { get; set; }
    }

    private sealed class SeriesInfoResponse
    {
        [JsonPropertyName("episodes")]
        public Dictionary<string, List<SeriesEpisode>>? Episodes { get; set; }
    }

    private sealed class AuthResponse
    {
        [JsonPropertyName("user_info")]
        public UserInfoDto? UserInfo { get; set; }
    }

    private sealed class UserInfoDto
    {
        [JsonPropertyName("exp_date")]
        public string? ExpDate { get; set; }
    }

    private sealed class SeriesEpisode
    {
        [JsonPropertyName("id")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int Id { get; set; }
        [JsonPropertyName("title")] public string? Title { get; set; }
        [JsonPropertyName("container_extension")] public string? ContainerExtension { get; set; }
    }
}
