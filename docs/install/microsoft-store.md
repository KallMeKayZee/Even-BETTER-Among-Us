# Install on the Microsoft Store / Xbox app (Windows)

Everything you need is in one zip: the BepInEx mod loader, the original BetterAmongUs `v1.3.4` files, Even BETTER Among Us and CustomRoleTimers. You do not need to download anything else.

> **Tested on the Microsoft Store version** (`v1.19.1`, Among Us `2026.12.1`): the mod works the same as on Steam, **except the Auto Farm, which is off on this version** (farming here can leave your account stuck at level 100 in glitch lobbies; farm on the Steam, Epic Games or itch.io version). Start the game from the Xbox app or the Start menu, not from `Among Us.exe`: only then does it sign in to Xbox and load your save. Coming from an older EBAU, the first start asks for your date of birth one more time (older versions never got to save it); after that it is remembered, and so is the news you have read. If something goes wrong, please open an [issue](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/issues) with your `BepInEx\LogOutput.log`.

> Other stores: [Steam](steam.md) · [Epic Games](epic-games.md) · [itch.io](itch-io.md)

## What you need

- Windows and Among Us installed from the Microsoft Store through the **Xbox app** (PC).
- The newest `Even-BETTER-Among-Us-vX.Y.Z.zip` from the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page.
- A game folder you are allowed to change. Games from the Xbox app are normally installed in `C:\XboxGames\Among Us\Content` (or the same path on another drive), and that is fine. A copy that only exists inside `C:\Program Files\WindowsApps` is locked by Windows and cannot be modded. If that is your case, uninstall the game and install it again from the Xbox app, and use the app's settings to choose a normal install location.
- The Store keeps the game up to date and does not let you go back to an older version. The mod was built for Among Us `2026.9.29` and played on `2026.12.1`. If the Store version is newer, the mod can fail to load until a new version of this mod is released, so check the changelog.

## Install

1. **Download and extract.** Extract the zip anywhere, for example your Downloads folder. Do **not** extract it into the game folder.
2. **Close Among Us.**
3. **Run the installer.** Open the extracted folder and double-click `Install EBAU.bat`. If Windows shows "Windows protected your PC", click **More info** and **Run anyway**. The installer asks which version of Among Us you have; pick this store. If it can not find the game, a window opens to pick your Among Us folder (the one with `Among Us.exe`).
   - It looks for the Xbox app copy of Among Us by itself (the `XboxGames\Among Us\Content` folder on each drive). If it finds more than one copy of the game, it asks which one.
   - It saves your current `BetterAmongUs.dll` as `BetterAmongUs.dll.backup` (once), keeps your existing `BepInEx.cfg`, and copies everything from the `game-files` folder into the game folder.
   - If it can not find the game, a window opens to pick the folder. Use the folder from the steps below (the `Content` folder; picking `Among Us` above it also works).
4. **Start the game from the Xbox app** with the normal **Play** button. The first start takes longer while BepInEx prepares itself.

### Doing it by hand instead

1. In the Xbox app, open your **Library**, right-click **Among Us** and choose **Manage**. Open the **Files** tab, click **Browse**, then open the `Among Us` folder and its `Content` folder. That folder has `Among Us.exe` in it.
2. Open the `game-files` folder from the extracted zip, select everything inside it and copy it into that `Content` folder. Choose **Replace the files in the destination** when Windows asks.

## Check that it works

- A console window with **EVEN BETTER AMONG US** opens next to the game.
- The main menu shows **EvenBAU** with the version at the bottom.
- `BepInEx\LogOutput.log` in the game folder lists `EvenBetterAmongUs` and `CustomRoleTimers` as loaded.

## Updating

Download the newest zip and run the installer again. Your BepInEx settings are kept. If you only want the plugins, copy the two loose files from the release page, `BetterAmongUs.dll` and `CustomRoleTimers.dll`, into `BepInEx\plugins`.

If the Xbox app updates or repairs Among Us and the mod disappears or stops loading, run the installer again.

## Turning it off, or going back to the original

- **Turn the mod off for now:** rename `winhttp.dll` in the game folder to `winhttp.dll.off`. Rename it back to turn it on again.
- **Go back to the original BetterAmongUs:** copy `BepInEx\plugins\BetterAmongUs.dll.backup` over `BetterAmongUs.dll` and delete `CustomRoleTimers.dll`.

## Problems

- **"Access is denied" when installing.** Open **Windows PowerShell as administrator** (right-click it in the Start menu, **Run as administrator**) and run:

  ```powershell
  powershell -ExecutionPolicy Bypass -File "C:\path\to\Install-EvenBetter.ps1"
  ```

  Use the real path to the extracted `Install-EvenBetter.ps1`. If it still says access is denied, the game is in the locked `WindowsApps` folder, see "What you need" above.
- **No console window and no EvenBAU in the menu.** Check that `winhttp.dll`, `doorstop_config.ini`, and the `BepInEx` and `dotnet` folders sit right next to `Among Us.exe`, not in a sub folder. Then open `BepInEx\LogOutput.log` and look for errors.
- **Windows or your antivirus complains about `winhttp.dll`.** It is part of BepInEx's Doorstop loader and is the same file the original BetterAmongUs release contains. Antivirus programs sometimes flag it as a false alarm.
