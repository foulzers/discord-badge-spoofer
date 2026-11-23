using System.Net.Http;
using System.Text.Json;

namespace FoulzDiscordBadgeSpoofer.Engine;

public static class GameArt
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly Dictionary<string, string?> Cache = new();
    private static readonly object Gate = new();

    public static async System.Threading.Tasks.Task<string?> ResolveAsync(string applicationId)
    {
        if (string.IsNullOrWhiteSpace(applicationId)) return null;

        lock (Gate)
        {
            if (Cache.TryGetValue(applicationId, out var cached)) return cached;
        }

        string? url = null;
        try
        {
            var response = await Http.GetAsync(
                $"https://discord.com/api/v9/applications/public?application_ids[]={applicationId}");
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                url = ParseIcon(applicationId, body);
            }
        }
        catch
        {
            url = null;
        }

        lock (Gate)
        {
            Cache[applicationId] = url;
        }
        return url;
    }

    private static string? ParseIcon(string applicationId, string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            var app = root.ValueKind switch
            {
                JsonValueKind.Array when root.GetArrayLength() > 0 => root[0],
                JsonValueKind.Object => root,
                _ => default
            };

            if (app.ValueKind != JsonValueKind.Object) return null;
            if (!app.TryGetProperty("icon", out var icon) || icon.ValueKind != JsonValueKind.String)
                return null;

            var hash = icon.GetString();
            if (string.IsNullOrWhiteSpace(hash)) return null;
            return $"https://cdn.discordapp.com/app-icons/{applicationId}/{hash}.png";
        }
        catch
        {
            return null;
        }
    }
}
