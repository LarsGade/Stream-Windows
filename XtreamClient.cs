using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

public static class XtreamClient
{
    public static async Task<IReadOnlyList<PlaylistItem>> LoadLiveChannelsAsync(
        string serverUrl,
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = serverUrl.Trim().TrimEnd('/');
        var apiUrl = $"{baseUrl}/player_api.php?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&action=get_live_streams";

        using var httpClient = new HttpClient();
        using var response = await httpClient.GetAsync(apiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var streams = JsonSerializer.Deserialize<List<XtreamLiveStream>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<XtreamLiveStream>();

        var channels = streams
            .Where(s => s.StreamId > 0)
            .Select(s => new PlaylistItem(
                string.IsNullOrWhiteSpace(s.Name) ? $"Kanal {s.StreamId}" : s.Name!,
                $"{baseUrl}/live/{username}/{password}/{s.StreamId}.ts"))
            .ToList();

        return channels;
    }

    private sealed class XtreamLiveStream
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("stream_id")]
        public int StreamId { get; set; }
    }
}
