# Building Gungeon Legacy

## Build / install

Requires Windows, a legitimate local Enter the Gungeon installation, and a mod profile with [BepInExPack_EtG](https://thunderstore.io/c/enter-the-gungeon/p/BepInEx/BepInExPack_EtG/). Close the game before installing.

For menu support, install CaptainPretzel-Gunfig 1.2.0 and its dependencies in the reference profile before building. Check `gunfiguration_menu` in the packaged BUILDINFO.json.

From the repository root, run `INSTALL.cmd` and follow the folder prompts, or compile without installing:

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

The script builds `HEAD` in an isolated directory using `Install.ps1 -BuildOnly`. The ZIP at `dist/GungeonLegacy-v1.0.0.zip` includes `BUILDINFO.json` with the source commit and DLL SHA-256. To run the real prototype-DLL packaging regression, set `GUNGEON_LEGACY_GAME_FOLDER` and `GUNGEON_LEGACY_PROFILE_FOLDER` to the same reference paths before running the Python suite. The local integration test requires the `v0.1.0` tag and its history. Use a separate profile for manager import and gameplay QA.

## Release checklist

1. Extract the package into a temporary directory. Compare `source_commit` in `BUILDINFO.json` with `git rev-parse HEAD` and `dll_sha256` with `Get-FileHash` on the extracted DLL. Confirm `gunfiguration_menu` is true for a menu-enabled release.
2. Complete the [in-game checklist](QA.md) with that package. Review the [manifest](../packaging/manifest.json), [package description](../packaging/README.md), [changelog](../CHANGELOG.md) and distribution rights.
3. The existing tag `v0.1.0` identifies the original prototype. Leave it intact and obtain owner approval before creating `v1.0.0`. Attach the verified package to the GitHub release and use the same ZIP for manual Thunderstore submission after approval.

## Contributing

Make focused branches and pull requests. Preserve upgrade IDs and save compatibility. Record actual build/playtest results and known limitations in PRs. No third-party game binaries, personal save files or game logs should be committed. Original code is available under the [MIT license](../LICENSE).
