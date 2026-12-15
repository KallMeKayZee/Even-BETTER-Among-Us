# Install on Steam (Windows)

This is the version the mod is made and tested on. Everything you need is in one zip: the BepInEx mod loader, the original BetterAmongUs `v1.3.4` files, Even BETTER Among Us and CustomRoleTimers. You do not need to download anything else.

> Other stores: [Epic Games](epic-games.md) · [Microsoft Store / Xbox app](microsoft-store.md) · [itch.io](itch-io.md)

## What you need

- Windows and Among Us bought on Steam.
- The newest `Even-BETTER-Among-Us-vX.Y.Z.zip` from the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page.

## Install

1. **Download and extract.** Extract the zip anywhere, for example your Downloads folder. Do **not** extract it into the game folder.
2. **Close Among Us.** Also close it in Steam if it shows as running.
3. **Run the installer.** Open the extracted folder and double-click `Install EBAU.bat`. If Windows shows "Windows protected your PC", click **More info** and **Run anyway**. The installer asks which version of Among Us you have; pick this store. If it can not find the game, a window opens to pick your Among Us folder (the one with `Among Us.exe`).
   - It finds your Steam copy of Among Us by itself, including a copy on another drive or in another Steam library. If it finds more than one copy, it asks which one. The window stays open until you press Enter, so you can read what it did.
   - It saves your current `BetterAmongUs.dll` as `BetterAmongUs.dll.backup` (once), keeps your existing `BepInEx.cfg`, and copies everything from the `game-files` folder into the game folder.
4. **Start the game from Steam** as usual. The first start takes longer while BepInEx prepares itself.

### Doing it by hand instead

1. In Steam, right-click **Among Us** in your Library, choose **Manage**, then **Browse local files**. The usual folder is `C:\Program Files (x86)\Steam\steamapps\common\Among Us`. It is the one that has `Among Us.exe` in it.
2. Open the `game-files` folder from the extracted zip, select everything inside it and copy it into that game folder. Choose **Replace the files in the destination** when Windows asks.

## Check that it works

- A console window with **EVEN BETTER AMONG US** opens next to the game.
- The main menu shows **EvenBAU** with the version at the bottom.
- `BepInEx\LogOutput.log` in the game folder lists `EvenBetterAmongUs` and `CustomRoleTimers` as loaded.

## Updating

Download the newest zip and run the installer again. Your BepInEx settings are kept. If you only want the plugins, copy the two loose files from the release page, `BetterAmongUs.dll` and `CustomRoleTimers.dll`, into `BepInEx\plugins`.

When Among Us itself updates, the mod can stop working until a new version of this mod is released.

## Turning it off, or going back to the original

- **Turn the mod off for now:** rename `winhttp.dll` in the game folder to `winhttp.dll.off`. Rename it back to turn it on again.
- **Go back to the original BetterAmongUs:** copy `BepInEx\plugins\BetterAmongUs.dll.backup` over `BetterAmongUs.dll` and delete `CustomRoleTimers.dll`.

## Problems

- **No console window and no EvenBAU in the menu.** Check that `winhttp.dll`, `doorstop_config.ini`, and the `BepInEx` and `dotnet` folders sit right next to `Among Us.exe`, not in a sub folder. Then open `BepInEx\LogOutput.log` and look for errors.
- **Windows or your antivirus complains about `winhttp.dll`.** It is part of BepInEx's Doorstop loader and is the same file the original BetterAmongUs release contains. Antivirus programs sometimes flag it as a false alarm.
- **Linux or Steam Deck.** Not covered here. The original BetterAmongUs documents the Proton steps.

Bug reports: [Issues](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/issues). Include your Among Us version and the relevant part of `BepInEx\LogOutput.log`.
