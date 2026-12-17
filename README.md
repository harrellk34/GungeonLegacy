# Gungeon Legacy — A Meta Progression Mod

Gungeon Legacy adds permanent progression to *Enter the Gungeon*. Earn **Legacy Shards** during a run, keep them after death and spend them at the Archivist in the Breach. All characters in your mod profile share the same wallet and **18 upgrades across 207 ranks**.

[Installation](#installation) · [Upgrade reference](#upgrade-reference) · [Settings](#settings-and-saves) · [GitHub Releases](https://github.com/harrellk34/GungeonLegacy/releases)

![The Archivist greeting the Marine beside the books on the east rug in the Breach](docs/images/archivist.png)

## Installation

### Thunderstore or r2modman

1. Choose **Enter the Gungeon** and select a profile in Thunderstore Mod Manager or r2modman.
2. Once the Thunderstore listing is live, search for **GungeonLegacy** and install it with its required dependency, [BepInExPack_EtG](https://thunderstore.io/c/enter-the-gungeon/p/BepInEx/BepInExPack_EtG/).
3. Select **Start modded** and choose a character.

### Manual DLL installation

With the game closed, install BepInExPack_EtG and download [`GungeonLegacy-v1.0.0.zip`](https://github.com/harrellk34/GungeonLegacy/releases/download/v1.0.0/GungeonLegacy-v1.0.0.zip) from [GitHub Releases](https://github.com/harrellk34/GungeonLegacy/releases). The **Source code** archives contain developer files only.

Copy `plugins/GungeonLegacy.dll` from the package into `BepInEx/plugins/GungeonLegacy/` under your active profile or manual game installation. Create that folder if needed. Keep one copy of the DLL and leave your config folder intact when updating.

## Your first run

Start a normal run. At default settings, you earn **1 shard** per eligible enemy and **3 shards** per combat room cleared. Bosses and minibosses pay **35 + 10 per floor**, starting at 45 on floor one. The counter below your keys shows your balance after clears and boss kills. Fractional rewards carry over.

![The in-game shard counter below the keys showing three shards for clearing a room](docs/images/dungeon-hud.png)

Back in the Breach, head east to the rug just left of Frifle and the Grey Mauser. If the rug is occupied, check nearby. Stand by the Archivist's books and press **Interact**. With 45 shards, you can buy Ballistics for 5% more damage on your next fresh run.

![The native Archivist shop showing the Combat tab, Ballistics preview and 45-shard price](docs/images/shop.png)

Use **W/S** to select, **A/D** to switch tabs, **Enter** to buy one rank and **Esc** to leave. The shop also accepts mouse input and controller menu actions.

## Upgrade reference

Prices rise with each rank. Costs below are in shards at default settings. Effects are per rank unless a progression or fixed unlock is shown.

| Combat | First rank | Max rank | Effect |
|---|---:|---:|---|
| Ballistics | 45 | 40 | +5% damage |
| Rapid fire | 60 | 20 | +5% fire rate |
| Quick hands | 55 | 20 | Divide reload time by 1 + 0.05 × rank, down to half at max |
| Vitality | 250 | 5 | +1 maximum heart or +2 starting armor for the Robot |
| Footwork | 65 | 20 | +3% movement speed |
| Precision | 55 | 10 | 4% less spread |
| Boss hunter | 130 | 10 | +5% boss damage, subject to damage caps |
| Echo rounds | 500 | 5 | +10 percentage points to shadow shot chance |
| Limit breaker | 5,000 | 1 | Eligible projectiles bypass damage caps |

| Utility | First rank | Max rank | Effect |
|---|---:|---:|---|
| Scavenger | 55 | 20 | +10% enemy money for the team |
| Deep pockets | 45 | 20 | +10% magazine capacity, subject to game rounding |
| Bottomless reserves | 4,500 | 1 | Refill eligible ammo reserves. Reloads still apply |
| Field medic | 350 | 5 | Heal half a heart or repair one Robot armor every 12, 10, 8, 6 or 4 combat rooms |
| Locksmith | 650 | 2 | +1 shared key per eligible floor |
| Haggler | 100 | 10 | 3% off eligible shop prices |

| Fortune | First rank | Max rank | Effect |
|---|---:|---:|---|
| Treasure hunter | 180 | 10 | +4% chance to raise an eligible D–A reward chest by one tier |
| Prismatic luck | 900 | 5 | +1% chance to turn an eligible chest rainbow in the Keep or after completing the Rat quest |
| Prepared for war | 900 | 3 | Player one starts with an AK-47, then adds Crutch at rank 2 and Ballot at rank 3 |

## Settings and saves

With **Gunfiguration** and **Mod the Gungeon API** installed on a menu-enabled build, open **Options → Mod Config → Gungeon Legacy**. Otherwise, close the game and edit `BepInEx/config/kieran.gungeon.legacy.cfg`.

- **Shard income** and **upgrade cost** default to 1× and affect future earnings and purchases.
- **Upgrade effectiveness** defaults to 1×. Changes take effect on a fresh run or Quick Restart. Continue keeps the original setting.
- **Shard HUD** defaults to Rewards. Choose Always or Hidden, set notices to 1–10 seconds (default 3), or enable diagnostic logging (off by default).

See [all settings and scaling rules](docs/SETTINGS.md). Back up `BepInEx/config/GungeonLegacy.progress.txt`, its `.bak` copy and your game saves together. Legacy tracks one active run per profile. Restoring mismatched saves can repeat or omit rewards.

## Compatibility and limitations

- Developed on Windows with Steam version 2.1.9 and BepInExPack_EtG 5.4.2101. Physical controllers and local co-op still need full playtesting. Co-op shares rewards, discounts and keys.
- Normal runs and shortcuts support progression. Seeded runs, Boss Rush, tutorials and character pasts disable bonuses and earnings.
- Rainbow Mode disables both chest upgrades. Only ordinary reward-room placements qualify. The Rat's lair skips chest bonuses and key grants. Random-gun characters may receive a different starting weapon.

## Development

The [C# progression library](src/Progression/) handles prices, effects and save compatibility independently of Unity. The [game plugin](src/Game/) connects it to the game through BepInEx and Harmony.

[Build and packaging](docs/BUILD.md) · [Gameplay rules](docs/GAMEPLAY.md) · [Testing checklist](docs/QA.md) · [Changelog](CHANGELOG.md)

## License and credits

The [MIT license](LICENSE) covers Gungeon Legacy's original code. *Enter the Gungeon* is a game by Dodge Roll, published by Devolver Digital. Game art and screenshots remain subject to their respective owners' rights.

This independent mod uses BepInEx and HarmonyX. The optional settings menu uses Gunfiguration and Mod the Gungeon API. These dependencies are distributed separately under their own terms.
