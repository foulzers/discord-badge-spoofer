using System;
using System.Windows.Input;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class OnboardingViewModel : ObservableObject
{
    private bool _readReadme;
    private bool _agreeToken;

    public bool ReadReadme
    {
        get => _readReadme;
        set
        {
            if (Set(ref _readReadme, value))
            {
                Raise(nameof(BothChecked));
                Raise(nameof(ShowRequired));
                ContinueCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool AgreeToken
    {
        get => _agreeToken;
        set
        {
            if (Set(ref _agreeToken, value))
            {
                Raise(nameof(BothChecked));
                Raise(nameof(ShowRequired));
                ContinueCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool BothChecked => _readReadme && _agreeToken;

    public bool ShowRequired => !BothChecked;

    public RelayCommand ContinueCommand { get; }

    public event EventHandler? ContinueRequested;

    public OnboardingViewModel()
    {
        ContinueCommand = new RelayCommand(_ => ContinueRequested?.Invoke(this, EventArgs.Empty), _ => BothChecked);
    }
}
