using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IPTVPlayer;

internal enum DebridMediaType { Movie, Series }

internal sealed record DebridTitle(string Id, string Name, DebridMediaType Type)
{
    public override string ToString() => Name;
}

internal sealed record DebridStream(string Scraper, string Title, string Quality, string Url, bool IsCached, int Seeders)
{
    public override string ToString() => $"[{Scraper}] {Quality}  {Title}";
}

internal sealed record DebridSubtitle(string Language, string Url)
{
    public override string ToString() => $"OpenSubtitles – {Language}";
}

internal sealed record DebridEpisode(string Id, string Name, int Season, int Episode)
{
    public override string ToString() => Name;
}

internal sealed class DebridClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<bool> ValidateRealDebridKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.real-debrid.com/rest/1.0/user");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<IReadOnlyList<DebridTitle>> SearchTitlesAsync(string query, DebridMediaType type, CancellationToken cancellationToken = default)
    {
        var kind = type == DebridMediaType.Movie ? "movie" : "series";
        var url = $"https://v3-cinemeta.strem.io/catalog/{kind}/top/search={Uri.EscapeDataString(query)}.json";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var catalog = await JsonSerializer.DeserializeAsync<CatalogResponse>(stream, JsonOptions, cancellationToken);
        return catalog?.Metas?
            .Where(item => !string.IsNullOrWhiteSpace(item.Id) && !string.IsNullOrWhiteSpace(item.Name))
            .Select(item => new DebridTitle(item.Id!, item.Name!, type)).ToList() ?? [];
    }

    public async Task<IReadOnlyList<DebridEpisode>> GetEpisodesAsync(DebridTitle title, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"https://v3-cinemeta.strem.io/meta/series/{Uri.EscapeDataString(title.Id)}.json", cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<MetaResponse>(stream, JsonOptions, cancellationToken);
        return payload?.Meta?.Videos?.Where(video => video.Season > 0 && video.Episode > 0)
            .Select(video => new DebridEpisode(video.Id ?? $"{title.Id}:{video.Season}:{video.Episode}",
                video.Name ?? $"Sæson {video.Season}, episode {video.Episode}", video.Season, video.Episode)).ToList() ?? [];
    }

    public async Task<IReadOnlyList<DebridStream>> GetStreamsAsync(
        DebridTitle title, int season, int episode, string apiKey, IEnumerable<string> scrapers,
        CancellationToken cancellationToken = default)
    {
        var kind = title.Type == DebridMediaType.Movie ? "movie" : "series";
        var id = title.Type == DebridMediaType.Movie ? title.Id : $"{title.Id}:{season}:{episode}";
        var tasks = scrapers.Select(scraper => GetScraperStreamsAsync(scraper, kind, id, apiKey, cancellationToken));
        var results = await Task.WhenAll(tasks);
        return results.SelectMany(result => result).ToList();
    }

    private async Task<IReadOnlyList<DebridStream>> GetScraperStreamsAsync(
        string scraper, string kind, string id, string apiKey, CancellationToken cancellationToken)
    {
        var root = scraper switch
        {
            "Torrentio" => $"https://torrentio.strem.fun/realdebrid={Uri.EscapeDataString(apiKey)}/stream",
            "Comet" => $"https://comet.elfhosted.com/realdebrid={Uri.EscapeDataString(apiKey)}/stream",
            "MediaFusion" => $"https://mediafusion.elfhosted.com/realdebrid={Uri.EscapeDataString(apiKey)}/stream",
            "Stremthru Torz" => $"https://stremthru.13377001.xyz/stremio/torz/realdebrid={Uri.EscapeDataString(apiKey)}/stream",
            _ => throw new ArgumentOutOfRangeException(nameof(scraper))
        };

        try
        {
            using var response = await httpClient.GetAsync($"{root}/{kind}/{Uri.EscapeDataString(id)}.json", cancellationToken);
            if (!response.IsSuccessStatusCode) return [];
            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<StreamResponse>(content, JsonOptions, cancellationToken);
            return payload?.Streams?
                .Where(item => !string.IsNullOrWhiteSpace(item.Url))
                .Select(item =>
                {
                    var display = string.Join(" ", new[] { item.Title, item.Name }.Where(value => !string.IsNullOrWhiteSpace(value)));
                    var cached = display.Contains("cached", StringComparison.OrdinalIgnoreCase)
                        || display.Contains("⚡", StringComparison.OrdinalIgnoreCase)
                        || display.Contains("RD+", StringComparison.OrdinalIgnoreCase);
                    return new DebridStream(scraper, display, DetectQuality(display), item.Url!, cached, DetectSeeders(display));
                }).ToList() ?? [];
        }
        catch (HttpRequestException) { return []; }
        catch (JsonException) { return []; }
    }

    public async Task<IReadOnlyList<DebridSubtitle>> GetOpenSubtitlesAsync(
        DebridTitle title, int season, int episode, CancellationToken cancellationToken = default)
    {
        var kind = title.Type == DebridMediaType.Movie ? "movie" : "series";
        var id = title.Type == DebridMediaType.Movie ? title.Id : $"{title.Id}:{season}:{episode}";
        try
        {
            using var response = await httpClient.GetAsync(
                $"https://opensubtitles-v3.strem.io/subtitles/{kind}/{Uri.EscapeDataString(id)}.json", cancellationToken);
            if (!response.IsSuccessStatusCode) return [];
            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<SubtitleResponse>(content, JsonOptions, cancellationToken);
            return payload?.Subtitles?.Where(item => !string.IsNullOrWhiteSpace(item.Url))
                .Select(item => new DebridSubtitle(item.Lang ?? "Ukendt", item.Url!)).ToList() ?? [];
        }
        catch (HttpRequestException) { return []; }
        catch (JsonException) { return []; }
    }

    private static string DetectQuality(string value)
    {
        var match = Regex.Match(value, @"(?<!\d)(2160p|4K|1080p|720p|480p)(?!\d)", RegexOptions.IgnoreCase);
        return match.Success ? match.Value.ToUpperInvariant().Replace("2160P", "4K") : "Ukendt kvalitet";
    }

    private static int DetectSeeders(string value)
    {
        var match = Regex.Match(value, @"(?:👤|seeders?|seeds?|S:)\s*(\d+)", RegexOptions.IgnoreCase);
        return match.Success && int.TryParse(match.Groups[1].Value, out var seeders) ? seeders : 0;
    }

    private sealed class CatalogResponse { public List<CatalogItem>? Metas { get; set; } }
    private sealed class CatalogItem { public string? Id { get; set; } public string? Name { get; set; } }
    private sealed class MetaResponse { public MetaItem? Meta { get; set; } }
    private sealed class MetaItem { public List<VideoItem>? Videos { get; set; } }
    private sealed class VideoItem { public string? Id { get; set; } public string? Name { get; set; } public int Season { get; set; } public int Episode { get; set; } }
    private sealed class StreamResponse { public List<StreamItem>? Streams { get; set; } }
    private sealed class StreamItem { public string? Name { get; set; } public string? Title { get; set; } public string? Url { get; set; } }
    private sealed class SubtitleResponse { public List<SubtitleItem>? Subtitles { get; set; } }
    private sealed class SubtitleItem { public string? Lang { get; set; } public string? Url { get; set; } }
}
