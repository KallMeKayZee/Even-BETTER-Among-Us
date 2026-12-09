# Glitched lobbies and the Find GL button

## What "glitched lobby" means

In a glitched lobby the server forgets your account level for the game you play there: the XP screen after the game shows level 1, while your real level is higher, and the XP is added to your real level. It relies on a bug in Innersloth's servers, so it can stop working at any time.

## The Find GL button

The **Find GL** button sits on the Create Game screen, between REGION and CREATE GAME. One press searches for a glitched lobby. Each attempt:

1. creates a lobby on **North America** (the `Region` setting),
2. starts a solo game with the normal game ending switched off and ends it after **35 seconds** (the game only gives XP to games longer than 30 seconds),
3. waits for the game's **XP screen** and reads the level it shows. Level 1 while your real level is higher means the lobby is glitched,
4. shows the verdict on the XP screen for a few seconds (**Normal lobby** or **Glitched lobby!**, with the level on the XP screen and your own level),
5. if it is normal, leaves, waits **2 seconds** and tries again. If it is glitched, it stops, presses Play Again to go back to that lobby, keeps the lobby open, and tells you: a green panel with the code, a game notification and a system message in the lobby chat.

A small panel at the top of the screen, styled like the game's own panels, shows the attempt, the room code and the current step. Its red **STOP** button, or the **F8** key, stops the search at any time and puts your region back. There is **no attempt limit**: the search keeps going until it finds a glitched lobby or you stop it. When something fails (the lobby could not be made, or the game did not end normally) it waits longer before the next try, 5, 15, 30 and then 60 seconds, and it gives up after 6 failures in a row, which usually means the servers are down. The panel sits at the top of the screen, where the game has no buttons of its own: in the middle of the top bar in the menus and on the win/lose and XP screens, and under the lobby timer in the lobby and in the game. When a glitched lobby is found the panel turns green and stays until you press **OK**.

Every step is written to the BepInEx log (`BepInEx/LogOutput.log`) with the tag `[GLFinder]`, including the numbers the XP screen showed.

## Settings

In `BepInEx/config/com.d1gq.betteramongus.cfg`, section `GlitchedLobbyFinder`:

| Setting | Default | What it does |
|---|---|---|
| `Region` | `North America` | Region the lobbies are made on (North America, Europe or Asia). |
| `GameSeconds` | `35` | How long each solo game runs before it is ended. Never below 31. |
| `SecondsBetweenAttempts` | `2` | Wait after one attempt is fully finished (back on the main menu) before the next lobby is made. Never below 2. |
| `ExtendFoundLobby` | `true` | Accept the server's offer of more time for a found lobby automatically (see below). |
| `PretendGlitched` | `false` | Testing only: treats the first lobby as glitched, to see the found message. |
| `SimulateForTesting` | `false` | Testing only: runs the loop without lobbies or games (no XP) to check the attempt counter and the waits. Attempts 4 and 5 pretend to fail. |
| `SimulateFoundAtAttempt` | `25` | Testing only, with `SimulateForTesting`: the attempt that pretends to find a glitched lobby. |

Settings from older versions (`DelaySeconds`, `MaxAttempts`, `Endings`, `MinGameSeconds`, `MarginSeconds`, `SignInRefreshSeconds`, `OfficialRegion`, `DryRun`, `DryRunPretendGlitched`) are no longer read.

## Keeping a found lobby open past 10 minutes

The 10 minute limit is enforced by Innersloth's server, not by the game on your computer, so it can't be switched off from a mod. The game does have one supported way to get more time: shortly before the lobby closes the server can offer the host an extension (the game's own "extend the lobby" popup), and the host accepts it. With `ExtendFoundLobby` on, Even BETTER Among Us accepts that offer automatically for a lobby that Find GL found, exactly as pressing the game's button would.

What was seen when this was tested (December 2026, a found lobby with only the host in it): the server **did not offer an extension**. At 1 minute left the game showed its own "Lobby will close in 58s" warning, and at 0:00 the server closed the lobby with "The server closed the room due to inactivity". So for a lobby nobody else is in, the server decides not to extend it, and nothing on the client can change that. Whether it offers more time once other players are in the lobby could not be tested here.

One thing that does restart the clock: the 10 minutes started again when the found lobby was entered again after its game (Play Again). Starting another game in the lobby therefore gives it a fresh 10 minutes. Find GL does not do that by itself, because playing in the found lobby is your decision. The lobby timer in the top right always shows the time the game reports, it is never padded or faked.


## AUGL Codes region and the room code mark are gone

Earlier versions worked with the third party AUGL project: Find GL created its lobbies on the **AUGL Codes** region, and the lobby showed a green check or red X after the room code, from a list of 1,897 "glitched" code endings. Creating lobbies on AUGL Codes did not work, and the ending list turned out to match ordinary North America codes as well, so it could not tell a glitched lobby from a normal one. Since `1.12.0`:

- the AUGL Codes region is removed from the region list when the game starts, and the game saves the cleaned list to `regionInfo.json` (`%APPDATA%\..\LocalLow\Innersloth\Among Us\regionInfo.json`). If it was the selected region, North America is selected instead,
- the check mark after the room code and the ending list are removed,
- Find GL only uses the XP screen to decide.

## Limits

- **A real glitched lobby has not been seen by the button yet.** The loop, the XP screen and the verdict were tested on normal lobbies, and the found flow with `PretendGlitched`.
- It plays real solo games on your account (each one earns some XP) and relies on a server bug that Innersloth has not approved of. Use an account you can afford to lose.
