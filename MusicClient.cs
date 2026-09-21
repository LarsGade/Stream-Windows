using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

/// <summary>Searches the public iTunes music catalogue for playable previews.</summary>
public static class MusicClient
{
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static async Task<IReadOnlyList<PlaylistItem>> SearchTracksAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return [];
        }

        var requestUri = $"https://itunes.apple.com/search?term={Uri.EscapeDataString(searchTerm.Trim())}&country=DK&media=music&entity=song&limit=200";
        using var response = await HttpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return results.EnumerateArray()
            .Select(CreateItem)
            .Where(item => item is not null)
            .Cast<PlaylistItem>()
            .GroupBy(item => item.ItemId)
            .Select(group => group.First())
            .ToList();
    }

    private static PlaylistItem? CreateItem(JsonElement track)
    {
        if (!track.TryGetProperty("trackId", out var idElement)
            || !idElement.TryGetInt32(out var id)
            || !track.TryGetProperty("trackName", out var titleElement)
            || !track.TryGetProperty("previewUrl", out var previewElement))
        {
            return null;
        }

        var title = titleElement.GetString()?.Trim();
        var previewUrl = previewElement.GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(previewUrl))
        {
            return null;
        }

        var artist = track.TryGetProperty("artistName", out var artistElement) ? artistElement.GetString()?.Trim() : null;
        var displayName = string.IsNullOrWhiteSpace(artist) ? title : $"{artist} - {title}";
        return new PlaylistItem(displayName, previewUrl, PlaylistItemType.Music, id, "m4a", CategoryName: "iTunes", SourceKey: "itunes");
    }
}
