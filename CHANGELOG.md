# Changelog

All notable changes to **Even BETTER Among Us** are listed here, newest first. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the version numbers follow [Semantic Versioning](https://semver.org/): a new feature raises the middle number, a bug fix raises the last number.

This project is a modified copy of [BetterAmongUs](https://github.com/D1GQ/BetterAmongUs) `v1.3.4` by D1GQ. The version numbers here are this fork's own. The BetterAmongUs plugin inside still reports itself as `1.3.4`.

> **About the early versions.** `1.0.0` to `1.4.0` were private builds that were never published one by one. This history was rebuilt from the build and file timestamps when the repository was created, so the dates are the day each change was made. Only `1.5.0` and later exist as GitHub releases. Every change from now on is added here under a new version, see [`docs/RELEASING.md`](docs/RELEASING.md).

## [Unreleased]

Nothing yet. New changes are listed here first and move under a version number when they are released.

## [1.5.0] - 2026-12-07

First version published on GitHub. Built for Among Us `v19.0.0 / 2026.9.29` and played on `v19.1.0 / 2026.12.1`.

### Added

- **Repository.** Source, README, this changelog, issue templates, `docs/AUGL.md` and `docs/RELEASING.md`.
- **Installer.** `tools/Install-EvenBetter.ps1` backs up your `BetterAmongUs.dll` and installs both plugins.
- **Release zip.** `Even-BETTER-Among-Us-v1.5.0.zip` holds both DLLs, the installer and a short readme.

### Changed

- **Outfit page arrows are always visible.** The previous page and next page arrows now show on every page, whatever the number of pages. The arrow with no page behind it is dimmed and does nothing except play the click sound, and you stay on the same page. Before, the arrows disappeared on page 2.

### Removed

- **Version warning popup.** The "Among Us version is above/below the supported versions" popup on the main menu is gone. The mismatch is written to the log instead. Set `ShowVersionWarning` to `true` in `src/Patches/Client/ClientPatch.cs` to bring the popup back.

## [1.4.0] - 2026-12-07

### Added

- **Glitched lobby check.** A green check or a red X is drawn after the room code in the lobby. It compares the last 4 letters of the code with the 1,897 glitched code endings from the AUGL list (`src/Modules/GlitchedLobbyCodes.cs`). It is hidden in freeplay, for old 4 letter codes and when streamer mode hides the code.

### Fixed

- **Add Outfit button was half shaded.** The button is now a flat rounded button drawn in front of the game's own shading square, so it no longer looks cut in half.

## [1.3.0] - 2026-12-07

### Added

- **CustomRoleTimers 1.1.0**, a separate plugin for the host (`CustomRoleTimers/`):
  - Settings in seconds go from `0s` to `999s`.
  - Crewmate Vision and Crewmate Flashlight Size go from `0x` to `20x`.
  - Click a number box, type an exact value and press Enter. Esc or clicking elsewhere cancels.
  - It skips the disabled number boxes BetterAmongUs uses for its own options.
  - The limits can be changed in `BepInEx/config/com.evenbetteramongus.customroletimers.cfg`.
  - It first shipped as a seconds-only plugin (`1.0.0`) and gained the crew vision settings in `1.1.0`.

## [1.2.0] - 2026-12-07

### Fixed

- **"Better User" label.** A player is now marked as a Better User as soon as their BetterAmongUs handshake packet arrives, instead of only after the secret key exchange succeeds. If the key exchange fails afterwards, a warning is written to the log. This hardens the detection, but the exact cause of the missing label was never proven, so some players may still not show it.

## [1.1.0] - 2026-12-07

### Added

- **Outfit preset pages.** Up to 60 presets instead of 6, shown 6 per page, with previous and next page arrows and a page number.
- **Add Outfit** button that saves the outfit you are wearing as a new preset.
- **Remove preset.** A red circle with a minus appears on a hovered preset and deletes it. The first preset can't be removed, and removing the preset you are wearing switches you back to the first one.

### Changed

- Preset data is stored as a list instead of 6 fixed slots. Existing presets are kept and the list is padded to 6, so older data files still load.

## [1.0.0] - 2026-12-04

The start of Even BETTER Among Us: BetterAmongUs `v1.3.4` with a cleaner, more vanilla look and a Game Summary tab.

### Added

- **Game Summary tab** in the Match Info Guide. It shows the summary of the previous round (who won and every player).
- **Match Info button in the lobby**, so the Game Summary tab can be opened there too.

### Changed

- **Vanilla main menu.** The BetterAmongUs logo, the green UI theme, the custom mod stamp and the version watermark are turned off.
- **Ping display.** The BetterAmongUs ping tracker is turned off and the normal Among Us ping display at the bottom of the screen is used. The lobby layout is unchanged. The code that places the BetterAmongUs ping next to the top-right buttons is still in `src/MonoScripts/BetterPingTracker.cs`, but it is not used.
- **Colorblind text** always stays in its normal spot below the player name, also when Better Colorblind Text is on.

### Notes

- The in-game updater still checks the original BetterAmongUs repository. See the README.
- Only tested on Steam for Windows.

[Unreleased]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/compare/v1.5.0...HEAD
[1.5.0]: https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases/tag/v1.5.0
