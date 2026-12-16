# Gungeon Legacy

Earn **Legacy Shards** in Enter the Gungeon and keep them when a run ends. Back in the Breach, visit the Archivist to spend them on permanent upgrades for your next run.

## Install on Windows

1. Close the game. In r2modman, choose Enter the Gungeon and the profile you want to play. Install [BepInExPack_EtG](https://thunderstore.io/c/enter-the-gungeon/p/BepInEx/BepInExPack_EtG/).
2. If you have the **Gungeon Legacy package ZIP**, open the profile folder from the manager settings. Copy `plugins/GungeonLegacy.dll` from the ZIP into `BepInEx/plugins/GungeonLegacy/`. When updating, replace the existing DLL and keep just one copy.
3. Select **Start modded**. Choose a character and head east in the Breach.

This is a development build. The GitHub source ZIP needs [a local build](docs/BUILD.md). The original v0.1.0 tag contains an earlier prototype.

## Find the Archivist

Look for the hooded reader on the east rug, just left of Frifle and the Grey Mauser. If the rug is occupied, check nearby. Stand beside the books and press **Interact**.

![The Archivist at the book stand on the east rug, left of the two hunters](docs/archivist-breach.png)

## Buy your first upgrade

Start a normal run. At default settings, each eligible enemy earns **1 shard**, each combat room earns **3**, and a first-floor boss earns **45**. Watch below the key counter after a clear. Fractions from custom income settings carry over automatically.

Back in the Breach, **45 shards** buys the first rank of Ballistics for **5% more damage**. The bonus starts on your next fresh run. You can also save up across runs.

| Category | What you can buy |
| --- | --- |
| Combat | Hit harder, reload faster or add hearts. The Robot gets starting armor from Vitality. |
| Utility | Carry larger magazines, recover health between fights or earn extra keys each floor. |
| Fortune | Improve eligible chests or start with an AK-47, then add Crutch and Ballot at higher ranks. |

The Archivist offers 18 upgrades across 207 ranks. Use **W/S** to choose an upgrade, **A/D** to switch categories, **Enter** to buy one rank and **Esc** to leave. Mouse and controller menu actions also work.

## Settings and saves

- **Change the pace.** With Gunfiguration and Mod the Gungeon API installed on a menu-enabled build, open **Options > Mod Config > Gungeon Legacy**. Try 2x income for faster purchases. Effectiveness changes start on the next fresh run. Continue keeps the current run's effectiveness.
- **Use the config file.** With the game closed, edit `BepInEx/config/kieran.gungeon.legacy.cfg`. See the [settings guide](docs/SETTINGS.md) for all 18 effects and HUD options.
- **Keep your progress.** Each profile has its own `BepInEx/config/GungeonLegacy.progress.txt`. Back up the file, its .bak copy and your game saves together before switching profiles or versions.
- **Choose a mode.** Local co-op shares one wallet. Seeded runs and Boss Rush disable Legacy rewards and upgrades. Rainbow Mode keeps progression but skips chest bonuses.

[Build from source](docs/BUILD.md) | [Gameplay details](docs/PHASE2.md) | [Known testing gaps](docs/QA.md) | [Changelog](CHANGELOG.md)
