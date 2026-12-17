# Auto Farm

The **Auto Farm** farms XP (and beans) in a lobby you host alone, on its own, round after round. Since `1.18.5` it is a completely new farm: it earns XP from shield cracks, runs whole nights by itself through **routines** you can edit with blocks, and drains the banked XP between rounds. It replaces the kill-count farm of `1.14.0` to `1.17.1`.

The farm only acts while it is in use: while a routine is running, or after you arm it yourself. With the farm off, your own lobbies play like normal Among Us (normal 5 second countdown, games end the normal way) whatever the farm's settings are. A game you start alone with the farm off is kept going for 30 seconds and then ends, so the end screen and its XP always show.

It relies on bugs in Innersloth's servers (glitched lobbies) and sends a lot of game packets. Innersloth can break it or act against accounts that use it at any time. Use an account you can afford to lose.

## Opening it

1. Open **Create Game**. The **Auto Farm** button sits just above the game's own Create Game button. Press it and the Auto Farm window opens.
2. Move the window by its title bar. It comes back where you left it.
3. The window stays hidden unless you open it. **While the farm is on**, **Delete** shows and hides it anywhere (menus, lobby, round). When the farm is off, Delete does nothing and the window stays hidden.

The quickest start: go to **RUN** and press **Run** on **Automatic Level Farm**. The window gets out of the way and the farm starts.

## The window

The title bar shows where you are (menus, lobby or round), your ping and the frames a second.

At the top, one big **ACTIONS ACTIVE / PAUSED** switch arms or pauses everything the farm does. It glows while actions are active. It reads **LOCKED: NOT HOST** when you are in a lobby you don't host. If the farm stopped itself, a red **STOPPED AT** card says when, why and how many beans you had.

The tabs:

| Tab | What it has |
| --- | --- |
| **LIVE** | Four bars with icons, each sliding to its value with the number counting on it: **cracks a second** (red), **turn** time left (gold; while a glitch lobby drains it becomes an orange hourglass bar counting down the minutes left), **level** (green, lime in a glitch lobby) and **beans**. Hover a bar for details. Below: the running routine with its phase in colour, the turn dial, the lobby card (code, region, host or guest; green with **GLITCHED!** when the lobby pays), the level goal and the session numbers. |
| **RUN** | Every routine as a card, the **SPOOF** card and your presets. See [Routines](#routines) and [Presets](#presets). |
| **ACTION** | The **Crack Loop** switch with the cracks this round, the farm's status line, the impostor (role, alive, target), one-press actions (angel, shield, force, kill, revive, look), the rate (crack interval, packet size and the cracks a second it makes, pack the packets, adaptive rate), round switches, **END ROUND**, the **DEAD SWITCH** and Disable vote kick. |
| **KEYS** | Rebind every hotkey (see [Hotkeys](#hotkeys)). |
| **SETUP** | Keep the PC awake, resume after a restart, how long a freeze lasts before a restart, the farm bar, sounds, lobby rules and the glitched-server list. |
| **VISUAL** | Window size, glow, animations, smooth or blocky corners and 24 colour themes (EBAU is the default). Changing them keeps your place on the page. |

### The level bar and +N

In a glitch lobby the level shows **+N** next to it: the levels still to come. As each level lands, the level counts up and +N counts down. During a drain the level bar fills with the levels gained out of the whole drain: empty at the start, 5/80 full after 5 of 80 levels, and all but full with one level to go.

### The drain timer

While a glitch lobby drains, the turn bar becomes an orange hourglass bar that counts down to the end of the drain, with the time of day it should end beside it (for example `45m 30s ~2:39 PM`). Each level is one whole round (the 30 second round, its countdown, the wait in the lobby and the end screen, about 36 seconds), so the first estimate comes from those settings and then from the real rounds as they are timed. Hover the bar for the levels left and the measured time a round.

### Phase colours

The routine on LIVE, its card on RUN and the farm bar all show which phase the farm is in:

| Phase | Colour |
| --- | --- |
| Find lobby | yellow |
| Test | blue |
| Farm | red |
| Drain | white |
| Retry | purple |

## Routines

A routine is a list of steps the farm runs by itself, again and again. On **RUN** each routine is a card with its phases in colour (lit for the phase it is in, outlined once passed) and its status.

- **Run** starts the routine at once and hides the window.
- **Stop** ends it and takes you back to the main menu, from a lobby or a round.
- **Click the card itself** to open its block editor.

Two routines come ready, set up to run as they are: install EBAU, press **Run**, and nothing needs changing.

- **Automatic Level Farm**: turns on PlayStation mode, makes a 4-player lobby on Europe, tests it with a short round, farms with the Solo Farm preset, then drains the banked levels with the Drain preset (30 second rounds back to back, one level each) until the drain is done, and starts over.
- **Bean Farm**: the same farm, built for beans. It banks XP the same way, then drains with the **Bean Drain** preset: every 30 second round is played as a crewmate, the lobby is set to the most tasks the game allows, and your tasks are finished one after another across the round, so each round ends in a win with every task done. Beans at the end of a round grow with the tasks you finished and with a win, and the level-up bonus multiplies them; a drain levels you up every round, so every round pays the bonus.

Routines can be renamed, reset to how they came, duplicated and deleted.

### Block editor

Routines are built from blocks, Scratch style, on a light canvas with dots. The palette on the left has **Control**, **Lobby**, **Basic**, **Settings** and **Audio** blocks in their own colours. Blocks have white number pills, dropdowns, green checks and blue values.

- Click a block in the palette to add it.
- Drag blocks to reorder them, and drag one back to the palette to delete it.
- Blocks that should run once at the start sit in their own **at once** stack.
- While the routine runs, the block the farm is on is outlined.

Click **Done** when you are finished, then **Run** on the card. The editor is only for editing; it has no Run button.

## Presets

A preset is a set of farm settings you can apply in one click, by hand or from a routine block. On **RUN**, click a preset to apply it; its sliders button opens the preset editor. Four come ready and you can add your own:

- **Solo Farm**: banks XP in a glitch lobby. The crack loop runs (5 ms interval, packets of 40, packed), the round is held open, roles are forced and the intro is skipped.
- **Drain**: 30 second rounds back to back: auto-start after 0.25 s, a 1 second countdown, intro skip and 0.25 s on the end screen. The drain always takes every level the farm banked: it runs until the pocket is empty or a round no longer adds a level.
- **Bean Drain**: Drain played as a crewmate with **do tasks** on (roles are not forced).
- **OFF**: everything off, an ordinary game.

The preset editor has three groups:

- **ACTION**: crack loop, crack interval, packet size, pack the packets.
- **ROUNDS**: map, round duration, end at alive, end on turn end, force roles, don't end round, disable vote kick.
- **DRAIN**: auto-start, quick next, idle wait, start countdown, intro skip, do tasks, wait on end screen.

A lit **keep** next to a setting leaves it as it is when the preset is applied.

The **SPOOF** card on RUN has **Level Spoof**, **Automatic Spoof** and **Client Side Glitch Lobby** spoof.

## Hotkeys

They work even when the game is not the window in front, and every one can be changed on **KEYS**.

| Key | Does |
| --- | --- |
| **Delete** | show / hide the window (only while the farm is on) |
| **F8** | dead switch |
| **F9** | actions on / off |
| **F10** | run / stop the routine |
| **F6** | don't end round |
| **F5** | end round |

## The farm bar

While the farm works and the window is hidden, a small card in the bottom left shows the routine and its phase in colour, the cracks, turn (or drain time) and level bars, and your beans. **Menu** opens the window and **Stop** stops the farm and goes back to the main menu.

After **Stop** the bars start over from where your account is: your current level and beans, the timer at 0:00, cracks a second at 0, and no +N or drain time.

## Stopping and your real level

A glitch lobby makes the game read the wrong level for your account. When you press **Stop**, the farm leaves the lobby or round, goes back to the main menu and puts your real level back on the account tab right away. You no longer have to restart the game or join a public server to see it. Levels that were still to come (+N) count once they land.

## Spoof IP

**Spoof IP** is also in the game's region dropdown, separate from the Auto Farm. Pick it and **IP** and **PORT** rows appear beside the dropdown, in the same style as the game's own rows. Lobbies you make then go to that server (through the official region it belongs to), so you can force a glitched lobby by hand. The rows only show while Spoof IP is picked, hide while the region list is open, and remember the last IP and port.

## Running all night

- **Keep the PC awake** (SETUP): while the farm runs, Windows is asked to keep the PC and screen on.
- **Restart on freezes, crashes and login failures**: while a routine runs, a small watcher restarts Among Us if it stops responding or closes, and the routine picks up again on the main menu. How long a freeze lasts before a restart is set on SETUP.
- **`EBAU FARM WATCHDOG.bat`** in the `EBAU Switch` folder does the same from outside the game. Neither ever starts the game while EBAU is turned off.

## Where its files are

Everything the Auto Farm saves stays inside the Among Us folder, so **EBAU OFF / ON** moves it along with the rest of EBAU:

- `BepInEx\config\ebau.farm.cfg`, `ebau.farm.json` (routines, presets, theme, keys) and `ebau.farm.xp.json`
- `Better_Data\AutoFarm\` (the real-level record and the sounds folder)

## Crash logs

Two plain text files sit in the Among Us folder, next to `Among Us.exe`:

- **`crash log.txt`** keeps every crash, freeze and error from every session, newest at the bottom.
- **`latest crash log.txt`** is started fresh each time the game opens and holds only that session. It always exists; if nothing went wrong it says so when the game closes.

Each entry has the time, how long the session had run, the screen you were on, what the Auto Farm was doing, the memory in use and the error itself. A freeze is written when the game stops responding for 12 seconds (and again when it comes back). If a session never closes normally (the game crashed, froze and was closed, or the PC went down), the next start writes it up with the last lines it logged, the game's own log from then and any crash report Unity left behind. The same error is written at most three times a session. Send these files when you report a problem.

## Stutter when moving the mouse

If the game stutters (the crewmates in the background freeze for a moment) when you move the mouse quickly, for example in circles over the Find Game, Create Game and Enter Code buttons, the cause is almost certainly outside Among Us. This was measured in December 2026 on the author's PC:

- With a mouse sending 1,000 reports a second, fast movement made the game skip frames for up to 480 ms. Over a button or over empty space made no difference.
- In those slow frames, all of the game's and EBAU's code together ran for under 1 ms. The time was lost in Windows handing the mouse reports to the game.
- A plain test window that has nothing to do with Among Us stalled the same way. At 125 and 250 reports a second, the game and the test window were both perfectly smooth.

So a program on the PC that hooks the mouse (an overlay, a macro tool, a clip recorder) takes a few milliseconds per mouse report, and fast mice send more reports than it can keep up with. To check your own PC, double-click **`MOUSE LAG TEST.bat`** in the `EBAU Switch` folder and move the mouse in fast circles. It shows your mouse's reports per second, whether Windows stalls, and which running programs commonly hook the mouse. Lowering the polling rate in your mouse software to 250 or 500 Hz, or closing the program that hooks the mouse, makes the stutter go away.

To measure stutters inside the game, set `HitchLog = true` in the `Diagnostics` section of the config and start the game: every frame slower than `HitchMs` (34 ms) is written to `Better_Data\Diagnostics\hitches.log`, with the button under the mouse, the time the game's scripts took against the time spent drawing and reading input, and the slowest methods. `HitchDeep = true` also times the game's own menu hover methods. Both cost a little and are off by default.

## Removed

- **Stop draining at level** (`1.18.5` to `1.18.7`): the drain used to stop when the glitch lobby reached a set level (80 by default). It now always drains every level the farm banked. Routines and presets that still set it keep working and the value is ignored.
- **Fast drain** (`1.18.5` to `1.18.6`): the fast drain setting, the fast drain gap and the quick test round behind them are gone; they did not make the drain faster. Routines and presets that still set them keep working and the settings are ignored. The "use fast drain N times" block is now "play N rounds".
- **Level Farm (glitched servers)** (`1.18.5` to `1.18.6`): no longer comes ready. A copy you changed yourself is removed by the 1.18.7 update too; your old settings file is kept as `BepInEx\config\ebau.farm.before-1.18.7.json`.
- **The old Auto Farm** (`1.14.0` to `1.17.1`): its Level Farm, Settings and Platform tabs, the kill-count learning and `matches.csv` are gone. PlayStation mode replaces the platform spoof. Its old settings are no longer read.
- **Find GL** (`1.11.0` to `1.13.0`): removed in `1.14.0`. Its settings in the `GlitchedLobbyFinder` section of the config are no longer read and can be deleted.

## Limits

- Works on the Steam, Epic Games and itch.io versions for Windows. Start the Epic Games version from the Epic Games Launcher; the farm's own restarts do the same.
- **Off on the Microsoft Store version.** Farming there can leave an account stuck, so that every glitch lobby starts at level 100 and drains add no levels, and nothing on the player's side clears it. On that version the farm menu does not open and routines do not start.
- Glitched lobbies and their servers come and go.
- It plays real rounds on your account and sends far more packets than a normal game. Innersloth can act against accounts that do this.
