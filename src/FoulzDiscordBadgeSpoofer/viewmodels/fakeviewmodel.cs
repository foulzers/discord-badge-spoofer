using System.Collections.ObjectModel;
using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class FakeGameRow : ObservableObject
{
    private bool _isHighlighted;

    public string Name { get; init; } = string.Empty;
    public string Exe { get; init; } = string.Empty;
    public GameEntry Game { get; init; } = null!;

    public bool IsHighlighted
    {
        get => _isHighlighted;
        set => Set(ref _isHighlighted, value);
    }
}

public sealed class FakeViewModel : ObservableObject
{
    private readonly FarmEngine _engine;
    private readonly System.Windows.Threading.DispatcherTimer _tick = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private DateTime _startedAt = DateTime.UtcNow;
    private string _query = string.Empty;
    private bool _showResults;
    private int _highlight = -1;
    private int _totalMatches;
    private GameEntry? _selected;
    private string _selectedName = "no game picked";
    private string _selectedExe = "search above and pick one";
    private bool _hasSelected;
    private bool _isBusy;
    private bool _active;
    private bool _hasArt;
    private string _artUrl = string.Empty;
    private string _statusLine = "search the catalog, pick a game, hold it";
    private string _detectedLine = "not detected";
    private string _clockText = "00:00:00";

    public FakeViewModel(FarmEngine engine)
    {
        _engine = engine;

        _tick.Tick += (_, _) =>
        {
            if (!_active) return;
            ClockText = (DateTime.UtcNow - _startedAt).ToString(@"hh\:mm\:ss");
        };

        _engine.RunningChanged += OnRunning;
        _engine.GameStarted += OnGameStarted;
        _engine.DetectionChanged += OnDetected;
        _engine.Completed += OnCompleted;
        _engine.ArtChanged += OnArt;

        HoldCommand = new RelayCommand(_ => Hold(), _ => HasSelected && !_isBusy);
        StopCommand = new RelayCommand(_ => Stop(), _ => _active);
        SelectCommand = new RelayCommand(row => Select(row as FakeGameRow), _ => !_isBusy);
    }

    public ObservableCollection<FakeGameRow> Results { get; } = new();

    public RelayCommand HoldCommand { get; }

    public RelayCommand StopCommand { get; }

    public RelayCommand SelectCommand { get; }

    public int CatalogSize => GameCatalog.Count;

    public string Query
    {
        get => _query;
        set
        {
            Set(ref _query, value);
            Raise(nameof(IsEmpty));
            Search();
        }
    }

    public bool IsEmpty => string.IsNullOrWhiteSpace(_query);

    public bool ShowResults
    {
        get => _showResults;
        set => Set(ref _showResults, value);
    }

    public int Highlight
    {
        get => _highlight;
        private set => Set(ref _highlight, value);
    }

    public bool HasResults => Results.Count > 0;

    public string Hint
    {
        get
        {
            var q = _query.Trim();
            if (q.Length == 0) return $"type to search {CatalogSize:N0} games";
            if (Results.Count == 0) return $"no games match \"{q}\"";
            return $"top {Results.Count} of {_totalMatches:N0} matches";
        }
    }

    public bool HasSelected
    {
        get => _hasSelected;
        set
        {
            Set(ref _hasSelected, value);
            HoldCommand.RaiseCanExecuteChanged();
        }
    }

    public string SelectedName
    {
        get => _selectedName;
        set => Set(ref _selectedName, value);
    }

    public string SelectedExe
    {
        get => _selectedExe;
        set => Set(ref _selectedExe, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            Set(ref _isBusy, value);
            HoldCommand.RaiseCanExecuteChanged();
            SelectCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsActive
    {
        get => _active;
        set
        {
            Set(ref _active, value);
            StopCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasArt
    {
        get => _hasArt;
        set => Set(ref _hasArt, value);
    }

    public string ArtUrl
    {
        get => _artUrl;
        set => Set(ref _artUrl, value);
    }

    public string StatusLine
    {
        get => _statusLine;
        set => Set(ref _statusLine, value);
    }

    public string DetectedLine
    {
        get => _detectedLine;
        set => Set(ref _detectedLine, value);
    }

    public string ClockText
    {
        get => _clockText;
        set => Set(ref _clockText, value);
    }

    private void Search()
    {
        Results.Clear();
        SetHighlight(-1);

        var q = _query.Trim();
        if (q.Length == 0)
        {
            ShowResults = false;
            _totalMatches = 0;
        }
        else
        {
            foreach (var game in GameCatalog.Search(q, 5))
            {
                Results.Add(new FakeGameRow
                {
                    Name = game.Name,
                    Exe = game.Preferred?.FileName ?? string.Empty,
                    Game = game
                });
            }

            _totalMatches = GameCatalog.SearchTotal(q);
            ShowResults = Results.Count > 0;
        }

        Raise(nameof(HasResults));
        Raise(nameof(Hint));
    }

    public void MoveHighlight(int delta)
    {
        if (Results.Count == 0) return;
        var next = Highlight + delta;
        if (next < -1) next = -1;
        if (next >= Results.Count) next = Results.Count - 1;
        SetHighlight(next);
    }

    private void SetHighlight(int index)
    {
        if (_highlight >= 0 && _highlight < Results.Count) Results[_highlight].IsHighlighted = false;
        _highlight = index;
        if (_highlight >= 0 && _highlight < Results.Count) Results[_highlight].IsHighlighted = true;
        Raise(nameof(Highlight));
    }

    public void PickHighlight()
    {
        if (Results.Count == 0) return;
        Select(Results[Highlight >= 0 && Highlight < Results.Count ? Highlight : 0]);
    }

    public void Select(FakeGameRow? row)
    {
        if (row is null) return;

        _selected = row.Game;
        SelectedName = row.Name;
        SelectedExe = row.Exe;
        HasSelected = true;
        Query = row.Name;
        ShowResults = false;
        SetHighlight(-1);
        StatusLine = IsActive ? $"holding {row.Name}" : "ready - hold it whenever";
    }

    private void Hold()
    {
        if (_selected is null) return;

        if (_engine.IsRunning)
        {
            StatusLine = "something is already running - stop it first";
            return;
        }

        IsActive = true;
        if (!_engine.StartFake(_selected, publishPresence: true))
        {
            IsActive = false;
            StatusLine = "couldn't start - try again";
            return;
        }

        StatusLine = $"holding {SelectedName}";
        DetectedLine = "not detected";
        ClockText = "00:00:00";
        HasArt = false;
    }

    private void Stop() => _engine.Stop();

    private void OnRunning(bool running)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            IsBusy = running;

            if (running)
            {
                if (!_active) return;
                _startedAt = DateTime.UtcNow;
                _tick.Start();
                StatusLine = $"holding {SelectedName}";
            }
            else
            {
                if (!_active) return;
                _tick.Stop();
            }
        });
    }

    private void OnGameStarted(GameEntry game, int played, int total)
    {
        if (!_active) return;
        App.Instance?.InvokeOnUi(() => StatusLine = $"holding {game.Name}");
    }

    private void OnDetected(string? visible)
    {
        if (!_active) return;
        App.Instance?.InvokeOnUi(() =>
            DetectedLine = string.IsNullOrEmpty(visible) ? "not detected" : visible);
    }

    private void OnArt(string? url)
    {
        if (!_active) return;
        App.Instance?.InvokeOnUi(() =>
        {
            ArtUrl = url ?? string.Empty;
            HasArt = !string.IsNullOrEmpty(url);
        });
    }

    private void OnCompleted(FarmSummary summary)
    {
        App.Instance?.InvokeOnUi(() =>
        {
            if (!_active) return;
            IsActive = false;
            StatusLine = summary.Cancelled
                ? $"released after {summary.GamesPlayed} - pick another game anytime"
                : "released - pick another game anytime";
        });
    }
}
