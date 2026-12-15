# Install on itch.io (Windows)

Everything you need is in one zip: the BepInEx mod loader, the original BetterAmongUs `v1.3.4` files, Even BETTER Among Us and CustomRoleTimers. You do not need to download anything else.

> **Not tested yet.** The author only plays on Steam. The itch.io version is the same Windows game, so the same loader files should work, but this mod has not been tried on it. If something goes wrong, please open an [issue](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/issues) with your `BepInEx\LogOutput.log`.

> Other stores: [Steam](steam.md) · [Epic Games](epic-games.md) · [Microsoft Store / Xbox app](microsoft-store.md)

## What you need

- Windows and Among Us from itch.io, installed with the itch app or downloaded from the website and extracted.
- The newest `Even-BETTER-Among-Us-vX.Y.Z.zip` from the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page.
- The mod was built for Among Us `2026.9.29` and played on `2026.12.1`. If your itch.io copy is much older or newer, the mod can fail to load, so check the changelog.

## Install

1. **Download and extract.** Extract the zip anywhere, for example your Downloads folder. Do **not** extract it into the game folder.
2. **Close Among Us.**
3. **Run the installer.** Open the extracted folder and double-click `Install EBAU.bat`. If Windows shows "Windows protected your PC", click **More info** and **Run anyway**. When it asks which version of Among Us you have, type **4** (itch.io).
   - It looks in the itch app's games folder (`%APPDATA%\itch\apps`) and in your Downloads and Desktop folders.
   - If it can not find the game, a window opens: pick your Among Us folder, the one with `Among Us.exe` in it. In the itch app: **Library**, the gear next to Among Us, **Manage**, **Open folder in Explorer** shows where it is.
   - It saves your current `BetterAmongUs.dll` as `BetterAmongUs.dll.backup` (once), keeps your existing `BepInEx.cfg`, and copies everything from the `game-files` folder into the game folder.
4. **Start the game** the usual way. The first start takes longer while BepInEx prepares itself.

### Doing it by hand instead

Open the `game-files` folder from the extracted zip, select everything inside it and copy it into your Among Us folder (the one with `Among Us.exe`). Choose **Replace the files in the destination** when Windows asks.

## Check that it works

- A console window with **EVEN BETTER AMONG US** opens next to the game.
- The main menu shows **EvenBAU** with the version at the bottom.
- `BepInEx\LogOutput.log` in the game folder lists `EvenBetterAmongUs` and `CustomRoleTimers` as loaded.

## Updating

Download the newest zip and run the installer again. Your BepInEx settings are kept. If the itch app updates Among Us and the mod disappears, run the installer again.
