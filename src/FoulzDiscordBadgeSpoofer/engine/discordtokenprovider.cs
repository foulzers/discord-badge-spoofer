using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace FoulzDiscordBadgeSpoofer.Engine;

public static partial class DiscordTokenProvider
{
    [GeneratedRegex(@"[A-Za-z0-9_-]{20,30}\.[A-Za-z0-9_-]{6}\.[A-Za-z0-9_-]{27,40}")]
    private static partial Regex TokenPattern();

    public static int? SelectedProcessId { get; set; }

    public static bool IsManualMode { get; set; }

    private static readonly HttpClient ValidationHttp = new() { Timeout = TimeSpan.FromSeconds(10) };

    static DiscordTokenProvider()
    {
        ValidationHttp.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
    }

    private static string? _cachedToken;
    private static DateTime _cachedAt;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(2);

    public static async Task<string?> FindTokenAsync(CancellationToken ct = default)
    {

        var pinned = ScienceState.Load().DiscordToken;
        if (!string.IsNullOrEmpty(pinned)) return pinned;

        if (_cachedToken is not null && DateTime.UtcNow - _cachedAt < CacheTtl)
            return _cachedToken;

        var candidates = await Task.Run(() =>
        {
            var list = new List<string>(DiscordCookieProvider.DecryptTokensFromLevelDb());
            foreach (var t in FindAllTokensFromLevelDb())
                if (!list.Contains(t)) list.Add(t);
            return DiscordCookieProvider.DropPrefixDuplicates(list);
        }, ct);

        foreach (var candidate in candidates)
        {
            if (await IsValidAsync(candidate, ct)) return Cache(candidate);
        }

        var memCandidates = await Task.Run(DiscordCookieProvider.GetTokenCandidates, ct);
        foreach (var t in memCandidates)
            if (!candidates.Contains(t)) candidates.Add(t);
        candidates = DiscordCookieProvider.DropPrefixDuplicates(candidates);

        foreach (var candidate in memCandidates)
        {
            if (await IsValidAsync(candidate, ct)) return Cache(candidate);
        }

        return null;
    }

    private static string Cache(string token)
    {
        _cachedToken = token;
        _cachedAt    = DateTime.UtcNow;
        return token;
    }

    public static Task<bool> ValidateTokenAsync(string token, CancellationToken ct = default) =>
        IsValidAsync(token, ct);

    private static async Task<bool> IsValidAsync(string token, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://discord.com/api/v9/users/@me");
            request.Headers.TryAddWithoutValidation("Authorization", token);
            using var response = await ValidationHttp.SendAsync(request, ct);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public static List<string> GetAllTokenCandidates()
    {
        var result = new List<string>(DiscordCookieProvider.DecryptTokensFromLevelDb());
        foreach (var t in DiscordCookieProvider.GetTokenCandidates())
            if (!result.Contains(t)) result.Add(t);
        foreach (var t in FindAllTokensFromLevelDb())
            if (!result.Contains(t)) result.Add(t);
        return DiscordCookieProvider.DropPrefixDuplicates(result);
    }

    public static List<string> FindAllTokensFromLevelDb()
    {
        var found     = new List<string>();
        var directory = AppPaths.DiscordLevelDb;
        if (!Directory.Exists(directory)) return found;

        var files = Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)
            .Where(f => f.EndsWith(".ldb", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".log", StringComparison.OrdinalIgnoreCase));

        foreach (var file in files)
        {
            byte[] blob;
            try { blob = File.ReadAllBytes(file); }
            catch { continue; }

            var text = System.Text.Encoding.ASCII.GetString(blob);
            foreach (Match match in TokenPattern().Matches(text))
            {
                var candidate = match.Value;
                if (candidate.Split('.').Length != 3) continue;
                if (candidate.Length < 50 || candidate.Length > 90) continue;
                if (!found.Contains(candidate)) found.Add(candidate);
            }
        }

        return found;
    }

    public static bool DiscordIsRunning()
    {
        var processes = System.Diagnostics.Process.GetProcessesByName("Discord");
        var alive = processes.Length > 0;
        foreach (var process in processes) process.Dispose();
        return alive;
    }

    public record DiscordProcess(int Id, string Name, string Title);

    public static IReadOnlyList<DiscordProcess> GetDiscordProcesses()
    {
        var list = new List<DiscordProcess>();
        foreach (var process in System.Diagnostics.Process.GetProcessesByName("Discord"))
        {
            try
            {

                if (process.MainWindowHandle == IntPtr.Zero) continue;
                list.Add(new DiscordProcess(process.Id, process.ProcessName,
                    process.MainWindowTitle ?? string.Empty));
            }
            finally
            {
                process.Dispose();
            }
        }
        return list;
    }
}
