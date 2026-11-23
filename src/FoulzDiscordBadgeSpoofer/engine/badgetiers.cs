namespace FoulzDiscordBadgeSpoofer.Engine;

public static class BadgeTiers
{
    public sealed record Tier(string Name, int Games, string Descriptor);

    public static IReadOnlyList<Tier> Tiers { get; } = new List<Tier>
    {
        new("Sampler", 2, "2 detectable games"),
        new("Dabbler", 5, "5 detectable games"),
        new("Enthusiast", 10, "10 detectable games"),
        new("Ranger", 15, "15 detectable games"),
        new("Explorer", 20, "20 detectable games"),
        new("Adventurer", 30, "30 detectable games"),
        new("Voyager", 40, "40 detectable games"),
        new("Maverick", 60, "60 detectable games"),
        new("Polymath", 80, "80 detectable games"),
        new("Universalist", 100, "100+ detectable games")
    };

    public static Tier Current(int games)
    {
        var current = Tiers[0];
        foreach (var tier in Tiers)
        {
            if (games >= tier.Games) current = tier;
        }
        return current;
    }

    public static Tier? Next(int games)
    {
        foreach (var tier in Tiers)
        {
            if (games < tier.Games) return tier;
        }
        return null;
    }

    public static int ProgressToNext(int games)
    {
        var next = Next(games);
        if (next is null) return 100;
        var current = Current(games);
        var span = next.Games - current.Games;
        if (span <= 0) return 100;
        return (int)Math.Clamp((games - current.Games) / (double)span * 100, 0, 100);
    }

    public static int GamesUntilNext(int games)
    {
        var next = Next(games);
        return next is null ? 0 : Math.Max(0, next.Games - games);
    }
}
