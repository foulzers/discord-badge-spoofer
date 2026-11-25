using System.IO;
using System.Text.Json;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed class ScienceState
{
    private static readonly string FilePath = Path.Combine(AppPaths.LocalRoot, "smart_state.json");
    private const long MaxAgeSeconds = 12 * 3600;

    public string AnalyticsToken { get; set; } = string.Empty;

    public string DiscordToken { get; set; } = string.Empty;

    public string PinnedCfClearance { get; set; } = string.Empty;
    public long FetchedAt { get; set; }
    public List<string> UsedGames { get; set; } = new();

    public string ExecutableFingerprint { get; set; } = string.Empty;
    public string FingerprintUserId { get; set; } = string.Empty;

    public bool IsTokenStale =>
        string.IsNullOrEmpty(AnalyticsToken) ||
        DateTimeOffset.UtcNow.ToUnixTimeSeconds() - FetchedAt > MaxAgeSeconds;

    private string _loadedDiscordToken = string.Empty;
    private string _loadedPinnedCfClearance = string.Empty;
    private string _loadedFingerprint = string.Empty;

    public static ScienceState Load()
    {
        var state = LoadRaw();
        state._loadedDiscordToken      = state.DiscordToken;
        state._loadedPinnedCfClearance = state.PinnedCfClearance;
        state._loadedFingerprint       = state.ExecutableFingerprint;
        return state;
    }

    private static ScienceState LoadRaw()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<ScienceState>(File.ReadAllText(FilePath, System.Text.Encoding.UTF8))
                       ?? new ScienceState();
        }
        catch { }
        return new ScienceState();
    }

    public void Save()
    {
        try
        {

            var onDisk = LoadRaw();
            if (DiscordToken == _loadedDiscordToken) DiscordToken = onDisk.DiscordToken;
            if (PinnedCfClearance == _loadedPinnedCfClearance) PinnedCfClearance = onDisk.PinnedCfClearance;
            if (ExecutableFingerprint == _loadedFingerprint)
            {
                ExecutableFingerprint = onDisk.ExecutableFingerprint;
                FingerprintUserId     = onDisk.FingerprintUserId;
            }
            _loadedDiscordToken      = DiscordToken;
            _loadedPinnedCfClearance = PinnedCfClearance;
            _loadedFingerprint       = ExecutableFingerprint;

            AppPaths.EnsureDirectories();
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }),
                System.Text.Encoding.UTF8);
        }
        catch { }
    }

    public void RecordUsed(IEnumerable<string> ids)
    {
        var seen = new HashSet<string>(UsedGames);
        foreach (var id in ids) seen.Add(id);
        UsedGames = seen.TakeLast(20_000).ToList();
        Save();
    }
}
