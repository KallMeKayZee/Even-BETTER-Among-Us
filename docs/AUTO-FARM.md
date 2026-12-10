# Auto Farm

The **Auto Farm** levels your account up in private solo lobbies, on its own, one match after another. It replaces the Find GL button of earlier versions.

It relies on a server bug ("glitched" lobbies, where the server treats you as level 1, so one level-up only needs about 100 XP) and on flooding self kills, the way the SickoMenu level farm does. Innersloth can break it or act against accounts that use it at any time. Use an account you can afford to lose.

## Using it

1. Open **Create Game**. The **Auto Farm** button sits just above the game's own Create Game button.
2. Press it. The Auto Farm menu opens; its **X** closes it. Move it by dragging its top bar; it comes back where you left it.
3. Check the **Settings** tab (server IP and port), then press **START AUTO FARM** on the **Level Farm** tab. The menu hides itself and the farm starts. **While the farm runs**, **Del** shows and hides the menu anywhere (menu, lobby, game). At any other time Del does nothing.
4. While it runs, a red **STOP** button sits in the bottom left corner, with a line above it saying what the farm is doing. In the game, the task bar at the top shows the farm instead of tasks: the estimated XP of this match against the XP a level-up needs.
5. **STOP** ends the farm, leaves the lobby or game you are in and goes back to the main menu. To open the menu again, press **Auto Farm** on the Create Game screen.

Every number with − and + buttons can also be typed: click the number, type (the first digit replaces it), then press **Enter** or click elsewhere to save, or **Esc** to cancel.

## What one match does

1. Creates a private lobby on the custom server (or, with **Play Again in the same lobby** on, stays in the lobby the last match came back to). It always makes a new lobby after a match that went wrong, and when it is not alone or not the host.
2. Waits the **lobby wait** (2 seconds), starts the game with the normal game ending switched off (a one player game would otherwise end at once).
3. Waits the **intro wait** (6 seconds), checks you are alone, turns you into an impostor ghost and sends self kills, about 40 per packet and 15 packets a second, until the match's kill target is reached. If no kill packet can go out for 20 seconds (the connection hangs), it gives up on that match and starts over.
4. Keeps the match going for at least **Hold each match** (32 seconds; shorter matches earn no XP), ends it as an impostor win and waits for the XP result the server sends.
5. Learns from the result (below), writes it to the match records, then leaves and starts the next match.

When something fails (no lobby, the game did not start or end, no XP result) it waits 5, 15, 30, 60, 120 and then 300 seconds between tries, and keeps trying for as long as it takes (**Never stop on errors**, on by default). With that setting off it stops after 6 failures in a row, as before.

## How many kills

A level-up needs 100 XP, and the XP a match gives grows with its kills up to about 103. A count right at the edge (about 65,000 kills on the author's account) gives 98, 99 or 100 XP from one match to the next, so it levels up only some of the time. The farm keeps the count a safe step above that edge:

- **A match that did not level up raises the count** for the next match, by as much as the missing XP suggests plus 6%, at least 8% and at most 60% (98 XP for 65,000 kills → 71,000 kills). This works with learning off too (**Raise kills after a miss**, on by default), and never goes above **Most kills** (300,000).
- **A match that levelled up keeps its count.** With **Try fewer kills after a level-up** on, it only tries a few percent fewer after 3 level-ups in a row, and never comes closer than 8% above the highest count that ever missed.
- **More kills that bring no more XP** (two raises in a row with the same or less XP) means the XP has stopped growing: the count is kept and a notification says so.
- **A lobby that is not glitched** (a level-up there needs thousands of XP, for example when the platform spoof is off) teaches nothing and leaves the count alone. After 3 of those in a row, a notification asks whether the platform spoof is on.

Only the game's own "levelled up" flag is trusted. In these lobbies the level numbers the server sends back always say 0 to 1 or 1 to 2 and do not mean anything.

Measured on the author's account (December 2026): 20,000 kills gave 28 XP, 64,000 to 65,000 kills gave 97 to 100 XP, 89,320 and 108,400 kills both gave 103 XP. The kills a level-up needs can be different for other accounts, which is what the learning is for.

## Settings

Everything is in the menu, and also in `BepInEx/config/com.d1gq.betteramongus.cfg`, section `AutoFarm`.

**Level Farm tab**

| Setting | Default | What it does |
|---|---|---|
| XP to level up | 100 | XP a level-up needs, for the estimate on the task bar. Set by you, never by the game (1 to 1000). |
| Kills per match | 89,320 | Kills farmed in each match. Click it to type your own count, or use − / + (steps of 1,000). It is used whether learning is on or off. A match that misses raises it (with learning on, or with **Raise kills after a miss** on). `0` (shown as "auto") uses the estimate. A change made during a match counts from the next match. |
| Kills while unknown | 90,000 | Kill count while nothing is learned. |
| Learn from each match's XP | on | Updates the kill count after every match, as described above. |
| Try fewer kills after a level-up | on | Looks for the fastest count that still levels up. |
| Fewer by | 3% | How much fewer. |
| Safety margin | 25% | Extra kills on top of the XP estimate, only while no count is learned. |
| Play Again in the same lobby | off | Press Play Again after each match instead of making a new lobby. |
| Lobby wait | 2 s | Wait in the lobby before starting. |
| Intro wait | 6 s | Wait after the game starts before farming. |
| XP result wait | 12 s | The longest wait for the XP result on the end screen. |
| Stop after matches | never | Stop after this many matches. |
| RESET LEARNED | | Forgets the learned count, the highest count that missed and the level-up streak. |

**Settings tab**

| Setting | Default | What it does |
|---|---|---|
| Use custom server for farm lobbies | on | Create the farm lobbies on the server below. |
| Server IP | `156.59.199.226` | The server's address. |
| Server port | `22223` | The server's port. |
| Force DTLS | off | Connect with DTLS. Leave off unless the server needs it. |
| Region | North America | Region selected while the farm makes lobbies. Your own region comes back when it stops. |

The custom server is only used while the Auto Farm runs. Your normal lobbies are not affected.

The right half of the Settings tab, **RELIABILITY**, is for leaving the farm alone for hours:

| Setting | Config name | Default | What it does |
|---|---|---|---|
| Keep the PC awake | `KeepPcAwake` | on | Asks Windows to keep the PC and screen on while the farm runs, like a video player does, and lets go on STOP. Without it, laptops with Modern Standby go to sleep soon after the screen turns off, which drops the connection and the sign-in. Closing the lid or pressing the power button still puts the PC to sleep. |
| Raise kills after a miss | `RaiseKillsAfterMiss` | on | A match without a level-up raises the next count, even with learning off (see How many kills). |
| Never stop on errors | `RetryForever` | on | Keep retrying after failures, waiting up to 5 minutes between tries. Off: stop after 6 failures in a row. |
| Resume after a game restart | `ResumeAfterRestart` | on | If the game closes or crashes while the farm runs (you did not press STOP), the farm starts again by itself the next time the main menu opens, after a 10 second countdown that STOP cancels. |
| Restart the game if stuck | `RestartGameWhenStuck` | on | When the game has lost its sign-in ("User is not logged in", for example after the PC slept) or 6 lobbies in a row fail, the farm closes Among Us and has it started again (by `ebau.ps1 relaunch` in the `EBAU Switch` folder, or Steam), and resumes on the main menu. At most 4 times an hour; after that it keeps retrying instead. Needs **Resume after a game restart**. |
| Hold each match | `MinMatchSeconds` | 32 s | The shortest a match may last (32 to 300 seconds). Shorter matches earn no XP. |
| Most kills | `MaxKillsPerMatch` | 300,000 | The highest count a raise may reach (10,000 to 1,000,000). Click it to type a value. |

**Platform tab**

The same as SickoMenu's *Spoof Platform*: the game tells the server which platform you play on when it connects (Steam, Epic Games, PlayStation and so on), and this replaces it. With **PlayStation** your own lobbies behave as glitched lobbies. Because the platform is sent when the game connects, a change counts from the next lobby you create or join, not the one you are in.

| Setting | Default | What it does |
|---|---|---|
| Spoof platform | off | Send the platform below instead of your real one. |
| Platform | PlayStation | Epic Games, Steam, Mac, MS Store, itch.io, iOS, Android, Switch, Xbox or PlayStation. Click the name or the arrows. |
| Also in lobbies you make or join | off | Off: only the Auto Farm's lobbies get the spoofed platform. On: every lobby you create or join. |
| Random ID instead of 0 | off | PlayStation sends a PSN ID, Xbox and MS Store an Xbox ID. Off sends `0`, as SickoMenu does. On sends a saved random ID (16 digits for PSN, SickoMenu's range for Xbox). |
| New ID for every lobby | on | Before every lobby the Auto Farm creates, makes a new random PSN ID (Xbox ID for Xbox and MS Store) and turns **Random ID instead of 0** on. Creating lobby after lobby with the same ID can get stuck on a black screen; a new ID fixes it. The ID used is written to `farm-log.txt`. |
| NEW RANDOM ID | | Makes new random PSN and Xbox IDs now. |
| Spoof platform name | off | Also replace the platform name (the console account name) with the name typed below. |

Only the message that goes to the server is changed: right after it is written, the game's own platform data is put back, so the version text and everything else in the game still show your real platform. Every spoofed connection is written to the log, for example `Platform spoof: sending Playstation (was StandaloneSteamPC), Xbox ID 0, PSN ID 0`.

Other BetterAmongUs hosts flag a PlayStation or Xbox with ID `0` as a platform spoofer when you join their lobby (with **Random ID** on, the IDs pass that check). In your own lobbies you are the host, and EBAU never runs that check on yourself.

## Running it overnight

1. Plug the laptop in and leave the lid open. Turn the platform spoof on (PlayStation) and press **START AUTO FARM** once. Leave **Keep the PC awake**, **Never stop on errors**, **Resume after a game restart** and **Restart the game if stuck** on.
2. Double-click **`EBAU FARM WATCHDOG.bat`** in the `EBAU Switch` folder of your Among Us folder and leave its window open. Every 30 seconds it checks the game. If Among Us closed or crashed while the farm was running, it starts the game again, and the farm resumes by itself on the main menu. If the game stops responding for 3 minutes, it closes it and starts it again. It starts the game at most 5 times an hour, does nothing while the farm is stopped (after STOP), and writes what it did to `Better_Data\AutoFarm\watchdog.log`. Close its window to end it. The same is `ebau.cmd watch` from a terminal.
3. In the morning, `Better_Data\AutoFarm\matches.csv` lists every match.

Nothing here needs you to restart the game or change a number between matches. If the sign-in is lost, the farm restarts the game itself. What can still stop a night: closing the lid or the battery running out, Steam itself signing you out, the custom server going down for good (the farm keeps retrying every 5 minutes until it is back), or Innersloth changing the game.

## Records

Everything the farm does is kept in `Better_Data\AutoFarm` in your Among Us folder, across game restarts:

- **`matches.csv`**: one line per match, which opens in Excel or Google Sheets: date, time, match number, lobby code, server, platform, kills, seconds, the XP granted, the XP before the match and the XP needed, the levels the server sent, whether it levelled up, the kill count chosen for the next match and why.
- **`farm-log.txt`**: every step with a timestamp (lobby made, game started, kills sent, XP result, retries, resumes). Above 8 MB it is renamed to `farm-log.old.txt` and a new one is started.
- **`watchdog.log`**: what the watchdog did, when it runs.

The same lines also go to `BepInEx/LogOutput.log` with the tag `[AutoFarm]`, but that file starts over every time the game starts.

## Stutter when moving the mouse

If the game stutters (the crewmates in the background freeze for a moment) when you move the mouse quickly, for example in circles over the Find Game, Create Game and Enter Code buttons, the cause is almost certainly outside Among Us. This was measured in December 2026 on the author's PC:

- With a mouse sending 1,000 reports a second, fast movement made the game skip frames for up to 480 ms. Over a button or over empty space made no difference.
- In those slow frames, all of the game's and EBAU's code together ran for under 1 ms. The time was lost in Windows handing the mouse reports to the game.
- A plain test window that has nothing to do with Among Us stalled the same way. At 125 and 250 reports a second, the game and the test window were both perfectly smooth.

So a program on the PC that hooks the mouse (an overlay, a macro tool, a clip recorder) takes a few milliseconds per mouse report, and fast mice send more reports than it can keep up with. To check your own PC, double-click **`MOUSE LAG TEST.bat`** in the `EBAU Switch` folder and move the mouse in fast circles. It shows your mouse's reports per second, whether Windows stalls, and which running programs commonly hook the mouse. Lowering the polling rate in your mouse software to 250 or 500 Hz, or closing the program that hooks the mouse, makes the stutter go away.

To measure stutters inside the game, set `HitchLog = true` in the `Diagnostics` section of the config and start the game: every frame slower than `HitchMs` (34 ms) is written to `Better_Data\Diagnostics\hitches.log`, with the button under the mouse, the time the game's scripts took against the time spent drawing and reading input, and the slowest methods. `HitchDeep = true` also times the game's own menu hover methods. Both cost a little and are off by default.

## Removed: Find GL

The Find GL button (1.11.0 to 1.13.0) searched for a glitched lobby by playing 35 second solo games on North America and reading the level on the XP screen. It is gone: the Auto Farm uses a server where every lobby already behaves that way. Its settings in the `GlitchedLobbyFinder` section of the config are no longer read and can be deleted.
