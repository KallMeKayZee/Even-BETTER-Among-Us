# Releasing

Every update, change, bug fix or new feature of Even BETTER Among Us goes into the repository **under a version number**. Nothing is added without a version and a changelog entry.

The current version is in the [`VERSION`](../VERSION) file. The history is in [`CHANGELOG.md`](../CHANGELOG.md).

## Which number to raise

Versions look like `MAJOR.MINOR.PATCH`, for example `1.5.0`.

| Change | Raise | Example |
| --- | --- | --- |
| A bug fix, a small tweak, a rebuild for a new game version | `PATCH` | `1.5.0` to `1.5.1` |
| A new feature or a visible change | `MINOR` | `1.5.1` to `1.6.0` |
| A big rework, or something that breaks old settings or data | `MAJOR` | `1.6.0` to `2.0.0` |

When a raise of the middle number happens, the last number goes back to `0`.

## Steps for every change

1. **Make the change** and test it in the game.
2. **Write the changelog entry** in [`CHANGELOG.md`](../CHANGELOG.md) under `## [Unreleased]`, in the right group: `Added`, `Changed`, `Fixed` or `Removed`. Say what the player sees, not what the code does.
3. **Choose the version** with the table above. Rename `## [Unreleased]` to `## [X.Y.Z] - YYYY-MM-DD`, then add a new empty `## [Unreleased]` above it. Add the link at the bottom of the file for the new version.
4. **Update the numbers**:
   - the [`VERSION`](../VERSION) file
   - `VERSION_NUMBER` in [`src/EvenBetter.cs`](../src/EvenBetter.cs), the version the game shows (`tools/Make-Release.ps1` stops if it does not match `VERSION`)
   - the `Status` line in [`README.md`](../README.md) and the current version in the "Versions and updates" section
   - `Version` in `CustomRoleTimers/CustomRoleTimers.csproj`, only if CustomRoleTimers changed
5. **Build and package** with `tools/Make-Release.ps1`. It builds both plugins, checks that the changelog has the version and that the bundled original release in [`vendor/`](../vendor) is the expected file, and writes the all-in-one `_release/Even-BETTER-Among-Us-vX.Y.Z.zip` (BepInEx, the original BetterAmongUs files, our two plugins, the installer, the license and the notices). It prints the SHA256 hashes. Use `-NoBuild` to package the DLLs that are already built.
6. **Commit, tag and push**:

   ```powershell
   git add -A
   git commit -m "Release vX.Y.Z: short summary"
   git tag vX.Y.Z
   git push origin main --tags
   ```

7. **Publish the release** on GitHub: open the [Releases](https://github.com/KallMeKayZee/Even-BETTER-Among-Us/releases) page, create a release from the tag `vX.Y.Z`, paste that version's changelog section as the notes, and attach the zip and the two DLLs (the DLLs are for players who already have BepInEx).

## Notes

- The game shows the version from `src/EvenBetter.cs` (EvenBAU v1.13.0). The network version that other BetterAmongUs players see stays `1.3.4` on purpose, so everyone can still play together.
- `_release/` and the built DLLs are not committed. The DLLs and the zip live on the Releases page. The original BetterAmongUs zip that goes into every release is committed in [`vendor/`](../vendor), see [`vendor/README.md`](../vendor/README.md) for what to do when the original publishes a new version.
- If the game updates and the mod has to be rebuilt, that is a `PATCH` release even if no feature changed. Say which game version it was built for in the changelog.
