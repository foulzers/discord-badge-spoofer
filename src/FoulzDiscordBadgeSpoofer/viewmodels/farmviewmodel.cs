using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using FoulzDiscordBadgeSpoofer.Engine;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Animations;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class FarmViewModel : ObservableObject
{
    private readonly FarmEngine _engine;
    private readonly DispatcherClock _clock;
    private readonly System.Windows.Threading.DispatcherTimer _prune = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private readonly List<(DateTime At, string Line)> _minute = new();
    private readonly HashSet<string> _savedIds;

    private string _targetGames = "60";
    private string _dwellSeconds = "5";
    private int _gamesPlayed;
    private int _gamesDetected;
    private string _currentGame = "idle";
    private string _currentExecutable = string.Empty;
    private string _detected = "not detected";
    private bool _isRunning;
    private bool _farmActive;
    private bool _skipPlayed = true;
    private bool _waitUntilSeen = true;
    private bool _hasArt;
    private string _currentArtUrl = string.Empty;
    private double _progress;
    private string _statusLine = "ready";
    private string _sessionClock = "00:00:00";

    public FarmViewModel(FarmEngine engine)
    {
        _engine = engine;
        _savedIds = LoadSaved();
        _clock = new DispatcherClock(this);
        _prune.Tick += (_, _) => PruneMinute();
        _prune.Start();

        _engine.Log += OnLog;
        _engine.GameStarted += OnGameStarted;
        _engine.DetectionChanged += OnDetected;
        _engine.ProgressChanged += OnProgress;
        _engine.RunningChanged += OnRunning;
        _engine.Completed += OnCompleted;
        _engine.GameFinished += OnGameFinished;
        _engine.ArtChanged += OnArt;

        StartCommand = new RelayCommand(_ => Start(), _ => !_isRunning);
        StopCommand = new RelayCommand(_ => Stop(), _ => _isRunning);
        ClearSavedCommand = new RelayCommand(_ => ClearSaved(), _ => _savedIds.Count > 0);
    }

    public ObservableCollection<string> LogLines { get; } = new();

    public RelayCommand StartCommand { get; }

    public RelayCommand StopCommand { get; }

    public RelayCommand ClearSavedCommand { get; }

    public event Action<int>? SavedCountChanged;

    public string TargetGames
    {
        get => _targetGames;
        set => Set(ref _targetGames, value);
    }

    public string DwellSeconds
    {
        get => _dwellSeconds;
        set => Set(ref _dwellSeconds, value);
    }

    public bool WaitUntilSeen
    {
        get => _waitUntilSeen;
        set => Set(ref _waitUntilSeen, value);
    }

    public bool SkipPlayed
    {
        get => _skipPlayed;
        set => Set(ref _skipPlayed, value);
    }

    public int SavedCount => _savedIds.Count;

    public bool HasSaved => _savedIds.Count > 0;

    public int GamesPlayed
    {
        get => _gamesPlayed;
        set
        {
            Set(ref _gamesPlayed, value);
            Raise(nameof(PlayedText));
        }
    }

    public string PlayedText => $"{_gamesPlayed:N0}";

    public int GamesDetected
    {
        get => _gamesDetected;
        set
        {
            Set(ref _gamesDetected, value);
            Raise(nameof(DetectionRate));
        }
    }

    public string DetectionRate => _gamesPlayed == 0 ? "-" : $"{_gamesDetected * 100 / Math.Max(1, _gamesPlayed)}%";

    public string CurrentGame
    {
        get => _currentGame;
        set => Set(ref _currentGame, value);
    }

    public string CurrentExecutable
    {
        get => _currentExecutable;
        set => Set(ref _currentExecutable, value);
    }

    public string CurrentArtUrl
    {
        get => _currentArtUrl;
        set => Set(ref _currentArtUrl, value);
    }

    public bool HasArt
    {
        get => _hasArt;
        set => Set(ref _hasArt, value);
    }

    public string Detected
    {
        get => _detected;
        set => Set(ref _detected, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            Set(ref _isRunning, value);
            StartCommand.RaiseCanExecuteChanged();
            StopCommand.RaiseCanExecuteChanged();
        }
    }

    public double Progress
    {
        get => _progress;
        set
        {
            Set(ref _progress, value);
            Raise(nameof(ProgressText));
        }
    }

    public string ProgressText => $"{_progress:0}%";

    public string StatusLine
    {
        get => _statusLine;
        set => Set(ref _statusLine, value);
    }

    public string SessionClock
    {
        get => _sessionClock;
        set => Set(ref _sessionClock, value);
    }

    public int CatalogSize => GameCatalog.Count;

    public void Start()
    {
        var parsedTarget = int.TryParse(TargetGames, out var parsed) ? parsed : 60;
        var max = Math.Max(1, GameCatalog.Count);
        var target = Math.Clamp(parsedTarget, 1, max);
        var capped = target != parsedTarget;
        if (capped) TargetGames = target.ToString();

        var dwell = int.TryParse(DwellSeconds, out var seconds) ? Math.Clamp(seconds, 1, 3600) : 5;

        _minute.Clear();
        LogLines.Clear();

        var options = new FarmOptions
        {
            TargetGames = target,
            DwellSeconds = dwell,
            PublishPresence = true,
            WaitUntilSeen = WaitUntilSeen,
            FallbackSeconds = 5,
            SkipIds = SkipPlayed ? new HashSet<string>(_savedIds) : null
        };

        _farmActive = true;
        if (!_engine.Start(options))
        {
            _farmActive = false;
            OnLog("engine is busy - stop whatever is running first");
            return;
        }

        if (capped) OnLog($"how many games capped at your catalog - {max:N0} is the max");
        _clock.Start();
    }

    public void Stop() => _engine.Stop();

    public void ClearSaved()
    {
        _savedIds.Clear();
        try
        {
            if (File.Exists(AppPaths.PlayedFile)) File.Delete(AppPaths.PlayedFile);
        }
        catch
        {
        }

        App.Instance?.InvokeOnUi(() =>
        {
            Raise(nameof(SavedCount));
            Raise(nameof(HasSaved));
            SavedCountChanged?.Invoke(0);
        });
        OnLog("saved played-games list cleared");
    }

    private static HashSet<string> LoadSaved()
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            if (File.Exists(AppPaths.PlayedFile))
            {
                foreach (var line in File.ReadAllLines(AppPaths.PlayedFile))
                {
                    if (!string.IsNullOrWhiteSpace(line)) set.Add(line.Trim());
                }
            }
        }
        catch
        {
        }

        return set;
    }

    private void OnLog(string message)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
            _minute.Insert(0, (DateTime.Now, line));
            LogLines.Insert(0, line);

            while (_minute.Count > 80)
            {
                _minute.RemoveAt(_minute.Count - 1);
                if (LogLines.Count > 0) LogLines.RemoveAt(LogLines.Count - 1);
            }

            PruneMinute();
        });
    }

    private void PruneMinute()
    {
        if (_minute.Count == 0) return;

        var cutoff = DateTime.Now.AddSeconds(-60);
        var removed = false;
        while (_minute.Count > 0 && _minute[^1].At < cutoff)
        {
            _minute.RemoveAt(_minute.Count - 1);
            if (LogLines.Count > 0) LogLines.RemoveAt(LogLines.Count - 1);
            removed = true;
        }

        _ = removed;
    }

    private void OnGameStarted(GameEntry game, int played, int total)
    {
        if (!_farmActive) return;

        App.Instance?.InvokeOnUi(() =>
        {
            CurrentGame = game.Name;
            CurrentExecutable = game.Preferred?.Name ?? string.Empty;
            StatusLine = $"{game.Name} - game {played + 1} of {total}";
            Progress = total == 0 ? 0 : played * 100.0 / total;
        });
    }

    private void OnDetected(string? visible)
    {
        if (!_farmActive) return;

        App.Instance?.InvokeOnUi(() =>
        {
            Detected = string.IsNullOrEmpty(visible) ? "not detected" : visible;
            if (!string.IsNullOrEmpty(visible))
            {
                var pulse = App.Instance?.FindVisual<FrameworkElement>("detection_pulse");
                if (pulse is not null) animations.pulse(pulse);
            }
        });
    }

    private void OnProgress(int played, int total)
    {
        if (!_farmActive) return;

        App.Instance?.InvokeOnUi(() =>
        {
            GamesPlayed = played;
            Progress = total == 0 ? 0 : played * 100.0 / total;
        });
    }

    private void OnArt(string? url)
    {
        if (!_farmActive) return;

        App.Instance?.InvokeOnUi(() =>
        {
            CurrentArtUrl = url ?? string.Empty;
            HasArt = !string.IsNullOrEmpty(url);
        });
    }

    private void OnGameFinished(GameEntry game)
    {
        if (!_farmActive || !SkipPlayed) return;
        if (!_savedIds.Add(game.Id)) return;

        try
        {
            File.AppendAllText(AppPaths.PlayedFile, game.Id + Environment.NewLine);
        }
        catch
        {
        }

        App.Instance?.InvokeOnUi(() =>
        {
            Raise(nameof(SavedCount));
            Raise(nameof(HasSaved));
            SavedCountChanged?.Invoke(SavedCount);
        });
    }

    private void OnRunning(bool running)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            if (running)
            {
                if (!_farmActive) return;
                IsRunning = true;
            }
            else
            {
                if (!_farmActive) return;
                IsRunning = false;
                CurrentGame = "idle";
                CurrentExecutable = string.Empty;
                CurrentArtUrl = string.Empty;
                HasArt = false;
            }
        });
    }

    private void OnCompleted(FarmSummary summary)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            if (!_farmActive) return;
            _farmActive = false;
            _clock.Stop();
            StatusLine = summary.Cancelled
                ? $"stopped after {summary.GamesPlayed} games"
                : $"session complete - {summary.GamesPlayed} games, {summary.GamesDetected} detected";
            if (summary.GamesDetected > 0) Sound.Success();
        });
    }

    private sealed class DispatcherClock
    {
        private readonly System.Windows.Threading.DispatcherTimer _timer = new()
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        private readonly FarmViewModel _owner;
        private DateTime _start = DateTime.UtcNow;

        public DispatcherClock(FarmViewModel owner) => _owner = owner;

        public void Start()
        {
            _start = DateTime.UtcNow;
            _timer.Tick += (_, _) =>
            {
                var span = DateTime.UtcNow - _start;
                App.Instance?.InvokeOnUi(() => _owner.SessionClock = span.ToString(@"hh\:mm\:ss"));
            };
            _timer.Start();
        }

        public void Stop() => _timer.Stop();
    }
}
