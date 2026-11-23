using System.Diagnostics;
using System.IO;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed record FarmSummary(int GamesPlayed, int GamesDetected, TimeSpan Elapsed, bool Cancelled);

public sealed record FarmOptions
{
    public int TargetGames { get; init; } = 60;
    public int DwellSeconds { get; init; } = 5;
    public bool PublishPresence { get; init; } = true;
    public bool WaitUntilSeen { get; init; }
    public int FallbackSeconds { get; init; } = 5;
    public HashSet<string>? SkipIds { get; init; }
}

public sealed class FarmEngine
{
    private readonly DummyGameHost _host = new();
    private readonly DetectionWatcher _watcher = new();
    private readonly IpcPresence _presence = new();
    private readonly Stopwatch _clock = new();

    private CancellationTokenSource? _cancellation;
    private Task? _worker;
    private int _played;
    private int _detected;
    private string? _currentName;

    public event Action<string>? Log;
    public event Action<GameEntry, int, int>? GameStarted;
    public event Action<string?>? DetectionChanged;
    public event Action<int, int>? ProgressChanged;
    public event Action<bool>? RunningChanged;
    public event Action<FarmSummary>? Completed;
    public event Action<GameEntry>? GameFinished;
    public event Action<string?>? ArtChanged;

    public bool IsRunning { get; private set; }

    public bool PublishPresence { get; set; } = true;

    public bool IsFakeRun { get; private set; }

    public int GamesPlayed => _played;

    public int GamesDetected => _detected;

    public string? CurrentGame => _currentName;

    public bool Start(FarmOptions options)
    {
        if (IsRunning) return false;

        PublishPresence = options.PublishPresence;
        IsFakeRun = false;
        _played = 0;
        _detected = 0;
        _clock.Restart();
        _cancellation = new CancellationTokenSource();
        IsRunning = true;
        RunningChanged?.Invoke(true);

        var token = _cancellation.Token;
        _worker = Task.Run(() => Run(options, token), token);
        return true;
    }

    public bool StartFake(GameEntry game, bool publishPresence)
    {
        if (IsRunning) return false;

        PublishPresence = publishPresence;
        IsFakeRun = true;
        _played = 0;
        _detected = 0;
        _clock.Restart();
        _cancellation = new CancellationTokenSource();
        IsRunning = true;
        RunningChanged?.Invoke(true);

        var token = _cancellation.Token;
        _worker = Task.Run(() => RunFake(game, token), token);
        return true;
    }

    public void Stop()
    {
        if (!IsRunning) return;
        _cancellation?.Cancel();
    }

    private async Task Run(FarmOptions options, CancellationToken token)
    {
        var cancelled = false;

        try
        {
            AppPaths.EnsureDirectories();
            _host.EnsureRuntime();
            _watcher.Poll();

            var rotation = GameCatalog.BuildRotation(options.TargetGames);
            if (options.SkipIds is { Count: > 0 } skip)
            {
                var before = rotation.Count;
                rotation = rotation.Where(g => !skip.Contains(g.Id)).ToList();
                if (before > rotation.Count)
                    Log?.Invoke($"skipped {before - rotation.Count} already-played games");
            }

            Stats.Sessions++;
            Log?.Invoke(rotation.Count > 0
                ? $"rotation ready - {rotation.Count} games queued from {GameCatalog.Count:N0} detectable titles"
                : "rotation is empty - every queued game has already been played");
            Log?.Invoke($"discord desktop detected: {(DiscordTokenProvider.DiscordIsRunning() ? "running" : "not running")}");

            foreach (var game in rotation)
            {
                if (token.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                var executable = _host.Stage(game);
                if (executable is null)
                {
                    Log?.Invoke($"skipped {game.Name} - no usable executable");
                    continue;
                }

                _currentName = game.Name;
                GameStarted?.Invoke(game, _played, rotation.Count);

                var process = _host.Launch(executable, game.Name);
                if (process is null)
                {
                    Log?.Invoke($"failed to launch {game.Name}");
                    continue;
                }

                await ApplyPresenceAsync(game, $"Playing {game.Name}");
                Log?.Invoke($"running {game.Name} - {Path.GetFileName(executable)}");

                var seen = false;
                var capSeconds = options.WaitUntilSeen
                    ? Math.Max(1, options.FallbackSeconds)
                    : Math.Max(1, options.DwellSeconds);
                var deadline = DateTime.UtcNow.AddSeconds(capSeconds);

                while (DateTime.UtcNow < deadline && !token.IsCancellationRequested)
                {
                    Thread.Sleep(600);
                    var visible = _watcher.Poll();
                    if (!string.IsNullOrEmpty(visible) && !seen)
                    {
                        seen = true;
                        _detected++;
                        Stats.GamesDetected++;
                        DetectionChanged?.Invoke(visible);
                        Log?.Invoke($"discord detects: {visible}");
                    }

                    if (options.WaitUntilSeen && seen) break;
                }

                if (options.WaitUntilSeen && !seen)
                    Log?.Invoke($"discord didn't confirm {game.Name} - held {capSeconds}s fallback");

                _host.Stop(process);

                _played++;
                Stats.GamesPlayed++;
                GameFinished?.Invoke(game);
                ProgressChanged?.Invoke(_played, rotation.Count);
                Log?.Invoke($"finished {game.Name} - {_played}/{rotation.Count} played");

                if (token.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            Log?.Invoke($"engine error: {exception.Message}");
        }
        finally
        {
            Finish(cancelled);
        }
    }

    private async Task RunFake(GameEntry game, CancellationToken token)
    {
        var cancelled = false;

        try
        {
            AppPaths.EnsureDirectories();
            _host.EnsureRuntime();
            _watcher.Poll();
            Stats.Sessions++;

            var executable = _host.Stage(game);
            if (executable is null)
            {
                Log?.Invoke($"can't stage {game.Name} - no usable executable");
                return;
            }

            _currentName = game.Name;
            GameStarted?.Invoke(game, 0, 1);

            var process = _host.Launch(executable, game.Name);
            if (process is null)
            {
                Log?.Invoke($"failed to launch {game.Name}");
                return;
            }

            await ApplyPresenceAsync(game, $"Playing {game.Name}");
            Log?.Invoke($"holding {game.Name} - {Path.GetFileName(executable)}");

            var announced = false;
            while (!token.IsCancellationRequested)
            {
                Thread.Sleep(600);
                var visible = _watcher.Poll();
                if (!string.IsNullOrEmpty(visible) && !announced)
                {
                    announced = true;
                    _detected++;
                    Stats.GamesDetected++;
                    DetectionChanged?.Invoke(visible);
                    Log?.Invoke($"discord detects: {visible}");
                }
            }

            cancelled = true;
            _host.Stop(process);
            GameFinished?.Invoke(game);
            Log?.Invoke($"released {game.Name}");
        }
        catch (Exception exception)
        {
            Log?.Invoke($"engine error: {exception.Message}");
        }
        finally
        {
            Finish(cancelled);
        }
    }

    private async Task<string?> ApplyPresenceAsync(GameEntry game, string details)
    {
        string? art = null;
        try
        {
            art = await GameArt.ResolveAsync(game.Id);
        }
        catch
        {
            art = null;
        }

        ArtChanged?.Invoke(art);

        if (PublishPresence)
        {
            await _presence.ConnectAsync(game.Id);
            await _presence.SetActivityAsync(game.Id, details, art);
        }

        return art;
    }

    private void Finish(bool cancelled)
    {
        _presence.Dispose();
        _currentName = null;
        IsRunning = false;
        IsFakeRun = false;
        _clock.Stop();
        RunningChanged?.Invoke(false);
        Completed?.Invoke(new FarmSummary(_played, _detected, _clock.Elapsed, cancelled));
        _cancellation?.Dispose();
        _cancellation = null;
    }
}
