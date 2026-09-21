using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

/// <summary>Loads playable, openly available tracks from Audius' public discovery API.</summary>
public static class MusicClient
{
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static async Task<IReadOnlyList<PlaylistItem>> LoadTrendingTracksAsync(CancellationToken cancellationToken = default)
    {
        using var hostsResponse = await HttpClient.GetAsync("https://api.audius.co", cancellationToken);
        hostsResponse.EnsureSuccessStatusCode();
        var hosts = await JsonSerializer.DeserializeAsync<List<string>>(await hostsResponse.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken) ?? [];
        var host = hosts.FirstOrDefault(uri => Uri.TryCreate(uri, UriKind.Absolute, out _));
        if (host is null)
        {
            throw new InvalidOperationException("Audius returnerede ingen tilgængelig musikserver.");
        }

        var requestUri = $"{host.TrimEnd('/')}/v1/tracks/trending?limit=100";
        using var tracksResponse = await HttpClient.GetAsync(requestUri, cancellationToken);
        tracksResponse.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await tracksResponse.Content.ReadAsStreamAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("data", out var tracks) || tracks.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return tracks.EnumerateArray()
            .Select(track => CreateItem(host, track))
            .Where(item => item is not null)
            .Cast<PlaylistItem>()
            .GroupBy(item => item.ItemId)
            .Select(group => group.First())
            .ToList();
    }

    private static PlaylistItem? CreateItem(string host, JsonElement track)
    {
        if (!track.TryGetProperty("id", out var idElement) || !track.TryGetProperty("title", out var titleElement))
        {
            return null;
        }

        var trackId = idElement.GetString()?.Trim();
        var title = titleElement.GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(trackId) || string.IsNullOrWhiteSpace(title)) return null;
        var artist = track.TryGetProperty("user", out var user) && user.TryGetProperty("name", out var name)
            ? name.GetString()?.Trim()
            : null;
        var displayName = string.IsNullOrWhiteSpace(artist) ? title : $"{artist} - {title}";
        return new PlaylistItem(displayName, $"{host.TrimEnd('/')}/v1/tracks/{Uri.EscapeDataString(trackId)}/stream", PlaylistItemType.Music, StringComparer.Ordinal.GetHashCode(trackId), "mp3", CategoryName: "Audius", SourceKey: "audius");
    }
}
