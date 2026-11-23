using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class BadgeViewModel
{
    public string Id { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Link { get; init; } = string.Empty;
    public BitmapSource? Image { get; set; }
}

public sealed class InformationViewModel : ObservableObject
{
    private readonly DiscordApiClient _api = new();

    private string _displayName = "connecting";
    private string _tag = string.Empty;
    private string _bio = string.Empty;
    private BitmapSource? _avatar;
    private BitmapSource? _banner;
    private string _accountAge = "-";
    private string _premium = "No Nitro";
    private string _connectionState = "locating discord";
    private int _badgesFound;
    private bool _showCurrentGame = true;
    private int _varietyGames;
    private bool _varietyKnown;

    public InformationViewModel()
    {
        RefreshCommand = new RelayCommand(_ => _ = RefreshAsync());
    }

    public ObservableCollection<BadgeViewModel> Badges { get; } = new();

    public RelayCommand RefreshCommand { get; }

    public string DisplayName
    {
        get => _displayName;
        set => Set(ref _displayName, value);
    }

    public string Tag
    {
        get => _tag;
        set => Set(ref _tag, value);
    }

    public string Bio
    {
        get => _bio;
        set => Set(ref _bio, value);
    }

    public BitmapSource? Avatar
    {
        get => _avatar;
        set => Set(ref _avatar, value);
    }

    public BitmapSource? Banner
    {
        get => _banner;
        set => Set(ref _banner, value);
    }

    public string AccountAge
    {
        get => _accountAge;
        set => Set(ref _accountAge, value);
    }

    public string Premium
    {
        get => _premium;
        set => Set(ref _premium, value);
    }

    public string ConnectionState
    {
        get => _connectionState;
        set => Set(ref _connectionState, value);
    }

    public int BadgesFound
    {
        get => _badgesFound;
        set
        {
            Set(ref _badgesFound, value);
            Raise(nameof(BadgeSummary));
        }
    }

    public string BadgeSummary => $"{_badgesFound} profile badges";

    public bool ShowCurrentGame
    {
        get => _showCurrentGame;
        set
        {
            if (!Set(ref _showCurrentGame, value)) return;
            _ = _api.ShowCurrentGameAsync(value);
        }
    }

    public int VarietyGames
    {
        get => _varietyGames;
        set
        {
            Set(ref _varietyGames, value);
            Raise(nameof(VarietyTier));
            Raise(nameof(VarietyDescriptor));
            Raise(nameof(VarietyProgress));
            Raise(nameof(VarietyNext));
        }
    }

    public bool VarietyKnown
    {
        get => _varietyKnown;
        set
        {
            Set(ref _varietyKnown, value);
            Raise(nameof(VarietyNext));
        }
    }

    public static string NitroLabel(int premiumType) => premiumType switch
    {
        1 => "Nitro Classic",
        2 => "Nitro",
        3 => "Nitro Basic",
        _ => "No Nitro"
    };

    public string VarietyTier => BadgeTiers.Current(_varietyGames).Name;

    public string VarietyDescriptor => BadgeTiers.Current(_varietyGames).Descriptor;

    public double VarietyProgress => BadgeTiers.ProgressToNext(_varietyGames);

    public string VarietyNext
    {
        get
        {
            if (VarietyKnown)
            {
                var next = BadgeTiers.Next(_varietyGames);
                return next is null
                    ? "Universalist reached - every tier unlocked"
                    : $"{next.Name} at {next.Games} games ({BadgeTiers.GamesUntilNext(_varietyGames)} to go)";
            }

            return "Detected on this device so far - Discord's own counter is server-side.";
        }
    }

    public async Task LoadShowCurrentGameAsync()
    {
        var value = await _api.FetchShowCurrentGameAsync();
        if (value.HasValue) ShowCurrentGame = value.Value;
    }

    private CancellationTokenSource? _refreshCts;

    public async Task RefreshAsync()
    {

        _refreshCts?.Cancel();
        var cts = new CancellationTokenSource();
        _refreshCts = cts;
        var ct = cts.Token;

        ConnectionState = "validating discord token";
        if (!await _api.TryAuthenticateAsync(ct))
        {
            if (ct.IsCancellationRequested) return;
            ConnectionState = "no valid discord token found - sign in on the desktop app";
            return;
        }
        if (ct.IsCancellationRequested) return;

        ConnectionState = "fetching profile";
        var user = await _api.FetchCurrentUserAsync(ct);
        if (ct.IsCancellationRequested) return;
        if (user is null)
        {
            ConnectionState = string.IsNullOrEmpty(_api.LastError)
                ? "profile request failed"
                : $"profile request failed - {_api.LastError}";
            return;
        }

        DisplayName = user.DisplayName;
        Tag = user.Tag;

        var profile = await _api.FetchProfileAsync(user.Id, ct);
        if (ct.IsCancellationRequested) return;
        Bio = profile?.Bio ?? string.Empty;

        Badges.Clear();
        if (profile is not null)
        {
            foreach (var badge in profile.Badges)
            {
                Badges.Add(new BadgeViewModel
                {
                    Id = badge.Id,
                    Description = badge.Description,
                    Link = badge.Link ?? string.Empty,
                    Image = await ImageLoader.LoadAsync(badge.IconUrl)
                });
            }
        }
        BadgesFound = Badges.Count;

        var snowflake = long.TryParse(user.Id, out var parsed) ? parsed : 0L;
        var created = DateTimeOffset.FromUnixTimeMilliseconds((snowflake >> 22) + 1420070400000L);
        AccountAge = $"{(DateTimeOffset.UtcNow - created).TotalDays:N0} days old";
        Premium = NitroLabel(profile?.PremiumType ?? 0);

        VarietyGames = Stats.GamesDetected;
        VarietyKnown = profile?.Badges.Any(b => b.Id.StartsWith("game_variety", StringComparison.OrdinalIgnoreCase)) == true;

        var avatarTask = ImageLoader.LoadAsync(DiscordApiClient.AvatarUrl(user));
        var bannerTask = ImageLoader.LoadAsync(DiscordApiClient.BannerUrl(user));
        Avatar = await avatarTask;
        Banner = await bannerTask;
        if (ct.IsCancellationRequested) return;

        ConnectionState = "connected";
    }
}
