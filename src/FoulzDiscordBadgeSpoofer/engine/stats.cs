namespace FoulzDiscordBadgeSpoofer.Engine;

public static class Stats
{
    public static int GamesPlayed;
    public static int GamesDetected;
    public static int Sessions;

    public static void Reset()
    {
        GamesPlayed = 0;
        GamesDetected = 0;
        Sessions = 0;
    }
}
