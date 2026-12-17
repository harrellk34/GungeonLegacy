# Gungeon Legacy — A Meta Progression Mod

Turn a short run into a permanent upgrade. Collect **Legacy Shards** from enemies, combat rooms and bosses. Keep your shards after death and spend them in the Breach.

## Getting started

1. Install **Gungeon Legacy** and **BepInExPack_EtG** in the same Enter the Gungeon profile. Choose **Start modded** in your mod manager.
2. Pick a character and start a normal run. Look below the key counter after clearing a room to see your earnings.
3. When you return to the Breach, go east. Find the hooded **Archivist** among the books just left of the two hunters. Stand nearby and press **Interact**.

## What should I buy?

At default prices, **45 shards** gets you **5% more damage** with Ballistics. Purchases apply on your next fresh run. Choose from 18 upgrades across three tabs.

- **Combat** improves damage, fire rate, health and more.
- **Utility** offers larger magazines, extra keys and healing after combat rooms.
- **Fortune** improves eligible reward chests or adds starting gear. Prepared for War grants an AK-47 at rank one, adds Crutch at rank two and adds Ballot at rank three.

Use W/S to move, A/D to change tabs, Enter to buy a rank and Esc to leave. You can also use the mouse or the game's controller menu actions.

## Make it your own

For the optional in-game menu on supported builds, install **CaptainPretzel-Gunfig** and **Mod the Gungeon API**. Open **Options > Mod Config > Gungeon Legacy** and confirm your changes. Try 2x shard income for a quicker start, or choose **Always** to keep the counter visible.

Without the menu, close the game and edit `BepInEx/config/kieran.gungeon.legacy.cfg` in your profile. Income and prices affect future rewards and purchases. Effectiveness changes start on a fresh run.

## Before you play

- Normal and shortcut runs share progress. Local co-op uses one wallet. Seeded runs and Boss Rush disable Legacy gameplay. Rainbow Mode skips chest bonuses.
- Back up `BepInEx/config/GungeonLegacy.progress.txt`, its .bak copy and your native game saves together before updating.
- For manual installation, close the game and copy `plugins/GungeonLegacy.dll` from the package into your profile's `BepInEx/plugins/GungeonLegacy/` folder. Keep only one copy and leave your config folder intact.

[Upgrade reference and screenshots](https://github.com/harrellk34/GungeonLegacy#upgrade-reference) · [Settings](https://github.com/harrellk34/GungeonLegacy/blob/main/docs/SETTINGS.md)

## License and credits

The MIT license covers Gungeon Legacy's original code. *Enter the Gungeon* is a game by Dodge Roll, published by Devolver Digital. Game art and screenshots remain subject to their respective owners' rights.

This independent mod uses BepInEx and HarmonyX. The optional settings menu uses Gunfiguration and Mod the Gungeon API. These dependencies are distributed separately under their own terms.
