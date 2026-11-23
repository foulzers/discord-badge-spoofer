using System.Collections.ObjectModel;
using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class ActivityViewModel : ObservableObject
{
    private readonly FarmEngine _engine;
    private readonly System.Windows.Threading.DispatcherTimer _tick = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private DateTime _startedAt = DateTime.UtcNow;
    private int _savedCount;

    private bool _isRunning;
    private string _stateText = "idle";
    private string _modeText = "nothing running";
    private string _currentGame = "-";
    private string _detected = "not detected";
    private string _summaryLine = "no runs yet";
    private string _clockText = "00:00:00";
    private string _playedText = "0";
    private string _detectedCountText = "0";

    public ActivityViewModel(FarmEngine engine)
    {
        _engine = engine;

        _tick.Tick += (_, _) =>
        {
            if (!_isRunning) return;
            ClockText = (DateTime.UtcNow - _startedAt).ToString(@"hh\:mm\:ss");
        };

        _engine.Log += OnLog;
        _engine.RunningChanged += OnRunning;
        _engine.GameStarted += OnGameStarted;
        _engine.DetectionChanged += OnDetected;
        _engine.ProgressChanged += OnProgress;
        _engine.Completed += OnCompleted;
    }

    public ObservableCollection<string> LogLines { get; } = new();

    public bool IsRunning
    {
        get => _isRunning;
        set => Set(ref _isRunning, value);
    }

    public string StateText
    {
        get => _stateText;
        set => Set(ref _stateText, value);
    }

    public string ModeText
    {
        get => _modeText;
        set => Set(ref _modeText, value);
    }

    public string CurrentGame
    {
        get => _currentGame;
        set => Set(ref _currentGame, value);
    }

    public string Detected
    {
        get => _detected;
        set => Set(ref _detected, value);
    }

    public string SummaryLine
    {
        get => _summaryLine;
        set => Set(ref _summaryLine, value);
    }

    public string ClockText
    {
        get => _clockText;
        set => Set(ref _clockText, value);
    }

    public string PlayedText
    {
        get => _playedText;
        set => Set(ref _playedText, value);
    }

    public string DetectedCountText
    {
        get => _detectedCountText;
        set => Set(ref _detectedCountText, value);
    }

    public int SavedCount
    {
        get => _savedCount;
        set => Set(ref _savedCount, value);
    }

    private void OnLog(string message)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            LogLines.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
            while (LogLines.Count > 26) LogLines.RemoveAt(LogLines.Count - 1);
        });
    }

    private void OnRunning(bool running)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            IsRunning = running;
            StateText = running ? "running" : "idle";

            if (running)
            {
                _startedAt = DateTime.UtcNow;
                ClockText = "00:00:00";
                _tick.Start();
                ModeText = _engine.IsFakeRun ? "holding one game" : "rotating games";
                Detected = "not detected";
            }
            else
            {
                _tick.Stop();
                ModeText = "nothing running";
                CurrentGame = "-";
            }
        });
    }

    private void OnGameStarted(GameEntry game, int played, int total)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            CurrentGame = game.Name;
            ModeText = _engine.IsFakeRun
                ? "holding one game"
                : $"rotating - game {played + 1} of {total}";
        });
    }

    private void OnDetected(string? visible)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            Detected = string.IsNullOrEmpty(visible) ? "not detected" : visible;
            DetectedCountText = _engine.GamesDetected.ToString();
        });
    }

    private void OnProgress(int played, int total)
    {
        App.Instance?.InvokeOnUi(() => PlayedText = played.ToString());
    }

    private void OnCompleted(FarmSummary summary)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            PlayedText = summary.GamesPlayed.ToString();
            DetectedCountText = summary.GamesDetected.ToString();
            SummaryLine = summary.Cancelled
                ? $"last stop - {summary.GamesPlayed} played, {summary.GamesDetected} detected"
                : $"last run - {summary.GamesPlayed} played, {summary.GamesDetected} detected";
        });
    }
}
