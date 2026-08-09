using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

public sealed record XtreamCatalog(
    IReadOnlyList<PlaylistItem> LiveChannels,
    IReadOnlyList<PlaylistItem> Movies,
    IReadOnlyList<PlaylistItem> Series,
    IReadOnlyList<PlaylistItem> RadioStations);

public static class XtreamClient
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = Timeout.InfiniteTimeSpan };

    public static async Task<DateTimeOffset?> GetPlaylistExpiryAsync(
        string serverUrl,
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}";

        using var response = await SharedHttpClient.GetAsync(apiUrl, cancellationToken);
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
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');

        var liveCategoriesTask = LoadCategoryMapAsync(baseUrl, username, password, "get_live_categories", "category_id", "category_name", cancellationToken);
        var movieCategoriesTask = LoadCategoryMapAsync(baseUrl, username, password, "get_vod_categories", "category_id", "category_name", cancellationToken);
        var seriesCategoriesTask = LoadCategoryMapAsync(baseUrl, username, password, "get_series_categories", "category_id", "category_name", cancellationToken);
        var liveStreamsTask = LoadJsonListAsync<LiveDto>(baseUrl, username, password, "get_live_streams", cancellationToken);
        var movieStreamsTask = LoadJsonListAsync<MovieDto>(baseUrl, username, password, "get_vod_streams", cancellationToken);
        var seriesStreamsTask = LoadJsonListAsync<SeriesDto>(baseUrl, username, password, "get_series", cancellationToken);
        var radioCategoriesTask = LoadOptionalCategoryMapAsync(baseUrl, username, password, "get_radio_categories", cancellationToken);
        var radioStreamsTask = LoadOptionalJsonListAsync<LiveDto>(baseUrl, username, password, "get_radio_streams", cancellationToken);

        await Task.WhenAll(liveCategoriesTask, movieCategoriesTask, seriesCategoriesTask, liveStreamsTask, movieStreamsTask, seriesStreamsTask, radioCategoriesTask, radioStreamsTask);

        var radioStreamIds = radioStreamsTask.Result.Select(stream => stream.StreamId).ToHashSet();
        var radioFromLive = liveStreamsTask.Result.Where(stream => IsRadioStream(stream, liveCategoriesTask.Result)).ToList();
        radioStreamIds.UnionWith(radioFromLive.Select(stream => stream.StreamId));
        var live = BuildLive(baseUrl, username, password,
            liveStreamsTask.Result.Where(stream => !radioStreamIds.Contains(stream.StreamId)).ToList(), liveCategoriesTask.Result);
        var allRadioStreams = radioStreamsTask.Result
            .Concat(radioFromLive)
            .GroupBy(stream => stream.StreamId)
            .Select(group => group.First())
            .ToList();
        var radioCategories = radioCategoriesTask.Result.Count > 0 ? radioCategoriesTask.Result : liveCategoriesTask.Result;
        var radio = BuildRadio(baseUrl, username, password, allRadioStreams, radioCategories);
        var movies = BuildMovies(baseUrl, username, password, movieStreamsTask.Result, movieCategoriesTask.Result);
        var series = BuildSeries(seriesStreamsTask.Result, seriesCategoriesTask.Result);

        return new XtreamCatalog(live, movies, series, radio);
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

        using var response = await SharedHttpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var info = DeserializeSeriesInfoResponse(json);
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

        using var response = await SharedHttpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var info = DeserializeSeriesInfoResponse(json);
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
                var title = FormatEpisodeTitle(code, x.Episode.Title);
                return new PlaylistItem(
                    FormatEpisodeDisplayName(seriesItem.Name, title, includeSeriesName: true),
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

        using var response = await SharedHttpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var info = DeserializeSeriesInfoResponse(json);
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
                    var title = FormatEpisodeTitle(code, episode.Title);
                    return new PlaylistItem(
                        FormatEpisodeDisplayName(seriesItem.Name, title, includeSeriesName: false),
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

    private static SeriesInfoResponse? DeserializeSeriesInfoResponse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("episodes", out var episodesElement))
            {
                return new SeriesInfoResponse { Episodes = [] };
            }

            var episodes = new Dictionary<string, List<SeriesEpisode>>(StringComparer.OrdinalIgnoreCase);
            if (episodesElement.ValueKind == JsonValueKind.Array)
            {
                episodes["1"] = ParseSeriesEpisodeCollection(episodesElement);
            }
            else if (episodesElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var seasonProperty in episodesElement.EnumerateObject())
                {
                    var seasonEpisodes = ParseSeriesEpisodeCollection(seasonProperty.Value);
                    if (seasonEpisodes.Count > 0)
                    {
                        episodes[seasonProperty.Name] = seasonEpisodes;
                    }
                }
            }

            return new SeriesInfoResponse { Episodes = episodes };
        }
        catch (JsonException)
        {
            return new SeriesInfoResponse { Episodes = [] };
        }
    }

    private static List<SeriesEpisode> ParseSeriesEpisodeCollection(JsonElement collectionElement)
    {
        var episodes = new List<SeriesEpisode>();
        IEnumerable<JsonElement> episodeElements = collectionElement.ValueKind switch
        {
            JsonValueKind.Array => collectionElement.EnumerateArray(),
            JsonValueKind.Object => collectionElement.EnumerateObject().Select(property => property.Value),
            _ => Enumerable.Empty<JsonElement>()
        };

        foreach (var episodeElement in episodeElements)
        {
            if (episodeElement.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            episodes.Add(new SeriesEpisode
            {
                Id = GetIntProperty(episodeElement, "id"),
                Title = GetStringProperty(episodeElement, "title"),
                ContainerExtension = GetStringProperty(episodeElement, "container_extension")
            });
        }

        return episodes;
    }

    private static int GetIntProperty(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return 0;
        }

        return property.ValueKind switch
        {
            JsonValueKind.Number when property.TryGetInt32(out var value) => value,
            JsonValueKind.String when int.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) => value,
            _ => 0
        };
    }

    private static string? GetStringProperty(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => null
        };
    }

    private static string FormatEpisodeTitle(string code, string? episodeTitle)
    {
        var trimmedTitle = episodeTitle?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedTitle))
        {
            return code;
        }

        return ContainsEpisodeCode(trimmedTitle, code)
            ? trimmedTitle
            : $"{code} - {trimmedTitle}";
    }

    private static bool ContainsEpisodeCode(string title, string code)
    {
        var match = Regex.Match(code, @"^S(?<season>\d+)E(?<episode>\d+)$", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return title.Contains(code, StringComparison.CurrentCultureIgnoreCase);
        }

        var season = int.Parse(match.Groups["season"].Value, CultureInfo.InvariantCulture);
        var episode = int.Parse(match.Groups["episode"].Value, CultureInfo.InvariantCulture);
        return Regex.IsMatch(
            title,
            $@"(?<![A-Z0-9])S0*{season}E0*{episode}(?!\d)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string FormatEpisodeDisplayName(string seriesName, string title, bool includeSeriesName)
    {
        var trimmedSeriesName = seriesName.Trim();
        var trimmedTitle = title.Trim();
        if (!includeSeriesName || string.IsNullOrWhiteSpace(trimmedSeriesName))
        {
            return trimmedTitle;
        }

        return trimmedTitle.StartsWith(trimmedSeriesName, StringComparison.CurrentCultureIgnoreCase)
            ? trimmedTitle
            : $"{trimmedSeriesName} - {trimmedTitle}";
    }

    private static async Task<IReadOnlyDictionary<string, string>> LoadCategoryMapAsync(
        string baseUrl,
        string username,
        string password,
        string action,
        string idProperty,
        string nameProperty,
        CancellationToken ct)
    {
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action={action}";
        using var response = await SharedHttpClient.GetAsync(apiUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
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

    private static async Task<List<T>> LoadJsonListAsync<T>(
        string baseUrl,
        string username,
        string password,
        string action,
        CancellationToken ct)
    {
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action={action}";
        using var response = await SharedHttpClient.GetAsync(apiUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, ct) ?? [];
    }

    private static async Task<List<T>> LoadOptionalJsonListAsync<T>(
        string baseUrl, string username, string password, string action, CancellationToken ct)
    {
        try
        {
            return await LoadJsonListAsync<T>(baseUrl, username, password, action, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static async Task<IReadOnlyDictionary<string, string>> LoadOptionalCategoryMapAsync(
        string baseUrl, string username, string password, string action, CancellationToken ct)
    {
        try
        {
            return await LoadCategoryMapAsync(baseUrl, username, password, action, "category_id", "category_name", ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }

    private static IReadOnlyList<PlaylistItem> BuildLive(string baseUrl, string username, string password, IReadOnlyList<LiveDto> streams, IReadOnlyDictionary<string, string> categories)
    {
        var result = new List<PlaylistItem>(streams.Count);
        foreach (var s in streams)
        {
            if (s.StreamId <= 0)
            {
                continue;
            }

            result.Add(new PlaylistItem(
                string.IsNullOrWhiteSpace(s.Name) ? $"Kanal {s.StreamId}" : s.Name!,
                $"{baseUrl}/live/{username}/{password}/{s.StreamId}.ts",
                PlaylistItemType.Live,
                s.StreamId,
                "ts",
                s.EpgChannelId,
                s.CategoryId,
                ResolveCategoryName(categories, s.CategoryId),
                LogoUrl: s.StreamIcon));
        }

        result.Sort(ComparePlaylistItemsByName);
        return result;
    }

    private static IReadOnlyList<PlaylistItem> BuildRadio(string baseUrl, string username, string password, IReadOnlyList<LiveDto> streams, IReadOnlyDictionary<string, string> categories)
    {
        var result = streams
            .Where(stream => stream.StreamId > 0)
            .Select(stream => new PlaylistItem(
                string.IsNullOrWhiteSpace(stream.Name) ? $"Radiostation {stream.StreamId}" : stream.Name!,
                $"{baseUrl}/radio/{username}/{password}/{stream.StreamId}.mp3",
                PlaylistItemType.Radio,
                stream.StreamId,
                "mp3",
                CategoryId: stream.CategoryId,
                CategoryName: ResolveCategoryName(categories, stream.CategoryId),
                LogoUrl: stream.StreamIcon))
            .ToList();
        result.Sort(ComparePlaylistItemsByName);
        return result;
    }

    private static bool IsRadioStream(LiveDto stream, IReadOnlyDictionary<string, string> categories)
    {
        if (stream.StreamType?.Contains("radio", StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        var categoryName = ResolveCategoryName(categories, stream.CategoryId);
        return categoryName.Contains("radio", StringComparison.OrdinalIgnoreCase)
            || categoryName.Contains("radiostation", StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<PlaylistItem> BuildMovies(string baseUrl, string username, string password, IReadOnlyList<MovieDto> streams, IReadOnlyDictionary<string, string> categories)
    {
        var result = new List<PlaylistItem>(streams.Count);
        foreach (var s in streams)
        {
            if (s.StreamId <= 0)
            {
                continue;
            }

            var ext = string.IsNullOrWhiteSpace(s.ContainerExtension) ? "mp4" : s.ContainerExtension!;
            result.Add(new PlaylistItem(
                string.IsNullOrWhiteSpace(s.Name) ? $"Film {s.StreamId}" : s.Name!,
                $"{baseUrl}/movie/{username}/{password}/{s.StreamId}.{ext}",
                PlaylistItemType.Movie,
                s.StreamId,
                ext,
                null,
                s.CategoryId,
                ResolveCategoryName(categories, s.CategoryId)));
        }

        result.Sort(ComparePlaylistItemsByName);
        return result;
    }

    private static IReadOnlyList<PlaylistItem> BuildSeries(IReadOnlyList<SeriesDto> streams, IReadOnlyDictionary<string, string> categories)
    {
        var result = new List<PlaylistItem>(streams.Count);
        foreach (var s in streams)
        {
            if (s.SeriesId <= 0)
            {
                continue;
            }

            result.Add(new PlaylistItem(
                string.IsNullOrWhiteSpace(s.Name) ? $"Serie {s.SeriesId}" : s.Name!,
                string.Empty,
                PlaylistItemType.Series,
                s.SeriesId,
                null,
                null,
                s.CategoryId,
                ResolveCategoryName(categories, s.CategoryId)));
        }

        result.Sort(ComparePlaylistItemsByName);
        return result;
    }

    private static int ComparePlaylistItemsByName(PlaylistItem left, PlaylistItem right)
    {
        return StringComparer.CurrentCultureIgnoreCase.Compare(left.Name, right.Name);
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
        [JsonPropertyName("stream_icon")] public string? StreamIcon { get; set; }
        [JsonPropertyName("stream_type")] public string? StreamType { get; set; }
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
