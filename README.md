# Foulzer's Discord Badge Spoofer

A Discord game farming tool. Builds the **Game Variety** badge, the
**Game Time** badge, and covers game-related **quests**.

> [!CAUTION]
> Using your Discord token outside the official client is against
> Discord's Terms of Service in general, though there's realistically no
> way for Discord to detect that part on its own.

---

## Smart Farm

The main feature. Claims games straight through Discord's own API as
played events, no game ever actually runs on your PC. Pick specific games
with their own hours each, or just claim the whole catalog at once. Hours
per game go up to 100,000, and it runs the whole queue on its own.

This is the part that actually talks to Discord's API directly, so it's
the one the warnings below are about. Classic Farm and Fake a game below
just spoof local process detection, nothing is sent to Discord that
wouldn't look like a normal game launching.

> [!WARNING]
> Undetected right now, and there's basically no way for Discord to
> validate this, so it'll probably stay that way for a while. Discord
> could still add detection down the line though, and this readme will
> get updated if that ever happens.

> [!CAUTION]
> Can get badge progress removed, your account warned, or suspended.
> Running this on a main account? See the tip below.

> [!TIP]
> To look legit, keep your game variety badge under roughly
> **2,000-4,000 games** and total hours under roughly **7,000-9,000**.
> Badges only update once a day and can take 24-48 hours to show new games.
> Running this through a VPN (Cloudflare's WARP works fine) so it's not on
> the same IP you normally use that account from is optional, but it's a
> tiny bit of extra safety if you want it.

## Classic Farm / Fake a game

These actually launch a placeholder exe renamed to match a real game, so
Discord's live process detection picks it up and shows it as your current
Rich Presence. Use this when you want a game to look live right now. This
only spoofs what's running locally, so none of the API-side warnings
above apply here.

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
