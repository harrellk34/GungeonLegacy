# Gungeon Legacy settings

The 1x defaults are the intended long-term progression balance. Change income for a faster or slower wallet, cost for a different purchase curve or effectiveness to change what each purchased rank contributes. No setting resells, refunds or removes ranks.

## In-game menu

Install CaptainPretzel-Gunfig 1.2.0 with its Mod the Gungeon API dependency (requires 1.9.2, tested with 1.9.3). Open **Options > Mod Config > Gungeon Legacy**. Use the arrows to select values. Choose **Confirm** to apply or **Cancel** to discard pending edits. The **Restore defaults (confirm to apply)** button at the bottom of the Legacy page stages just these six defaults. It leaves the wallet and upgrades untouched.

| Control | Default | Values | When it applies |
|---|---|---|---|
| Shard income | 1 | 0.25, 0.5, 0.75, 1, 1.25, 1.5, 2, 3, 5, 10 | New kill, room and boss rewards after confirmation |
| Upgrade cost | 1 | Same choices as income | Future shop quotes and purchases |
| Upgrade effectiveness | 1 | Same choices through 5 | Next fresh run, including Quick Restart. Shop previews show this upcoming value |
| Shard HUD | Rewards | Rewards, Always, Hidden | Immediately after confirmation. Rewards shows the balance and gain below keys after clears and bosses. Always keeps the balance visible during eligible play. Hidden suppresses both |
| Notification seconds | 3 | 1 through 10 | Next notice. Existing notices keep their original expiry |
| Diagnostic logging | Off | On or off | Future log events. Enable before restarting to capture patch registration |

**Income and prices.** Each new award adds its scaled value in ten-millionths of a shard. Whole shards enter the wallet and lifetime total. The saved fraction survives spending, run changes and multiplier edits. At 0.25x, four kills pay one shard in total. Prices still round the base curve up to a multiple of five, then apply the cost multiplier and round to nearest, ties to even, minimum one. A 45-shard price at 0.5x becomes 22.

## Effectiveness

Let r be the purchased rank and s the run's effectiveness. A factor multiplies the existing native stat. For discrete quantities, U(x) rounds x to the nearest integer, halves upward, minimum one for a purchased benefit and zero when unowned. Percentages in the shop are rounded for display to two decimal places.

| Upgrade | Contribution |
|---|---|
| Ballistics | Damage factor 1 + 0.05 r s |
| Rapid fire | Rate factor 1 + 0.05 r s |
| Quick hands | Reload time factor 1 / (1 + 0.05 r s), minimum 1/6 at current caps |
| Vitality | U(r s) extra hearts or U(2 r s) starting Robot armor, up to 25 hearts or 50 armor |
| Footwork | Movement factor 1 + 0.03 r s |
| Precision | Spread factor max(0.10, 1 - 0.04 r s) |
| Boss hunter | Boss damage factor 1 + 0.05 r s |
| Echo rounds | min(100, 10 r s) native percentage points |
| Limit breaker | Fixed projectile cap bypass unlock |
| Scavenger | Enemy money factor 1 + 0.10 r s, once per team |
| Deep pockets | Magazine factor 1 + 0.10 r s, native clip rounding |
| Bottomless reserves | Fixed refill unlock |
| Field medic | Every max(2, 14 - U(2 r s)) combat rooms when owned. Half a heart or one armor each time. Robot repair ceiling is six plus the Vitality armor bonus |
| Locksmith | U(r s) shared keys per eligible floor, up to 10 |
| Haggler | Ordinary shop factor max(0.10, 1 - 0.03 r s), once per team |
| Treasure hunter | min(100, 4 r s)% chance of one tier on eligible placements |
| Prismatic luck | r s% chance on eligible chests, at most 25% |
| Prepared for war | Primary player starts with AK-47 (15), then also Crutch (240), then also Ballot (115). Random-gun characters follow native substitution |

The [gameplay restrictions](GAMEPLAY.md) still apply. Seeded and Boss Rush runs remain excluded. Rainbow runs suppress both chest effects. Neither scaling nor restoring defaults issues a grant or recalculates current health. Native effects and other mods may contribute their own modifiers.

## Storage and fallback

With Gunfiguration present the saved menu values take precedence. The first registration uses the existing BepInEx values. Confirmed changes also update the profile's `BepInEx/config/kieran.gungeon.legacy.cfg`. Gunfig stores its own page under the game save directory. Keys use a hash of the profile's configuration path so different mod profiles have separate entries. Moving a profile changes this prefix. Keep the BepInEx file when moving profiles.

Without the menu, close the game and edit that file. Under **Progression**, use RewardMultiplier (0.1 to 10 for compatibility), CostMultiplier (0.25 to 10) and EffectMultiplier (0.25 to 5). Under **Interface**, use HudMode and NotificationSeconds (1 to 10). The old ShowHud=false hides the fallback HUD and initializes a new menu as Hidden. Under **Testing**, use Diagnostics. Numeric file values can be between presets and use a decimal point. A valid custom value can appear as an extra menu choice. Out-of-range finite inputs clamp. Missing, invalid and nonfinite inputs use defaults. File changes take effect on startup. Use the menu for subsequent changes if it has saved settings.

The optional schema-1 runEffect field records a non-default active multiplier for continuation. Absent or malformed values default to 1. A native Continue uses the last Legacy run snapshot even when the configured value has changed. The independent-save limitations in the gameplay guide still apply.

## Integration notes

The local Gunfig 1.2.0 manifest, README, changelog and assembly were inspected. The plugin declares soft dependencies on pretzel.etg.gunfig and etgmodding.etg.mtgapi. BepInExPack_EtG remains the sole mandatory package. Build with one Gunfig.dll and one ModTheGungeonAPI.dll in the reference profile's plugins tree to include the menu. A build without them supports file configuration only. Check gunfiguration_menu in BUILDINFO.json before distribution.

The adapter schedules registration with ETGModMainBehaviour.WaitForGameManagerStart. Gunfig.Get creates or loads the page. AddLabel groups native AddScrollBox choices with per-value help and an AddToggle. WithDefault sets the initial selection. Value and Enabled read existing values. OnConfirm callbacks receive the key and selected string. AddButton and SetPendingValue stage the reset. Gunfig also supports AddSubMenu, immediate and restart updates, dynamic choices and pending-change events. This page uses ordinary option navigation through BraveOptionsMenuItem and UIKeyControls. Physical controller testing is still pending.
