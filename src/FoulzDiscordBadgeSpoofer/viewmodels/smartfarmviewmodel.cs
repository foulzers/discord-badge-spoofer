using System.Collections.ObjectModel;
using System.Windows;
using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class SmartSearchRow : ObservableObject
{
    private bool _isHighlighted;

    public string Name  { get; init; } = string.Empty;
    public string Exe   { get; init; } = string.Empty;
    public string Id    { get; init; } = string.Empty;
    public bool   Already { get; init; }

    public bool IsHighlighted
    {
        get => _isHighlighted;
        set => Set(ref _isHighlighted, value);
    }
}

public sealed class SmartClaimRow : ObservableObject
{
    private int _hours = 2;

    public string Name { get; init; } = string.Empty;
    public string Exe  { get; init; } = string.Empty;
    public string Id   { get; init; } = string.Empty;

    public int Hours
    {
        get => _hours;
        set
        {
            var clamped = value < 1 ? 1 : value > 100_000 ? 100_000 : value;
            if (Set(ref _hours, clamped)) Raise(nameof(HoursLabel));
        }
    }

    public string HoursLabel => _hours == 1 ? "1 hr" : $"{_hours:N0} hrs";
}

public sealed class SmartFarmViewModel : ObservableObject
{
    private readonly ScienceClient           _science = new();
    private readonly ScienceState            _state   = ScienceState.Load();
    private          CancellationTokenSource? _claimCancel;

    private bool   _isBusy;
    private bool   _specific;
    private string _query       = string.Empty;
    private bool   _showResults;
    private int    _totalMatches;
    private int    _maxGames    = 5182;
    private int    _defaultHours = 1;
    private int    _highlight   = -1;
    private string _detectionLine = "idle";
    private string _statusLine    = "claiming your whole catalog - tweak the options below";

    public SmartFarmViewModel()
    {
        RemoveCommand   = new RelayCommand(row => Remove(row as SmartClaimRow));
        ClearCommand    = new RelayCommand(_ => ClearQueue(), _ => HasClaims && !IsBusy);
        ClaimCommand    = new RelayCommand(_ => Claim(),      _ => CanClaim);
        StopCommand     = new RelayCommand(_ => StopClaim(),  _ => IsBusy);
        UseAllCommand   = new RelayCommand(_ => SetMode(false));
        UseSpecificCommand = new RelayCommand(_ => SetMode(true));

        Activity.Add("ready - hit claim to start");
        Activity.Add("· token auto-read from discord");
        Activity.Add("· no game ever runs on your pc");
    }

    public ObservableCollection<SmartSearchRow> Results  { get; } = new();
    public ObservableCollection<SmartClaimRow>  Claims   { get; } = new();
    public ObservableCollection<string>         Activity { get; } = new();

    public RelayCommand RemoveCommand   { get; }
    public RelayCommand ClearCommand    { get; }
    public RelayCommand ClaimCommand    { get; }
    public RelayCommand StopCommand     { get; }
    public RelayCommand UseAllCommand   { get; }
    public RelayCommand UseSpecificCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!Set(ref _isBusy, value)) return;
            Raise(nameof(ShowClear));
            ClaimCommand.RaiseCanExecuteChanged();
            StopCommand.RaiseCanExecuteChanged();
            ClearCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsAllMode      => !_specific;
    public bool IsSpecificMode => _specific;

    public void SetMode(bool specific)
    {
        if (_specific == specific) return;
        _specific = specific;

        StatusLine = specific
            ? "pick the games you want, each with its own hours"
            : "claiming your whole catalog - tweak the options below";

        if (!specific)
        {
            Query       = string.Empty;
            ShowResults = false;
        }

        Raise(nameof(IsAllMode));
        Raise(nameof(IsSpecificMode));
        RefreshTargets();
    }

    public int    CatalogSize => GameCatalog.Count;
    public string CatalogLine => $"every detectable title · {CatalogSize:N0} games";
    public int    UsedCount   => _state.UsedGames.Count;
    public string MaxGamesHint => UsedCount == 0
        ? $"your target total out of the {CatalogSize:N0}-game catalog - this run claims toward it"
        : $"your target total · {UsedCount:N0} already claimed from past runs, this run tops up the rest";

    public bool CanClaim  => !IsBusy && (IsAllMode || HasClaims);
    public bool ShowClear => IsSpecificMode && !IsBusy;

    public string ClaimLabel
    {
        get
        {
            if (IsBusy) return "Claiming...";
            if (IsAllMode)
                return PlannedCount >= CatalogSize
                    ? $"Claim all {CatalogSize:N0} games"
                    : $"Claim {PlannedCount:N0} games";
            if (Claims.Count == 0) return "Claim lineup";
            return Claims.Count == 1 ? "Claim 1 game" : $"Claim {Claims.Count} games";
        }
    }

    public string HoursHint => IsAllMode
        ? "applied to every game in the catalog"
        : "default for new picks - tweak any row above";

    public string QueueSummary =>
        Claims.Count == 0
            ? "nothing picked yet"
            : $"{Claims.Count} picked · ~{FormatHours(TotalHours)} hr total";

    private int PlannedCount => IsAllMode
        ? Math.Max(0, Math.Min(CatalogSize, MaxGames) - UsedCount)
        : Claims.Count;

    public string PlanGames   => $"{PlannedCount:N0}";
    public string PlanGamesCaption => IsAllMode ? $"of {CatalogSize:N0} total" : string.Empty;
    public string PlanPerGame => IsAllMode
        ? $"{DefaultHours}"
        : Claims.Count == 0 ? "-" : $"{(int)Math.Round(TotalHours / (double)Claims.Count)}";
    public string PlanTotal => IsAllMode
        ? FormatHours((long)PlannedCount * DefaultHours)
        : FormatHours(TotalHours);

    private void RaisePlan()
    {
        Raise(nameof(UsedCount));
        Raise(nameof(MaxGamesHint));
        Raise(nameof(PlanGames));
        Raise(nameof(PlanGamesCaption));
        Raise(nameof(PlanPerGame));
        Raise(nameof(PlanTotal));
        Raise(nameof(ClaimLabel));
    }

    public string Query
    {
        get => _query;
        set { Set(ref _query, value); Search(); }
    }

    public bool ShowResults
    {
        get => _showResults;
        set => Set(ref _showResults, value);
    }

    public bool HasResults => Results.Count > 0;

    public int Highlight
    {
        get => _highlight;
        private set => Set(ref _highlight, value);
    }

    public string Hint
    {
        get
        {
            var q = _query.Trim();
            if (q.Length == 0)   return $"search {CatalogSize:N0} detectable games";
            if (Results.Count == 0) return $"no games match \"{q}\"";
            return $"top {Results.Count} of {_totalMatches:N0} - click to add";
        }
    }

    public bool HasClaims   => Claims.Count > 0;
    public bool IsEmptyQueue => Claims.Count == 0;

    public long TotalHours
    {
        get { var sum = 0L; foreach (var r in Claims) sum += r.Hours; return sum; }
    }

    private static string FormatHours(long hours) =>
        hours >= 1_000_000 ? $"{hours / 1_000_000.0:0.#}M" : hours.ToString("N0");

    public int MaxGames
    {
        get => _maxGames;
        set
        {
            var v = value < 1 ? 1 : value > CatalogSize ? CatalogSize : value;
            if (Set(ref _maxGames, v)) RaisePlan();
        }
    }

    public int DefaultHours
    {
        get => _defaultHours;
        set
        {
            var v = value < 1 ? 1 : value > 100_000 ? 100_000 : value;
            if (Set(ref _defaultHours, v)) RaisePlan();
        }
    }

    public string DetectionLine
    {
        get => _detectionLine;
        set => Set(ref _detectionLine, value);
    }

    public string StatusLine
    {
        get => _statusLine;
        set => Set(ref _statusLine, value);
    }

    private void Search()
    {
        Results.Clear();
        SetHighlight(-1);

        var q = _query.Trim();
        if (q.Length == 0)
        {
            ShowResults   = false;
            _totalMatches = 0;
        }
        else
        {
            foreach (var game in GameCatalog.Search(q, 6))
            {
                Results.Add(new SmartSearchRow
                {
                    Name    = game.Name,
                    Exe     = game.Preferred?.FileName ?? string.Empty,
                    Id      = game.Id,
                    Already = Claims.Any(c => c.Id == game.Id)
                });
            }
            _totalMatches = GameCatalog.SearchTotal(q);
            ShowResults   = Results.Count > 0;
        }

        Raise(nameof(HasResults));
        Raise(nameof(Hint));
    }

    public void MoveHighlight(int delta)
    {
        if (Results.Count == 0) return;
        var next = Highlight + delta;
        if (next < -1)              next = -1;
        if (next >= Results.Count)  next = Results.Count - 1;
        SetHighlight(next);
    }

    private void SetHighlight(int index)
    {
        if (_highlight >= 0 && _highlight < Results.Count) Results[_highlight].IsHighlighted = false;
        Highlight = index;
        if (_highlight >= 0 && _highlight < Results.Count) Results[_highlight].IsHighlighted = true;
    }

    public void PickHighlight()
    {
        if (Results.Count == 0) return;
        Add(Results[Highlight >= 0 && Highlight < Results.Count ? Highlight : 0]);
    }

    public void Add(SmartSearchRow? row)
    {
        if (row is null) return;
        if (Claims.Any(c => c.Id == row.Id))
        {
            StatusLine = $"{row.Name} is already picked";
        }
        else
        {
            var claim = new SmartClaimRow { Name = row.Name, Exe = row.Exe, Id = row.Id, Hours = DefaultHours };
            claim.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SmartClaimRow.Hours))
                {
                    Raise(nameof(TotalHours));
                    Raise(nameof(QueueSummary));
                }
            };
            Claims.Add(claim);
            StatusLine = $"added {row.Name}";
            PushActivity($"picked {row.Name}");
        }
        Query       = string.Empty;
        ShowResults = false;
        RefreshTargets();
    }

    private void Remove(SmartClaimRow? row)
    {
        if (row is null) return;
        Claims.Remove(row);
        StatusLine = $"removed {row.Name}";
        RefreshTargets();
    }

    private void ClearQueue()
    {
        Claims.Clear();
        StatusLine = "lineup cleared";
        RefreshTargets();
    }

    private async void Claim()
    {
        if (IsBusy) return;

        IsBusy     = true;
        StatusLine = "validating discord token...";

        var token = await DiscordTokenProvider.FindTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            StatusLine = "discord token not found - is discord running?";
            PushActivity("token not found - open discord and try again");
            IsBusy = false;
            return;
        }

        List<ScienceGame> games;
        if (IsAllMode)
        {
            var usedSet  = new HashSet<string>(_state.UsedGames);
            var target   = Math.Min(MaxGames, CatalogSize);
            var remaining = Math.Max(0, target - usedSet.Count);
            if (remaining == 0)
            {
                StatusLine = $"already at or above your target of {target:N0} games - raise it to claim more";
                IsBusy = false;
                return;
            }

            var rotation = GameCatalog.BuildRotation(0);
            games = rotation
                .Where(g => !usedSet.Contains(g.Id))
                .Take(remaining)
                .Select(g => new ScienceGame(
                    g.Id, g.Name,
                    g.Preferred?.FileName ?? "game.exe",
                    (long)DefaultHours * 3_600_000L))
                .ToList();
        }
        else
        {
            if (Claims.Count == 0) { IsBusy = false; return; }
            games = Claims
                .Select(c => new ScienceGame(c.Id, c.Name, c.Exe, (long)c.Hours * 3_600_000L))
                .ToList();
        }

        DetectionLine  = $"0/{games.Count}";
        StatusLine     = $"starting - {games.Count} games queued";
        Activity.Clear();
        PushActivity($"claim started - {games.Count} game{(games.Count == 1 ? "" : "s")} · {(IsAllMode ? DefaultHours + "h each" : TotalHours + "h total")}");

        var cookieCandidates = await DiscordCookieProvider.GetCfClearanceCandidatesForClaimAsync();
        if (cookieCandidates.Count > 0)
            PushActivity($"cf_clearance ready ({cookieCandidates.Count} candidate{(cookieCandidates.Count == 1 ? "" : "s")})");
        else
            PushActivity("no cf_clearance found - set one on the keys tab");
        var state  = _state;
        var dispatch = Application.Current.Dispatcher;
        _claimCancel  = new CancellationTokenSource();
        var cancel    = _claimCancel.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await _science.ClaimAsync(
                    token, cookieCandidates, games, state,
                    line    => dispatch.BeginInvoke(() => { PushActivity(line); StatusLine = line; }),
                    (s, t)  => dispatch.BeginInvoke(() => { DetectionLine = $"{s}/{t} claimed"; }),
                    cancel);
            }
            catch (OperationCanceledException)
            {
                dispatch.BeginInvoke(() =>
                {
                    PushActivity("stopped by user");
                    StatusLine    = "claim stopped";
                    DetectionLine = "stopped";
                });
            }
            catch (Exception ex)
            {
                dispatch.BeginInvoke(() =>
                {
                    PushActivity($"error: {ex.Message}");
                    StatusLine = $"error: {ex.Message}";
                });
            }
            finally
            {
                dispatch.BeginInvoke(() =>
                {
                    IsBusy = false;
                    RaisePlan();
                    _claimCancel?.Dispose();
                    _claimCancel = null;
                });
            }
        }, CancellationToken.None);
    }

    private void StopClaim()
    {
        _claimCancel?.Cancel();
    }

    private void PushActivity(string line)
    {
        Activity.Insert(0, line);
        while (Activity.Count > 24) Activity.RemoveAt(Activity.Count - 1);
    }

    private void RefreshTargets()
    {
        Raise(nameof(HasClaims));
        Raise(nameof(IsEmptyQueue));
        Raise(nameof(TotalHours));
        Raise(nameof(QueueSummary));
        Raise(nameof(ClaimLabel));
        Raise(nameof(HoursHint));
        Raise(nameof(CanClaim));
        Raise(nameof(ShowClear));
        RaisePlan();
        ClearCommand.RaiseCanExecuteChanged();
        ClaimCommand.RaiseCanExecuteChanged();
    }
}
