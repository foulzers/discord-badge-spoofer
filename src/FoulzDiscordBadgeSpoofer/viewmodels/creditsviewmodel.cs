namespace FoulzDiscordBadgeSpoofer.ViewModels;

public sealed class CreditsViewModel
{
    public string AppName => "Foulzer's Discord Badge Spoofer";

    public string Tagline => "A local badge spoofer for Discord's profile badges - Game Variety and beyond";

    public string Version => "1.0.0";

    public string EngineSummary =>
        "Reads executable names off the process table; each stage is a placeholder " +
        "wearing a real game's name.";

    public string PrivacySummary =>
        "Everything runs on this machine; the Discord token only ever returns to discord.com. " +
        "Nothing else leaves.";

    public string StackSummary =>
        "WPF on .NET 10, hand-written graphics, no packages, no telemetry.";

    public string SourceSummary =>
        "The full source of this application is public. Read it, fork it, audit it.";

    public string WarningSummary =>
        "This can violate Discord's official TOS. In practice they can't detect it - someone would " +
        "have to snitch. Keep it private, don't run it open.";

    public IReadOnlyList<CreditEntry> Credits { get; } = new List<CreditEntry>
    {
        new("Concept & Code", "Foulz"),
        new("Game detection research", "Game Badge Presence community"),
        new("Graphics engine", "Hand-drawn starfield, aurora, glass"),
        new("Catalog source", "discord.com/api/v9/games/detectable"),
        new("Badge tiers", "Discord Profile Badges 101")
    };

    public sealed record CreditEntry(string Role, string Credit);
}
