# Gungeon Legacy

A permanent-progression overhaul for **Enter the Gungeon**. Earn Legacy Shards during dungeon runs, then spend them at the Archivist in the Breach on capped combat, utility and fortune upgrades.

![Archivist sprite preview](Archivist_preview.png)

*Original sprite preview, not an in-game screenshot.*

## Features

- 18 upgrade paths with 207 total ranks; escalating costs encourage long-term progression.
- Currency rewards for eligible kills, combat-room clears and bosses.
- Persistent, profile-local progression with backups and configurable reward rate.
- Damage, fire rate, health, movement, magazine size, reserve refill, loot and other upgrades.
- Custom vendor with a three-category shop and optional unobtrusive HUD.

## Development status

- `v0.1.0`: original source baseline; the supplied compiled DLL loaded on the developer's machine. Full gameplay verification is incomplete.
- `main`: v0.2.0 source, including the UI refresh, magazine upgrade, shutdown guard and optional diagnostics. Build and playtest locally before release.

## Build / install

Requires Windows, a legitimate local Enter the Gungeon installation, and a mod profile with [BepInExPack_EtG](https://thunderstore.io/c/enter-the-gungeon/p/BepInEx/BepInExPack_EtG/). Close the game before installing.

Run `INSTALL.cmd` and follow the folder prompts, or compile without installing:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1 -GameFolder 'D:\path\Enter the Gungeon' -ProfileFolder 'C:\path\profile' -BuildOnly
```

The resulting `build/GungeonLegacy.dll` is built against the local game and BepInEx assemblies. No proprietary game assemblies are included. Use a separate test profile.

## Development and packaging

- `GungeonLegacy.cs`: plugin implementation and embedded original pixel art.
- `Install.ps1`: local compiler/installer; use `-BuildOnly` for development.
- `tests/test_source.py`: source-level regression checks; run `python -m unittest discover -s tests`.
- `packaging/`: release manifest, icon, player README and package script.
- [Development roadmap](docs/ROADMAP.md) and [manual QA checklist](docs/QA.md).
- [Detailed gameplay/configuration notes](docs/v0.2.0-original-notes.md).

After compiling the version on the current branch, create a manager-importable package:

```powershell
python packaging/package.py --dll build/GungeonLegacy.dll
```

The output in `dist/` is intended for local import and release testing. Do not publish unverified builds. CI only runs source-level tests, not Unity runtime tests or C# compilation.

## Contributing

Make focused branches and pull requests. Preserve upgrade IDs and save compatibility. Record actual build/playtest results and known limitations in PRs. No third-party game binaries, personal save files or game logs should be committed. A distribution license has not yet been selected.
