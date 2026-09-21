using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace IPTVPlayer;

/// <summary>Spotify's documented Authorization Code flow for installed apps, using PKCE and a loopback redirect.</summary>
internal sealed class SpotifyOAuth
{
    internal const string RedirectUri = "http://127.0.0.1:43817/spotify/callback";
    private const string AuthorizeEndpoint = "https://accounts.spotify.com/authorize";
    private const string TokenEndpoint = "https://accounts.spotify.com/api/token";
    private const string SearchEndpoint = "https://api.spotify.com/v1/search";
    private static readonly HttpClient Client = new();

    public async Task<SpotifyToken> SignInAsync(string clientId, CancellationToken cancellationToken)
    {
        var verifier = CreateVerifier();
        var state = CreateRandomUrlSafeValue();
        var challenge = CreateChallenge(verifier);
        var authorizeUri = $"{AuthorizeEndpoint}?response_type=code&client_id={Uri.EscapeDataString(clientId)}&redirect_uri={Uri.EscapeDataString(RedirectUri)}&code_challenge_method=S256&code_challenge={Uri.EscapeDataString(challenge)}&state={Uri.EscapeDataString(state)}&scope={Uri.EscapeDataString("user-read-private user-read-email streaming")}";

        using var listener = new HttpListener();
        listener.Prefixes.Add("http://127.0.0.1:43817/spotify/");
        listener.Start();
        Process.Start(new ProcessStartInfo(authorizeUri) { UseShellExecute = true });

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        var context = await listener.GetContextAsync().WaitAsync(timeout.Token);
        var query = context.Request.QueryString;
        var code = query["code"];
        var returnedState = query["state"];
        var error = query["error"];
        var responseHtml = string.IsNullOrWhiteSpace(code) || !string.Equals(state, returnedState, StringComparison.Ordinal)
            ? "<html><body><h2>Spotify-login blev ikke gennemført.</h2><p>Du kan lukke dette vindue.</p></body></html>"
            : "<html><body><h2>Spotify-login gennemført.</h2><p>Du kan lukke dette vindue og vende tilbage til Stream.</p></body></html>";
        var responseBytes = Encoding.UTF8.GetBytes(responseHtml);
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = responseBytes.Length;
        await context.Response.OutputStream.WriteAsync(responseBytes, cancellationToken);
        context.Response.Close();

        if (!string.IsNullOrWhiteSpace(error)) throw new InvalidOperationException($"Spotify afviste login: {error}.");
        if (string.IsNullOrWhiteSpace(code) || !string.Equals(state, returnedState, StringComparison.Ordinal))
            throw new InvalidOperationException("Spotify-login kunne ikke valideres. Prøv igen.");

        return await RequestTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code", ["code"] = code, ["redirect_uri"] = RedirectUri,
            ["client_id"] = clientId, ["code_verifier"] = verifier
        }, cancellationToken);
    }

    public async Task<SpotifyToken> RefreshAsync(string clientId, string refreshToken, CancellationToken cancellationToken)
    {
        var token = await RequestTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token", ["refresh_token"] = refreshToken, ["client_id"] = clientId
        }, cancellationToken);
        return string.IsNullOrWhiteSpace(token.RefreshToken) ? token with { RefreshToken = refreshToken } : token;
    }

    public async Task<IReadOnlyList<SpotifyTrack>> SearchTracksAsync(string accessToken, string term, CancellationToken cancellationToken)
    {
        // Spotify's current Search API accepts at most 10 items per request.
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{SearchEndpoint}?q={Uri.EscapeDataString(term)}&type=track&limit=10");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await Client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new SpotifyApiException(response.StatusCode, "Spotify-søgning fejlede: " + await response.Content.ReadAsStringAsync(cancellationToken));
        }
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.RootElement.GetProperty("tracks").GetProperty("items").EnumerateArray().Select(item => new SpotifyTrack(
            item.GetProperty("id").GetString() ?? string.Empty,
            item.GetProperty("name").GetString() ?? string.Empty,
            string.Join(", ", item.GetProperty("artists").EnumerateArray().Select(artist => artist.GetProperty("name").GetString())),
            item.TryGetProperty("album", out var album) ? album.GetProperty("name").GetString() ?? string.Empty : string.Empty)).Where(track => !string.IsNullOrWhiteSpace(track.Id)).ToList();
    }

    private static async Task<SpotifyToken> RequestTokenAsync(Dictionary<string, string> values, CancellationToken cancellationToken)
    {
        using var response = await Client.PostAsync(TokenEndpoint, new FormUrlEncodedContent(values), cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Spotify-token kunne ikke hentes: " + body);
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        return new SpotifyToken(root.GetProperty("access_token").GetString() ?? string.Empty,
            root.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : null,
            DateTimeOffset.UtcNow.AddSeconds(root.TryGetProperty("expires_in", out var expiry) ? expiry.GetInt32() : 3600));
    }

    private static string CreateVerifier() => CreateRandomUrlSafeValue(64);
    private static string CreateRandomUrlSafeValue(int byteCount = 32) => Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteCount)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static string CreateChallenge(string verifier) => Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

internal sealed record SpotifyToken(string AccessToken, string? RefreshToken, DateTimeOffset ExpiresAtUtc);
internal sealed class SpotifyApiException(System.Net.HttpStatusCode statusCode, string message) : Exception(message)
{
    public System.Net.HttpStatusCode StatusCode { get; } = statusCode;
}
internal sealed record SpotifyTrack(string Id, string Name, string Artists, string Album)
{
    public override string ToString() => $"{Artists} - {Name}";
}
