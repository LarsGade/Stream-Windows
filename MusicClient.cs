using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

/// <summary>Searches Internet Archive's open audio collection for complete, playable audio files.</summary>
public static class MusicClient
{
    private const int SearchResultLimit = 25;
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static async Task<IReadOnlyList<PlaylistItem>> SearchTracksAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return [];
        }

        var query = $"collection:opensource_audio AND mediatype:audio AND ({searchTerm.Trim()})";
        var requestUri = "https://archive.org/advancedsearch.php"
            + $"?q={Uri.EscapeDataString(query)}&fl[]=identifier&fl[]=title&fl[]=creator&rows={SearchResultLimit}&page=1&output=json";
        using var response = await HttpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("response", out var searchResponse)
            || !searchResponse.TryGetProperty("docs", out var documents)
            || documents.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var candidates = documents.EnumerateArray()
            .Select(CreateCandidate)
            .Where(candidate => candidate is not null)
            .Cast<MusicCandidate>()
            .ToList();
        var tracks = await Task.WhenAll(candidates.Select(candidate => ResolveTrackSafelyAsync(candidate, cancellationToken)));
        return tracks
            .Where(track => track is not null)
            .Cast<PlaylistItem>()
            .GroupBy(track => track.Url, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }

    private static MusicCandidate? CreateCandidate(JsonElement document)
    {
        if (!document.TryGetProperty("identifier", out var identifierElement))
        {
            return null;
        }

        var identifier = GetStringValue(identifierElement);
        if (string.IsNullOrWhiteSpace(identifier)) return null;
        var title = document.TryGetProperty("title", out var titleElement) ? GetStringValue(titleElement) : null;
        var creator = document.TryGetProperty("creator", out var creatorElement) ? GetStringValue(creatorElement) : null;
        return new MusicCandidate(identifier, title, creator);
    }

    private static async Task<PlaylistItem?> ResolveTrackSafelyAsync(MusicCandidate candidate, CancellationToken cancellationToken)
    {
        try
        {
            return await ResolveTrackAsync(candidate, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<PlaylistItem?> ResolveTrackAsync(MusicCandidate candidate, CancellationToken cancellationToken)
    {
        using var response = await HttpClient.GetAsync($"https://archive.org/metadata/{Uri.EscapeDataString(candidate.Identifier)}", cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("files", out var files) || files.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var file = files.EnumerateArray().FirstOrDefault(IsPlayableAudioFile);
        if (file.ValueKind != JsonValueKind.Object || !file.TryGetProperty("name", out var nameElement))
        {
            return null;
        }

        var fileName = GetStringValue(nameElement);
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        var title = candidate.Title ?? System.IO.Path.GetFileNameWithoutExtension(fileName);
        var displayName = string.IsNullOrWhiteSpace(candidate.Creator) ? title : $"{candidate.Creator} - {title}";
        var extension = System.IO.Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
        var url = $"https://archive.org/download/{Uri.EscapeDataString(candidate.Identifier)}/{Uri.EscapeDataString(fileName)}";
        return new PlaylistItem(displayName, url, PlaylistItemType.Music, StringComparer.Ordinal.GetHashCode(url), extension, CategoryName: "Internet Archive", SourceKey: "internet-archive");
    }

    private static bool IsPlayableAudioFile(JsonElement file)
    {
        if (file.ValueKind != JsonValueKind.Object || !file.TryGetProperty("name", out var nameElement)) return false;
        var name = GetStringValue(nameElement);
        return !string.IsNullOrWhiteSpace(name)
            && (name.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".m4a", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".flac", StringComparison.OrdinalIgnoreCase));
    }

    private static string? GetStringValue(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString()?.Trim();
        }

        if (element.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var firstString = element.EnumerateArray().FirstOrDefault(value => value.ValueKind == JsonValueKind.String);
        return firstString.ValueKind == JsonValueKind.String ? firstString.GetString()?.Trim() : null;
    }

    private sealed record MusicCandidate(string Identifier, string? Title, string? Creator);
}
