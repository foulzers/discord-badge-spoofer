using System.IO;
using System.Reflection;
using System.Text.Json;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed class GameEntry
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<GameExecutable> Exes { get; set; } = new();
    public bool Overlay { get; set; }
    public bool Hook { get; set; }

    public GameExecutable? Preferred => Exes.FirstOrDefault(e => !e.IsLauncher)
                                      ?? Exes.FirstOrDefault();
}

public sealed class GameExecutable
{
    public string Name { get; set; } = string.Empty;
    public bool IsLauncher { get; set; }

    public string FileName
    {
        get
        {
            var cleaned = Name.Replace(">", string.Empty).Replace("\\", "/");
            var index = cleaned.LastIndexOf('/');
            return index >= 0 ? cleaned[(index + 1)..] : cleaned;
        }
    }

    public string Folder
    {
        get
        {
            var cleaned = Name.Replace(">", string.Empty).Replace("\\", "/");
            var index = cleaned.LastIndexOf('/');
            return index > 0 ? cleaned[..index] : string.Empty;
        }
    }
}

public static class GameCatalog
{
    private static readonly object Gate = new();
    private static List<GameEntry>? _cache;

    public static string[] PopularOrder { get; } =
    {
        "VALORANT", "Minecraft", "Fortnite", "Counter-Strike 2", "Overwatch 2", "Rocket League",
        "League of Legends", "Dota 2", "Apex Legends", "ROBLOX", "Destiny 2", "Cyberpunk 2077",
        "Terraria", "Rust", "Warframe", "ELDEN RING", "Hades", "Hollow Knight", "Stardew Valley",
        "Among Us", "Dead by Daylight", "HELLDIVERS 2", "Grand Theft Auto V Legacy", "The Witcher 3",
        "Baldur's Gate 3", "Diablo IV", "Path of Exile", "World of Warcraft", "FINAL FANTASY XIV",
        "Deep Rock Galactic", "War Thunder", "World of Tanks", "Rainbow Six Siege", "Escape from Tarkov",
        "Call of Duty", "Battlefield 2042", "Halo Infinite", "Ready or Not", "Squad", "Arma 3",
        "Garry's Mod", "Fall Guys", "Euro Truck Simulator 2", "BeamNG.drive", "Cities: Skylines II",
        "Factorio", "Satisfactory", "RimWorld", "Oxygen Not Included", "Frostpunk 2", "Civilization VI",
        "Age of Empires IV", "Crusader Kings III", "Europa Universalis IV", "Hearts of Iron IV",
        "Stellaris", "StarCraft II", "Warcraft III", "XCOM 2", "Into the Breach", "Hades II",
        "Dead Cells", "Celeste", "Cuphead", "Ori and the Will of the Wisps", "The Binding of Isaac",
        "Vampire Survivors", "Risk of Rain 2", "Slay the Spire", "Balatro", "Dave the Diver",
        "Disco Elysium", "Undertale", "Deltarune", "Resident Evil 4", "Silent Hill 2", "Dead Space",
        "Alan Wake 2", "Control", "The Last of Us Part I", "God of War Ragnarok", "Horizon Forbidden West",
        "Ghost of Tsushima", "Far Cry 6", "Death Stranding", "No Man's Sky", "Subnautica",
        "Sea of Thieves", "Monster Hunter Wilds", "Hogwarts Legacy", "Black Myth: Wukong",
        "METAL GEAR SOLID", "Persona 5", "Nioh 2", "Gran Turismo 7", "Frostpunk", "Deathloop"
    };

    public static List<GameEntry> All
    {
        get
        {
            lock (Gate)
            {
                return _cache ??= Load();
            }
        }
    }

    public static int Count => All.Count;

    private static List<GameEntry> Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream("FoulzDiscordBadgeSpoofer.data.games.json");
        if (stream is null) return new List<GameEntry>();

        using var reader = new StreamReader(stream);
        using var document = JsonDocument.Parse(reader.ReadToEnd());
        if (!document.RootElement.TryGetProperty("games", out var games)) return new List<GameEntry>();

        var list = new List<GameEntry>();
        foreach (var item in games.EnumerateArray())
        {
            var entry = new GameEntry
            {
                Id = item.TryGetProperty("id", out var id) ? id.GetString() ?? string.Empty : string.Empty,
                Name = item.TryGetProperty("name", out var name) ? name.GetString() ?? string.Empty : string.Empty,
                Overlay = item.TryGetProperty("overlay", out var overlay) && overlay.GetBoolean(),
                Hook = item.TryGetProperty("hook", out var hook) && hook.GetBoolean()
            };

            if (item.TryGetProperty("exes", out var exes))
            {
                foreach (var exe in exes.EnumerateArray())
                {
                    entry.Exes.Add(new GameExecutable
                    {
                        Name = exe.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty,
                        IsLauncher = exe.TryGetProperty("is_launcher", out var l) && l.GetBoolean()
                    });
                }
            }

            if (entry.Id.Length > 0 && entry.Name.Length > 0 && entry.Exes.Count > 0) list.Add(entry);
        }

        return list;
    }

    public static List<GameEntry> BuildRotation(int count)
    {
        var all = All;
        var byName = new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var game in all) byName.TryAdd(game.Name, game);

        var ordered = new List<GameEntry>();
        var taken = new HashSet<string>();

        foreach (var wanted in PopularOrder)
        {
            if (byName.TryGetValue(wanted, out var game) && taken.Add(game.Id)) ordered.Add(game);
        }

        foreach (var game in all)
        {
            if (taken.Add(game.Id)) ordered.Add(game);
        }

        if (count > 0 && ordered.Count > count) ordered = ordered.Take(count).ToList();
        return ordered;
    }

    public static List<GameEntry> Search(string query, int limit = 40)
    {
        if (string.IsNullOrWhiteSpace(query)) return All.Take(limit).ToList();
        var needle = query.Trim();

        var matches = All
            .Where(g => g.Name.Contains(needle, StringComparison.OrdinalIgnoreCase))
            .OrderBy(g => Rank(g.Name, needle))
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return matches.Take(limit).ToList();
    }

    public static int SearchTotal(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return All.Count;
        var needle = query.Trim();
        return All.Count(g => g.Name.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    private static int Rank(string name, string needle)
    {
        if (name.StartsWith(needle, StringComparison.OrdinalIgnoreCase)) return 0;
        var index = name.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
        if (index > 0 && (name[index - 1] is ' ' or '-' or '\'' or ':')) return 1;
        return 2;
    }
}
