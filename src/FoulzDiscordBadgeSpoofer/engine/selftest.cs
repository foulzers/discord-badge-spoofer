using System.Diagnostics;
using System.IO;
using System.Text;

namespace FoulzDiscordBadgeSpoofer.Engine;

public static class SelfTest
{
    public static async Task<int> Run()
    {
        var report = new StringBuilder();
        void Say(string line) => report.AppendLine($"[{DateTime.Now:HH:mm:ss}] {line}");

        try
        {
            AppPaths.EnsureDirectories();
            Say($"catalog loaded: {GameCatalog.Count:N0} games with win32 executables");
            Say("embedded resources: " + string.Join(", ",
                System.Reflection.Assembly.GetExecutingAssembly()
                    .GetManifestResourceNames()
                    .Where(n => !n.EndsWith("games.json"))));

            var rotation = GameCatalog.BuildRotation(5);
            Say($"rotation head: {string.Join(", ", rotation.Select(g => g.Name))}");

            var valorant = GameCatalog.All.FirstOrDefault(g => g.Name.Equals("VALORANT", StringComparison.OrdinalIgnoreCase));
            if (valorant is null)
            {
                Say("VALORANT missing from catalog");
            }
            else
            {
                var host = new DummyGameHost();
                host.EnsureRuntime();
                Say($"runtime extracted to {host.RuntimeDirectory}");

                var staged = host.Stage(valorant);
                Say($"staged: {staged}");

                if (staged is not null)
                {
                    var watcher = new DetectionWatcher();
                    var process = host.Launch(staged, valorant.Name);
                    Say($"launched pid {process?.Id}");

                    var detected = string.Empty;
                    var deadline = DateTime.UtcNow.AddSeconds(20);
                    while (DateTime.UtcNow < deadline && detected.Length == 0)
                    {
                        Thread.Sleep(500);
                        var visible = watcher.Poll();
                        if (!string.IsNullOrEmpty(visible)) detected = visible;
                    }

                    Say(detected.Length > 0
                        ? $"DETECTION CONFIRMED: discord sees {detected}"
                        : "no detection seen in 20 seconds");

                    host.Stop(process);
                }
            }

            var api = new DiscordApiClient();
            var authenticated = await api.TryAuthenticateAsync();
            Say($"discord token found: {authenticated}");
            if (authenticated)
            {
                var user = await api.FetchCurrentUserAsync();
                Say(user is null ? "profile fetch failed" : $"profile: {user.DisplayName} ({user.Id})");
                var profile = await api.FetchProfileAsync(user!.Id);
                Say(profile is null ? $"badges fetch failed: {api.LastError}" : $"badges: {profile.Badges.Count}");
            }
            api.Dispose();

            var presence = new IpcPresence();
            var connected = await presence.ConnectAsync("700136079562375258");
            Say($"ipc presence connected: {connected}  err={presence.LastError}");
            if (connected) await presence.SetActivityAsync("700136079562375258", "Foulz self test");
            presence.Dispose();
        }
        catch (Exception exception)
        {
            Say($"EXCEPTION: {exception}");
        }

        var path = Path.Combine(AppPaths.LogRoot, "selftest.txt");
        File.WriteAllText(path, report.ToString());
        return 0;
    }
}
