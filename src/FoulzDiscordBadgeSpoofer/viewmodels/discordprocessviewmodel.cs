using System.Collections.ObjectModel;
using System.Windows.Input;
using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class DiscordProcessItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Display => string.IsNullOrWhiteSpace(Title) ? Name : $"{Name} - {Title}";
}

public enum AttachStage { Picker, ManualEntry, Detecting }

public sealed class DiscordProcessViewModel : ObservableObject
{
    private DiscordProcessItem? _selected;
    private AttachStage _stage = AttachStage.Picker;
    private bool _fetchDone;
    private bool _gatherDone;
    private bool _validateDone;
    private string _manualToken  = string.Empty;
    private string _manualCookie = string.Empty;
    private string _manualError  = string.Empty;
    private string _detectError  = string.Empty;
    private bool _isConfirmingManual;

    public KeysViewModel? Keys { get; set; }

    public ObservableCollection<DiscordProcessItem> Processes { get; } = new();

    public DiscordProcessItem? Selected
    {
        get => _selected;
        set
        {
            if (Set(ref _selected, value))
            {
                Raise(nameof(PidText));
                SelectCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string PidText => _selected is null ? "no process selected" : $"PID: {_selected.Id}";

    public AttachStage Stage
    {
        get => _stage;
        private set
        {
            if (!Set(ref _stage, value)) return;
            Raise(nameof(ShowPicker));
            Raise(nameof(ShowManualEntry));
            Raise(nameof(IsDetecting));
        }
    }

    public bool ShowPicker      => _stage == AttachStage.Picker;
    public bool ShowManualEntry => _stage == AttachStage.ManualEntry;
    public bool IsDetecting     => _stage == AttachStage.Detecting;

    public string ManualToken
    {
        get => _manualToken;
        set { if (Set(ref _manualToken, value)) { ConfirmManualCommand.RaiseCanExecuteChanged(); ManualError = string.Empty; } }
    }

    public string ManualCookie
    {
        get => _manualCookie;
        set { if (Set(ref _manualCookie, value)) { ConfirmManualCommand.RaiseCanExecuteChanged(); ManualError = string.Empty; } }
    }

    public string ManualError
    {
        get => _manualError;
        private set { if (Set(ref _manualError, value)) Raise(nameof(HasManualError)); }
    }

    public bool HasManualError => !string.IsNullOrEmpty(_manualError);

    public bool IsConfirmingManual
    {
        get => _isConfirmingManual;
        private set { if (Set(ref _isConfirmingManual, value)) ConfirmManualCommand.RaiseCanExecuteChanged(); }
    }

    public string ConfirmManualLabel => _isConfirmingManual ? "Checking with Discord..." : "Continue";

    public bool FetchDone  { get => _fetchDone;  private set { if (Set(ref _fetchDone, value)) { Raise(nameof(FetchLabel)); Raise(nameof(GatherLabel)); } } }
    public bool GatherDone { get => _gatherDone; private set { if (Set(ref _gatherDone, value)) { Raise(nameof(GatherLabel)); Raise(nameof(ValidateLabel)); } } }
    public bool ValidateDone { get => _validateDone; private set { if (Set(ref _validateDone, value)) Raise(nameof(ValidateLabel)); } }

    public string FetchLabel    => _fetchDone ? "completed" : "fetching token";
    public string GatherLabel   => _gatherDone ? "gathered" : _fetchDone ? "gathering credentials" : "waiting";
    public string ValidateLabel => _validateDone ? "verified" : _gatherDone ? "validating profile with discord" : "waiting";

    public string DetectError
    {
        get => _detectError;
        private set { if (Set(ref _detectError, value)) Raise(nameof(HasDetectError)); }
    }

    public bool HasDetectError => !string.IsNullOrEmpty(_detectError);

    public RelayCommand RefreshCommand { get; }
    public RelayCommand SelectCommand { get; }
    public RelayCommand ManualEntryCommand { get; }
    public RelayCommand CancelManualCommand { get; }
    public RelayCommand ConfirmManualCommand { get; }

    public event EventHandler<int>? ProcessSelected;

    public event EventHandler? ManualEntryCompleted;

    public DiscordProcessViewModel()
    {
        RefreshCommand       = new RelayCommand(_ => Refresh());
        SelectCommand        = new RelayCommand(_ => _ = RunDetectionAsync(), _ => _selected is not null && _stage == AttachStage.Picker);
        ManualEntryCommand   = new RelayCommand(_ => Stage = AttachStage.ManualEntry);
        CancelManualCommand  = new RelayCommand(_ =>
        {
            ManualToken  = string.Empty;
            ManualCookie = string.Empty;
            ManualError  = string.Empty;
            Stage        = AttachStage.Picker;
        });
        ConfirmManualCommand = new RelayCommand(_ => _ = ConfirmManualAsync(),
            _ => !_isConfirmingManual && !string.IsNullOrWhiteSpace(_manualToken) && !string.IsNullOrWhiteSpace(_manualCookie));
        Refresh();
    }

    private void Refresh()
    {
        Selected = null;
        Processes.Clear();
        foreach (var proc in DiscordTokenProvider.GetDiscordProcesses())
            Processes.Add(new DiscordProcessItem { Id = proc.Id, Name = proc.Name, Title = proc.Title });
        if (Processes.Count == 1) Selected = Processes[0];
        Raise(nameof(PidText));
    }

    private async Task ConfirmManualAsync()
    {
        var token  = ManualToken.Trim();
        var cookie = DiscordCookieProvider.ExtractCfClearanceValue(ManualCookie);
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(cookie)) return;

        IsConfirmingManual = true;
        ManualError         = string.Empty;
        Raise(nameof(ConfirmManualLabel));
        try
        {
            var valid = await DiscordTokenProvider.ValidateTokenAsync(token);
            if (!valid)
            {
                ManualError = "discord rejected that token (401/403) — make sure you copied the Authorization value, not something else, then try again";
                return;
            }

            var state = ScienceState.Load();
            state.DiscordToken      = token;
            state.PinnedCfClearance = cookie;
            state.Save();

            DiscordTokenProvider.SelectedProcessId = null;
            DiscordTokenProvider.IsManualMode      = true;

            ManualToken  = string.Empty;
            ManualCookie = string.Empty;
            ManualEntryCompleted?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            IsConfirmingManual = false;
            Raise(nameof(ConfirmManualLabel));
        }
    }

    private async Task RunDetectionAsync()
    {
        if (_selected is null || _stage != AttachStage.Picker) return;
        var pid = _selected.Id;

        DiscordTokenProvider.SelectedProcessId = pid;
        DiscordTokenProvider.IsManualMode      = false;

        Stage        = AttachStage.Detecting;
        FetchDone    = false;
        GatherDone   = false;
        ValidateDone = false;
        DetectError  = string.Empty;
        SelectCommand.RaiseCanExecuteChanged();

        await DiscordTokenProvider.FindTokenAsync();
        FetchDone = true;

        if (Keys is not null)
            await Keys.RefreshAsync();
        else
            await Task.Run(() => DiscordCookieProvider.CanReadLocalData());
        GatherDone = true;

        using (var api = new DiscordApiClient())
        {
            var validated = await api.TryAuthenticateAsync() && await api.FetchCurrentUserAsync() is not null;
            if (!validated)
            {
                DetectError = string.IsNullOrEmpty(api.LastError)
                    ? "couldn't validate a discord profile for this process - make sure you're signed in on it, or try another process"
                    : $"discord rejected validation - {api.LastError}";
                Stage = AttachStage.Picker;
                SelectCommand.RaiseCanExecuteChanged();
                return;
            }
        }
        ValidateDone = true;

        await Task.Delay(300);

        SelectCommand.RaiseCanExecuteChanged();
        ProcessSelected?.Invoke(this, pid);
    }
}
