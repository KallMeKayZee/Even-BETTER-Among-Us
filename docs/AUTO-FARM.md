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

1. Creates a private lobby on the custom server (or, with **Play Again in the same lobby** on, stays in the lobby the last match came back to).
2. Waits the **lobby wait** (2 seconds), starts the game with the normal game ending switched off (a one player game would otherwise end at once).
3. Waits the **intro wait** (6 seconds), checks you are alone, turns you into an impostor ghost and sends self kills, about 40 per packet and 15 packets a second, until the match's kill target is reached.
4. Lets the match pass 30 seconds (shorter matches earn no XP), ends it as an impostor win and waits for the XP result the server sends.
5. Learns from the result (below), then leaves and starts the next match.

When something fails (no lobby, the game did not start or end) it waits 5, 15, 30 and then 60 seconds before trying again, and stops after 6 failures in a row.

## How many kills

The farm aims for one level-up per match with as few kills as possible:

- A match that **levelled up** proves its kill count is enough. With **Try fewer kills after a level-up** on, the next match tries a few percent fewer (3% by default).
- A match that **did not level up** after a count had already worked goes back to the fewest count that worked and stops trying fewer.
- Before anything has worked, a match without a level-up raises the count by half.

Only the game's own "levelled up" flag is trusted. In these lobbies the level numbers the server sends back always say 1 to 2 and do not mean anything.

Measured with the SickoMenu farm on the author's account (December 2026): 20,000 kills gave 28 XP (no level-up), 89,320 kills gave 103 XP (level-up), 108,400 kills also gave 103 XP. A match seems to give at most about 103 XP, and a level-up needs 100, so the farm starts at 89,320 kills and works down from there.

## Settings

Everything is in the menu, and also in `BepInEx/config/com.d1gq.betteramongus.cfg`, section `AutoFarm`.

**Level Farm tab**

| Setting | Default | What it does |
|---|---|---|
| XP to level up | 100 | XP a level-up needs, for the estimate on the task bar. Set by you, never by the game (1 to 1000). |
| Kills per match | 89,320 | Kills farmed in each match. Click it to type your own count, or use − / + (steps of 1,000). It is used whether learning is on or off; with learning on, each match's result changes it afterwards. `0` (shown as "auto") uses the estimate. A change made during a match counts from the next match. |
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
| RESET LEARNED | | Forgets the learned count. |

**Settings tab**

| Setting | Default | What it does |
|---|---|---|
| Use custom server for farm lobbies | on | Create the farm lobbies on the server below. |
| Server IP | `156.59.199.226` | The server's address. |
| Server port | `22223` | The server's port. |
| Force DTLS | off | Connect with DTLS. Leave off unless the server needs it. |
| Region | North America | Region selected while the farm makes lobbies. Your own region comes back when it stops. |

The custom server is only used while the Auto Farm runs. Your normal lobbies are not affected.

**Platform tab**

The same as SickoMenu's *Spoof Platform*: the game tells the server which platform you play on when it connects (Steam, Epic Games, PlayStation and so on), and this replaces it. With **PlayStation** your own lobbies behave as glitched lobbies. Because the platform is sent when the game connects, a change counts from the next lobby you create or join, not the one you are in.

| Setting | Default | What it does |
|---|---|---|
| Spoof platform | off | Send the platform below instead of your real one. |
| Platform | PlayStation | Epic Games, Steam, Mac, MS Store, itch.io, iOS, Android, Switch, Xbox or PlayStation. Click the name or the arrows. |
| Also in lobbies you make or join | off | Off: only the Auto Farm's lobbies get the spoofed platform. On: every lobby you create or join. |
| Random ID instead of 0 | off | PlayStation sends a PSN ID, Xbox and MS Store an Xbox ID. Off sends `0`, as SickoMenu does. On sends a saved random ID (16 digits for PSN, SickoMenu's range for Xbox). |
| NEW RANDOM ID | | Makes new random PSN and Xbox IDs. |
| Spoof platform name | off | Also replace the platform name (the console account name) with the name typed below. |

Only the message that goes to the server is changed: right after it is written, the game's own platform data is put back, so the version text and everything else in the game still show your real platform. Every spoofed connection is written to the log, for example `Platform spoof: sending Playstation (was StandaloneSteamPC), Xbox ID 0, PSN ID 0`.

Other BetterAmongUs hosts flag a PlayStation or Xbox with ID `0` as a platform spoofer when you join their lobby (with **Random ID** on, the IDs pass that check). In your own lobbies you are the host, and EBAU never runs that check on yourself.

## Log

Every step is written to `BepInEx/LogOutput.log` with the tag `[AutoFarm]`, including the XP result of each match and the kill count chosen for the next one.

## Removed: Find GL

The Find GL button (1.11.0 to 1.13.0) searched for a glitched lobby by playing 35 second solo games on North America and reading the level on the XP screen. It is gone: the Auto Farm uses a server where every lobby already behaves that way. Its settings in the `GlitchedLobbyFinder` section of the config are no longer read and can be deleted.
