# Foulzer's Discord Badge Spoofer

A Discord game farming tool. Builds the **Game Variety** badge, the
**Game Time** badge, and covers game-related **quests**.

> [!IMPORTANT]
> Discord patched game time farming, so only your **Game Variety** badge will update now.

> [!IMPORTANT]
> By using this app, you agree to let it read your Discord token and
> cf_clearance cookie from your local Discord install, or you can enter
> both yourself manually instead. Neither one is ever stored, everything
> stays local, and the full source is right here in this repo so you can
> check that yourself.

> [!IMPORTANT]
> Using your token outside the official client is against Discord's
> Terms of Service in general, though there's realistically no way for
> Discord to detect that part on its own.

---

## Smart Farm

The main feature. Claims games straight through Discord's own API as
played events, no game ever actually runs on your PC. Pick specific games
with their own hours each, or just claim the whole catalog at once. Hours
per game go up to 100,000, and it runs the whole queue on its own.

> [!NOTE]
> This is the part that talks to Discord's API directly, which is why
> the warnings below exist. Classic Farm and Fake a game only spoof
> local process detection, nothing API-side.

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
> You can check your current badge tier and progress on the Account tab.
> Smart Farm also has a built-in calculator: set the games count and hours
> per game and it shows you the live total, so you can dial in an exact
> number instead of guessing. Running this through a VPN (Cloudflare's
> WARP works fine) so it's not on the same IP you normally use that
> account from is optional, but it's a tiny bit of extra safety if you
> want it.

## Classic Farm / Fake a game

These actually launch a placeholder exe renamed to match a real game, so
Discord's live process detection picks it up and shows it as your current
Rich Presence. Use this when you want a game to look live right now. No
API calls, so the warnings above don't apply here.

> [!NOTE]
> This also covers game-related quests that require playing a specific
> game for X minutes, since those just check the same detection. You
> don't need to own the game, you just need Discord to see the right
> exe name running.

## Other tabs

- **Activity** - live log of whatever's currently running.
- **Account** - shows your Discord profile before anything runs.
- **Keys** - auto-scans and pins your Discord token and cf_clearance cookie,
  or paste them in yourself.

---

## Requirements

- Windows, Discord desktop client running and logged in.
- **.NET 10.0 Desktop Runtime (x64)**:
  https://dotnet.microsoft.com/en-us/download/dotnet/10.0
  (tested on 10.0.13, any 10.0.x works)

> [!NOTE]
> In Discord's settings under Privacy & Safety, **"Use data to improve
> Discord"** and **"Use data to personalize my Discord experience"**
> both need to be turned on, or your badges won't actually update.

## Build

```powershell
dotnet build src/FoulzDiscordBadgeSpoofer/FoulzDiscordBadgeSpoofer.csproj -c Release
.\src\FoulzDiscordBadgeSpoofer\bin\Release\net10.0-windows\FoulzDiscordBadgeSpoofer.exe
```

> [!NOTE]
> The app stores its own data in `%LOCALAPPDATA%\FoulzDiscordBadgeSpoofer`
> (staging files, logs, played games list). If you want to use it once
> and remove all traces, just delete that folder afterward.
