# vendor

This folder holds the **original BetterAmongUs release zip** that is bundled into every Even BETTER Among Us release, so players get BepInEx, the .NET runtime and the original files in the same download and do not need a second step.

| File | What it is |
| --- | --- |
| `BAU-Steam-Epic-MsStore-v1.3.4.zip` | Unchanged copy of the [BetterAmongUs v1.3.4 release](https://github.com/D1GQ/BetterAmongUs/releases/tag/v1.3.4) asset for Steam, Epic Games and Microsoft Store (64 bit) |
| `THIRD-PARTY-NOTICES.txt` | What is inside and under which licenses. It is copied into every release zip |

SHA256 of the zip: `BF4E203F8C8F6CC65110BD4B66E38F7871BCDF0D3FF26A17EB8565ED1F0F4770`

BetterAmongUs is licensed under the GNU General Public License v3.0, the same license as this project, and its authors are credited in the [README](../README.md#credits-and-license). The Itch.io build of the original (32 bit) is not bundled.

## How it is used

`tools/Make-Release.ps1` unpacks this zip, replaces `BepInEx/plugins/BetterAmongUs.dll` with our build, adds `CustomRoleTimers.dll`, and writes the finished zip to `_release/`. It checks the SHA256 above first, so a changed or damaged file stops the release.

## When the original updates

1. Download the new `BAU-Steam-Epic-MsStore-vX.Y.Z.zip` from the [original releases](https://github.com/D1GQ/BetterAmongUs/releases) into this folder and delete the old one.
2. In `tools/Make-Release.ps1`, change `$upstreamVersion`, `$upstreamZip` and `$upstreamSha256`. Update the version and hash in this file and in `README.md`.
3. Port the original's changes into `src/`, rebuild, and release a new version of Even BETTER Among Us (see [`docs/RELEASING.md`](../docs/RELEASING.md)).
