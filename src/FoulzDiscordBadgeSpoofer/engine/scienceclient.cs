using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed record ScienceGame(string Id, string Name, string Exe, long DurationMs);

public sealed class ScienceClient : IDisposable
{
    private const string ScUrl    = "https://discord.com/api/v9/science";
    private const string MeUrl    = "https://discord.com/api/v9/users/@me?with_analytics_token=true";
    private const string PropsUrl = "https://cordapi.dolfi.es/api/v2/properties/windows";
    private const string Ua       =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
      + "(KHTML, like Gecko) discord/1.0.9253 Chrome/148.0.7778.280 "
      + "Electron/42.7.1 Safari/537.36";
    private const string ClientVersion = "1.0.9253";
    private const int    BuildNumber   = 594031;
    private const int    NativeBuild   = 88414;

    private const long MinDurationMs       = 60_000;
    private const long MaxSessionMs        = 24 * 60 * 60 * 1000L;
    private const int  MaxSessionsPerBatch = 20;
    private const int  MaxSessionsPerRun   = 4000;

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(25) };
    private int _seq;

    private readonly record struct Session(ScienceGame Game, long DurationMs, long Start, long End);

    public ScienceClient()
    {
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", Ua);
    }

    public async Task<string> BuildSuperPropsAsync(string launchSig, string heartbeatId)
    {
        Dictionary<string, object?> props;
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Post, PropsUrl)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            };
            using var resp = await _http.SendAsync(req);
            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var propsElem = doc.RootElement.GetProperty("properties");
            props = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var p in propsElem.EnumerateObject())
                props[p.Name] = p.Value.ToString();
        }
        catch
        {
            props = LocalProps();
        }
        props["client_launch_id"]              = Guid.NewGuid().ToString();
        props["launch_signature"]               = launchSig;
        props["client_heartbeat_session_id"]    = heartbeatId;
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(props)));
    }

    private static Dictionary<string, object?> LocalProps() => new()
    {
        ["os"]                   = "Windows",
        ["browser"]              = "Discord Client",
        ["release_channel"]      = "stable",
        ["client_version"]       = ClientVersion,
        ["os_version"]           = "10.0.26200",
        ["os_arch"]              = "x64",
        ["app_arch"]             = "x64",
        ["system_locale"]        = "en-GB",
        ["has_client_mods"]      = false,
        ["browser_user_agent"]   = Ua,
        ["browser_version"]      = "42.7.1",
        ["os_sdk_version"]       = "26200",
        ["client_build_number"]  = BuildNumber,
        ["native_build_number"]  = NativeBuild,
        ["client_event_source"]  = null,
        ["client_app_state"]     = "focused",
    };

    public async Task<string> FetchAnalyticsTokenAsync(string authToken, string superProps)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, MeUrl);
        req.Headers.TryAddWithoutValidation("authorization", authToken);
        req.Headers.TryAddWithoutValidation("x-super-properties", superProps);
        using var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"auth rejected ({(int)resp.StatusCode})");
        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("analytics_token", out var el) || el.ValueKind != JsonValueKind.String)
            throw new InvalidOperationException("analytics_token not in response");
        return el.GetString()!;
    }

    private readonly Dictionary<string, string> _fingerprintCache = new(StringComparer.Ordinal);

    private string GenerateFingerprint(string userId, ScienceGame game)
    {
        var cacheKey = $"{userId}:{game.Id}";
        if (_fingerprintCache.TryGetValue(cacheKey, out var cached)) return cached;

        using var sha = System.Security.Cryptography.SHA256.Create();
        byte[] Hash(string s) => sha.ComputeHash(Encoding.UTF8.GetBytes(s));

        var seed     = $"{game.Id}:{game.Exe.ToLowerInvariant()}:{userId}";
        var hHeader  = Hash($"pe_header_{seed}");
        var hUuid    = Hash($"pe_guid_{seed}");
        var hSection = Hash($"pe_section_{seed}");
        var hCert    = Hash($"pe_cert_{seed}");
        var mask     = Hash($"{userId}https://discord.com/careers");

        var buf        = new byte[146];
        var sizeSeed   = (ulong)(((hHeader[0] << 16) | (hHeader[1] << 8) | hHeader[2]) + 8_388_608);
        var buildEpoch = (uint)(1_735_689_600 + ((hUuid[0] << 16) | (hUuid[1] << 8) | hUuid[2]));

        buf[0] = 1;
        buf[1] = 3;
        BitConverter.TryWriteBytes(buf.AsSpan(2, 8), sizeSeed);
        BitConverter.TryWriteBytes(buf.AsSpan(10, 4), buildEpoch);
        BitConverter.TryWriteBytes(buf.AsSpan(14, 4), (uint)sizeSeed);
        Array.Copy(hHeader, 0, buf, 18, 32);
        Array.Copy(hUuid, 0, buf, 50, 32);
        Array.Copy(hSection, 0, buf, 82, 32);
        Array.Copy(hCert, 0, buf, 114, 32);

        for (var i = 1; i < buf.Length; i++)
            buf[i] ^= mask[(i - 1) & 31];

        var fingerprint = Convert.ToBase64String(buf);
        _fingerprintCache[cacheKey] = fingerprint;
        return fingerprint;
    }

    private static string? ExtractUserId(string token)
    {
        try
        {
            var part   = token.Split('.')[0];
            var padded = part + new string('=', (4 - part.Length % 4) % 4);
            var bytes  = Convert.FromBase64String(padded.Replace('-', '+').Replace('_', '/'));
            return Encoding.UTF8.GetString(bytes);
        }
        catch { return null; }
    }

    private int NextSeq() => ++_seq;

    private static List<Session> ExpandSessions(IReadOnlyList<ScienceGame> games, long now)
    {
        var sessions = new List<Session>();
        foreach (var game in games)
        {
            var remaining = game.DurationMs;
            var cursor    = now;
            while (remaining > 0 && sessions.Count < MaxSessionsPerRun)
            {
                var chunk = Math.Min(remaining, MaxSessionMs);
                if (chunk < MinDurationMs) break;
                var end   = cursor;
                var start = end - chunk;
                sessions.Add(new Session(game, chunk, start, end));
                cursor     = start;
                remaining -= chunk;
            }
            if (sessions.Count >= MaxSessionsPerRun) break;
        }
        return sessions;
    }

    private object Heartbeat(ScienceGame g, long durMs, string sid, bool init, bool final,
                              long trackAt, long sendAt, string launchSig, string hbId) => new
    {
        type = "running_game_heartbeat",
        properties = new
        {
            client_track_timestamp       = trackAt,
            client_heartbeat_session_id  = hbId,
            event_sequence_number        = NextSeq(),
            game_id                      = g.Id,
            game_name                    = g.Name,
            game_metadata                = (object?)null,
            game_executable              = g.Exe,
            game_detection_enabled       = true,
            initial_heartbeat            = init,
            final_heartbeat              = final,
            game_session_id              = sid,
            duration_tracked_ms          = durMs,
            rtc_connection_id            = (object?)null,
            media_session_id             = (object?)null,
            launch_signature             = launchSig,
            client_app_state             = "focused",
            client_send_timestamp        = sendAt,
        }
    };

    private object Launch(ScienceGame g, long trackAt, long sendAt, string launchSig, string hbId, string? fingerprint)
    {
        var properties = new Dictionary<string, object?>
        {
            ["client_track_timestamp"]        = trackAt,
            ["client_heartbeat_session_id"]   = hbId,
            ["event_sequence_number"]         = NextSeq(),
            ["game"]                          = g.Name,
            ["game_id"]                       = g.Id,
            ["verified"]                      = true,
            ["elevated"]                      = false,
            ["is_launcher"]                   = false,
            ["game_platform"]                 = "desktop",
            ["detection_method"]              = "verified_game",
            ["is_overlay_enabled"]            = false,
            ["is_overlay_game_enabled"]       = true,
            ["is_overlay_game_source"]        = "OOP_DEFAULT_DATABASE",
            ["fullscreen_type"]               = "UNKNOWN",
            ["hardware_display_count"]        = 1,
            ["overlay_method"]                = "Disabled",
            ["activity_status_enabled"]       = true,
            ["activity_status_shared_guilds"] = Array.Empty<string>(),
            ["current_user_status"]           = "online",
            ["game_detection_enabled"]        = true,
            ["executable_path"]               = g.Exe,
            ["voice_channel_id"]              = null,
            ["voice_channel_type"]            = null,
            ["voice_channel_bitrate"]         = null,
            ["voice_channel_guild_id"]        = null,
            ["hidden_by_distributor"]         = false,
            ["game_metadata"]                 = null,
        };
        if (!string.IsNullOrEmpty(fingerprint))
            properties["executable_fingerprint"] = fingerprint;
        properties["client_performance_cpu"]    = null;
        properties["client_performance_memory"] = null;
        properties["cpu_core_count"]            = null;
        properties["accessibility_features"]    = 0;
        properties["rendered_locale"]           = "en-GB";
        properties["launch_signature"]          = launchSig;
        properties["client_rtc_state"]          = null;
        properties["client_app_state"]          = "focused";
        properties["client_send_timestamp"]     = sendAt;

        return new { type = "launch_game", properties };
    }

    private List<object> BuildSession(Session s, long sendAt, string launchSig, string hbId, string userId)
    {
        var sid         = Guid.NewGuid().ToString();
        var fingerprint = GenerateFingerprint(userId, s.Game);
        return new List<object>
        {
            Heartbeat(s.Game, 0, sid, true, false, s.Start, sendAt, launchSig, hbId),
            Launch(s.Game, s.End, sendAt, launchSig, hbId, fingerprint),
            Heartbeat(s.Game, s.DurationMs, sid, false, true, s.End, sendAt, launchSig, hbId),
        };
    }

    private async Task<int> PostBatchAsync(
        IReadOnlyList<object> events,
        string authToken, string cookie,
        string analyticsToken, string superProps)
    {
        var payload = JsonSerializer.Serialize(new { token = analyticsToken, events });
        var req = new HttpRequestMessage(HttpMethod.Post, ScUrl)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        req.Headers.TryAddWithoutValidation("authorization",       authToken);
        req.Headers.TryAddWithoutValidation("accept",              "*/*");
        req.Headers.TryAddWithoutValidation("accept-language",     "en-GB");
        req.Headers.TryAddWithoutValidation("origin",              "https://discord.com");
        req.Headers.TryAddWithoutValidation("referer",             "https://discord.com/channels/@me");
        req.Headers.TryAddWithoutValidation("x-debug-options",    "bugReporterEnabled");
        req.Headers.TryAddWithoutValidation("x-discord-locale",   "en-GB");
        req.Headers.TryAddWithoutValidation("x-discord-timezone", "Europe/Oslo");
        req.Headers.TryAddWithoutValidation("x-super-properties",  superProps);
        if (!string.IsNullOrWhiteSpace(cookie))
            req.Headers.TryAddWithoutValidation("cookie", cookie);
        try
        {
            using var resp = await _http.SendAsync(req);
            return (int)resp.StatusCode;
        }
        catch
        {
            return 0;
        }
    }

    public async Task ClaimAsync(
        string authToken,
        IReadOnlyList<string> cookieCandidates,
        IReadOnlyList<ScienceGame> games,
        ScienceState state,
        Action<string> log,
        Action<int, int> progress,
        CancellationToken cancel = default)
    {
        var hbId      = Guid.NewGuid().ToString();
        var launchSig = Guid.NewGuid().ToString();
        _seq = 0;

        log("building session...");
        var superProps = await BuildSuperPropsAsync(launchSig, hbId);
        var userId     = ExtractUserId(authToken) ?? string.Empty;

        string analyticsToken;
        if (!state.IsTokenStale)
        {
            analyticsToken = state.AnalyticsToken;
            log("token cached - ready");
        }
        else
        {
            log("fetching analytics token...");
            analyticsToken = await FetchAnalyticsTokenAsync(authToken, superProps);
            state.AnalyticsToken = analyticsToken;
            state.FetchedAt      = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            state.Save();
            log("token ready");
        }

        var totalGames = games.Select(g => g.Id).Distinct().Count();
        var sessions   = ExpandSessions(games, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

        if (sessions.Count == 0)
        {
            log("nothing to claim - durations too short");
            return;
        }

        var scheduledGames = sessions.Select(s => s.Game.Id).Distinct().Count();
        if (scheduledGames < totalGames)
            log($"heads up - the hours you asked for only fit {scheduledGames}/{totalGames} games into one run " +
                "(discord caps each session at 24h, long totals need several runs). run it again for the rest.");

        var total          = sessions.Count;
        var sent            = 0;
        var claimedGameIds  = new HashSet<string>();
        var cookieIndex     = 0;
        string CurrentCookie() =>
            cookieCandidates.Count > 0 ? cookieCandidates[Math.Min(cookieIndex, cookieCandidates.Count - 1)] : string.Empty;

        for (var i = 0; i < sessions.Count; i += MaxSessionsPerBatch)
        {
            cancel.ThrowIfCancellationRequested();
            var chunk  = sessions.Skip(i).Take(MaxSessionsPerBatch).ToList();
            var sendAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var events = new List<object>();
            foreach (var s in chunk)
                events.AddRange(BuildSession(s, sendAt, launchSig, hbId, userId));

            var status = await PostBatchAsync(events, authToken, CurrentCookie(), analyticsToken, superProps);
            var batch  = i / MaxSessionsPerBatch + 1;

            if (status is 403 or 503 && cookieIndex + 1 < cookieCandidates.Count)
            {
                cookieIndex++;
                log($"[{status}] trying a different cf_clearance candidate...");
                status = await PostBatchAsync(events, authToken, CurrentCookie(), analyticsToken, superProps);
            }

            if (status is 200 or 204)
            {
                sent += chunk.Count;
                foreach (var s in chunk) claimedGameIds.Add(s.Game.Id);
                log($"batch {batch} ok ({sent}/{total} sessions)");
            }
            else if (status is 401 or 403)
            {
                log($"[{status}] auth rejected - the discord token is wrong or stale, re-check it on the keys tab");
                break;
            }
            else if (status == 429)
            {
                log($"batch {batch} - rate limited, waiting a bit...");
                await Task.Delay(5000, cancel);
                var retry = await PostBatchAsync(events, authToken, CurrentCookie(), analyticsToken, superProps);
                if (retry is 200 or 204)
                {
                    sent += chunk.Count;
                    foreach (var s in chunk) claimedGameIds.Add(s.Game.Id);
                    log($"batch {batch} ok (retry) ({sent}/{total} sessions)");
                }
                else
                {
                    log($"batch {batch} still rate limited [{retry}]");
                }
            }
            else if (status == 0)
            {
                log($"batch {batch} - network error, retrying once...");
                await Task.Delay(2000, cancel);
                var retry = await PostBatchAsync(events, authToken, CurrentCookie(), analyticsToken, superProps);
                if (retry is 200 or 204)
                {
                    sent += chunk.Count;
                    foreach (var s in chunk) claimedGameIds.Add(s.Game.Id);
                    log($"batch {batch} ok (retry) ({sent}/{total} sessions)");
                }
                else
                {
                    log($"batch {batch} failed [{retry}]");
                }
            }
            else
            {
                log($"batch {batch} [{status}]");
            }

            progress(claimedGameIds.Count, totalGames);

            if (i + MaxSessionsPerBatch < sessions.Count)
                await Task.Delay(1000, cancel);
        }

        if (claimedGameIds.Count > 0) state.RecordUsed(claimedGameIds);
        log($"done - {claimedGameIds.Count}/{totalGames} games claimed ({sent}/{total} sessions sent)");
    }

    public void Dispose() => _http.Dispose();
}
