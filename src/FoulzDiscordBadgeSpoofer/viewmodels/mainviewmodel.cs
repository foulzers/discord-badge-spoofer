using FoulzDiscordBadgeSpoofer.Engine;

namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private string _pageTitle = "Farm";
    private string _pageSubtitle = "Rotate detectable games so Discord records them";
    private string _status = "idle";

    public MainViewModel()
    {
        Engine = new FarmEngine();
        Farm = new FarmViewModel(Engine);
        SmartFarm = new SmartFarmViewModel();
        Activity = new ActivityViewModel(Engine);
        Fake = new FakeViewModel(Engine);
        Information = new InformationViewModel();
        Credits = new CreditsViewModel();
        Keys = new KeysViewModel();
        Onboarding = new OnboardingViewModel();
        DiscordProcess = new DiscordProcessViewModel();

        Activity.SavedCount = Farm.SavedCount;
        Farm.SavedCountChanged += count => Activity.SavedCount = count;
    }

    public FarmEngine Engine { get; }

    public FarmViewModel Farm { get; }

    public SmartFarmViewModel SmartFarm { get; }

    public ActivityViewModel Activity { get; }

    public FakeViewModel Fake { get; }

    public InformationViewModel Information { get; }

    public CreditsViewModel Credits { get; }

    public KeysViewModel Keys { get; }

    public OnboardingViewModel Onboarding { get; }

    public DiscordProcessViewModel DiscordProcess { get; }

    public string PageTitle
    {
        get => _pageTitle;
        set => Set(ref _pageTitle, value);
    }

    public string PageSubtitle
    {
        get => _pageSubtitle;
        set => Set(ref _pageSubtitle, value);
    }

    public string Status
    {
        get => _status;
        set => Set(ref _status, value);
    }

    public int CatalogSize => GameCatalog.Count;
}
