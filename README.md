# Foulzer's Discord Badge Spoofer

A Discord game farming tool. Builds the **Game Variety** badge, racks up
game hours, and covers game-related quests.

> [!WARNING]
> Against Discord's Terms of Service. Use an account you don't care about
> losing. Full warnings at the bottom.

---

## Smart Farm

The main feature. Claims games straight through Discord's own API as
played events, no game ever actually runs on your PC. Pick specific games
with their own hours each, or just claim the whole catalog at once. Hours
per game go up to 100,000, and it runs the whole queue on its own.

## Classic Farm / Fake a game

These actually launch a placeholder exe renamed to match a real game, so
Discord's live process detection picks it up and shows it as your current
Rich Presence. Use this when you want a game to look live right now.

## Other tabs

* **Activity** - live log of whatever's currently running.
* **Account** - shows your Discord profile before anything runs.
* **Keys** - auto-scans and pins your Discord token and cf_clearance cookie,
  or paste them in yourself.

---

## Requirements

* Windows, Discord desktop client running and logged in.
* **.NET 10.0 Desktop Runtime (x64)**:
  https://dotnet.microsoft.com/en-us/download/dotnet/10.0
  (tested on 10.0.13, any 10.0.x works)

## Build

```powershell
dotnet build src/FoulzDiscordBadgeSpoofer/FoulzDiscordBadgeSpoofer.csproj -c Release
.\src\FoulzDiscordBadgeSpoofer\bin\Release\net10.0-windows\FoulzDiscordBadgeSpoofer.exe
```

---

## Warnings

> [!WARNING]
> Can get badge progress removed, your account warned, or suspended.
> Don't run this on a main account.

> [!WARNING]
> To look legit, keep your game variety badge under roughly
> **2,000-4,000 games** and total hours under roughly **7,000-9,000**.
> Going way past that doesn't look like a real player.

Currently flies under Discord's radar, but that can change if Discord
tightens detection later. Badges also only update once a day and can take
24-48 hours to show new games.
