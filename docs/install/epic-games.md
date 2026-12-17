# Install on Epic Games (Windows)

Everything you need is in one zip: the BepInEx mod loader, the original BetterAmongUs `v1.3.4` files, Even BETTER Among Us and CustomRoleTimers. You do not need to download anything else.

> **Tested on the Epic Games version** (`v1.19.0`, Among Us `2026.12.1`): the mod, the Auto Farm and its restarts work the same as on Steam. Always start the game from the Epic Games Launcher: Epic only signs the game in when its launcher starts it, and started from `Among Us.exe` it stops at "Unable to get Epic Account ID". The Auto Farm's own restarts go through the launcher too. If something goes wrong, please open an [issue](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/issues) with your `BepInEx\LogOutput.log`.

> Other stores: [Steam](steam.md) · [Microsoft Store / Xbox app](microsoft-store.md) · [itch.io](itch-io.md)

## What you need

- Windows, the Epic Games Launcher, and Among Us installed from Epic.
- The newest `Even-BETTER-Among-Us-vX.Y.Z.zip` from the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page.
- The Epic version has to be on the same game version the mod was built for, or close to it. The mod was built for Among Us `2026.9.29` and played on `2026.12.1`. The Epic launcher keeps the game up to date on its own, so check the changelog if the mod does not load after a game update.

## Install

1. **Download and extract.** Extract the zip anywhere, for example your Downloads folder. Do **not** extract it into the game folder.
2. **Close Among Us** and the Epic Games Launcher's game window if it is running.
3. **Run the installer.** Open the extracted folder and double-click `Install EBAU.bat`. If Windows shows "Windows protected your PC", click **More info** and **Run anyway**. The installer asks which version of Among Us you have; pick this store. If it can not find the game, a window opens to pick your Among Us folder (the one with `Among Us.exe`).
   - It looks for the Epic Games copy of Among Us by itself (the launcher's own list of installed games, then `C:\Program Files\Epic Games\AmongUs`). If it finds more than one Epic copy, it asks which one. If the folder needs administrator rights (Program Files), Windows asks for them and the install carries on in a new window.
   - It saves your current `BetterAmongUs.dll` as `BetterAmongUs.dll.backup` (once), keeps your existing `BepInEx.cfg`, and copies everything from the `game-files` folder into the game folder.
4. **Start the game from the Epic Games Launcher** with the normal **Launch** button. The first start takes longer while BepInEx prepares itself.

### Doing it by hand instead

1. In the Epic Games Launcher, open your **Library**, find **Among Us**, open its menu (the three dots, or right-click) and choose **Manage**. Click the folder icon in the **Installation** box. The usual folder is `C:\Program Files\Epic Games\AmongUs`. It is the one that has `Among Us.exe` in it.
2. Open the `game-files` folder from the extracted zip, select everything inside it and copy it into that game folder. Choose **Replace the files in the destination** when Windows asks.

## Check that it works

- A console window with **EVEN BETTER AMONG US** opens next to the game.
- The main menu shows **EvenBAU** with the version at the bottom.
- `BepInEx\LogOutput.log` in the game folder lists `EvenBetterAmongUs` and `CustomRoleTimers` as loaded.

## Updating

Download the newest zip and run the installer again. Your BepInEx settings are kept. If you only want the plugins, copy the two loose files from the release page, `BetterAmongUs.dll` and `CustomRoleTimers.dll`, into `BepInEx\plugins`.

If the Epic Games Launcher updates or repairs Among Us and the mod disappears or stops loading, run the installer again.

## Turning it off, or going back to the original

- **Turn the mod off for now:** rename `winhttp.dll` in the game folder to `winhttp.dll.off`. Rename it back to turn it on again.
- **Go back to the original BetterAmongUs:** copy `BepInEx\plugins\BetterAmongUs.dll.backup` over `BetterAmongUs.dll` and delete `CustomRoleTimers.dll`.

## Problems

- **"Access is denied" when installing.** The game folder is inside `Program Files`, which Windows can protect. Open **Windows PowerShell as administrator** (right-click it in the Start menu, **Run as administrator**) and run:

  ```powershell
  powershell -ExecutionPolicy Bypass -File "C:\path\to\Install-EvenBetter.ps1"
  ```

  Use the real path to the extracted `Install-EvenBetter.ps1`.
- **No console window and no EvenBAU in the menu.** Check that `winhttp.dll`, `doorstop_config.ini`, and the `BepInEx` and `dotnet` folders sit right next to `Among Us.exe`, not in a sub folder. Then open `BepInEx\LogOutput.log` and look for errors.
- **Windows or your antivirus complains about `winhttp.dll`.** It is part of BepInEx's Doorstop loader and is the same file the original BetterAmongUs release contains. Antivirus programs sometimes flag it as a false alarm.
