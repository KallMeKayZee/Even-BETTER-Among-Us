# Even BETTER Among Us

A customized build of [BetterAmongUs](https://github.com/D1GQ/BetterAmongUs) (BAU) for Among Us on PC. It keeps everything BAU does and adds more outfit presets with pages, a Find GL button that searches for glitched lobbies, a Game Summary tab, a cleaner main menu, and a companion mod (**CustomRoleTimers**) that lets the host type exact cooldowns, durations and crewmate vision values.

> **Unofficial.** This project is a fan-made fork. It is not affiliated with, endorsed by, or associated with Innersloth LLC, Among Us, D1GQ, or the BetterAmongUs team. All trademarks and copyrights related to Among Us belong to Innersloth LLC. See [Credits and license](#credits-and-license).

**Status:** `v1.13.0` (see the [changelog](CHANGELOG.md)), built from BAU `v1.3.4`. Made for Among Us `v19.0.0 / 2026.9.29`, played by the author on `v19.1.0 / 2026.12.1` (Steam, Windows). Other platforms are untested.

## What is in this repository

| Part | What it is | Where |
| --- | --- | --- |
| **Even BETTER Among Us** | The modified BetterAmongUs plugin (`BetterAmongUs.dll`) | [`src/`](src) |
| **CustomRoleTimers** | A separate small plugin for custom timers and crew vision | [`CustomRoleTimers/`](CustomRoleTimers) |
| **Installer** | A PowerShell script that installs everything into your game folder safely | [`tools/Install-EvenBetter.ps1`](tools/Install-EvenBetter.ps1) |
| **Install guides** | Step by step guides for Steam, Epic Games and the Microsoft Store (Xbox app) | [`docs/install/`](docs/install) |
| **Original BAU release** | The unchanged BetterAmongUs v1.3.4 zip (BepInEx loader, .NET runtime, original files) that is bundled into every release | [`vendor/`](vendor) |
| **Glitched lobbies** | What the Find GL button does, its settings and its limits | [`docs/GLITCHED-LOBBIES.md`](docs/GLITCHED-LOBBIES.md) |

## Features

### Changes on top of BetterAmongUs

- **More outfit presets, in pages.** BAU only has 6 presets (nameplate, hat, visor, skin and pet). Now there are up to 60, shown 6 per page.
  - `< page >` arrows under the presets. Both arrows are always visible. The arrow with no page behind it is dimmed, and clicking it only plays the click sound.
  - **Add Outfit** saves the outfit you are wearing as a new preset.
  - Hover a preset and a **red circle with a minus** appears. Click it to delete that preset. The first preset (the default Among Us outfit) can't be removed. Deleting the preset you are wearing switches you back to the default.
  - Presets are stored in BAU's data file, so existing presets carry over.
- **Find GL button.** On the Create Game screen, between REGION and CREATE GAME, one press automates the search for a glitched lobby: it creates a lobby on North America, plays a 35 second solo game, waits for the game's XP screen and reads the level it shows (a level of 1 while your real level is higher means glitched), and either leaves and tries again 2 seconds later, with no attempt limit, or stops and keeps that lobby open. A small panel at the top of the screen, styled like the game's own panels, shows each step and the verdict, with a **STOP** button (or **F8**). Settings are in the BepInEx config (section `GlitchedLobbyFinder`). It has been tested on normal lobbies, not yet on a real glitched one. See [`docs/GLITCHED-LOBBIES.md`](docs/GLITCHED-LOBBIES.md).
- **Custom game and role presets.** Three preset buttons under the game's own CORE SETTINGS and ROLES GALORE presets on the Game Presets tab. Left-click applies one (after the game's own warning popup), right-click opens a small menu to save the current game settings or role settings into it, rename it (up to 16 characters) or reset it. They are kept in `Better_Data/Settings/SettingsPresets.json` and only the host can use them, in Classic games.
- **Better User label fix.** A player is now marked as a Better User as soon as their BAU handshake packet arrives, even if the secret key exchange fails afterwards, and a warning is written to the log if it does. This is meant to bring back the "Better User" label above other BAU players' names. Since `1.10.0` a handshake that arrives before the other player has finished loading is kept and handled a moment later instead of being lost, the handshake answer also counts, and your handshake is sent again after 8 and 25 seconds to players that are still unknown. The log lists every handshake that arrives (`[RPC] Handshake received from ...`).
- **Game Summary tab** in the Match Info Guide. It shows the summary of the previous round, and the Match Info button is available in the lobby too. In the lobby it is just the game summary, titled **Game Summary**, with no tab button or grey tab strip (players, settings and roles have nothing to show there). During a round it has all four tabs.
- **Lobby timer.** A timer left of the Match Info button in the top right of the lobby counts down how long the lobby has before it closes. It works when you create a lobby and when you join one: if the game or the host tells your client the time left it is exact, a lobby picked from the public list starts from the age the list shows (shown with a ~), and a lobby joined by code counts down from 10:00 and is marked **UP TO**, because nobody can tell a joining player how old the lobby already is. It switches to the exact time as soon as the host (when also on Even BETTER Among Us) or the game tells your client. See the changelog for details.
- **Even BETTER Among Us title.** The title screen that shows after the Innersloth screen says **Even BETTER Among Us**.
- **Version warning popup removed.** The "Among Us version is above the supported versions" popup on the main menu is gone. The mismatch is only written to the log. (Set `ShowVersionWarning` to `true` in [`ClientPatch.cs`](src/Patches/Client/ClientPatch.cs) to bring it back.)
- **Cleaner look.** The BAU logo, green UI theme, custom mod stamp and version watermark are turned off, so the game looks vanilla. The normal Among Us ping display at the bottom of the screen is used instead of the BAU ping tracker, and colorblind text stays in its normal spot below the name.
- **Its own name everywhere.** The game shows **EvenBAU** and the Even BETTER Among Us version instead of BAU and the BAU version: the version text on the main menu, the Discord status, the console window (with an `EVEN BETTER AMONG US` banner), the log (`EvenBetterAmongUs[...]`) and the welcome notification and chat message.
- **Even Better User tag.** Players using Even BETTER Among Us show **Even Better User** above their name, players on the original BetterAmongUs still show **Better User**. The mod adds a few extra bytes to BAU's handshake packet for this, and the original BAU ignores them, so both can still play together.
- **`/scan` command.** Type `/scan` in the chat to check every other player in the lobby against your saved cheater lists (Sicko, AUM, Kill Network, Mod Menu Crew and players the anti-cheat flagged before) and against what the anti-cheat caught in this game. It lists who is flagged and why, and which players are Better Among Us users. As the host, `/scan kick` (or `/scan ban`) removes every flagged player in one go. A match on friend code or hashed PUID is confirmed; a match on the name alone is shown but never removed. It can only find what is already known, so a clean scan is not a guarantee.
- **Match Info button hides in the wardrobe.** The lobby Match Info button is hidden while the wardrobe is open, so it no longer covers the Cosmicube tab, and comes back when the wardrobe closes.

Everything else in BetterAmongUs (anti-cheat, host tools, commands, options, and so on) works as in the original. See the [BAU README](https://github.com/D1GQ/BetterAmongUs#readme) for the full feature list and commands.

### CustomRoleTimers

A separate plugin, so it also works without BAU. The host can set values the normal game doesn't allow.

- **Wider ranges.** Every setting measured in **seconds** (role cooldowns, durations, timers) goes from `0s` to `999s`. **Crewmate Vision** and **Crewmate Flashlight Size** go from `0x` to `20x`.
- **Type an exact value.** Click a number box, type something like `12.5`, and press `Enter`. `Esc` or clicking elsewhere cancels the typing and shows the old value again, without closing the menu, and you can click the same or another box right away. Press `Esc` again (with nothing being edited) to close the menu.
- Only settings in seconds and the two crew vision settings change. Counts such as impostors or emergency meetings keep their normal limits.
- Only the host can change values, as in the normal game. The values reach other players through the game's normal settings sync, so they don't need the mod.
- It ignores the disabled number boxes BAU uses for its own options.
- The limits can be changed in `BepInEx/config/com.evenbetteramongus.customroletimers.cfg` after the first launch.

> The servers may reject or reset values far outside the normal range, especially in public lobbies. If a value jumps back after you set it, that is the server, not the mod.

## Installation

Pick the guide for the store you play Among Us on (Windows). All of them use the same single zip, which already contains the BepInEx mod loader and the original BetterAmongUs `v1.3.4` files, so **nothing else has to be downloaded**.

| Store | Guide | Status |
| --- | --- | --- |
| **Steam** | [Install on Steam](docs/install/steam.md) | Made and tested here |
| **Epic Games** | [Install on Epic Games](docs/install/epic-games.md) | Not tested yet |
| **Microsoft Store / Xbox app** | [Install on the Microsoft Store](docs/install/microsoft-store.md) | Not tested yet |

The short version, the same for all three:

1. **Download the zip.** Get `Even-BETTER-Among-Us-vX.Y.Z.zip` (the newest version) from the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page and extract it anywhere except the game folder.
2. **Close Among Us**, then right-click `Install-EvenBetter.ps1` and choose **Run with PowerShell**. It looks for Among Us on Steam, Epic Games and the Xbox app by itself (and asks you if it finds several copies or none), backs up your current `BetterAmongUs.dll` once, keeps your existing `BepInEx.cfg`, and copies everything in the `game-files` folder into the game folder.
3. **Start the game from its launcher.** The first start takes longer while BepInEx prepares itself. A console window with `EVEN BETTER AMONG US` opens, and the main menu shows `EvenBAU` with the version.

The guides also explain how to find the game folder and copy the files by hand, how to check that it works, how to update, and what to do when something goes wrong on that store. They are in the zip too, in the `install-guides` folder.

Already have BepInEx or BetterAmongUs installed? You can also just copy the two loose files from the release page, `BetterAmongUs.dll` and `CustomRoleTimers.dll`, into `<Among Us folder>/BepInEx/plugins`.

The bundled files are the unchanged [BetterAmongUs v1.3.4 release](https://github.com/D1GQ/BetterAmongUs/releases/tag/v1.3.4) for Steam, Epic Games and Microsoft Store (64 bit), see [`vendor/`](vendor) and `THIRD-PARTY-NOTICES.txt` in the zip. The Itch.io build of the original (32 bit), Linux and Steam Deck are not covered.

To go back to the original, put the original `BetterAmongUs.dll` back (the installer saves your old one as `BetterAmongUs.dll.backup`) and delete `CustomRoleTimers.dll`.
> **Careful with BAU's in-game updater.** It still checks the original BetterAmongUs repository. If the original ever publishes a new version and the update button appears in the main menu, pressing it would replace this build with the original. Update from this repository's Releases page instead.

## Versions and updates

Every update, change, bug fix or new feature is released under a version number, listed in the [changelog](CHANGELOG.md) and published on the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page. The first version of Even BETTER Among Us is `1.0.0`, and the current one is `1.13.0`. Versions `1.0.0` to `1.5.0` were private builds, so only `1.6.0` and later are published as releases. How a release is made is described in [`docs/RELEASING.md`](docs/RELEASING.md).

## Building from source

Requirements: the [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) and Windows PowerShell (the build runs a couple of helper scripts).

```powershell
# Even BETTER Among Us (BetterAmongUs.dll)
dotnet build src -c Release
# -> src/bin/Release/net6.0/BetterAmongUs.dll

# CustomRoleTimers
dotnet build CustomRoleTimers -c Release
# -> CustomRoleTimers/bin/Release/net6.0/CustomRoleTimers.dll
```

The projects reference the `AmongUs.GameLibs.Steam` NuGet package (`2026.9.29`) and BepInEx 6 (IL2CPP), which are restored automatically. If the build tries to copy the DLL into your game folder, add `-p:CopyToGame=false`.

The BAU project rejects some C# null operators (for example `??=`) because they break under IL2CPP. The build tells you if you used one.

## Known limitations

- Built for Among Us `2026.9.29`. It loaded and ran on `2026.12.1` for the author, but the game changes often and parts of it may break after other updates.
- Only tested on Steam for Windows. Linux, Android (Starlight) and itch.io are untested.
- The Find GL button relies on a bug in Innersloth's servers. It plays real solo games on your account (they earn XP), and a real glitched lobby has not been seen by it yet. Use an account you can afford to lose.
- The outfit preset UI has only been tried on the author's own setup. If a layout looks off for you, please open an issue with a screenshot.
- The Better User label fix is a hardening of the detection code. If other players still don't show it, they may be on a BAU version that can't talk to this one.
- The **Even Better User** tag depends on the extra bytes in the handshake packet. Reading the original BAU code shows it ignores them, but this has not been tried yet with a real BAU player in a lobby.
- BAU's anti-cheat has not been tested against extreme CustomRoleTimers values.

## Credits and license

- **BetterAmongUs** is created by **D1GQ**, with contributions from Nyx and At0mBomba. This project is a modified copy of [their work](https://github.com/D1GQ/BetterAmongUs) (v1.3.4) and would not exist without it. Please support the original.
- **CustomRoleTimers**, the outfit presets, the Find GL button and the other changes above were made for this fork.
- Uses [BepInEx](https://github.com/BepInEx/BepInEx) and [Harmony](https://github.com/pardeike/Harmony). The release zip bundles the original BetterAmongUs v1.3.4 release (which contains BepInEx and the .NET runtime) unchanged, see [`vendor/THIRD-PARTY-NOTICES.txt`](vendor/THIRD-PARTY-NOTICES.txt) for the licenses.

BetterAmongUs is licensed under the **GNU General Public License v3.0**, so this fork is too. See [`LICENSE`](LICENSE). The full list of changes is in [`CHANGELOG.md`](CHANGELOG.md), and the git history keeps the original authors' commits.

## Contributing

Bug reports and ideas are welcome in [Issues](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/issues). Include your Among Us version, a screenshot if it's a visual problem, and the relevant part of `BepInEx/LogOutput.log`.

## Disclaimer

Even BETTER Among Us is an unofficial, fan-made mod for Among Us. It is not affiliated with, endorsed by, or associated with InnerSloth LLC or the official Among Us game. It is made purely for entertainment. Modding the game is done at your own risk, and nobody here can promise that Innersloth will allow it.
