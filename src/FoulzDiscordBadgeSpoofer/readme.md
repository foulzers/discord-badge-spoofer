# Foulzer's Discord Badge Spoofer

A local, open-source game-detection farm for Discord's new **Game Variety**
profile badge.

Discord's badge counts *detectable games* — games Discord's own client can see
you running, the ones that light up above the You Bar. This app feeds that
detector a real process with a real executable name.

---

## How it works

Discord watches the process table for the executable names it knows about. A
placeholder binary named exactly like a real game's executable is enough for
the client to conclude you are playing it. No patching, no injection, no client
internals touched.

```
data/games.json          10,463 games with Windows executables, harvested
                         straight from Discord's own API
        |
        v
engine/dummygamehost     stages a copy of the placeholder under each
                         title's real executable name
        |
        v
engine/farmengine        launches it, holds the dwell window, closes it,
                         moves to the next title
        |
        v
Discord                 native detection fires -> visibleGame=VALORANT
```

Verified live against a real client:

```
[RunningGameStore] Running Games Changed {runningGames: Array(1), added: Array(1)}
[Clips] decider: handleRunningGamesChange visibleGame=VALORANT
   newPrimaryKey=c:/.../win64/valorant-win64-shipping.exe:VALORANT
```

The app also talks to Discord's local RPC pipe directly, so the presence shows
up before the detector's next poll.

---

## Layout

```
FoulzDiscordBadgeSpoofer/
├── app.xaml
├── app.xaml.cs
├── mainwindow.xaml
├── mainwindow.xaml.cs
├── FoulzDiscordBadgeSpoofer.csproj
├── readme.md
├── assets/            favicon + the embedded placeholder binary
├── data/              games.json - the catalog, embedded as a resource
├── engine/            everything that talks to Discord or the OS
│   ├── apppaths.cs
│   ├── badgetiers.cs
│   ├── discordapiclient.cs
│   ├── discordmodels.cs
│   ├── discordtokenprovider.cs
│   ├── dummygamehost.cs
│   ├── farmengine.cs
│   ├── gamecatalog.cs
│   ├── ipcpresence.cs
│   └── selftest.cs
├── interface/
│   ├── configuration/
│   │   └── configuration.cs
│   ├── graphics/
│   │   ├── elements/      spacefield, glasscard, playercard, statpill,
│   │   │                  progressring, softbutton, softlabel, sound,
│   │   │                  converters, elements.xaml, icons.xaml
│   │   ├── animations/    animations.xaml + animations.cs
│   │   ├── transitions/   transitions.xaml + transitions.cs
│   │   ├── images/        loader.cs
│   │   └── theme/         palette.cs
│   └── pages/
│       ├── farm/          farmpage.xaml + .cs
│       ├── information/   informationpage.xaml + .cs
│       └── credits/       creditspage.xaml + .cs
└── viewmodels/        farm, information, credits, main, observableobject
```

The graphics layer is hand written: a hue-derived palette, a starfield and
sparkle field, glass panels, progress rings, a floating player card, and
procedurally generated UI sounds. No third-party packages.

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

* The Discord token is read from Discord's own local storage
  (`%APPDATA%\discord\Local Storage\leveldb`) purely to populate the
  Account tab. It is only ever sent back to `discord.com`.
* The catalog comes from `discord.com/api/v9/games/detectable`.
* Nothing is uploaded, logged off-machine, or forwarded anywhere. There is no
  telemetry, no updater, and no third-party package in the build.

---

## Warnings

Automating game activity is **not** an official Discord feature. It can violate
the Terms of Service, and Discord may remove badge progress, warn the account,
or suspend it. Badge availability and progression rules are in beta and vary
per account.

Use an account you can afford to lose. Read the source — it is all here, and
it is all local.

Two more things worth knowing:

* Badges only update **once per day**, and Discord's backend can take
  **24-48 hours** to reflect newly detected games.
* Detection is not foolproof. Discord samples behaviour and can discard
  progress it does not believe. A slow rotation with plausible dwell times
  behaves like a person who owns a lot of games; a fast spin does not.
