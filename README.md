# Foulzer's Discord Badge Spoofer

A local game-detection farm for Discord. It feeds Discord's client a real
process with a real executable name so Discord's own detection sees you
"playing" a game, no patching, no injection, no client internals touched.

Useful for:

* The **Game Variety** profile badge, which counts distinct detectable games.
* **Game hours**, since Discord tracks how long you've shown as playing.
* Discord's **game-related quests** that check for a detectable game running,
  since they use the same detection as the badge.

> [!WARNING]
> Automating game activity is against Discord's Terms of Service. Read the
> full warnings near the bottom before you run this on an account you care
> about.

---

## Smart Farm (the main feature)

This is the one you actually want to use. Give it a list of games, how many
hours each one should show, and how fast it should move, and it builds a
queue and runs the whole thing on its own: staging each game, holding it for
its dwell time, closing it, and moving to the next one, with no babysitting.

* Set hours per game up to 100,000, and it'll total everything up for you
  (abbreviated once it gets into the millions, like `1.2M`).
* Search and queue games in bulk instead of one at a time.
* Leave it running in the background while you do something else; the
  Activity tab shows you exactly what it's doing live.

## Other tabs

* **Classic Farm** - the manual version of Smart Farm: search the catalog
  and run one game at a time yourself.
* **Fake a game** - show a single specific game as active right now, with
  live art and a running clock.
* **Activity** - a live log and status view of whatever the farm engine is
  currently doing.
* **Account** - pulls your profile from Discord so you can see what's about
  to be sent before you run anything.
* **Keys** - scans and pins the Discord token and cf_clearance cookie it
  needs from your local Discord install, or you can paste both in by hand.

---

## How it works

Discord watches the process table for executable names it recognizes. A
placeholder binary named exactly like a real game's executable is enough for
Discord to conclude you're playing it.

```
data/games.json          10,000+ games with Windows executables, pulled
                          straight from Discord's own API
        |
        v
engine/dummygamehost      stages a copy of the placeholder under each
                          title's real executable name
        |
        v
engine/farmengine         launches it, holds the dwell window, closes it,
                          moves to the next title
        |
        v
Discord                  native detection fires -> visibleGame=VALORANT
```

It also talks to Discord's local RPC pipe directly, so the presence shows up
immediately instead of waiting on the next detection poll.

> [!NOTE]
> This currently flies under Discord's radar and isn't a known detection
> target. That can change at any time if Discord tightens things up, so
> treat it as undetected today, not undetected forever.

---

## Requirements

* Windows.
* Discord desktop client, running and logged in.
* **.NET 10.0 Desktop Runtime (x64)** - download from
  https://dotnet.microsoft.com/en-us/download/dotnet/10.0 (grab the
  "Desktop Runtime" x64 installer, not the SDK, unless you're building from
  source). Any 10.0.x patch works; this was built and tested against
  10.0.13.

---

## Build

Requires the .NET 10 SDK.

```powershell
dotnet build src/FoulzDiscordBadgeSpoofer/FoulzDiscordBadgeSpoofer.csproj -c Release
```

Run it:

```powershell
.\src\FoulzDiscordBadgeSpoofer\bin\Release\net10.0-windows\FoulzDiscordBadgeSpoofer.exe
```

Useful switches:

| switch | effect |
|---|---|
| `--selftest` | headless: loads the catalog, stages VALORANT, confirms Discord detects it, reads the token, prints a report to `%LOCALAPPDATA%\FoulzDiscordBadgeSpoofer\logs\selftest.txt` |
| `--autostart` | start a farm session the moment the window opens |
| `--page=farm` | open on a given page (`farm`, `info`, `credits`) |

---

## Privacy

Everything happens on this machine.

* The Discord token and cf_clearance cookie are read from Discord's own
  local storage purely to talk to Discord's API as you. They are only ever
  sent to `discord.com`.
* The catalog comes from `discord.com/api/v9/games/detectable`.
* Nothing is uploaded, logged off-machine, or forwarded anywhere. No
  telemetry, no updater, no third-party package in the build.

---

## Warnings

> [!WARNING]
> Automating game activity is **against Discord's Terms of Service**. It can
> get badge progress removed, your account warned, or your account
> suspended. Badge and quest rules are not public and can change without
> notice.
>
> **Use an account you don't care about losing.** Do not run this on your
> main.

> [!WARNING]
> For legit-looking use, if you want to keep risk low: keep your game
> variety badge under roughly **2,000-4,000 games** and your total game
> hours under roughly **7,000-9,000 hours**. Going far past that starts to
> look nothing like a real player and is more likely to get flagged if
> Discord ever starts actively checking for it.

A couple more things worth knowing:

* Badges only update **once per day**, and Discord's backend can take
  **24-48 hours** to reflect newly detected games.
* Detection is not foolproof. Discord samples behavior and can discard
  progress it doesn't believe. A slow rotation with plausible dwell times
  behaves like a person who owns a lot of games; a fast spin does not.
