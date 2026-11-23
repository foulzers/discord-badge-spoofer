using System.IO;
using System.Reflection;

namespace FoulzDiscordBadgeSpoofer.Engine;

public static class AppPaths
{
    public static string LocalRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FoulzDiscordBadgeSpoofer");

    public static string StagingRoot { get; } = Path.Combine(LocalRoot, "staging");

    public static string LogRoot { get; } = Path.Combine(LocalRoot, "logs");

    public static string DiscordRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "discord");

    public static string DiscordLevelDb { get; } = Path.Combine(DiscordRoot, "Local Storage", "leveldb");

    public static string DiscordRendererLog { get; } = Path.Combine(DiscordRoot, "logs", "renderer_js.log");

    public static string PlayedFile { get; } = Path.Combine(LocalRoot, "played_games.txt");

    public static string ExtractEmbedded(string resourceName, string targetPath)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(resourceName);
        using var target = File.Create(targetPath);
        stream.CopyTo(target);
        return targetPath;
    }

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(LocalRoot);
        Directory.CreateDirectory(StagingRoot);
        Directory.CreateDirectory(LogRoot);
    }
}
