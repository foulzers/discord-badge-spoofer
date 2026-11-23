using System.Text.Json;
using System.Text.Json.Serialization;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed class DiscordUser
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("username")] public string Username { get; set; } = string.Empty;
    [JsonPropertyName("global_name")] public string? GlobalName { get; set; }
    [JsonPropertyName("discriminator")] public string Discriminator { get; set; } = "0";
    [JsonPropertyName("avatar")] public string? Avatar { get; set; }
    [JsonPropertyName("banner")] public string? Banner { get; set; }
    [JsonPropertyName("accent_color")] public int AccentColor { get; set; }
    [JsonPropertyName("flags")] public int Flags { get; set; }
    [JsonPropertyName("public_flags")] public int PublicFlags { get; set; }
    [JsonPropertyName("bot")] public bool Bot { get; set; }

    public string DisplayName => string.IsNullOrWhiteSpace(GlobalName) ? Username : GlobalName!;

    public string Tag => Discriminator is "0" or "" ? DisplayName : $"{DisplayName}#{Discriminator}";
}

public sealed class DiscordBadge
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
    [JsonPropertyName("icon")] public string? Icon { get; set; }
    [JsonPropertyName("link")] public string? Link { get; set; }

    public string IconUrl => string.IsNullOrEmpty(Icon)
        ? string.Empty
        : $"https://cdn.discordapp.com/badge-icons/{Icon}.png?size=160";
}

public sealed class DiscordProfile
{
    [JsonPropertyName("user")] public DiscordUser User { get; set; } = new();
    [JsonPropertyName("badges")] public List<DiscordBadge> Badges { get; set; } = new();
    [JsonPropertyName("guild_badges")] public List<DiscordBadge> GuildBadges { get; set; } = new();
    [JsonPropertyName("premium_type")] public int PremiumType { get; set; }
    [JsonPropertyName("premium_since")] public JsonElement PremiumSince { get; set; }
    [JsonPropertyName("premium_guild_since")] public JsonElement PremiumGuildSince { get; set; }
    [JsonPropertyName("user_profile")] public JsonElement UserProfile { get; set; }

    public string Bio
    {
        get
        {
            if (UserProfile.ValueKind != JsonValueKind.Object) return string.Empty;
            return UserProfile.TryGetProperty("bio", out var bio) ? bio.GetString() ?? string.Empty : string.Empty;
        }
    }
}
