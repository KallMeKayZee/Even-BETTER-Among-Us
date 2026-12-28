# Even BETTER Among Us

[![Join the Discord](https://img.shields.io/badge/Discord-Join%20the%20EBAU%20server-5865F2?logo=discord&logoColor=white)](https://discord.gg/Kbn5WJqfwt)

**💬 Join the community: [discord.gg/Kbn5WJqfwt](https://discord.gg/Kbn5WJqfwt)** for downloads, help, bug reports, suggestions, glitched lobbies and development updates. The first 100 members get the exclusive 🏅 First 100 role and priority on their suggestions.

A customized build of [BetterAmongUs](https://github.com/D1GQ/BetterAmongUs) (BAU) for Among Us on PC. It keeps everything BAU does and adds more outfit presets with pages, an Auto Farm that farms XP and beans by itself in lobbies you host alone (with routines you build from blocks), a Spoof IP region, a Game Summary tab, a cleaner main menu, and a companion mod (**CustomRoleTimers**) that lets the host type exact cooldowns, durations and crewmate vision values.

> **Unofficial.** This project is a fan-made fork. It is not affiliated with, endorsed by, or associated with Innersloth LLC, Among Us, D1GQ, or the BetterAmongUs team. All trademarks and copyrights related to Among Us belong to Innersloth LLC. See [Credits and license](#credits-and-license).

**Status:** `v1.20.2` (see the [changelog](CHANGELOG.md)), built from BAU `v1.3.4`. Made for Among Us `v19.0.0 / 2026.9.29`, played by the author on `v19.1.0 / 2026.12.1` on Windows, tested on the Steam, Epic Games, Microsoft Store and itch.io versions.

## What is in this repository

| Part | What it is | Where |
| --- | --- | --- |
| **Even BETTER Among Us** | The modified BetterAmongUs plugin (`BetterAmongUs.dll`) | [`src/`](src) |
| **Auto Farm engine** | The farm's own project (`EBAU.Farm`), built with `src` and packed inside `BetterAmongUs.dll` | [`farm/`](farm) |
| **CustomRoleTimers** | A separate small plugin for custom timers and crew vision | [`CustomRoleTimers/`](CustomRoleTimers) |
| **Installer** | `Install EBAU.bat` (double-click) runs the installer script, which asks for your store, finds the game and installs everything safely | [`tools/Install-EvenBetter.ps1`](tools/Install-EvenBetter.ps1) |
| **Install guides** | Step by step guides for Steam, Epic Games, the Microsoft Store (Xbox app) and itch.io | [`docs/install/`](docs/install) |
| **Original BAU release** | The unchanged BetterAmongUs v1.3.4 zip (BepInEx loader, .NET runtime, original files) that is bundled into every release | [`vendor/`](vendor) |
| **Auto Farm** | What the Auto Farm does, its menu, its settings and its limits | [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md) |
| **Unit tests** | Tests for the plain logic (chat splitting, role lookup, `/maxplayers` rules, presets, leaderboard, game summary). Run `dotnet test tests\EBAU.Tests` | [`tests/EBAU.Tests/`](tests/EBAU.Tests) |

## Features

### Changes on top of BetterAmongUs

- **Outfit presets with no limit, in pages.** BAU has 6 fixed presets (nameplate, hat, visor, skin and pet). Here you see the Among Us Preset plus only the presets you made (Preset 1, Preset 2 and so on), with no limit, shown 6 per page. Deleting one renumbers the rest.
  - `< page >` arrows under the presets. The back arrow shows when there is an earlier page, the forward arrow when there is a later one.
  - **Add Outfit** saves the outfit you are wearing as a new preset.
  - Hover a preset and a **red circle with a minus** appears. Click it to delete that preset. The first preset (the default Among Us outfit) can't be removed. Deleting the preset you are wearing switches you back to the default.
  - Presets are stored in BAU's data file, so existing presets carry over.
- **Auto Farm.** On the Create Game screen, just above CREATE GAME (Steam, Epic Games and itch.io; it is off on the Microsoft Store version, see below). Rebuilt from the ground up in `1.18.5`: it farms XP from shield cracks in a lobby you host alone, drains the banked XP between rounds, and runs whole nights by itself through **routines**. It opens a compact window with colour-coded cards: **LIVE** bars with icons (cracks a second, turn or drain time, level with the **+N** levels still to come, beans), the routine's phase in colour (Find lobby, Test, Farm, Drain, Retry), the turn dial and the lobby card (green with **GLITCHED!** when the lobby pays). On **RUN**, **Run** starts a routine at once and **Stop** takes you back to the main menu with your real level showing on the account tab right away; clicking a routine opens a Scratch-style **block editor** to change its steps. Two routines (Automatic Level Farm, Bean Farm) and four presets (Solo Farm, Drain, Bean Drain, OFF) come ready and run as they are: install EBAU, press **Run**, nothing to change. More tabs: ACTION, KEYS (rebindable hotkeys that work even when the game isn't in front), SETUP and VISUAL (24 colour themes). While the farm is on, **Delete** shows and hides the window, and a small farm bar in the bottom left shows its progress with Menu and Stop. It keeps the PC awake and restarts the game if it freezes, closes or loses its sign-in. Crashes, freezes and errors are written to `crash log.txt` (every session) and `latest crash log.txt` (this session) in the Among Us folder. See [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md).
- **Spoof IP.** A **Spoof IP** entry in the region dropdown. Pick it and **IP** and **PORT** rows appear beside the dropdown, in the game's own style; lobbies you make then go to that server, so you can force a glitched lobby without the Auto Farm. The last IP and port are remembered.
- **Cosmetics search.** A search box at the top right of the Hats, Skins, Visors, Pets, Nameplates and Cosmicubes tabs. Every item has tags for what it is, where it comes from (collab, event, map, bundle, cosmicube) and what it looks like, so "avatar", "christmas", "cat ears" or "sunglasses" find the right items even when their names are puns. It understands phrases, words that mean the same, and small typos. Add your own tags in `Better_Data\cosmetic-tags.tsv`.
- **EBAU news in the announcements.** The announcements on the main menu have an item for every Even BETTER Among Us version, with its date, a headline, the full list of changes and a link to the release, marked with the EBAU logo. Like the game's own news, each one shows the "new" mark until you open it once. New versions bring their own news with them (it is built from the changelog).
- **Main menu shimmer and Discord link.** The EvenBAU version and **By Seanneverleft** in the bottom left of the main menu shimmer through shades of green, and clicking **By Seanneverleft** (with the Discord logo) opens the [EBAU Discord server](https://discord.gg/Kbn5WJqfwt) in your browser.
- **Custom game and role presets.** Three preset buttons under the game's own CORE SETTINGS and ROLES GALORE presets on the Game Presets tab. Left-click applies one (after the game's own warning popup), right-click opens a small menu to save the current game settings or role settings into it, rename it (up to 16 characters) or reset it. They are kept in `Better_Data/Settings/SettingsPresets.json` and only the host can use them, in Classic games.
- **Better User label fix.** A player is now marked as a Better User as soon as their BAU handshake packet arrives, even if the secret key exchange fails afterwards, and a warning is written to the log if it does. This is meant to bring back the "Better User" label above other BAU players' names. Since `1.10.0` a handshake that arrives before the other player has finished loading is kept and handled a moment later instead of being lost, the handshake answer also counts, and your handshake is sent again after 8 and 25 seconds to players that are still unknown. The log lists every handshake that arrives (`[RPC] Handshake received from ...`).
- **Game Summary tab** in the Match Info Guide. It shows the summary of the previous round, and the Match Info button is available in the lobby too. In the lobby it is just the game summary, titled **Game Summary**, with no tab button or grey tab strip (players, settings and roles have nothing to show there). During a round it has all four tabs.
- **Lobby timer.** A timer left of the Match Info button in the top right of the lobby counts down how long the lobby has before it closes. It works when you create a lobby and when you join one: if the game or the host tells your client the time left it is exact, a lobby picked from the public list starts from the age the list shows (shown with a ~), and a lobby joined by code counts down from 10:00 and is marked **UP TO**, because nobody can tell a joining player how old the lobby already is. It switches to the exact time as soon as the host (when also on Even BETTER Among Us) or the game tells your client. When you host, every extension the server offers is accepted by itself (no command needed), and each time the lobby gets more time a green **+5:00** pops up under the timer for a moment. See the changelog for details.
- **Even BETTER Among Us title.** The title screen that shows after the Innersloth screen says **Even BETTER Among Us**.
- **Version warning popup removed.** The "Among Us version is above the supported versions" popup on the main menu is gone. The mismatch is only written to the log. (Set `ShowVersionWarning` to `true` in [`ClientPatch.cs`](src/Patches/Client/ClientPatch.cs) to bring it back.)
- **Cleaner look.** The BAU logo, green UI theme, custom mod stamp and version watermark are turned off, so the game looks vanilla. The normal Among Us ping display at the bottom of the screen is used instead of the BAU ping tracker, and colorblind text stays in its normal spot below the name.
- **Its own name everywhere.** The game shows **EvenBAU** and the Even BETTER Among Us version instead of BAU and the BAU version: the version text on the main menu, the Discord status, the console window (with an `EVEN BETTER AMONG US` banner), the log (`EvenBetterAmongUs[...]`) and the welcome notification and chat message.
- **Even Better User tag.** Players using Even BETTER Among Us show **Even Better User** above their name, players on the original BetterAmongUs still show **Better User**. The mod adds a few extra bytes to BAU's handshake packet for this, and the original BAU ignores them, so both can still play together.
- **`/scan` command.** Type `/scan` in the chat to check every other player in the lobby against your saved cheater lists (Sicko, AUM, Kill Network, Mod Menu Crew and players the anti-cheat flagged before) against what the anti-cheat caught in this game, and against the community cheater list at [ncau.net](https://ncau.net/cheaters) (No Cheaters Among Us), by friend code. A player on the NCAU list is shown with what the site says about them now: the cheats used, when they were last seen cheating, the names they are known by and a link to their entry (players NCAU marks as stopped cheating are shown but not removed). The NCAU list is downloaded on the first scan and kept for 6 hours. It lists who is flagged and why, and which players are Better Among Us users. As the host, `/scan kick` (or `/scan ban`) removes every flagged player in one go. A match on friend code or hashed PUID is confirmed; a match on the name alone is shown but never removed. It can only find what is already known, so a clean scan is not a guarantee.
- **The anti-cheat asks before it removes anyone.** When the anti-cheat would kick or ban a player in the lobby you host, it says who was detected and why in the chat and waits: type `/y` to kick or ban them (the **When cheating** setting decides which) or `/n` to let them stay. After a no it asks again only if the player triggers the anti-cheat again. Players you trust go on the whitelist: `/whitelist add {player}` (a name, friend code or ID from the lobby, or any friend code), `/whitelist remove {player}`, and `/whitelist` to see the list. Whitelisted players are never checked, flagged or asked about, in any lobby, and the list is kept between games.
- **`/banlist` and `/unban`.** `/banlist` lists the players banned from the lobby you host and `/unban {number or name}` lets one back in (also off the permanent ban list). Among Us servers can not lift a ban, so in your own lobby a ban is sent to the server as a kick and EBAU keeps the player out itself; a new lobby starts with an empty list.
- **No Auto Farm on the Microsoft Store version.** Farming on the Microsoft Store version can leave an account stuck, so that every glitch lobby starts at level 100 and drains add no levels. On that version the farm menu does not open and routines do not start; everything else works. Farm on the Steam, Epic Games or itch.io version.
- **`/afk` mode.** Type `/afk` in the chat and EBAU plays along while you're away: in meetings where you're alive it votes for a random living player (or skips if there's nobody else), and after each round **Continue** and **Play Again** are pressed for you. A small red dot in the top-left corner shows while it's on. As the host, the game also starts by itself once the lobby is full (4/4, 9/9, 10/10, 15/15 and so on) or has 10 players in an 11 player lobby, after waiting 3 seconds so the last player has loaded in. Type `/afk` again to turn it off.
- **Victory music on the SFX slider.** The victory and defeat music on the end screen plays through the **SFX** volume instead of the Music volume. **Play Victory Music** in Better Options turns it off completely.
- **Ghosts see votes live.** While you're dead, each player's vote shows on the meeting screen the moment they cast it (their coloured icon on the player they voted for, or under Skipped Voting), instead of only when everyone has voted. This also shows names when votes are anonymous. Living players see the meeting as normal.
- **Engineers use the vent key.** The Impostor vent key (Use Vent as Impostor in the key bindings) also takes Engineers in and out of vents, with the normal cooldown and time limit.
- **Move through vents with WASD.** While you're in a vent, W, A, S and D move you to the connected vent in that direction, the same as clicking its arrow.
- **Task count on the task bar.** The task bar shows how many tasks the crew has fully finished, and follows the host's task bar update setting.
- **Checkmark for the same version.** The green checkmark next to a player's Even Better User tag means they run the same EBAU version as you.
- **Lobby commands.** `/explain <role>` sends a full explanation of any role (with your lobby's values) to the chat for everyone. `/maxplayers <4-15>` changes the real lobby size on the server. `/leaderboard` shows everyone's stats since you joined the lobby (wins, kills, tasks, times Impostor and Crewmate, meetings and more), `/leaderboard send` posts them and `/leaderboard clear` starts them over. `/sendsummary` posts a summary of the last finished game. `/explain`, `/leaderboard send` and `/sendsummary` work for every player, not only the host. Messages are split to fit the chat and sent in order. Typing `/` suggests `/commands`, and suggestions line up with what you type in any case.
- **A clearer Stats screen.** My Account, Stats groups your numbers under headings in two columns, sized to fit, and the Roles page is a table of every role's wins and stats.
- **The anti-cheat never kicks or bans by itself.** Cheaters, your ban lists, banned chat patterns and the minimum level all ask you first (`/y` or `/n`), and whitelisted players never trigger anything.
- **Coloured map rooms.** Rooms that show on the admin table are coloured on the map in a colour that suits each room; hallways and outside keep the normal colour. **Coloured Map Rooms** in Better Options turns it off.
- **RESTART, JOIN LAST GAME and our own credits.** A RESTART button between CREDITS and QUIT restarts the game with EBAU through your store. JOIN LAST GAME under JOIN GAME rejoins the last lobby you joined. The CREDITS screen shows EBAU's credits and logo, with Discord and GitHub buttons in place of Facebook and X.
- **Setting descriptions.** Hold the mouse still over a Better Options button for 2 seconds to see what it does.
- **No Switch To Vanilla button.** The **Switch To Vanilla** button BAU adds to Better Options is removed.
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
| **Epic Games** | [Install on Epic Games](docs/install/epic-games.md) | Tested (`1.19.0`) |
| **Microsoft Store / Xbox app** | [Install on the Microsoft Store](docs/install/microsoft-store.md) | Tested (`1.19.1`), no Auto Farm |
| **itch.io** | [Install on itch.io](docs/install/itch-io.md) | Tested (`1.19.0`) |

The short version, the same for all four:

1. **Download the zip.** Get `Even-BETTER-Among-Us-vX.Y.Z.zip` (the newest version) from the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page and extract it anywhere except the game folder.
2. **Close Among Us**, then double-click `Install EBAU.bat`. It asks which version of Among Us you have (Steam, Epic Games, Microsoft Store or itch.io), looks for it in that store's usual places, and opens a window to pick your Among Us folder if it can not find it. It backs up your current `BetterAmongUs.dll` once, keeps your existing `BepInEx.cfg`, and copies everything in the `game-files` folder into the game folder. (Windows blocks `.ps1` scripts by default, so right-click > **Run with PowerShell** on `Install-EvenBetter.ps1` can open a window that closes at once; the `.bat` starts it properly.)
3. **Start the game from its launcher.** The first start takes longer while BepInEx prepares itself. A console window with `EVEN BETTER AMONG US` opens, and the main menu shows `EvenBAU` with the version.

The guides also explain how to find the game folder and copy the files by hand, how to check that it works, how to update, and what to do when something goes wrong on that store. They are in the zip too, in the `install-guides` folder.

Already have BepInEx or BetterAmongUs installed? You can also just copy the two loose files from the release page, `BetterAmongUs.dll` and `CustomRoleTimers.dll`, into `<Among Us folder>/BepInEx/plugins`.

The bundled files are the unchanged [BetterAmongUs v1.3.4 release](https://github.com/D1GQ/BetterAmongUs/releases/tag/v1.3.4) for Steam, Epic Games and Microsoft Store (64 bit), see [`vendor/`](vendor) and `THIRD-PARTY-NOTICES.txt` in the zip. The Itch.io build of the original (32 bit), Linux and Steam Deck are not covered.

### Turning EBAU off and on

The installer puts an `EBAU Switch` folder in your Among Us folder. Close Among Us first, then:

- **`EBAU OFF.bat`** moves every EBAU file (`BepInEx`, `dotnet`, `Better_Data`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, `steam_appid.txt`) into `EBAU Isolated` inside the Among Us folder. The game then starts vanilla, and you can install and test another mod without EBAU in the way.
- **`EBAU ON.bat`** moves them back, with your settings. If another mod left files with the same names (its own `BepInEx`, for example), they are moved to `Other Mods Isolated\<date and time>` first, never overwritten.

Nothing is deleted, and if a file can't be moved (because the game is still open, for example) everything is put back as it was. From a terminal the same is `ebau.cmd on`, `ebau.cmd off` and `ebau.cmd status` in that folder. Install updates while EBAU is on: the installer stops and says so when it is off.

The same folder has two more tools: **`EBAU FARM WATCHDOG.bat`** keeps the Auto Farm going overnight (it restarts Among Us if it closes, crashes or hangs while the farm runs), and **`MOUSE LAG TEST.bat`** checks whether a fast mouse makes Windows stall, which causes a stutter when you move the mouse quickly over the menus (see [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md)).

To go back to the original, put the original `BetterAmongUs.dll` back (the installer saves your old one as `BetterAmongUs.dll.backup`) and delete `CustomRoleTimers.dll`.
> **Careful with BAU's in-game updater.** It still checks the original BetterAmongUs repository. If the original ever publishes a new version and the update button appears in the main menu, pressing it would replace this build with the original. Update from this repository's Releases page instead.

## Versions and updates

Every update, change, bug fix or new feature is released under a version number, listed in the [changelog](CHANGELOG.md) and published on the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page. The first version of Even BETTER Among Us is `1.0.0`, and the current one is `1.20.2`. Versions `1.0.0` to `1.5.0` were private builds, so only `1.6.0` and later are published as releases. How a release is made is described in [`docs/RELEASING.md`](docs/RELEASING.md).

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
- The Auto Farm relies on bugs in Innersloth's servers (glitched lobbies) and sends far more game packets than a normal game, and its PlayStation mode reports a platform you don't play on. It plays real games on your account and Innersloth can act against accounts that do this. Use an account you can afford to lose.
- The outfit preset UI has only been tried on the author's own setup. If a layout looks off for you, please open an issue with a screenshot.
- The Better User label fix is a hardening of the detection code. If other players still don't show it, they may be on a BAU version that can't talk to this one.
- The **Even Better User** tag depends on the extra bytes in the handshake packet. Reading the original BAU code shows it ignores them, but this has not been tried yet with a real BAU player in a lobby.
- BAU's anti-cheat has not been tested against extreme CustomRoleTimers values.

## Credits and license

- **BetterAmongUs** is created by **D1GQ**, with contributions from Nyx and At0mBomba. This project is a modified copy of [their work](https://github.com/D1GQ/BetterAmongUs) (v1.3.4) and would not exist without it. Please support the original.
- **CustomRoleTimers**, the outfit presets, the Auto Farm and the other changes above were made for this fork.
- Uses [BepInEx](https://github.com/BepInEx/BepInEx) and [Harmony](https://github.com/pardeike/Harmony). The release zip bundles the original BetterAmongUs v1.3.4 release (which contains BepInEx and the .NET runtime) unchanged, see [`vendor/THIRD-PARTY-NOTICES.txt`](vendor/THIRD-PARTY-NOTICES.txt) for the licenses.

BetterAmongUs is licensed under the **GNU General Public License v3.0**, so this fork is too. See [`LICENSE`](LICENSE). The full list of changes is in [`CHANGELOG.md`](CHANGELOG.md), and the git history keeps the original authors' commits.

## Contributing

Bug reports and ideas are welcome in [Issues](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/issues) or on the [Discord server](https://discord.gg/Kbn5WJqfwt), where the report buttons in #report-here make a tracked post (staff can turn it into a GitHub issue). Include your Among Us version, a screenshot if it's a visual problem, and the relevant part of `BepInEx/LogOutput.log`.

## Disclaimer

Even BETTER Among Us is an unofficial, fan-made mod for Among Us. It is not affiliated with, endorsed by, or associated with InnerSloth LLC or the official Among Us game. It is made purely for entertainment. Modding the game is done at your own risk, and nobody here can promise that Innersloth will allow it.
