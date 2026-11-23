using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed class DiscordApiClient : IDisposable
{
    private readonly HttpClient _http;
    private string? _token;

    public bool IsAuthenticated => !string.IsNullOrEmpty(_token);

    public string? LastError { get; private set; }

    public DiscordApiClient()
    {
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(25)
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<bool> TryAuthenticateAsync(CancellationToken cancellation = default)
    {
        var token = await DiscordTokenProvider.FindTokenAsync(cancellation);
        if (string.IsNullOrEmpty(token)) return false;
        _token = token;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(token);

        var cookie = await DiscordCookieProvider.TryGetCfClearanceAsync();
        _http.DefaultRequestHeaders.Remove("Cookie");
        if (!string.IsNullOrEmpty(cookie))
            _http.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", $"cf_clearance={cookie}");

        return true;
    }

    public async Task<DiscordUser?> FetchCurrentUserAsync(CancellationToken cancellation = default)
    {
        if (!await EnsureAuthAsync(cancellation)) return null;
        try
        {
            using var response = await _http.GetAsync("https://discord.com/api/v9/users/@me", cancellation);
            var body = await response.Content.ReadAsStringAsync(cancellation);
            if (!response.IsSuccessStatusCode)
            {
                LastError = $"{(int)response.StatusCode} {response.StatusCode} - {body[..Math.Min(body.Length, 200)]}";
                return null;
            }
            return JsonSerializer.Deserialize<DiscordUser>(body);
        }
        catch (Exception exception)
        {
            LastError = exception.Message;
            return null;
        }
    }

    public async Task<DiscordProfile?> FetchProfileAsync(string userId, CancellationToken cancellation = default)
    {
        if (!await EnsureAuthAsync(cancellation)) return null;
        try
        {
            var json = await _http.GetStringAsync(
                $"https://discord.com/api/v9/users/{userId}/profile", cancellation);
            return JsonSerializer.Deserialize<DiscordProfile>(json);
        }
        catch (Exception exception)
        {
            LastError = exception.Message;
            return null;
        }
    }

    public async Task<bool?> FetchShowCurrentGameAsync(CancellationToken cancellation = default)
    {
        if (!await EnsureAuthAsync(cancellation)) return null;
        try
        {
            var json = await _http.GetStringAsync("https://discord.com/api/v9/users/@me/settings", cancellation);
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("show_current_game", out var value) &&
                value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                return value.GetBoolean();
            }
        }
        catch
        {
        }
        return null;
    }

    public async Task<bool> ShowCurrentGameAsync(bool enabled, CancellationToken cancellation = default)
    {
        if (!await EnsureAuthAsync(cancellation)) return false;
        try
        {
            var payload = $"{{\"show_current_game\":{(enabled ? "true" : "false")}}}";
            using var content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
            using var response = await _http.PatchAsync("https://discord.com/api/v9/users/@me/settings", content, cancellation);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public static string AvatarUrl(DiscordUser user)
    {
        if (string.IsNullOrEmpty(user.Avatar)) return string.Empty;
        return $"https://cdn.discordapp.com/avatars/{user.Id}/{user.Avatar}.png?size=256";
    }

    public static string BannerUrl(DiscordUser user)
    {
        if (string.IsNullOrEmpty(user.Banner)) return string.Empty;
        return $"https://cdn.discordapp.com/banners/{user.Id}/{user.Banner}.png?size=512";
    }

    private async Task<bool> EnsureAuthAsync(CancellationToken cancellation)
    {
        if (!string.IsNullOrEmpty(_token)) return true;
        return await TryAuthenticateAsync(cancellation);
    }

    public void Dispose() => _http.Dispose();
}
