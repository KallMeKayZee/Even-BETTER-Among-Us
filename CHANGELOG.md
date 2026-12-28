# Changelog

All notable changes to **Even BETTER Among Us** are listed here, newest first. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the version numbers follow [Semantic Versioning](https://semver.org/): a new feature raises the middle number, a bug fix raises the last number.

This project is a modified copy of [BetterAmongUs](https://github.com/D1GQ/BetterAmongUs) `v1.3.4` by D1GQ. The version numbers here are this fork's own. The BetterAmongUs plugin inside still reports itself as `1.3.4`.

> **About the early versions.** `1.0.0` to `1.5.0` were private builds that were never published one by one. This history was rebuilt from the build and file timestamps when the repository was created, so the dates are the day each change was made. Only `1.6.0` and later exist as GitHub releases (`1.5.0` was online for a short time and was replaced by `1.6.0`). Every change from now on is added here under a new version, see [`docs/RELEASING.md`](docs/RELEASING.md).

## [Unreleased]

Nothing yet. New changes are listed here first and move under a version number when they are released.

## [1.20.2] - 2026-12-28

### Added

- **`/afk` mode.** Type `/afk` in the chat and EBAU plays along while you're away: in every meeting where you're alive it votes for a random living player a moment after voting opens (or skips if there's nobody else), and after each round it presses **Continue** and **Play Again** for you. When you host, it also presses **Start** by itself once the lobby is full (4/4, 9/9, 10/10, 15/15 and so on) or has 10 players in an 11 player lobby, after waiting 3 seconds so the last player has loaded in. Cancel a countdown and it starts again 10 seconds later while the lobby is still full. While AFK mode is on, a small red dot shows in the top-left corner of the screen, in the lobby and in the game, so you can always tell it's on. Type `/afk` again to turn it off (the dot goes away); it is also off each time you start the game.
- **Play Victory Music.** A new toggle on the second page of Better Options. Turn it off and the victory and defeat music on the end screen doesn't play at all.
- **Move through vents with WASD.** While you're in a vent (as an impostor or an engineer), W, A, S and D move you to the connected vent in that direction, the same as clicking its arrow.
- **Task count on the task bar.** The task bar now reads **TOTAL TASKS COMPLETED - 5** and so on: the number of tasks the crew has fully finished. A task with several parts (like Fix Wiring) only counts once every part is done; a one-step task (like Monitor Tree) counts as soon as it's done. When the host has set task bar updates to meetings, the number only changes when a meeting starts, and when the task bar is turned off no number is shown.
- **Ghosts see votes live.** While you're dead (crewmate ghost, impostor ghost or guardian angel), each vote appears on the meeting screen the moment it's cast: the voter's coloured icon goes on the player they voted for. Skips show too: ghosts have no Skip Vote button, so the **Skipped Voting** row (where the results put skips) is there from the start of the meeting, and each skip's icon appears on it. The row and its skip votes stay in the results as normal. You no longer have to wait until everyone has voted. It shows who voted even when the host has turned on anonymous votes. When the results come in, the live icons are cleared first, so the results look exactly as normal (each vote spread out under the player it went to, instead of all piled into one spot). Living players see nothing different.
- **Engineers use the vent key.** As an Engineer, the key Impostors use to vent (whatever is set under **Use Vent as Impostor** in the game's key bindings) now takes you in and out of vents too. It presses your own Vent button, so the vent cooldown and the time limit inside vents work exactly as when you click it. Key bindings and Impostors are unchanged.
- **`/explain <role>`**. Sends a full explanation of a role to the lobby chat from your account, for everyone to read: what the role does, which team it's on, and the values set in your lobby (for example the Engineer's vent cooldown and time in vents, or whether the role is turned off). Works for every role, including Detective, Viper, Judge and Influencer. Any case and short names work (`/explain GA`, `/explain guardian angel`, `/explain imp`); an unknown name lists the roles. Long explanations are split into several messages, sent in order with the chat cooldown in between. Lobby or meetings only.
- **`/maxplayers <4-15>`** (host, in the lobby; short: `/mp`). Changes how many players can join your lobby. It changes the real lobby size on the Among Us servers (players looking the code up see the new size), not just the number on your screen. It refuses sizes outside 4 to 15 and sizes smaller than the players already in the lobby, lowers the number of Impostors when the new size allows fewer, and is remembered as your Capacity for the next lobby you create.
- **`/leaderboard`** (short: `/lb`). Shows the stats of everyone in the lobby since you joined or created it: wins, losses, win rate, kills, tasks completed, times Impostor, times Crewmate, meetings called, bodies reported, times killed, times ejected and rounds survived. Stats are kept per player across rounds (also through Play Again), stay with a player who leaves and comes back, and start over in a new lobby. Every number comes straight from what happened in the game; a game only counts once. **`/leaderboard send`** posts it in the chat for everyone, one line per player, and **`/leaderboard clear`** starts it over: everyone goes back to zero and only games from then on count (only on your screen; the last game's summary is kept).
- **`/sendsummary`**. Posts a summary of the last finished game in the chat for everyone: the map and length, who won and how, the Impostors, the survivors, who was killed and by whom, who was ejected (and in which meeting), who left, how many tasks were done, and every meeting (who called it or whose body was reported, the votes and the result). It always uses the last game that finished, never the one being played, and it is still there after you go back to the lobby. `/explain`, `/leaderboard send` and `/sendsummary` work for every player, not only the host, in the lobby or during a meeting (a ghost's messages in a meeting are only seen by other ghosts, as in the normal game).
- **Lobby extensions are accepted by themselves.** When you host and the Among Us server offers your lobby more time near the end of its 10 minutes (the game's own Extend popup), EBAU accepts it straight away, every time, exactly like pressing the game's Extend button, and closes the popup. No command or setting is needed. Every time the lobby gets more time, a green **+5:00** (however much was added) pops up under the **LOBBY CLOSES IN** timer, stays for about 3 seconds and fades out; players who aren't the host see it too. The server decides whether to offer an extension at all: in testing it made no offer to a private lobby with one or two players, which closed at 10 minutes with the server's inactivity message.
- **A new Stats screen** (My Account, Stats). The numbers are grouped under headings (Games, Crewmate, Kills and Deaths, Wins, Wins by Map, Hide n Seek, Fun) in two neat columns, and sized to fit the window with nothing cut off and no scrolling. The Roles page is now a table: every role with its wins and its own stats (Engineer vents, Detective interrogations, Judge overrules and so on).

- **Coloured map rooms.** On the map (crewmate and impostor alike), every room that shows up on the admin table is coloured in a colour that suits it: Electrical light blue, O2 green, Office and the Boiler Room red, Storage and Weapons orange, Laboratory teal, Specimens and Communications purple, Admin blue, Security yellow, the Dropship grey, and so on for every map. The colour fills exactly the floor drawn on the map inside each room's outlines (lighter parts of a room included), so it lines up with the room shapes. Hallways (such as the one between Electrical and O2), the Dropship's ramp, outside areas and anything else the admin table doesn't cover keep the normal map colour, and the impostor map keeps the same blue as the crewmate map instead of a red tint. Turn it off with **Coloured Map Rooms** in Better Options.
- **RESTART button.** On the main menu, between CREDITS and QUIT. It closes Among Us and starts it again with EBAU loaded, on whichever store your copy is from (Steam, Epic Games, Microsoft Store or itch.io).
- **JOIN LAST GAME button.** Under JOIN GAME on the Enter Code screen. It rejoins the last lobby you joined (not one you hosted), switching back to that lobby's server region if needed, and shows the code on the button. The code goes into the code box cleanly (the grey **Enter code...** hint no longer shows on top of it), and the code box, the four fields, JOIN GAME and JOIN LAST GAME are spaced evenly so they all fit inside the panel's outline without JOIN GAME covering CHAT TYPE.
- **Our own credits.** The CREDITS screen now shows the Even BETTER Among Us credits, with the EBAU logo where the Innersloth logo was: who made it, what it's built on, what it adds, the Discord, and a note that Among Us is made by Innersloth.
- **Descriptions on Better Options.** Keep the mouse still over a Better Options button for 2 seconds and a description of the setting pops up beside the mouse. It goes away when you move the mouse.

### Changed

- **The victory and defeat music now follows the SFX slider.** It used to play on the Music volume, so turning music down to keep the end-screen music also silenced the menus, or the other way round. It now plays through the **SFX** volume.

- **Outfit presets only list presets you made.** There used to be six preset buttons even when most of them were empty. Now you see the **Among Us Preset** (the outfit you wear without a preset) and then only the presets you made: the first one you add is **Preset 1**, the next **Preset 2**, and so on. There is no limit any more (it used to be 60). Delete one and the ones after it move up a number. The list changes right away. When you update, the empty presets older versions filled the list with are removed once; every preset with anything in it is kept.
- **Credits: Discord and GitHub instead of Facebook and X.** The social buttons beside the credits now open the EBAU Discord server and the EBAU GitHub page, each with its name next to it. The X button is gone, and the buttons no longer stick out past the edge of the screen on narrower windows.
- **The anti-cheat asks before every kick or ban, also for your own rules.** Players on your ban player list, names matching your ban name list, chat messages matching your banned chat patterns and players below your minimum level are no longer removed by themselves: you're asked in the chat first, the same way as for cheaters (`/y` or `/n`). Detection still happens on its own. Players banned from this lobby earlier (with your yes) are still kept out.
- **Player tags no longer overlap the friend code.** With colour names on, the tag, platform and level, name and colour name move up a little, so the colour name sits between your name and the friend code instead of on top of it.
- **Command errors are easier to read.** The text of an error is now light red instead of dark red on the dark chat bubble.

- **The green checkmark by a player's tag now means "same version as you".** In the lobby, other Even BETTER Among Us players show the **Even Better User** tag, and players on the original BetterAmongUs show **Better User**, as before. The checkmark next to the tag used to mean the secure handshake had been verified; it now means that player is running the **same EBAU version as you**. So an EBAU player on an older version shows **Even Better User** with no checkmark, and one on your version shows it with the checkmark. Your own tag always has the checkmark. The version is read from the handshake each client already sends, so nothing new is sent over the network.

### Fixed

- **Opening Settings again could crash the game.** EBAU's Better Options tab was added in a way the game's memory cleanup did not know about, so the list of tabs could be thrown away while it was still in use, and the next time you opened Settings the game closed. The tabs, the buttons EBAU adds and the longer game list on the Find a Game screen are now saved safely.

- **Changing your hat, skin, visor, pet or nameplate could crash the game.** EBAU's outfit presets listen for those changes, and the game's memory cleanup could throw that listener away while it was still in use. The next change then closed the game. The listeners are now saved safely.

- **Dead players keep their role name.** A player who died used to show as plain **Crewmate** (or **Impostor**) on their meeting tag when you were a ghost, and in the game summary at the end of the round, because the game swaps their role for a ghost role. Both now show the role they had, like **Engineer**, **Noisemaker** or **Shapeshifter**. A crewmate who became a Guardian Angel shows both, like **Engineer → Guardian Angel**.

- **Hosts now see the tags of players who join their lobby.** When you hosted, players who joined never got their **Even Better User** or **Better User** tag on your screen, even though they could see yours. Their handshake reached you, but EBAU threw it away before reading it. It's read properly now, so the tags show for everyone in the lobby whether you're hosting or not. This works with players on older EBAU versions and on the original BetterAmongUs too; only your copy needs the update.

- **Whitelisted players are left alone everywhere.** Some detections (cheat menu messages, platform checks and reports to Among Us) ran before the whitelist was looked at, so whitelisted players could still be put on a cheater list, labelled, reported or announced in the chat, again and again. The whitelist is now checked first in every detection: a whitelisted player gets no notification, label, prompt or report at all.

- **Typing just `/` no longer picks `/afk`.** It now suggests `/commands`, and pressing Enter runs that instead of `/afk`.

- **Commands work right after you send a message.** A command typed within 3 seconds of your last chat message used to be ignored (the chat cooldown), so `/afk` and others could seem to do nothing. Commands now always run; the cooldown only applies to normal chat.

- **Capital letters no longer make the command suggestion overlap what you typed.** The grey suggestion keeps your own letters (so `/AF` shows `/AFk`) and only adds the rest. Commands work in any case, and short names now work with options too (`/lb send`).

- **Kick votes no longer throw an error.** When someone voted to kick a player who had already left (or wasn't fully loaded yet), the vote log line crashed with an error in the log. That line is now skipped in that case; the vote itself still counts as normal.

### Removed

- **The Switch To Vanilla button.** The button BAU adds to Better Options to unload the mod is gone. Use **EBAU OFF.bat** in the EBAU Switch folder to play vanilla.
- **The Show FPS option.** It no longer did anything in EBAU, so it is gone from Better Options.
- **The Better Minimap Colors option.** It is gone from Better Options; the map keeps the blue look it gave.

## [1.19.1] - 2026-12-16

### Changed

- **The Auto Farm is off on the Microsoft Store version.** Farming on the Microsoft Store version can leave an account stuck: from then on every glitch lobby starts at level 100 instead of 1, so drains add no levels, on every version of the game and every server, and nothing on the player's side has cleared it. On the Microsoft Store version the farm menu no longer opens (it says why), routines and resumes do not start and the farm can not be armed. The rest of the mod works there as before. Farm on the Steam, Epic Games or itch.io version.
- **The anti-cheat asks before it kicks or bans anyone.** Players who use other mods were getting kicked and banned from EBAU hosts' lobbies by the anti-cheat. Now, when the anti-cheat would remove a player from the lobby you host, it says in the chat who was detected and why, and waits for you: type **`/y`** to kick or ban them (the **When cheating** setting still decides which, and **Notify** never asks) or **`/n`** to let them stay. A no is not a pass: if the same player triggers the anti-cheat again, you are asked again (at most once every 30 seconds; just being on the cheater list does not ask again). Several detections wait in line and are asked one at a time, and a player who leaves is dropped from the line.
- **Bans in your lobby can be lifted.** Among Us servers have no way to undo a ban, so in the lobby you host a ban (from the anti-cheat, `/kick`, `/scan ban`, the game's own ban button or the ban lists) is now sent to the server as a kick, and EBAU keeps the player out itself: if they join this lobby again they are removed at once. A new lobby starts with an empty list.

### Added

- **`/whitelist`.** `/whitelist add {player}` puts a player on the anti-cheat whitelist (a name, friend code or ID from the lobby, or the friend code of anyone who is not there), `/whitelist remove {player}` takes them off (by name, friend code or the number in the list), and `/whitelist` on its own shows the list. The anti-cheat never checks, flags, labels or asks about a whitelisted player, whatever they do. The list is kept in `Better_Data\SaveInfo\AntiCheatWhitelist.json`, so it is the same in every lobby and every day, and adding a player also takes them off your local cheater lists.
- **`/banlist` and `/unban`.** `/banlist` lists the players banned from the lobby you host, with how long ago; `/unban {number or name}` lets one back in, and also takes them off the permanent ban list (`Better_Data\SaveInfo\BanPlayerList.txt`, used when **Use ban player list** is on) so they can join your later lobbies too. `/unban name#1234` also takes a friend code off the permanent list when that player is not banned in this lobby.

### Fixed

- **Levels counted that were never earned.** A glitch lobby used to always start at level 1, and the Auto Farm counted every level above 1 as drained. An account that is stuck (see the Microsoft Store change above) gets glitch lobbies that start at 100 instead, with every build including the old 1.18.7, and the farm counted those 99 levels as drained over and over, so the account tab and the farm bar showed levels that did not exist (4091 and 4190 instead of 3992). The farm now counts from the level each glitch lobby starts at, writes a warning to the log when a lobby starts at 100 (a drain round can not add a level there; rounds still pay XP and beans), and no longer writes a broken "XP to the next level" for very high levels.
- **EBAU news: stray `/size>` after the release link.** The "Full release: vX.Y.Z on GitHub" line at the end of every EBAU news item ended in a stray `/size>`; it is gone.

## [1.19.0] - 2026-12-15

### Fixed

- **The Auto Farm works on the Epic Games and Microsoft Store versions.** On Epic Games every lobby was turned away at sign-in (`ErrorAuthNonceFailure`): PlayStation mode also told the game itself that it ran on a PlayStation, and Epic's sign-in does not accept that. PlayStation mode now only changes what the lobby is told, which is all it ever did on Steam and itch.io, so it behaves the same on all four. On the Microsoft Store version the game ignored BEGIN in a lobby the farm runs alone, so the test round and every round after it never started; the farm now starts the countdown itself when BEGIN does nothing.
- **Restarts go through the right launcher.** When the Auto Farm, its freeze and crash watch or EBAU Switch starts the game again, it now does it the way the game's store does: through Steam, the Epic Games Launcher or the Microsoft Store app. Every copy other than Steam used to be started from `Among Us.exe`, which on Epic Games stops at "Unable to get Epic Account ID" and on the Microsoft Store skips the Xbox sign-in and save.
- **The Microsoft Store version remembers you.** Every start asked for your date of birth again and showed all the news as unread. EBAU read your profile while the game was still starting, before it had signed in to Xbox and loaded your save, so the game made a new, empty profile instead, and nothing done in it (the date of birth, the news you read) ever reached your Xbox save. EBAU now waits until the game has loaded your profile itself. Coming from an older EBAU, the first start asks for your date of birth one last time, because it was never saved.
- **The installer finds Epic Games copies from the newer Epic launcher**, which keeps its list of installed games in a new place. Everything above is in the mod itself, so installing with `Install EBAU.bat` to an Epic Games or Microsoft Store copy brings all of it.

### Changed

- **The drain takes every level the farm banked.** A drain no longer stops at level 80: it runs until all the XP banked by the kill farm has turned into levels, which is the most the farm made possible, and ends when the pocket is empty or a round no longer adds a level. Every routine drains this way from 1.19.0 on.

### Removed

- **Stop draining at level.** The setting is gone from the preset editor's DRAIN group, from the built-in presets and from the farm's settings. Routines and presets that still set it keep working and the value is ignored.

## [1.18.7] - 2026-12-15

### Fixed

- **The installer works when you run it.** Windows blocks `.ps1` scripts by default, so right-clicking `Install-EvenBetter.ps1` and choosing **Run with PowerShell** opened a window that closed at once without installing anything. The release now has **`Install EBAU.bat`**: double-click it and the installer runs. The installer window also stays open until you press Enter, so its messages (and any error) can be read.
- **EBAU no longer flags you as a cheater.** While the Auto Farm left and re-hosted lobbies, the anti-cheat could keep counting your own packets against the player you had just been, decide that was "RPC Spam" and save your own account to its cheater list. From then on **Flagged Player** showed over your own name in every lobby. EBAU now never checks, flags or saves your own account (matched by player, friend code and account id), and an entry about you that was already saved is removed the next time the game starts.
- **The drain timer shows the real time left.** The orange hourglass bar threw away every drain level that took longer than 30 seconds (which is all of them) and guessed about 5 seconds a level, so a 45 minute drain showed as 5 minutes. A level is now counted as one whole round (the round, its countdown, the wait in the lobby and the end screen), the real rounds are timed as they come, and the bar shows the time left with the time of day the drain should end, for example `45m 30s ~2:39 PM`.
- **Stop resets the bars.** After **Stop**, the farm bar and LIVE went on showing the last glitch lobby's +N levels and drain time from the main menu. They now show your current level and beans, the timer reads 0:00 and cracks a second 0, and the session counts (+beans this session, cracks a second) start again from zero.

### Changed

- **The Auto Farm runs as it comes.** The built-in presets and routines are now the tuned ones the farm is run with, so installing EBAU and pressing **Run** on Automatic Level Farm is all it takes, with nothing to change.
  - **Automatic Level Farm**: PlayStation mode, a 4-player lobby on Europe, a short test round, Solo Farm with a 1 second start countdown, then Drain until the drain is done, and over again.
  - **Solo Farm**: crack loop on with a 5 ms interval, packets of 40, packed; kill gap 85 ms, shield settle 20 ms, kill range 10 with ultra distance; round held open and ended when the turn ends; roles forced; intro skipped.
  - **Drain**: 30 second rounds, auto-start after 0.25 s, a 1 second countdown, intro skip, 0.25 s on the end screen, round held open for the 30 seconds, roles forced, and the drain stops at level 80.
  - The game-wide defaults follow them (round 30 s, idle wait 0.25 s, end screen 0.25 s, countdown 1 s, stop draining at 80, crack interval 5 ms, kill gap 80 ms, shield settle 20 ms, auto-kill and auto-protect off, turns of 60 s, vote kicks ignored in your lobby).
  - On the first start of 1.18.7 the built-in presets (Solo Farm, Drain, OFF) and routines (Automatic Level Farm, Bean Farm) are replaced with these. Presets and routines you made yourself are kept, and your old settings are saved as `BepInEx\config\ebau.farm.before-1.18.7.json`.
- **A new Bean Farm.** It is now the Automatic Level Farm built for beans: it banks XP the same way, then drains with 30 second rounds back to back as fast as they can start, each played as a **crewmate** who finishes every task. Beans at the end of a round grow with the tasks you finished and with a win, and the level-up bonus multiplies them; a drain levels you up every round, so every round pays the bonus, and as a crewmate with every task done the round also counts as a win.

### Added

- **EBAU news in the game's announcements.** The announcements on the main menu now have an item for every Even BETTER Among Us version, from `1.0.0` to this one, each with its date, a headline and the full list of changes from this changelog, plus a link to the release. New versions bring their own news with them. Like the game's own news, an EBAU item has the "new" mark until you open it once, and it never comes back after that. The EBAU logo now sits beside these EBAU items instead of beside the original BetterAmongUs news.
- **NCAU cheater list in `/scan`.** `/scan` now also checks every player's friend code against the community cheater list at [ncau.net](https://ncau.net/cheaters) (No Cheaters Among Us). A player on it is shown with what the site says about them now: the cheats used, when they were last seen cheating (date and how long ago), the names they are known by, whether it is an alt account, and a link to their entry. The host can remove them with `/scan kick` or `/scan ban`; players NCAU marks as stopped cheating are shown but not removed. The list is downloaded on the first scan (about 15 seconds) and kept for 6 hours in `Better_Data\ncau-cheaters.json`; only the cheaters the site itself shows are used, and only what `/scan` displays is kept.
- **The installer asks which Among Us you have.** Before it does anything it asks: Steam, Epic Games, Microsoft Store (Xbox app) or itch.io, then looks for the game in that store's usual places (every Steam library; the Epic launcher's list and `Program Files\Epic Games`; `XboxGames\Among Us\Content` on every drive; the itch app's games folder, Downloads and Desktop). If it can not find it, a window opens to pick your Among Us folder (picking the folder above it works too). It asks Windows for administrator rights when the game folder needs them (Epic Games installs to Program Files), waits for you to close Among Us instead of stopping, and run from GitHub's source code download (no game files next to it) it offers to download the latest release and install that. A new install guide covers itch.io.
- **Bean Drain preset and "do tasks".** A new preset for the Bean Farm: Drain without forced roles (alone in your lobby you are a crewmate) and with the new **do tasks** setting on (DRAIN group). Do tasks sets the lobby you host to the most tasks the game allows (2 common, 3 long, 5 short) and finishes a crewmate's tasks one by one, spread across the round.
- **Crash logs.** Two plain text files in the Among Us folder: `crash log.txt` keeps every crash, freeze and error from every session, and `latest crash log.txt` is started fresh each time the game opens and holds only that session. Each entry has the time, the screen, what the Auto Farm was doing, the memory in use and the error. A freeze is written when the game stops responding for 12 seconds. A session that never closed normally is written up at the next start with its last log lines, the game's own log and any crash report Unity left behind.

### Removed

- **Fast drain.** The fast drain setting (Off, Low, Mid, Max), the fast drain gap and the quick test round behind them are removed: they did not make the drain faster. Routines and presets that still set them keep working and the settings are ignored. The "use fast drain N times" block is now "play N rounds", and the test round is always an ordinary round.
- **Level Farm (glitched servers)** no longer comes ready.

## [1.18.6] - 2026-12-14

### Fixed

- **Auto Farm settings no longer leak into your own games.** In `1.18.5` the farm stayed armed in every private lobby you host, so whatever the last farm run left on carried into normal games with the farm off: the start countdown was cut to 1 second, the round was held open and never ended (not even for a reactor meltdown), the end screen was clicked through, vote kicks were blocked, role effects and the join sound were hidden, and PlayStation mode stayed on. Now every farm feature only works while the Auto Farm is actually in use: a routine is running, or you armed the farm yourself. With the farm off, lobbies behave like normal Among Us: the countdown is the normal 5 seconds and games end the normal way. Your farm settings and presets are kept and come back the next time you run the farm.

### Added

- **Search bar in the cosmetics screen.** Hats, Skins, Visors, Pets, Nameplates and Cosmicubes have a search box at the top right, level with the tab's title, in the same place on every tab. Results show as you type: the items that match move up to the first places of the grid, with a count like "6 of 420" beside the box (or "No matches"). `Esc` clears it, the search stays when you switch tabs, and it starts empty each time the screen opens.
- **Every cosmetic has search tags.** All 1,281 hats, skins, visors, pets, nameplates and cosmicubes can be found by their name, what they are ("santa hat", "cat ears", "hard hat"), where they come from (the collab or game, such as Avatar, Destiny 2, Undertale, Henry Stickmin or hololive; the event, such as Halloween 2019 or Christmas 2021; the map; the bundle; the cosmicube they unlock from), what they look like (colours, animals, food, horns ...) and how they are bought (free, beans, stars). A cosmicube is also found by the items inside it, so "krampus" finds the cube that gives it.
- **Smart matching.** Words can match inside longer words ("bender" finds airbender), whole phrases match ("last airbender", "like a dragon"), words that mean the same are understood ("xmas", "gray", "imposter", "atla", "shades"), and if nothing matches, a search with one wrong letter still finds it ("avtar", "pumpkn"). Your own extra tags can go in `Better_Data\cosmetic-tags.tsv`; they are read again when the file changes.
- **By Seanneverleft shimmers too.** The credit on the main menu now moves through the same green gradient as the EvenBAU version, lighter and underlined under the mouse. Clicking it still opens the Discord server.
- **Solo games last 30 seconds.** With the Auto Farm off, a game you start alone in your own private lobby would end the moment it begins. It is now kept going for 30 seconds and then ends the normal way, so you always reach the end screen and get its XP. Nothing else is changed in that game.

## [1.18.5] - 2026-12-13

### Changed

- **The Auto Farm is rebuilt from the ground up.** The old kill-count farm is replaced by a new engine that farms XP from shield cracks in a lobby you host alone, runs whole nights by itself through routines, and drains the banked XP between rounds. The Auto Farm button on the Create Game screen opens its new window. It stays hidden otherwise; while the farm is on, **Delete** shows or hides it.
  - **A compact window** about half the screen, moved by its title bar, with bright text on dark cards and colour coding everywhere. The title bar shows where you are (menus, lobby, round), your ping and frames a second.
  - **ACTIONS ACTIVE / PAUSED**: one big switch at the top arms or pauses everything; it glows while actions are active (LOCKED: NOT HOST when it is not your lobby). If the farm stopped itself, a red **STOPPED AT** card says when, why and how many beans you had.
  - **LIVE**: four bars with icons, each sliding to its value with the number counting up or down on it: **cracks a second** (red), the **turn** time left (gold; it turns into an orange hourglass bar that counts down the minutes left while a glitch lobby drains), the **level** (green, lime in a glitch lobby, with **+N** next to it: the levels still to come, counting down as each one lands while the level counts up; during a drain the bar fills with the levels gained out of the whole drain, empty at the start and all but full with one level to go) and **beans**. Hover a bar for the details. Below: the running routine with its **phase in colour** (Find lobby yellow, Test blue, Farm red, Drain white, Retry purple; a pulsing dot, the step in plain words and how long it has run), the **turn dial**, and the **lobby** card (code, region, host or guest; green with GLITCHED! when the lobby pays). Then the level goal and session numbers.
  - **RUN**: every routine as a card with its phases in colour (lit now, outlined once passed), its status and **Run** (starts it at once and gets the window out of the way) / **Stop** (ends it and takes you back to the main menu, from a lobby or a round; after a glitch lobby your real level shows on the account tab right away, without restarting the game or joining a public server). **Click a routine to open its block editor.** Below: the **SPOOF** card (Level Spoof, Automatic Spoof, Client Side Glitch Lobby spoof) and your **presets** with icons (click one to apply it; the sliders button edits it).
  - **Block editor**: routines are built from blocks, Scratch style, on a light canvas with dots: Control, Lobby, Basic, Settings and Audio blocks in their colours, white number pills, dropdowns, green checks and blue values. Click a block in the palette to add it, drag blocks to reorder them, drag one back to the palette to delete it. The block the farm is on is outlined while it runs. Click **Done** when finished, then **Run** on the card. Routines can be renamed, reset, duplicated and deleted, and blocks that should run once at the start sit in their own "at once" stack. Three routines come ready: Automatic Level Farm, Level Farm (glitched servers) and Bean Farm.
  - **Preset editor**: ACTION (crack loop, crack interval, packet size, pack the packets), ROUNDS (map, round duration, end at alive, end on turn end, force roles, don't end round, disable vote kick) and DRAIN (auto-start, quick next, idle wait, start countdown, intro skip, fast drain, stop draining at level, fast drain gap, wait on end screen). A lit **keep** leaves that setting as it is when the preset is applied. Presets come ready as Solo Farm, Drain and OFF, and you can add your own.
  - **ACTION**: the **Crack Loop** switch with the cracks this round, the farm's own status line, the impostor (role, alive, target), one-press actions (angel, shield, force, kill, revive, look), the **rate** (crack interval, packet size with the cracks a second it makes, pack the packets, adaptive rate), round switches, END ROUND and the DEAD SWITCH, and Disable vote kick.
  - **KEYS**: two cards, MANAGEMENT and FARM. Rebind every hotkey; they work even when the game is not in front: Delete show / hide the window (only while the farm is on), F8 dead switch, F9 actions on / off, F10 run / stop the routine, F6 don't end round, F5 end round.
  - **SETUP**: keep the PC awake, resume after a restart, how long a freeze lasts before a restart, the farm bar, sounds, lobby rules and the glitched-server list.
  - **VISUAL**: window size, glow, animations, smooth or blocky corners, and 24 colour themes. Changing them keeps your place on the page.
  - **Farm bar**: while the farm works and the window is hidden, a small card in the bottom left shows the routine and its phase in colour, the cracks, turn (or drain) and level bars, and beans, with **Menu** and **Stop** (back to the main menu).
  - **Restart on freezes, crashes and login failures**: while a routine runs, a small watcher restarts Among Us if it stops responding or closes, and the routine picks up again on the main menu.
- The old Auto Farm's Level Farm, Settings and Platform tabs are gone; PlayStation mode replaces the platform spoof.
- Everything the Auto Farm saves stays inside the Among Us folder (`BepInEx\config` and `Better_Data\AutoFarm`), so EBAU OFF / ON moves it along with the rest of EBAU.
- The EBAU Switch watchdog follows the new Auto Farm, and the farm never restarts the game while EBAU is turned off.
- **Main menu**: the version line in the bottom left shimmers through shades of green, and clicking **By Seanneverleft** (with the Discord logo) opens the EBAU Discord server in your browser.
- Other mods' log lines are no longer written twice when they come from the Auto Farm.

### Added

- **Spoof IP** in the region dropdown. Pick it and **IP** and **PORT** rows appear beside the dropdown, in the same style as the game's own rows; lobbies you make then go to that server (through the official region it belongs to), so you can force a glitched lobby without the Auto Farm. The rows are only there while Spoof IP is picked and hides while the region list is open, and the last IP and port are remembered.

## [1.17.1] - 2026-12-10

### Fixed

- **The PC going to sleep stopped the overnight farm.** On the first overnight run of 1.17.0, the farm played 12 matches (11 level-ups; after the one miss at 64,950 kills it moved to 71,010 kills and got 103 XP ten times in a row). Then, at 03:52, 11 seconds into a match, the laptop went to sleep and stayed asleep until 12:10. Its power plan never sleeps on AC, but on a laptop with Modern Standby the PC sleeps soon after the screen turns off for inactivity, and the farm does not count as activity. After waking, the server connection was gone and the game had lost its sign-in, so every lobby was refused with "User is not logged in - can not authenticate".
  - **Keep the PC awake** (on): while the farm runs, EBAU asks Windows to keep the PC and screen on, as a video player does, and lets go on STOP. The watchdog does the same while the farm should run, including while the game restarts.
  - **Restart the game if stuck** (on): a lost sign-in, or 6 failed lobbies in a row, makes the farm close Among Us and have it started again, then resume on the main menu, at most 4 times an hour. A fresh start is what signs in again. It works without the watchdog: `ebau.ps1 relaunch` in the `EBAU Switch` folder (or Steam) starts the game again.

- **Lobby creation stuck on a black screen** after many lobbies with the same spoofed PSN ID: getting a new PSN ID fixed it. **New ID for every lobby** (Platform tab, on) now makes a fresh random PSN ID (Xbox ID for Xbox and MS Store) before every lobby the farm creates, and writes it to `farm-log.txt`.

### Tested and not tested

- **Tested:** the overnight run above (the sleep and the lost sign-in are in Windows' power log and the farm log). Keep the PC awake: with the farm running, Windows lists Among Us under its DISPLAY and SYSTEM power requests (`powercfg /requests`). Restart the game if stuck: with the farm pointed at a dead server, after 6 failed lobbies the farm closed Among Us by itself, and it was started again. The first try showed Steam ignoring a launch sent 13 seconds after the game closed, so the restart helper now waits 20 seconds and retries up to 5 times until the game is really running. New ID for every lobby: on the final build, two lobbies in a row each got a fresh PSN ID (the game sent it to the server), both were created normally, and the match levelled up with 103 XP.
- **Not tested:** closing the lid; a lost sign-in on Epic or the Microsoft Store; a whole night on 1.17.1; whether the black screen ever comes back with a new ID for every lobby; the restart helper's retries after a real Application.Quit (only the first, failed try was seen).

## [1.17.0] - 2026-12-10

### Fixed

- **The Auto Farm no longer gets stuck just short of a level-up.** A kill count right at the edge (about 65,000 on the author's account) gives 98, 99 or 100 XP from match to match, and with learning off nothing ever changed it, so after a few good matches every match ended at 97 to 99 XP. Now a match that misses raises the next count by as much as the missing XP suggests plus 6% (at least 8%, at most 60%), with learning on or off (**Raise kills after a miss**). A level-up keeps the count, and trying fewer kills only starts after 3 level-ups in a row and never comes within 8% of a count that missed. If more kills stop bringing more XP, the count is kept and a notification says so. See "How many kills" in [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md).
- **The Online button could stay dead** on some starts (the game logged "Failed to highlight PlayOnlineButton"): the earlier fix for it stopped checking after the first time the button was on, and the game could switch it off again later. It now keeps checking while the Play screen is open and turns the button and the menu's other startup buttons back on.

### Added

- **The Auto Farm can run all night without you.**
  - **Never stop on errors** (on): failures are retried for as long as it takes, waiting 5 s, 15 s, 30 s, 1, 2 and then 5 minutes between tries, instead of stopping after 6 in a row.
  - **Resume after a game restart** (on): if the game closes or crashes while the farm runs, the farm starts again by itself on the next main menu, after a 10 second countdown that STOP cancels.
  - **`EBAU FARM WATCHDOG.bat`** in the `EBAU Switch` folder (or `ebau.cmd watch`): restarts Among Us if it closes, crashes, or hangs for 3 minutes while the farm runs, at most 5 times an hour. It does nothing after STOP.
  - A match that goes wrong, or a lobby where you are not alone or not the host, now gets a new lobby instead of stopping the farm. A connection that hangs (no kill packet for 20 seconds) gives up on that match.
  - New settings on the Settings tab (**RELIABILITY**): Raise kills after a miss, Never stop on errors, Resume after a game restart, **Hold each match** (32 to 300 s) and **Most kills** (the highest count a raise may reach, 300,000).
  - A lobby that is not glitched (a level-up there needs thousands of XP) no longer changes the kill count. After 3 in a row, a notification asks whether the platform spoof is on.
- **Match records that survive restarts**, in `Better_Data\AutoFarm`: `matches.csv` (one line per match: kills, seconds, XP granted and needed, level-up, the next count and why) and `farm-log.txt` (every step with a timestamp). `BepInEx/LogOutput.log` starts over on every launch, which is how the record of the 97 to 99 XP matches was lost.
- **`MOUSE LAG TEST.bat`** in the `EBAU Switch` folder (or `ebau.cmd mousetest`): shows your mouse's reports per second, whether Windows stalls while it moves fast, and which running programs commonly hook the mouse.
- **Hitch log** for finding stutters (off by default): `HitchLog`, `HitchMs` and `HitchDeep` in the new `Diagnostics` section of the config write every slow frame to `Better_Data\Diagnostics\hitches.log`, with the button under the mouse, how long the scripts took against drawing and input, and the slowest methods.

### Investigated: stutter when circling the mouse over the Online buttons

Not caused by EBAU or Among Us, and nothing in the mod can fix it. Measured on the author's PC: with the mouse sending 1,000 reports a second, fast movement made the game skip frames for up to 480 ms, over the buttons or over empty space alike. In those frames, the game's and EBAU's code ran for under 1 ms together; the time was spent in Windows handing over the mouse reports. A plain test window with nothing to do with Among Us stalled the same way. At 125 and 250 reports a second everything was smooth. A program that hooks the mouse (an overlay, a clip recorder or a macro tool) is too slow for a fast mouse. Lowering the mouse's polling rate to 250 or 500 Hz, or closing that program, fixes it. `MOUSE LAG TEST.bat` checks your PC. Details are in [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md).

### Changed

- The game shows `EvenBAU` version `1.17.0`.
- After a level-up the farm keeps its kill target instead of the kills actually sent (the last packet overshoots by up to about 40), so the count no longer creeps up over a long run.
- Match numbers in the records start again at 1 after the game restarts; the date and time tell the runs apart.

### Tested and not tested

- **Tested in the game on the author's PC (Steam, PlayStation spoof, custom server):** 64,950 kills gave 100 XP (level-up), then 98 XP with the same count (no level-up, exactly the reported bug); the farm raised the next match to 71,000, which gave 103 XP (level-up). Among Us was killed in the middle of a match: the watchdog started it again 20 seconds later and the farm resumed by itself in a new lobby, without a click. `matches.csv` and `farm-log.txt` recorded every match across the restarts. The Online button opened on every start. The final 1.17.0 build loaded with no errors and resumed the farm.
- **The mouse stutter** was measured with the hitch log and with synthetic mouse input at 125, 250, 500 and 1,000 reports a second, in the game and in a plain window. `MOUSE LAG TEST.bat` was run with synthetic 250 and 1,000 Hz input, not with a real mouse.
- **Not tested:** a whole night; the watchdog's hang detection (3 minutes without responding) and its limit of 5 starts an hour; retries while the server is down; a lobby that is not glitched; the "more kills, no more XP" guard; trying fewer kills after 3 level-ups; the RELIABILITY settings were changed in the config, not clicked in the menu.

## [1.16.0] - 2026-12-10

### Added

- **Platform spoof in the Auto Farm menu.** A new **PLATFORM** tab next to Level Farm and Settings does what SickoMenu's *Spoof Platform* does: it replaces the platform the game tells the server when it connects. With **PlayStation**, your own lobbies behave as glitched lobbies. See the Platform tab section of [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md).
  - Platforms: Epic Games, Steam, Mac, MS Store, itch.io, iOS, Android, Switch, Xbox and **PlayStation** (the default), picked with the arrows or by clicking the name.
  - By default only the Auto Farm's lobbies get the spoofed platform. **Also in lobbies you make or join** uses it for every lobby.
  - **Console ID:** PlayStation sends a PSN ID, Xbox and MS Store an Xbox ID. It is `0` by default, which is what SickoMenu sends. **Random ID instead of 0** sends a saved random ID instead, and **NEW RANDOM ID** makes new ones.
  - **Spoof platform name** also replaces the platform (console account) name.
  - Only the message to the server changes. The game's own platform data is put back right after it is written, so the version text and everything else still show your real platform. Each spoofed connection is written to the log.
  - Settings are in the `AutoFarm` section of the config: `SpoofPlatform`, `SpoofPlatformTo`, `SpoofOutsideFarm`, `RandomConsoleId`, `PsnId`, `XboxId`, `SpoofPlatformName`, `PlatformName`.
- **Type the numbers in the Auto Farm menu.** Click the number between âˆ’ and + (**Kills per match**, **Kills while unknown**, **XP to level up**, **Stop after matches**) and type a value: the first digit replaces the old number, **Enter** or a click elsewhere saves, **Esc** cancels, Ctrl+V pastes. Hovering the number shows a box around it. Values are kept in their limits (kills per match 0 to 1,000,000, where 0 is "auto").

### Fixed

- **BetterAmongUs no longer checks your own platform data.** Its platform spoofer check (a PlayStation or Xbox with a too short ID) could look at your own client too, which would now flag and report you for your own spoof. It only checks other players.

### Changed

- **Del only works while the farm runs.** It shows and hides the Auto Farm menu during a farm and does nothing at any other time, even after Auto Farm was pressed. Outside a farm the menu opens with the **Auto Farm** button and closes with its **X**. The help text in the title bar and on the Settings tab says so.
- **Kills per match is used whether learning is on or off.** Before, a count was only used with "Learn from each match's XP" on, so a count you set yourself was ignored with learning off. With learning on, each match's result still changes it afterwards.
- The game shows `EvenBAU` version `1.16.0`.

### Tested and not tested

- **Platform spoof, tested in the game by the author:** the PLATFORM tab and spoofing to PlayStation work as intended (own lobbies behave as glitched lobbies).
- **Built and checked here:** everything compiles (0 errors), passes the IL2CPP restriction check, and the game starts with EvenBAU 1.16.0 and no errors in the log.
- **Not tested in the game:** typing the numbers, and Del being off outside a farm (both are small changes to the menu code, made after the author's test), Random ID, the platform name spoof, the platforms other than PlayStation, and joining another BetterAmongUs host's lobby while spoofing.

## [1.15.0] - 2026-12-10

### Added

- **EBAU ON / EBAU OFF switch.** A new `EBAU Switch` folder in the Among Us folder (the installer puts it there) turns the mod off and on without uninstalling it.
  - **`EBAU OFF.bat`** moves every EBAU file out of the game folder into `EBAU Isolated` (inside the Among Us folder): `BepInEx`, `dotnet`, `Better_Data`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt` and `steam_appid.txt`. Among Us then starts vanilla, and another mod can be installed and tested without EBAU in the way.
  - **`EBAU ON.bat`** moves them back, settings included. If another mod left files with the same names in the game folder (its own `BepInEx`, for example), they are moved to `Other Mods Isolated\<date and time>` first, never overwritten.
  - `ebau.cmd on`, `ebau.cmd off` and `ebau.cmd status` do the same from a terminal. `status` also lists anything else in the game folder and warns about other mod loader DLLs (such as Sicko's `version.dll`), which would still load.
  - Nothing is ever deleted. Files are only moved inside the Among Us folder, which is instant. If one can't be moved, everything moved so far is put back. It refuses to run while Among Us is open.

### Changed

- **The installer stops when EBAU is switched off**, and says to run `EBAU ON.bat` first, so an update never ends up next to the switched-off copy with your settings left behind in `EBAU Isolated`.
- The release zip contains `game-files\EBAU Switch`, and its readme explains the switch. The game shows `EvenBAU` version `1.15.0`.

### Tested and not tested

- **Tested on the author's PC (Steam):** OFF refused while Among Us was open; OFF with a file held open halfway moved 7 of the 8 items, failed on the 8th and put all 7 back; `EBAU OFF.bat` moved all 8 items and Among Us started vanilla (only the game's own DLLs loaded, no BepInEx console); OFF again said it was already off; with a fake other mod in the game folder (a `BepInEx` folder and a `changelog.txt`), `EBAU ON.bat` parked both in `Other Mods Isolated` and moved EBAU back; `status` in every state; the game started with EBAU `1.15.0` afterwards.
- **Not tested:** the installer's new check (the switched-off case was only read through, not run), Epic Games and Microsoft Store folders (the switch looks next to itself first, so it works wherever the installer put it, but only Steam was run), and a game folder on a different drive than Steam's default.

## [1.14.0] - 2026-12-09

### Added

- **Auto Farm.** A button on the Create Game screen, just above CREATE GAME (where Find GL was), that levels you up in private solo lobbies one match after another. See [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md).
  - **The menu.** Pressing Auto Farm opens a window made from the game's own look: the buttons, font and click and hover sounds of the game's Create Game button, its panel colours and its green hover highlight. It has a **Level Farm** tab (start, progress, results, the kill estimate, learning and loop settings, with check boxes, sliders and âˆ’ / + numbers like the game's settings) and a **Settings** tab (custom server IP and port, DTLS, region). Drag its top bar to move it; it comes back where you left it. **Del** shows and hides it anywhere once Auto Farm has been pressed. Clicks on the menu never reach the game's buttons under it.
  - **The loop.** START hides the menu and runs: a private lobby on the custom server, a solo game with the game ending switched off, self kills until the match's kill target is reached, an impostor win after at least 30 seconds (shorter matches earn no XP), the XP result, then the next lobby (or Play Again in the same lobby, if chosen). Failures are retried after 5, 15, 30 and 60 seconds; 6 in a row stop it.
  - **The estimate learns.** The game's own "levelled up" flag decides: a level-up proves the kill count, and the next match tries 3% fewer; a miss goes back to the fewest count that worked. The starting values come from real matches (89,320 kills gave 103 XP and a level-up; 20,000 kills gave 28 XP). The game's "XP required" and "old XP" numbers are not used: in these lobbies they are wrong (the game reported 17,444 required right after a 100 XP level-up), so "XP to level up" is only ever set by you.
  - **While it runs** a red **STOP** button sits in the bottom left with a line saying what the farm is doing, and in the game the task bar shows the farm instead of tasks ("AUTO FARM 62 / 100 XP"). STOP ends the farm, leaves the lobby or game and goes back to the main menu, and Del stays off until Auto Farm is pressed again.
  - The custom server and region are only used while the farm runs; your normal lobbies and region are not changed. Settings are in the menu and in the BepInEx config, section `AutoFarm`.

### Removed

- **Find GL** (the glitched lobby search of 1.11.0 to 1.13.0), its status panel and its automatic lobby extension. The Auto Farm creates its lobbies on a server where they already behave that way. The `GlitchedLobbyFinder` config section is no longer read.

### Changed

- The glitched lobby page is replaced by [`docs/AUTO-FARM.md`](docs/AUTO-FARM.md) (the old page now points there). The game shows `EvenBAU` version `1.14.0`.

### Tested and not tested

- **Tested in the game (Steam, 1389Ã—868 window):** the Auto Farm button above CREATE GAME, the menu opening with the game's button look, font and sounds, both tabs, dragging the top bar, Del hiding and showing the menu in the place it was moved to, and the settings (custom server 156.59.199.226:22223, region, steppers, sliders, check boxes) surviving a game restart.
- **Two full matches with START:** the menu hid, a private lobby was made on the custom server (the log shows the official address swapped for 156.59.199.226:22223), the game started on its own, the farm ran, the task bar showed "AUTO FARM 10 / 100 XP" with a filling bar, the game ended as an impostor win after about 3 minutes, and the next lobby was made on the custom server. Match 1: 89,320 kills, +103 XP, level up, next match set to 86,640 (3% fewer). Match 2: 86,640 kills, +119 XP, no level up, so the farm went back to 89,320 and stopped trying fewer. No errors in the log.
- **STOP during a running game** left the game, went back to the main menu, removed the STOP button, and Del no longer opened the menu.
- **Fixed during testing:** text in the menu was drawn under its panels (labels, the title and the values of the steppers and text fields were unreadable), the menu covered almost the whole screen (now about 80% of the height), the task bar text replaced the task panel's "Tasks" tab instead of "TOTAL TASKS COMPLETED", the STOP button was dark grey instead of red, and the farm learned a wrong "XP to level up" (8,173) from the game's XP report. A stored value above 1,000 is now ignored and 100 is used.
- **Not tested:** Play Again in the same lobby, Stop after matches, Force DTLS, the Europe and Asia regions, a failure streak reaching 6 (only single retries were seen in earlier Sicko testing), other screen resolutions and aspect ratios, and the menu in a lobby that has other players. The rest of Better Among Us was only checked in passing (menus, lobby, game HUD, log).

## [1.13.0] - 2026-12-08

### Added

- **Custom game and role presets.** Three preset buttons under the game's own CORE SETTINGS and ROLES GALORE presets on the Game Presets tab, made from the game's own buttons and popups.
  - **Left-click** applies a preset after the game's own WARNING popup ("Apply Preset 1? This replaces your current game settings."). An empty preset says so instead.
  - **Right-click** opens a small menu in the game's style: **Apply**, **Save game settings**, **Save role settings**, **Rename**, **Reset**. Right-clicking never applies the preset. Clicking outside the menu or pressing Esc closes it without closing the settings window.
  - Game settings and role settings are saved separately, so one preset can hold either or both. Applying one never changes the lobby's capacity, chat language or game mode. Saving over settings that are already there asks first.
  - **Rename:** type the new name on the button, **Enter** saves, **Esc** cancels (the settings window stays open), clicking elsewhere cancels, Ctrl+V pastes. Up to 16 characters; letters, digits, spaces and `- _ ' . ! ? & # + ( )` only, so nothing breaks the game's text. An empty name is refused and you stay in rename mode. Long names shrink to fit the button.
  - **Reset** asks first, then puts the preset back to its original state: its default name and nothing saved.
  - Hovering a preset shows what it holds and when it was saved. The result of every action stays in the menu's description line for a few seconds.
  - Presets are kept in `Better_Data/Settings/SettingsPresets.json` (written through a temporary file, so a crash can't leave half a file; a broken file is kept as `.broken` and the presets start empty). Only the host can use them, and only in Classic games.
- **Found lobbies accept the server's extension offer** (`ExtendFoundLobby`, on by default): when the server offers the host more time for a lobby that Find GL found, it is accepted automatically, the same as pressing the game's own extend button. See "Not possible" below.
- **Test mode for Find GL** (`SimulateForTesting`, `SimulateFoundAtAttempt`): runs the search loop without making lobbies or playing games, so the attempt counter, the waits and the found message can be checked without earning XP or using the servers.

### Changed

- **Find GL waits 2 seconds between attempts** (setting `SecondsBetweenAttempts`, never below 2), counted from when the previous attempt is fully finished and back on the main menu. The 35 second game and the XP screen check are unchanged.
- **Find GL has no attempt limit.** It keeps searching until it finds a glitched lobby or you stop it (STOP or F8). `MaxAttempts` is gone. When something fails it waits longer before the next try, 5, 15, 30 and then 60 seconds, and it gives up after 6 failures in a row.
- **Find GL status panel placement.** It sits where the game has no buttons or titles: in the middle of the top bar in the menus and on the win/lose and XP screens (it used to cover the top of "Victory" and "GAME COMPLETE"), and slightly lower in the lobby so it no longer touches the map button.
- **The Find GL button says "Stop searching" while a search runs**, and "Find GL" again when it stops.
- The game shows `EvenBAU` version `1.13.0`.

### Not possible

- **Keeping a found lobby open past 10 minutes.** The limit is enforced by Innersloth's server. The game's only supported way to get more time is the server's extension offer, which is now accepted automatically. In the test (a found lobby with only the host in it) the server never made that offer: at 1 minute left the game showed "Lobby will close in 58s" and at 0:00 the server closed it with "The server closed the room due to inactivity". Nothing on the client can change that, and the lobby timer is not faked. The 10 minutes do start again after a game is played in the lobby. See [`docs/GLITCHED-LOBBIES.md`](docs/GLITCHED-LOBBIES.md).

### Tested and not tested

- **Presets, tested in the game:** placement under the preset cards, right-click menu (also at the right edge of the window), saving game settings and role settings, applying them (# Impostors 3 back to 2; Scientist count 1 back to 3), the WARNING popup and Go Back, the game's own CORE SETTINGS popup still working, rename with a 20+ character name containing `<` and `>` (cut to 16, symbols dropped), an empty name refused, Esc cancelling a rename and closing the menu without closing the settings window, reset with confirmation, persistence after a game restart, and Esc closing the settings window normally afterwards. No errors in the log.
- **Find GL, tested in the game:** a 25 attempt test run (`SimulateForTesting`): every wait between attempts measured 2.0 to 2.1 seconds, the run went past attempt 20, two failures in a row waited 5 and then 15 seconds, and the search ended at the found attempt with nothing after it. STOP and F8 stopped it while it was making a lobby and while it was waiting after a failure. One real attempt with `PretendGlitched`: XP screen, verdict, back into the same lobby, green panel, notification and chat message, no further attempts, and the lobby kept until the server closed it at 10 minutes.
- **Not tested:** the presets as a non-host (the Game Presets tab is already locked for non-hosts by Better Among Us, and every preset action checks for host again), the presets in a Hide n Seek lobby (they are switched off there), other screen resolutions and aspect ratios (everything is placed from the game's own panels and cards, not fixed positions, but it was only seen at the author's resolution), the new panel position on the XP screen (it uses the same position that was checked on the Create Game screen), whether the server offers an extension when other players are in the lobby, and a real glitched lobby.

## [1.12.0] - 2026-12-08

### Changed

- **Find GL uses North America.** Creating lobbies on the AUGL Codes region did not work, and the AUGL list of "glitched" code endings turned out to match ordinary North America codes as well, so it could not tell a glitched lobby from a normal one. Each attempt now simply creates a lobby on North America (setting `Region`). The sign-in refresh lobby and the code ending check are gone.
- **The solo game runs 35 seconds** (setting `GameSeconds`, never below 31) before Find GL ends it, so the game counts it for XP.
- **Find GL waits for the XP screen.** After the game ends it waits for the game's own XP screen, reads the level shown there and shows its verdict on top of it for 4 seconds (**Normal lobby** or **Glitched lobby!**, with the level on the XP screen and your own level) before it leaves.
- **New status panel.** The black boxes in the bottom left corner are replaced by one small rounded panel at the top of the screen, in the style of the game's own panels: a dark fill, a light border and the game's menu font. The first line shows the attempt and the room code, the second line what is happening, and a red **STOP** button sits on the right (**F8** still works). When a glitched lobby is found the panel turns green with the code and an **OK** button.
- **A found glitched lobby is announced in the lobby** with the game notification on the left and a system message in the lobby chat, as well as the log line.
- **Settings.** The `GlitchedLobbyFinder` section now has `Region`, `GameSeconds`, `DelaySeconds`, `MaxAttempts` and `PretendGlitched`. `Endings`, `MinGameSeconds`, `MarginSeconds`, `SignInRefreshSeconds`, `OfficialRegion`, `DryRun` and `DryRunPretendGlitched` are no longer read.
- `docs/AUGL.md` is now [`docs/GLITCHED-LOBBIES.md`](docs/GLITCHED-LOBBIES.md). The game shows `EvenBAU` version `1.12.0`.

### Removed

- **AUGL Codes region.** It is removed from the region list when the game starts, and the game saves the cleaned list to `regionInfo.json`. If it was the selected region, North America is selected instead.
- **Room code check mark.** The green check or red X after the room code, and the built-in list of 1,897 code endings, are removed.

### Fixed

- **Online button that sometimes does nothing.** When the Epic sign-in finishes before the main menu has finished starting up, the game can leave its Online button switched off. Even BETTER Among Us now applies the game's own "online allowed" answer again once the menu is ready (only when the game said online is allowed, so accounts with parental limits are not affected). It writes `[OnlineButton]` lines to the log. This happened several times in a row while 1.12.0 was being tested, also with 1.11.0, but not on the launch where the fix was first in place, so the fix itself has not been seen acting yet.

### Tested and not tested

- Tested in the game on North America: the AUGL Codes region is removed from the list and from `regionInfo.json`, North America is selected, and no mark appears after the room code. Lobbies are created on North America, the solo game ends after 35 seconds, Continue is pressed, the XP screen shows (level 82, XP bar to 83), and the panel shows **Normal lobby Â· XP screen level 82, yours is 82** on it before the next lobby. The new panel renders in the game's Barlow font in the menu, the lobby, the game and on the XP screen. **STOP** (click) and **F8** both stop the search.
- The found flow was tested with `PretendGlitched`: back in the same lobby through Play Again, green **GLITCHED LOBBY FOUND** panel with the code and **OK** (OK dismisses it), the "Glitched lobby found: CODE" notification, and the system message in the lobby chat.
- **Not tested: a real glitched lobby.** None was found in the test runs, so the level 1 reading on a really glitched lobby is still untested.
- The test runs played several solo games on the author's account and earned some XP.
## [1.11.0] - 2026-12-08

### Added

- **Find GL button on the Create Game screen.** A new **Find GL** button sits between the REGION dropdown and the green CREATE GAME button. It automates the hunt for a glitched lobby on the AUGL Codes region. One press runs this loop:
  1. If the last lobby on an official region is older than 4 minutes, it makes and leaves one (AUGL needs a fresh sign-in from an official region, North America by default).
  2. It switches to **AUGL Codes** and creates a lobby. If the code does not end in one of the glitched endings (the 1,897 built-in ones, or your own list in the config) it leaves and tries again.
  3. On a match it starts a solo game with the normal game ending switched off, lets it run 38 seconds (the 30 seconds the game needs before it counts, plus an 8 second margin) and ends it.
  4. It reads the level from the end-of-game XP result, the same numbers the XP screen shows. A level of 1 there while your stored account level is higher means the lobby is **glitched**.
  5. Normal: it leaves, waits a few seconds and tries again. Glitched: it stops right away, presses Play Again to return to that lobby, keeps the lobby open and shows a green **GLITCHED LOBBY FOUND: CODE** box with a notification and a log line.
- **Status box and Stop.** While a search runs, a box in the bottom left corner of the screen (in the menu, the lobby and the game) shows what it is doing. **[ STOP ]** in the box (click it) or the **F8** key stops the search at any time. The search also stops by itself after the maximum number of attempts, or after 3 failed lobby creations in a row, and puts your region back. While it runs, the game keeps running when its window is not in focus.
- **Settings** in `BepInEx/config/com.d1gq.betteramongus.cfg`, section `GlitchedLobbyFinder`: `Endings` (your own list of 4 letter endings instead of the built-in one), `DelaySeconds` (8, never below 3), `MinGameSeconds` (30), `MarginSeconds` (8), `MaxAttempts` (20), `SignInRefreshSeconds` (240) and `OfficialRegion` (North America).
- **Practice mode.** `DryRun = true` runs the whole loop on the official region instead of AUGL Codes and ignores the code ending, to check that the automation works while AUGL has no glitched codes. `DryRunPretendGlitched = true` (together with `DryRun`) treats the first lobby as glitched, to see the found message and the return to the lobby. Both play real solo games on your account, so they earn some XP. Leave both off for a real search.
- Every step is written to the BepInEx log with the tag `[GLFinder]`, including the matchmaker sign-in, the level shown in the lobby and the XP screen numbers.

### Tested and not tested

- Tested in the game: the button position, the official-region sign-in lobby, creating a lobby through the Create Game confirmation popup, the solo game with the ending switched off, ending it after 38 seconds, reading the XP result (a normal lobby was judged **Normal**: level 82 to 83 against stored level 81), leaving and retrying, the Stop button (click) and the F8 key, the status box, and the whole found flow with `DryRunPretendGlitched` (back in the lobby with the code shown).
- **Not tested: a real glitched lobby.** On the day this was built AUGL listed 0 active glitched codes on all regions, and its Codes region refused every lobby with "You disconnected from the server" (AUGL says this region does not work without live codes). The search handled that refusal and stopped after 3 tries. So the code-ending check on AUGL codes and the level 1 verdict on a really glitched lobby are untested against a real one. A code that ends like a glitched one is not always glitched, which is why the level is read from the XP result.
- This uses a third party server (AUGL) that Innersloth has not approved, and plays solo games on your account. Use an account you can afford to lose, as [`docs/AUGL.md`](docs/AUGL.md) says.

### Changed

- The game now shows `EvenBAU` version `1.11.0`. The plugins are otherwise unchanged from `1.10.0`.

## [1.10.0] - 2026-12-08

### Added

- **`/scan` command.** Type `/scan` in the chat (in a lobby or a game) to check every other player against your saved cheater lists (Sicko, AUM, Kill Network, Mod Menu Crew and the players the anti-cheat flagged in earlier games) and against what the anti-cheat caught in this game. The result says how many players were checked, who is flagged, with the cheat client and the reason, and which players are Better Among Us users. A match on friend code or hashed PUID is a confirmed match. A match on the name alone is shown with `[same name only]`, because somebody else can use the same name. The scan only uses what is already known, so a clean scan does not prove that nobody cheats.
- **`/scan kick` and `/scan ban` (host only).** Remove every confirmed flagged player in one go. Players that only matched by name and the host are skipped, and the result says how many were skipped. Players who are not the host get a message that only the host can remove players. `/scan` is also mentioned in `/help` and shows up in `/commands`.

### Fixed

- **The lobby timer did nothing in a lobby joined by code.** It stayed on `LOBBY CLOSES IN --:--` for the whole stay, because a joining player is not told how old the lobby is and the host was not running Even BETTER Among Us (the game only announces the time shortly before the lobby closes). Now such a lobby counts down from the 10 minute maximum and is marked `UP TO`, for example `LOBBY CLOSES IN UP TO 09:41`: the lobby can have less time left than that, never more. The warning colors are not used for it. The exact time replaces it as soon as the game announces it or an Even BETTER Among Us host shares it. If the guess runs out the timer goes back to `--:--`. Lobbies you host, lobbies picked from the public list and exact times from the game or the host work as before.
- **Better Among Us users did not get the "Better User" label.** Reading the code found three ways a real handshake could be missed, and all three are handled now. A handshake that arrived while the other player was still loading was thrown away (and, with a missing extension, could even raise an error). It is now kept and handled as soon as the player is ready, for up to 20 seconds. The answer packet that only Better Among Us clients send now also marks the sender, even when their own handshake never arrived. And if a player is still unknown 8 seconds and 25 seconds after they appeared, your handshake is sent to them again, which makes a Better Among Us client send theirs back. The log now has a line for every handshake that arrives (`[RPC] Handshake received from <name>`) and for every resend, so a player that still has no label can be checked. This could not be tried here with a second Better Among Us player, so the log is the way to confirm it.

### Changed

- The game now shows `EvenBAU` version `1.10.0`. The plugins are otherwise unchanged from `1.9.1`.
## [1.9.1] - 2026-12-08

### Added

- **Separate installation guides for Steam, Epic Games and the Microsoft Store (Xbox app).** Each store has its own page in [`docs/install/`](docs/install): [Steam](docs/install/steam.md), [Epic Games](docs/install/epic-games.md) and [Microsoft Store](docs/install/microsoft-store.md). Every guide says what you need, how to find the game folder in that store's launcher, how to install with the installer or by hand, how to check that it works, how to update, how to turn the mod off or go back to the original, and what to do about the problems that store tends to have (for example `Access is denied` in `Program Files`, or the locked `WindowsApps` folder of the Microsoft Store). The Epic Games and Microsoft Store guides say plainly that the mod has not been tested on those stores yet. The guides are also in the release zip, in the `install-guides` folder.

### Changed

- **The installer finds the game on all three stores.** `Install-EvenBetter.ps1` now looks for Among Us in every Steam library (not only the default one), in the Epic Games Launcher's list of installed games and its default folder, and in the `XboxGames\Among Us\Content` folder of every drive. If it finds one copy it uses it, if it finds several it asks which one, and if it finds none it asks for the folder as before.
- **The README installation section points to the three guides** and keeps a short version of the steps. The game now shows `EvenBAU` version `1.9.1`. The plugins themselves are otherwise unchanged from `1.9.0`.
## [1.9.0] - 2026-12-08

### Added

- **One download, everything included.** The release zip now contains the BepInEx mod loader, the .NET runtime and the original BetterAmongUs `v1.3.4` files together with Even BETTER Among Us and CustomRoleTimers. Players no longer install the original BetterAmongUs first: extract the zip, run `Install-EvenBetter.ps1` (or copy the `game-files` folder into the Among Us folder by hand) and start the game. The unchanged original release zip is kept in the new [`vendor/`](vendor) folder of the repository, with its license notices, and `tools/Make-Release.ps1` builds the zip from it and checks its SHA256 first. The two DLLs are still attached to the release for players who already have BepInEx.
- **"By Seanneverleft" in the console.** The console window that opens with the game now ends its `EVEN BETTER AMONG US` banner with a centered `By Seanneverleft` line, in the same green as the rest of the banner.

### Changed

- **The installer installs everything.** `Install-EvenBetter.ps1` now copies the whole `game-files` folder (BepInEx, runtime, both plugins) into the game folder. It still keeps a backup of your previous `BetterAmongUs.dll` (once) and now also keeps your existing `BepInEx.cfg`, so your settings survive. Run from a repository checkout, it still installs just the two built plugin DLLs.
- **The installation guide no longer sends players to the original BetterAmongUs releases page.** The README describes the single-zip install.
## [1.8.0] - 2026-12-08

### Added

- **"By Seanneverleft" with a small Discord logo.** The version line at the bottom of the main menu (and of the Local host screen) now ends with `By Seanneverleft` in the same green as the mod name, followed by a small Discord logo. It is part of the same line of text, so it is the same size as the version number and fits next to it. The logo is the Discord logo the game already contains (the one on its own Discord button), copied once into a small text sprite, so no image file is added to the mod. If the game's logo can't be found, the credit is shown without it. In the lobby's welcome message in the chat the same credit sits on its own line under **Welcome To Even Better Among Us**.

### Changed

- **The lobby timer is hidden while a settings menu is open.** It used to be drawn over the tabs of the Settings menu (the gear). While the Settings menu or the Game Settings editor (Edit / View in the lobby) is open the timer is now hidden, and it comes back when the menu closes. It is hidden instead of drawn behind the menu, because the timer text is always drawn on top of everything.

### Fixed

- **Outfit presets: the back arrow never showed.** The back arrow was there (and clickable) but was drawn behind the game's "Bottom Gradient" square across the bottom left of the inventory screen, because it was too far from the camera. Both page arrows are now drawn in front of it. The back arrow is now hidden only on the first page and the forward arrow only on the last page. The back arrow is also its own mirrored picture now, instead of the forward arrow flipped by the renderer.

## [1.7.1] - 2026-12-07

### Changed

- **The lobby's Game Summary is a plain page now.** Opening the Match Info button in the lobby shows just the game summary: the **Game Summary** tab button and the grey strip behind the tab buttons (and the controller glyphs next to it) are gone, and the title at the top says **Game Summary** instead of Match Info Guide. During a round the guide is unchanged: all four tabs and the Match Info Guide title.

### Fixed

- **Esc while typing a timer or cooldown left the yellow underscore on the box (CustomRoleTimers 1.1.3).** The old number was restored internally, but the game only redraws a box when its value changes, so the box kept showing `_s`. The number is now written back onto the box right away, so one `Esc` shows the original value again. Clicking the same box or another box afterwards starts a new edit as usual. The key press is also kept away from the menu when the key is released, not only when it goes down. The plugin now writes a line to the log when an edit starts and when `Esc` cancels one, to make any leftover problem easy to trace.

## [1.7.0] - 2026-12-07

### Added

- **Lobby timer.** A timer in the top right of the lobby, just left of the Match Info button, counts down how long the lobby has before it closes (`LOBBY CLOSES IN 09:42`). It turns yellow under 5 minutes, orange under 2 minutes and red under 1 minute, and it hides together with the button while the wardrobe is open. It is shown in online lobbies only. Where the time comes from:
  - **You created the lobby:** it starts at 10:00 when the lobby opens (and starts again when the lobby comes back after a round).
  - **You joined from the public lobby list:** it starts from the age of the lobby that the list reports and is shown with a `~` in front, because the list is a few seconds old.
  - **You joined by code:** nothing is known yet, so it shows `--:--` until the host shares the time (Even BETTER Among Us hosts do this every 10 seconds, with a new RPC that other players ignore) or the game itself tells your client how long is left.
  - **The game tells your client the time left** (it does this shortly before a lobby closes): the timer switches to that exact value and always trusts it over everything else.
  - The values the game sends (and the time added when the host extends the lobby) are written to the log under `LobbyTimer`, so the numbers can be checked and tuned.
- **Even BETTER Among Us title screen.** The title that shows after the Innersloth screen now says **Even BETTER Among Us** instead of Better Among Us.

### Changed

- **Match Info guide in the lobby only has the Game Summary tab.** Players, Settings and Roles had nothing to show in the lobby, so their tab buttons are hidden there and the Game Summary tab sits in the middle. During a round all four tabs are there as before.
- **CustomRoleTimers 1.1.2.** Pressing `Esc` while typing a value in a timer, cooldown or crew vision box now only cancels the typing and puts the old value back. The menu stays open. Press `Esc` a second time to close the menu.
- The old lobby timer of BetterAmongUs (always started at 10:00 for everyone and added a fixed 30 seconds on extension) now uses the same timer as above.

### Fixed

- **Outfit presets had no back arrow on the first page.** The arrow that has no page behind it was drawn so dark and see-through that it looked missing. It is now always clearly visible (a plain gray, with the usable arrow brighter).
- **Errors in the log when opening the Match Info guide in the lobby.** The game was asked to switch to a tab that does not exist in the lobby (`ArgumentOutOfRangeException` from `SetActiveTab`). It is not asked any more.

## [1.6.0] - 2026-12-07

### Added

- **Its own name everywhere.** The game now shows **EvenBAU** and the Even BETTER Among Us version instead of BAU and the BAU version (the plugin inside still reports `1.3.4` to other BetterAmongUs players, so they can play together):
  - the version text on the main menu, for example `EvenBAU v1.6.0 ~ Steam ...`
  - the Discord status, for example `EvenBAU v1.6.0`, `EvenBAU - ABCDEF (NA)`
  - the console window title (`Among Us - EvenBAU Console`) and a new `EVEN BETTER AMONG US` banner in the same ASCII style
  - the log: `EvenBetterAmongUs[Log]: ...`, the "successfully loaded" line and the version line
  - the plugin name in the BepInEx log (`EvenBetterAmongUs 1.6.0`)
  - the welcome notification when you create or join a lobby and the welcome message in the chat: "Welcome To Even Better Among Us!" with the Even BETTER Among Us version
  - the `/help` command text, the log dump folder and file names
- **Even Better User tag.** Players using Even BETTER Among Us show **Even Better User** above their name (and in the chat tag), players on the original BetterAmongUs still show **Better User**. The mod adds a short marker at the end of BAU's handshake packet. The original BAU does not read it, so it is never confused by it.

### Changed

- **CustomRoleTimers 1.1.1.** The plugin ID is now `com.evenbetteramongus.customroletimers`, so its config file is now `BepInEx/config/com.evenbetteramongus.customroletimers.cfg`. The old config file is not read any more. Copy your values over if you changed the limits, then delete the old file.
- The repository moved to the GitHub account `KallMeKayZee`.

### Fixed

- **Match Info button covered the Cosmicube tab.** The Match Info button in the lobby is hidden while the wardrobe is open and shows again when it closes.

## [1.5.0] - 2026-12-07

First version published on GitHub. Built for Among Us `v19.0.0 / 2026.9.29` and played on `v19.1.0 / 2026.12.1`.

### Added

- **Repository.** Source, README, this changelog, issue templates, `docs/AUGL.md` and `docs/RELEASING.md`.
- **Installer.** `tools/Install-EvenBetter.ps1` backs up your `BetterAmongUs.dll` and installs both plugins.
- **Release zip.** `Even-BETTER-Among-Us-v1.5.0.zip` holds both DLLs, the installer and a short readme.

### Changed

- **Outfit page arrows are always visible.** The previous page and next page arrows now show on every page, whatever the number of pages. The arrow with no page behind it is dimmed and does nothing except play the click sound, and you stay on the same page. Before, the arrows disappeared on page 2.

### Removed

- **Version warning popup.** The "Among Us version is above/below the supported versions" popup on the main menu is gone. The mismatch is written to the log instead. Set `ShowVersionWarning` to `true` in `src/Patches/Client/ClientPatch.cs` to bring the popup back.

## [1.4.0] - 2026-12-07

### Added

- **Glitched lobby check.** A green check or a red X is drawn after the room code in the lobby. It compares the last 4 letters of the code with the 1,897 glitched code endings from the AUGL list (`src/Modules/GlitchedLobbyCodes.cs`). It is hidden in freeplay, for old 4 letter codes and when streamer mode hides the code.

### Fixed

- **Add Outfit button was half shaded.** The button is now a flat rounded button drawn in front of the game's own shading square, so it no longer looks cut in half.

## [1.3.0] - 2026-12-07

### Added

- **CustomRoleTimers 1.1.0**, a separate plugin for the host (`CustomRoleTimers/`):
  - Settings in seconds go from `0s` to `999s`.
  - Crewmate Vision and Crewmate Flashlight Size go from `0x` to `20x`.
  - Click a number box, type an exact value and press Enter. Esc or clicking elsewhere cancels.
  - It skips the disabled number boxes BetterAmongUs uses for its own options.
  - The limits can be changed in `BepInEx/config/com.evenbetteramongus.customroletimers.cfg`.
  - It first shipped as a seconds-only plugin (`1.0.0`) and gained the crew vision settings in `1.1.0`.

## [1.2.0] - 2026-12-07

### Fixed

- **"Better User" label.** A player is now marked as a Better User as soon as their BetterAmongUs handshake packet arrives, instead of only after the secret key exchange succeeds. If the key exchange fails afterwards, a warning is written to the log. This hardens the detection, but the exact cause of the missing label was never proven, so some players may still not show it.

## [1.1.0] - 2026-12-07

### Added

- **Outfit preset pages.** Up to 60 presets instead of 6, shown 6 per page, with previous and next page arrows and a page number.
- **Add Outfit** button that saves the outfit you are wearing as a new preset.
- **Remove preset.** A red circle with a minus appears on a hovered preset and deletes it. The first preset can't be removed, and removing the preset you are wearing switches you back to the first one.

### Changed

- Preset data is stored as a list instead of 6 fixed slots. Existing presets are kept and the list is padded to 6, so older data files still load.

## [1.0.0] - 2026-12-04

The start of Even BETTER Among Us: BetterAmongUs `v1.3.4` with a cleaner, more vanilla look and a Game Summary tab.

### Added

- **Game Summary tab** in the Match Info Guide. It shows the summary of the previous round (who won and every player).
- **Match Info button in the lobby**, so the Game Summary tab can be opened there too.

### Changed

- **Vanilla main menu.** The BetterAmongUs logo, the green UI theme, the custom mod stamp and the version watermark are turned off.
- **Ping display.** The BetterAmongUs ping tracker is turned off and the normal Among Us ping display at the bottom of the screen is used. The lobby layout is unchanged. The code that places the BetterAmongUs ping next to the top-right buttons is still in `src/MonoScripts/BetterPingTracker.cs`, but it is not used.
- **Colorblind text** always stays in its normal spot below the player name, also when Better Colorblind Text is on.

### Notes

- The in-game updater still checks the original BetterAmongUs repository. See the README.
- Only tested on Steam for Windows.

[Unreleased]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/compare/v1.20.2...HEAD
[1.20.2]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.20.2
[1.19.1]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.19.1
[1.19.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.19.1
[1.18.7]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.18.7
[1.18.6]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.18.6
[1.18.5]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.18.5
[1.17.1]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.17.1
[1.17.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.17.0
[1.16.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.16.0
[1.15.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.15.0
[1.14.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.14.0
[1.13.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.13.0
[1.12.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.12.0
[1.11.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.11.0
[1.10.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.10.0
[1.9.1]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.9.1
[1.9.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.9.0
[1.8.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.8.0
[1.7.1]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.7.1
[1.7.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.7.0
[1.6.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.6.0
[1.5.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/commits/v1.5.0
