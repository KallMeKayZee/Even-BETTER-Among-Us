# Glitched lobbies and the Find GL button

## What "glitched lobby" means

In a glitched lobby the server forgets your account level for the game you play there: the XP screen after the game shows level 1, while your real level is higher, and the XP is added to your real level. It relies on a bug in Innersloth's servers, so it can stop working at any time.

## The Find GL button

The **Find GL** button sits on the Create Game screen, between REGION and CREATE GAME. One press searches for a glitched lobby. Each attempt:

1. creates a lobby on **North America** (the `Region` setting),
2. starts a solo game with the normal game ending switched off and ends it after **35 seconds** (the game only gives XP to games longer than 30 seconds),
3. waits for the game's **XP screen** and reads the level it shows. Level 1 while your real level is higher means the lobby is glitched,
4. shows the verdict on the XP screen for a few seconds (**Normal lobby** or **Glitched lobby!**, with the level on the XP screen and your own level),
5. if it is normal, leaves, waits a few seconds and tries again. If it is glitched, it stops, presses Play Again to go back to that lobby, keeps the lobby open, and tells you: a green panel with the code, a game notification and a system message in the lobby chat.

A small panel at the top of the screen, styled like the game's own panels, shows the attempt, the room code and the current step. Its red **STOP** button, or the **F8** key, stops the search at any time. It also stops after `MaxAttempts` attempts or 3 failed lobby creations in a row, and puts your region back. When a glitched lobby is found the panel turns green and stays until you press **OK**.

Every step is written to the BepInEx log (`BepInEx/LogOutput.log`) with the tag `[GLFinder]`, including the numbers the XP screen showed.

## Settings

In `BepInEx/config/com.d1gq.betteramongus.cfg`, section `GlitchedLobbyFinder`:

| Setting | Default | What it does |
|---|---|---|
| `Region` | `North America` | Region the lobbies are made on (North America, Europe or Asia). |
| `GameSeconds` | `35` | How long each solo game runs before it is ended. Never below 31. |
| `DelaySeconds` | `8` | Wait between two attempts. Never below 3. |
| `MaxAttempts` | `20` | Stop after this many attempts. |
| `PretendGlitched` | `false` | Testing only: treats the first lobby as glitched, to see the found message. |

Settings from older versions (`Endings`, `MinGameSeconds`, `MarginSeconds`, `SignInRefreshSeconds`, `OfficialRegion`, `DryRun`, `DryRunPretendGlitched`) are no longer read.

## AUGL Codes region and the room code mark are gone

Earlier versions worked with the third party AUGL project: Find GL created its lobbies on the **AUGL Codes** region, and the lobby showed a green check or red X after the room code, from a list of 1,897 "glitched" code endings. Creating lobbies on AUGL Codes did not work, and the ending list turned out to match ordinary North America codes as well, so it could not tell a glitched lobby from a normal one. Since `1.12.0`:

- the AUGL Codes region is removed from the region list when the game starts, and the game saves the cleaned list to `regionInfo.json` (`%APPDATA%\..\LocalLow\Innersloth\Among Us\regionInfo.json`). If it was the selected region, North America is selected instead,
- the check mark after the room code and the ending list are removed,
- Find GL only uses the XP screen to decide.

## Limits

- **A real glitched lobby has not been seen by the button yet.** The loop, the XP screen and the verdict were tested on normal lobbies, and the found flow with `PretendGlitched`.
- It plays real solo games on your account (each one earns some XP) and relies on a server bug that Innersloth has not approved of. Use an account you can afford to lose.
