using System.Collections.ObjectModel;
using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class CredentialRow : ObservableObject
{
    private bool _revealed;
    private bool _isActive;

    public string Value { get; }

    public bool Revealed
    {
        get => _revealed;
        set { if (Set(ref _revealed, value)) Raise(nameof(ToggleLabel)); }
    }

    public bool IsActive
    {
        get => _isActive;
        set { if (Set(ref _isActive, value)) Raise(nameof(PinLabel)); }
    }

    public string ToggleLabel => _revealed ? "hide" : "show";
    public string PinLabel    => _isActive ? "unpin" : "use this";

    public RelayCommand ToggleCommand { get; }
    public RelayCommand CopyCommand { get; }
    public RelayCommand PinCommand { get; }

    public CredentialRow(string value, bool isActive, Action<string> onPin)
    {
        Value     = value;
        _isActive = isActive;
        ToggleCommand = new RelayCommand(_ => Revealed = !Revealed);
        CopyCommand   = new RelayCommand(_ => TryCopy(Value));
        PinCommand    = new RelayCommand(_ => onPin(Value));
    }

    private static void TryCopy(string text)
    {
        try { System.Windows.Clipboard.SetText(text); }
        catch { }
    }
}

public sealed class KeysViewModel : ObservableObject
{
    private string _userId = string.Empty;
    private string _status = string.Empty;
    private string _manualToken = string.Empty;
    private string _manualCookie = string.Empty;
    private Task? _refreshTask;

    public KeysViewModel()
    {
        RefreshCommand         = new RelayCommand(_ => _ = RefreshAsync());
        PinManualTokenCommand  = new RelayCommand(_ => PinManualToken());
        PinManualCookieCommand = new RelayCommand(_ => PinManualCookie());
        ClearTokenCommand      = new RelayCommand(_ => ClearToken());
        ClearCookieCommand     = new RelayCommand(_ => ClearCookie());
        _ = RefreshAsync();
    }

    public ObservableCollection<CredentialRow> Tokens  { get; } = new();
    public ObservableCollection<CredentialRow> Cookies { get; } = new();

    public string UserId { get => _userId; private set => Set(ref _userId, value); }
    public string Status { get => _status; private set => Set(ref _status, value); }

    public string ManualToken  { get => _manualToken;  set => Set(ref _manualToken, value); }
    public string ManualCookie { get => _manualCookie; set => Set(ref _manualCookie, value); }

    public bool UserIdFound => !string.IsNullOrEmpty(_userId);
    public bool HasTokens   => Tokens.Count  > 0;
    public bool HasCookies  => Cookies.Count > 0;
    public bool NoTokens    => !HasTokens;
    public bool NoCookies   => !HasCookies;

    public bool HasPinnedToken  => !string.IsNullOrEmpty(ScienceState.Load().DiscordToken);
    public bool HasPinnedCookie => !string.IsNullOrEmpty(ScienceState.Load().PinnedCfClearance);

    public RelayCommand RefreshCommand { get; }
    public RelayCommand PinManualTokenCommand { get; }
    public RelayCommand PinManualCookieCommand { get; }
    public RelayCommand ClearTokenCommand { get; }
    public RelayCommand ClearCookieCommand { get; }

    public event EventHandler? CredentialsChanged;

    public Task RefreshAsync()
    {
        if (_refreshTask is { IsCompleted: false } running) return running;
        var task = RefreshCoreAsync();
        _refreshTask = task;
        return task;
    }

    private async Task RefreshCoreAsync()
    {
        try
        {
            Tokens.Clear();
            Cookies.Clear();
            Status = "scanning discord...";

            var state = ScienceState.Load();

            var tokenCandidates = await Task.Run(DiscordTokenProvider.GetAllTokenCandidates);
            var activeToken = state.DiscordToken;
            if (string.IsNullOrEmpty(activeToken))
            {
                Status = "validating token against discord...";
                var validated = await DiscordTokenProvider.FindTokenAsync();
                if (!string.IsNullOrEmpty(validated))
                {
                    state = ScienceState.Load();
                    state.DiscordToken = validated;
                    state.Save();
                    activeToken = validated;
                }
            }

            if (!string.IsNullOrEmpty(activeToken))
            {
                tokenCandidates.Remove(activeToken);
                tokenCandidates.Insert(0, activeToken);
            }
            foreach (var t in tokenCandidates)
                Tokens.Add(new CredentialRow(t, t == activeToken, PinToken));

            var cookieCandidates = await Task.Run(DiscordCookieProvider.GetCfClearanceCandidates);
            var activeCookie = state.PinnedCfClearance;

            if (string.IsNullOrEmpty(activeCookie) && cookieCandidates.Count > 0)
            {
                activeCookie = DiscordCookieProvider.EnsurePinned(cookieCandidates[0]);
                state = ScienceState.Load();
            }

            if (!string.IsNullOrEmpty(activeCookie))
            {
                cookieCandidates.Remove(activeCookie);
                cookieCandidates.Insert(0, activeCookie);
            }
            foreach (var c in cookieCandidates)
                Cookies.Add(new CredentialRow(c, c == activeCookie, PinCookie));

            UserId = !string.IsNullOrEmpty(activeToken) ? ExtractUserId(activeToken) : string.Empty;

            Raise(nameof(HasTokens));
            Raise(nameof(HasCookies));
            Raise(nameof(NoTokens));
            Raise(nameof(NoCookies));
            Raise(nameof(UserIdFound));
            Raise(nameof(HasPinnedToken));
            Raise(nameof(HasPinnedCookie));

            Status = tokenCandidates.Count == 0 && cookieCandidates.Count == 0
                ? "nothing found · is discord running? you can paste both manually below"
                : string.IsNullOrEmpty(activeToken)
                    ? $"{tokenCandidates.Count} token candidate{(tokenCandidates.Count == 1 ? "" : "s")} found but none validated against discord · paste yours manually"
                    : $"{tokenCandidates.Count} token candidate{(tokenCandidates.Count == 1 ? "" : "s")} · " +
                      $"{cookieCandidates.Count} cookie candidate{(cookieCandidates.Count == 1 ? "" : "s")} · " +
                      "the token discord confirmed and the first cf_clearance found are pinned · compare against devtools and pin a different one if it doesn't match";
        }
        catch
        {
            Status = "scan failed · you can paste both manually below";
        }
    }

    private void PinToken(string value)
    {
        var state = ScienceState.Load();
        state.DiscordToken = state.DiscordToken == value ? string.Empty : value;
        state.Save();
        foreach (var row in Tokens) row.IsActive = row.Value == state.DiscordToken;
        Raise(nameof(HasPinnedToken));
        Status = string.IsNullOrEmpty(state.DiscordToken)
            ? "token unpinned · back to auto-detect"
            : "token pinned · this exact value is used everywhere until you unpin it";
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void PinManualToken()
    {
        var value = ManualToken.Trim();
        if (string.IsNullOrEmpty(value)) return;

        var state = ScienceState.Load();
        state.DiscordToken = value;
        state.Save();
        ManualToken = string.Empty;
        Status = "token pinned from manual paste · this exact value is used everywhere until you unpin it";
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
        _ = RefreshAsync();
    }

    private void PinCookie(string value)
    {
        var state = ScienceState.Load();
        state.PinnedCfClearance = state.PinnedCfClearance == value ? string.Empty : value;
        state.Save();
        foreach (var row in Cookies) row.IsActive = row.Value == state.PinnedCfClearance;
        Raise(nameof(HasPinnedCookie));
        Status = string.IsNullOrEmpty(state.PinnedCfClearance)
            ? "cf_clearance unpinned · back to auto-detect"
            : "cf_clearance pinned · this exact value is used everywhere until you unpin it";
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void PinManualCookie()
    {
        var value = DiscordCookieProvider.ExtractCfClearanceValue(ManualCookie);
        if (string.IsNullOrEmpty(value)) return;

        var state = ScienceState.Load();
        state.PinnedCfClearance = value;
        state.Save();
        ManualCookie = string.Empty;
        Status = "cf_clearance pinned from manual paste · this exact value is used everywhere until you unpin it";
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
        _ = RefreshAsync();
    }

    private void ClearToken()
    {
        var state = ScienceState.Load();
        state.DiscordToken = string.Empty;
        state.Save();
        Status = "saved token cleared · back to auto-detect";
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
        _ = RefreshAsync();
    }

    private void ClearCookie()
    {
        var state = ScienceState.Load();
        state.PinnedCfClearance = string.Empty;
        state.Save();
        Status = "saved cf_clearance cleared · back to auto-detect";
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
        _ = RefreshAsync();
    }

    private static string ExtractUserId(string token)
    {
        try
        {
            var part   = token.Split('.')[0];
            var padded = part + new string('=', (4 - part.Length % 4) % 4);
            var bytes  = Convert.FromBase64String(padded.Replace('-', '+').Replace('_', '/'));
            return System.Text.Encoding.UTF8.GetString(bytes);
        }
        catch { return string.Empty; }
    }
}
