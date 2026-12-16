# Gungeon Legacy

Turn a short run into a permanent upgrade. Collect **Legacy Shards** from enemies, combat rooms and bosses. Keep your shards after death and spend them in the Breach.

## Getting started

1. Install **Gungeon Legacy** and **BepInExPack_EtG** in the same Enter the Gungeon profile. Choose **Start modded** in your mod manager.
2. Pick a character and start a normal run. Look below the key counter after clearing a room to see your earnings.
3. When you return to the Breach, go east. Find the hooded **Archivist** among the books just left of the two hunters. Stand nearby and press **Interact**.

![The Archivist in a purple hood holding a book](https://raw.githubusercontent.com/harrellk34/GungeonLegacy/89e6e8b25b0c47c112d781e124f5b5ab6884e9b4/Archivist_preview.png)

## What should I buy?

At default prices, **45 shards** gets you **5% more damage** with Ballistics. Purchases apply on your next fresh run. Choose from 18 upgrades across three tabs.

- **Combat** improves damage, fire rate, health and more.
- **Utility** offers larger magazines, extra keys and healing after combat rooms.
- **Fortune** improves eligible reward chests or adds starting gear. Prepared for War grants an AK-47 at rank one, adds Crutch at rank two and adds Ballot at rank three.

Use W/S to move, A/D to change tabs, Enter to buy a rank and Esc to leave. You can also use the mouse or the game's controller menu actions.

## Make it your own

For the in-game menu, install **CaptainPretzel-Gunfig** and **Mod the Gungeon API**. Open **Options > Mod Config > Gungeon Legacy** and confirm your changes. Try 2x shard income for a quicker start, or choose **Always** to keep the counter visible.

Without the menu, close the game and edit `BepInEx/config/kieran.gungeon.legacy.cfg` in your profile. Income and prices affect future rewards and purchases. Effectiveness changes start on a fresh run.

## Before you play

- Normal and shortcut runs share progress. Local co-op uses one wallet. Seeded runs and Boss Rush disable Legacy gameplay. Rainbow Mode skips chest bonuses.
- This is a development build. Back up `BepInEx/config/GungeonLegacy.progress.txt`, its .bak copy and your native game saves together before updating.
- For manual installation, close the game and copy `plugins/GungeonLegacy.dll` from the package into your profile's `BepInEx/plugins/GungeonLegacy/` folder. Keep only one copy and leave your config folder intact.
