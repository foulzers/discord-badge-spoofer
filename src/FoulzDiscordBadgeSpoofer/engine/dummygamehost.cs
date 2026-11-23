using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed class DummyGameHost
{
    private static readonly Regex InvalidName = new("[<>:\"/\\\\|?*\\x00-\\x1f]", RegexOptions.Compiled);
    private readonly Dictionary<string, string> _staged = new();
    private string _runtimeDirectory = string.Empty;
    private bool _extracted;

    public string RuntimeDirectory => _runtimeDirectory;

    public void EnsureRuntime()
    {
        if (_extracted) return;
        AppPaths.EnsureDirectories();

        var runtime = Path.Combine(AppPaths.StagingRoot, "runtime");
        Directory.CreateDirectory(runtime);

        var resources = new (string Resource, string File)[]
        {
            ("FoulzDiscordBadgeSpoofer.assets.dummygame.exe", "DummyGame.exe"),
            ("FoulzDiscordBadgeSpoofer.assets.dummygame.dll", "DummyGame.dll"),
            ("FoulzDiscordBadgeSpoofer.assets.dummygame.deps.json", "DummyGame.deps.json"),
            ("FoulzDiscordBadgeSpoofer.assets.dummygame.runtimeconfig.json", "DummyGame.runtimeconfig.json")
        };

        foreach (var (resource, fileName) in resources)
        {
            var target = Path.Combine(runtime, fileName);
            if (!File.Exists(target))
            {
                AppPaths.ExtractEmbedded(resource, target);
            }
        }

        _runtimeDirectory = runtime;
        _extracted = true;
    }

    public string? Stage(GameEntry game)
    {
        var executable = game.Preferred;
        if (executable is null) return null;

        var fileName = Sanitize(executable.FileName);
        if (fileName.Length == 0) return null;

        var folder = Sanitize(executable.Folder);
        var key = $"{game.Id}/{folder}/{fileName}";
        if (_staged.TryGetValue(key, out var cached) && File.Exists(cached)) return cached;

        EnsureRuntime();

        var directory = Path.Combine(AppPaths.StagingRoot, game.Id);
        if (folder.Length > 0) directory = Path.Combine(directory, folder);
        Directory.CreateDirectory(directory);

        var target = Path.Combine(directory, fileName);
        if (!File.Exists(target))
        {
            File.Copy(Path.Combine(_runtimeDirectory, "DummyGame.exe"), target, true);
            foreach (var sidecar in new[] { "DummyGame.dll", "DummyGame.deps.json", "DummyGame.runtimeconfig.json" })
            {
                var source = Path.Combine(_runtimeDirectory, sidecar);
                if (File.Exists(source))
                {
                    File.Copy(source, Path.Combine(directory, sidecar), true);
                }
            }
        }

        _staged[key] = target;
        return target;
    }

    public Process? Launch(string executablePath, string displayName)
    {
        try
        {
            var info = new ProcessStartInfo(executablePath)
            {
                Arguments = $"\"{displayName}\"",
                WorkingDirectory = Path.GetDirectoryName(executablePath) ?? AppPaths.StagingRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            return Process.Start(info);
        }
        catch
        {
            return null;
        }
    }

    public void Stop(Process? process)
    {
        if (process is null) return;
        try
        {
            if (!process.HasExited)
            {
                process.Kill(true);
                process.WaitForExit(4000);
            }
        }
        catch
        {
        }
        finally
        {
            process.Dispose();
        }
    }

    public void ClearStaging()
    {
        try
        {
            if (Directory.Exists(AppPaths.StagingRoot))
            {
                Directory.Delete(AppPaths.StagingRoot, true);
            }
        }
        catch
        {
        }
        _staged.Clear();
    }

    private static string Sanitize(string name)
    {
        var cleaned = name.Replace(">", string.Empty);
        cleaned = InvalidName.Replace(cleaned, "_");
        cleaned = cleaned.Trim('.', ' ');
        return cleaned;
    }
}

public sealed class DetectionWatcher
{
    private long _offset;

    public DetectionWatcher()
    {
        try
        {
            if (File.Exists(AppPaths.DiscordRendererLog))
            {
                _offset = new FileInfo(AppPaths.DiscordRendererLog).Length;
            }
        }
        catch
        {
        }
    }

    public string? Poll()
    {
        try
        {
            if (!File.Exists(AppPaths.DiscordRendererLog)) return null;
            using var stream = new FileStream(AppPaths.DiscordRendererLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length <= _offset) return null;
            stream.Seek(_offset, SeekOrigin.Begin);
            using var reader = new StreamReader(stream);
            var chunk = reader.ReadToEnd();
            _offset = stream.Position;

            string? found = null;
            foreach (var line in chunk.Split('\n'))
            {
                var index = line.IndexOf("visibleGame=", StringComparison.Ordinal);
                if (index < 0) continue;
                var tail = line[(index + 12)..].Trim();
                var end = tail.IndexOf(' ');
                found = end > 0 ? tail[..end] : tail;
            }

            return found;
        }
        catch
        {
            return null;
        }
    }
}
