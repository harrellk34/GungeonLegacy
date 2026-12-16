# Gungeon Legacy

A permanent-progression overhaul for **Enter the Gungeon**. Earn Legacy Shards during dungeon runs, then spend them at the Archivist in the Breach on capped combat, utility and fortune upgrades.

Look for the Archivist on the east rug in the Breach, west of Frifle and the Grey Mauser.
Approach the stacks of books and use Interact to open the shop. Escape closes it.
If another mod occupies the rug, the Archivist checks two nearby sites.

## Features

- 18 upgrade paths with 207 total ranks; escalating costs encourage long-term progression.
- Currency rewards for eligible kills, combat-room clears and bosses.
- Persistent, profile-local progression with backups and configurable reward rate.
- Damage, fire rate, health, movement, magazine size, reserve refill, loot and other upgrades.
- Native three-category Archivist shop. Choose a row with the mouse, wheel, W/S or up/down. Change categories with A/D, left/right or Tab. Enter or Space purchases one rank. Controller input uses the game's directional selection, menu select and cancel actions.
- [Balance and starter compatibility](docs/PHASE6.md) covers all 18 upgrades and fractional income.
- The shard counter follows the key display. Choose Rewards, Always or Hidden under Interface.

## Custom progression

Use **Options > Mod Config > Gungeon Legacy** with Gunfiguration 1.2.0 and Mod the Gungeon API. The [settings guide](docs/SETTINGS.md) covers every upgrade, when changes take effect and the BepInEx fallback. Default multipliers preserve the intended long-term balance.

## Development status

- The original experimental build is retained in Git history (commit `df9b1ec`).
- Development targets `0.1.0`. The existing `v0.1.0` Git tag points to the prototype. See the [roadmap](docs/ROADMAP.md) and [manual QA checklist](docs/QA.md) for pending release work.

See [Phase 2 gameplay rules](docs/PHASE2.md) for supported chests, shared co-op effects, save recovery and mode exclusions. In-game QA remains pending.

## Build / install

Requires Windows, a legitimate local Enter the Gungeon installation, and a mod profile with [BepInExPack_EtG](https://thunderstore.io/c/enter-the-gungeon/p/BepInEx/BepInExPack_EtG/). Close the game before installing.

For menu support, install CaptainPretzel-Gunfig 1.2.0 and its dependencies in the reference profile before building. Check `gunfiguration_menu` in the packaged BUILDINFO.json.

Run `INSTALL.cmd` and follow the folder prompts, or compile without installing:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1 -GameFolder 'D:\path\Enter the Gungeon' -ProfileFolder 'C:\path\profile' -BuildOnly
```

The resulting `build/GungeonLegacy.dll` is built against the local game and BepInEx assemblies. No proprietary game assemblies are included. Use a separate test profile.

## Development and packaging

- `src/Progression/` contains the upgrade catalog, stat calculations, currency transactions, and schema-1 save code.
- `src/Game/` contains the plugin, run and player integration, Harmony patches, shop, HUD, and Archivist art.
- `Install.ps1` compiles both directories into a single C# 5 plugin against local Unity and game references.

Run the automated checks with the .NET 10 SDK and Python:

```text
dotnet run --project tests/Progression/Progression.Tests.csproj --configuration Release
python -m unittest discover -s tests
```

The test runner compiles the same C# 5 progression sources on .NET 10. The plugin still targets Unity 2017 and the game’s CLR 2-era assemblies. CI runs the independent C# and Python checks. Use the manual QA checklist for gameplay verification.

On Windows, build the candidate package from a clean Git commit:

```powershell
python packaging/package.py --game-folder 'D:\path\Enter the Gungeon' --profile-folder 'C:\path\profile'
```

The script builds `HEAD` in an isolated directory using `Install.ps1 -BuildOnly`. The ZIP in `dist/` includes `BUILDINFO.json` with the source commit and DLL SHA-256. To run the real prototype-DLL packaging regression, set `GUNGEON_LEGACY_GAME_FOLDER` and `GUNGEON_LEGACY_PROFILE_FOLDER` to the same reference paths before running the Python suite. The local integration test requires Git history containing `df9b1ec`. Use a separate profile for manager import and gameplay QA.

## Contributing

Make focused branches and pull requests. Preserve upgrade IDs and save compatibility. Record actual build/playtest results and known limitations in PRs. No third-party game binaries, personal save files or game logs should be committed. A distribution license has not yet been selected.
