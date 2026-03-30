using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace IPTVPlayer;

public static class M3UParser
{
    public static async Task<IReadOnlyList<PlaylistItem>> LoadFromUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        using var httpClient = new HttpClient();
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return Parse(content);
    }

    public static IReadOnlyList<PlaylistItem> Parse(string m3uContent)
    {
        var items = new List<PlaylistItem>();
        using var reader = new StringReader(m3uContent);

        string? line;
        string? currentName = null;

        while ((line = reader.ReadLine()) is not null)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (trimmed.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
            {
                var commaIndex = trimmed.IndexOf(',');
                currentName = commaIndex >= 0 && commaIndex < trimmed.Length - 1
                    ? trimmed[(commaIndex + 1)..].Trim()
                    : "Ukendt kanal";
                continue;
            }

            if (trimmed.StartsWith('#'))
            {
                continue;
            }

            var channelName = string.IsNullOrWhiteSpace(currentName)
                ? $"Kanal {items.Count + 1}"
                : currentName;

            items.Add(new PlaylistItem(channelName, trimmed));
            currentName = null;
        }

        return items;
    }
}
