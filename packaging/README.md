# Gungeon Legacy

Earn Legacy Shards from combat and purchase permanent upgrades at the Archivist in the Breach. Includes 18 upgrade paths, a separate progression save, and configurable reward income.

The intended long-term balance uses 1x income, cost and effectiveness. For the in-game menu, install CaptainPretzel-Gunfig 1.2.0 and its Mod the Gungeon API dependency, then open Options > Mod Config > Gungeon Legacy. Confirm changes or stage Restore defaults. Check gunfiguration_menu in BUILDINFO.json for menu support.

Income and price affect future rewards and purchases. Effectiveness applies next fresh run. Continuing uses the saved run scale. HUD mode defaults to Rewards, notices to three seconds and diagnostics to off. Without Gunfiguration, edit BepInEx/config/kieran.gungeon.legacy.cfg while the game is closed. See docs/SETTINGS.md in the repository for details.

This is an experimental v0.1.0 candidate. Back up your progress and test with other progression mods disabled. Deep Pockets improves magazine capacity; Bottomless Reserves restores reserve ammo while preserving reloads. Existing ranks are retained. See the project repository for details and known limitations.

Normal and shortcut runs share one wallet and one set of economy bonuses in co-op. Seeded runs and Boss Rush disable Legacy gameplay. Rainbow runs retain progression but skip chest bonuses. Only ordinary generated reward-room chests qualify. Prismatic Luck also skips potential Rat-note rewards and lock overrides.

Back up both saves together. Native continuation restores departure inventory and Legacy grants destination keys. A crash or independently restored backup can leave the two saves out of sync. Diagnostics are optional under Testing.
