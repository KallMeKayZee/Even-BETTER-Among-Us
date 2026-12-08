# Using Even BETTER Among Us with AUGL

**AUGL** (Among Us Glitched Lobbies, <https://augl.net>) is a separate, third party project. It is not part of this repository, it is not made by or approved by Innersloth, and this project does not host or redistribute any of its files. This page only explains how the two fit together.

## What "glitched lobby" means

A glitched lobby is a lobby whose room code ends with one of a known set of 4 letter endings. According to AUGL, the server forgets your account level in such a lobby and keeps adding to your real level, which is how some players end up past level 100. It relies on a bug in Innersloth's servers, so it can stop working at any time.

## What this mod adds

The room code in the lobby gets a mark after it:

- **Green check:** the code ends with one of the glitched endings from the AUGL list (1,897 unique endings across North America, Europe and Asia).
- **Red X:** it doesn't.

The list lives in [`src/Modules/GlitchedLobbyCodes.cs`](../src/Modules/GlitchedLobbyCodes.cs). It is a plain lookup of the last 4 letters of the code, so:

- A check does not prove the lobby is glitched right now. AUGL itself shows these endings as dormant while nobody is using them.
- About 0.4% of ordinary codes end in a listed ending by chance.
- The mark is hidden in freeplay, for old 4 letter codes, and when streamer mode hides the code.

You don't need AUGL installed to see the mark. It works in any lobby you join or host.

## The Find GL button

With the AUGL region installed (see below), the **Find GL** button on the Create Game screen (between REGION and CREATE GAME) searches for a glitched lobby for you. Each attempt:

1. makes a lobby on an official region when your sign-in is older than 4 minutes, then leaves it,
2. switches to **AUGL Codes** and creates a lobby, and leaves again if the code does not end like a glitched one,
3. starts a solo game, lets it run 38 seconds (the game only counts a game of at least 30 seconds), and ends it,
4. reads the level from the end-of-game XP result. A level of 1 while your stored level is higher means the lobby is glitched,
5. leaves and tries again if it is normal, or stops, returns to the lobby and keeps it open if it is glitched.

A status box in the bottom left corner shows the current step. Clicking **[ STOP ]** or pressing the **F8** key stops it. It also stops after `MaxAttempts` attempts (20 by default) or 3 failed lobby creations in a row. Settings are in `BepInEx/config/com.d1gq.betteramongus.cfg`, section `GlitchedLobbyFinder`, and every step is written to the log with the tag `[GLFinder]`.

Limits you should know about:

- **It needs live glitched codes.** AUGL says its Codes region does not work when there are none, and the game then shows "You disconnected from the server". The search treats that as a refused lobby and stops after 3 tries. Check the code page on augl.net first.
- **A real glitched lobby has not been seen by this mod yet.** The whole loop was tested on normal lobbies (`DryRun` in the config does the same on the official region) and the found flow was tested with `DryRunPretendGlitched`. The XP level of a really glitched lobby is the part that could not be tested.
- It plays real solo games on your account and uses a server Innersloth has not approved. Use an account you can afford to lose.

## Adding the AUGL region (optional)

Follow the instructions on [augl.net](https://augl.net), which are the source of truth. In short, AUGL gives you a `regionInfo.json` that adds an **AUGL Codes** region to Among Us. On Windows the file goes here:

```
%APPDATA%\..\LocalLow\Innersloth\Among Us\regionInfo.json
```

Things to know before you do it:

- **Back up your current `regionInfo.json` first.** AUGL's file replaces the whole region list, so any custom regions you added (for example through another mod) disappear. To undo it, close the game and put your backup back, or delete the file and Among Us rebuilds the default list on the next start.
- **Check the download.** AUGL's page shows a `curl -k` command. The `-k` flag turns off certificate checks. The PowerShell `Invoke-WebRequest` command on the same page does not skip them, so it is the safer choice. Open the file afterwards: it should only contain the official regions plus one entry that points at `augl.net`.
- **Create a lobby on North America, Europe or Asia first**, then switch to AUGL Codes. AUGL says this is required. Wait until you are fully back on the main menu before switching regions.
- **There may be no glitched codes.** AUGL's code page shows what is available. At the time this page was written it said "Broken Currently" and listed no active glitched codes.
- **It runs on someone else's server, and Innersloth hasn't approved it.** Innersloth could reset levels or act on accounts if they decide to crack down. Use an account you can afford to lose.

BAU and the AUGL region file don't touch each other: BAU never reads or writes `regionInfo.json`. If the AUGL region doesn't show up, another mod in your `BepInEx/plugins` folder that installs its own regions may be overwriting the file.
