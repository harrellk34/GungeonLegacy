# Gameplay rules and save compatibility

## Evidence and scope

The local Assembly-CSharp.dll inspected with Cecil had SHA-256
`c6c0eca9747651bbe3eeaceab5e9f391c89e2a7dfb22a0d20f7034a42a9845c3`.
The findings below describe its managed code. Room assets, other mods and actual Unity timing can change observed behavior.

### Modes

| Native state | Stats, ammo, projectiles, healing and earnings | Keys and starters | Chest bonuses |
|---|---|---|---|
| NORMAL or SHORTCUT, override NONE | Yes | Keys each eligible floor, equipment on fresh start | Eligible placements only |
| Ordinary secret floors with NONE | Yes | Keys, distinct tileset and floor | Same placement rules |
| Rainbow run | Same as underlying mode | Same as underlying mode | Off |
| RESOURCEFUL_RAT or RATGEON in a standard run | Yes | Off | Off |
| Seeded, BOSSRUSH or SUPERBOSSRUSH | Off | Off | Off |
| Foyer, tutorial, character past, end times, debug or unknown overrides | Off | Off | Off |

Seeded exclusion takes precedence. Boss Rush uses a separate game mode and a nonstandard reward schedule. Rat encounters keep combat and earnings but have their own keys and rewards. Challenge and Turbo follow the underlying mode. Loading blocks live callbacks. Generation consults the generating override and target dungeon because the current floor can still be the previous one. Missing game state or a locked progress file disables gameplay effects.

### What counts as a chest

Both bonuses use only the ordinary call in `FloorChestPlacer.ConfigureOnPlacement(RoomHandler)` in a REWARD room. Placer overrides for prefab, quality or mimic chance and floors with a seeded manifest are excluded. A per-dungeon set admits each placer once. Neither direct guns/items, mirror placement, clear rewards, shrine rewards, cached spawns nor arbitrary scripted Chest.Spawn calls are hooked.

The transpiler requires exactly one call to `RewardManager.GenerationSpawnRewardChestAt(IntVector2, RoomHandler, ItemQuality?, float)`. It passes the placer to a wrapper that invokes native generation once. This isolates two verified hazards. GetRewardObjectDaveStyle also calls GetRandomTargetQuality for a direct reward. MirrorController.Start sets IsMirrorChest only after the shared generator returns.

- Treasure Hunter uses the native GetRewardDataForFloor and GetRandomTargetQuality(true, suppressD) draw. It mirrors the two D limits (two total and the non-Keep floor limit), then rolls 4 percentage points per rank up to 40% at default effectiveness. D, C, B and A can rise one step. Seven Leaf Clover keeps its own selection. The nullable target feeds native positioning, GetTargetChestPrefab, magnificence and gun/item table assignment. There is no repaint or second quality draw. Native synergy replacement, rainbow, glitch and mimic decisions still happen afterwards and take precedence. A successful roll can therefore be superseded. An eventual mimic can originate from a higher base tier.
- Prismatic Luck waits for the generator to return. Chest.ConfigureOnPlacement calls Initialize, which resolves special behavior including MaybeBecomeMimic. The generator then assigns loot tables and registers the chest. GetQualityFromChest compares native loot weights. Open, broken, mirror, truth, mimic, glitched, rainbow, synergy, special-identifier, missing-table, forced or populated chests are excluded. A lock override is excluded because the placer can relock the chest after the generator returns.
- HandleQuestContentsModification can substitute a Rat note at opening and skips rainbow chests. Conversion is restricted to the Keep (native note chance zero) or profiles with RESOURCEFUL_RAT_COMPLETE. This deliberately excludes some otherwise ordinary chests. Eligible rolls use 1 percentage point per rank up to 5% at default effectiveness and call BecomeRainbowChest, which sets the native flag, multiple-drop tables, animations, lock and shader. Each bonus uses an independent integer draw outside Unity's random stream.

### Run ownership and continuation

QuickRestart(QuickRestartOptions) and returning to the Breach reset the run tracker. First entry includes direct starts and shortcuts. A new Dungeon object advances a floor. A player change or revival on the same dungeon does not. Dungeon.Regenerate clears ShouldAttemptToLoadFromMidgameSave before the plugin can reliably poll it. GeneratePlayerIfNecessary(MidGameSaveData) receives the verified save, and the tracker waits for the matching LoadDataFromMidGameSave(PlayerController, PlayerController) postfix after native initialization of both players. A failed native restore with no completion withholds gameplay until another load or restart.

MidGamePlayerData omits ignoredForSaveData modifiers. InitializePlayerData restores armor and calls ForceSetCurrentHealth, which clamps to the current maximum. RecalculateStatsInternal normally adds an unprocessed positive Health modifier to the healing amount. On resume the plugin marks Vitality processed before recalculation and repairs downward clamping up to the saved current health and new maximum. It leaves higher native health, ghosts and dead players alone. Robot uses a separate starting armor grant. No new armor is scheduled on continuation.

Shared consumables use the primary player's inventory. New runs grant cumulative starter IDs 15, 240 and 115 by rank. Older pending deliveries retain IDs 15, 134 and 131. GivePrefabToPlayer returns void, so delivery checks HasPickupID. CharacterUsesRandomGuns follows the native ChangeToRandomGun path, using normal return as acknowledgement. Key and armor setters mutate their backing fields before sending notifications. A notification exception after a confirmed change leaves a receipt.

### Save guarantees and limits

- Floor and starter receipts follow delivery. Failures log and retry every five seconds while eligible. Starter parts retry independently across eligible floors. Failed disk writes keep live receipts and dirty state for a later save. A floor key failure still outstanding on departure is not carried into another floor.
- Schema 1 adds optional `pendingStarter` for unfinished deliveries. The optional `starterCatalog` distinguishes new grants from legacy retries. Bits 1, 2, 4 and 8 represent the three ordered items and Robot armor. The loader checks these against ranks and run markers. Old files default to no pending deliveries. Invalid files lock progression. Preserve backups when testing older builds, which do not preserve this optional field.
- DoMidgameSave captures departure inventory including CurrentKeys. Confirmed continuation discards floor receipts from the later timeline and applies destination keys once after restoration. Completed starter grants are never inferred from missing native items. The wallet, purchased ranks, lifetime totals and healing counter follow Legacy's timeline.
- The two saves cannot commit atomically. A crash between native mutation and a durable receipt, a stale pending mask, a different native save slot, or a mod saving after arrival can produce missing or repeated benefits. Legacy has one active run per profile and no native snapshot journal. A pre-owned pickup can make a void native grant ambiguous. Replaying an earlier snapshot can earn shards again. Restore matched backups for recovery.

### Co-op, patches and verification

AIActor.HandleLootPinata multiplies and rounds money per player in both reward paths. ShopItemController.ModifiedPrice multiplies primary and secondary GlobalPriceMultiplier and respects PrecludeAllDiscounts. Only the primary gets Legacy economy modifiers. At cap this supplies one 3x factor and one 0.70 factor in either player count. Native rounding, other modifiers and price exemptions still apply. Individual combat modifiers belong to each controller. Event subscriptions are removed on detach. Kills use HealthHaver identity. NotifyPlayerRoomCleared dispatches to both players, so one postfix uses the actual RoomHandler identity even when players occupy different rooms. Distinct actors of a multi-actor boss remain distinct targets.

The chest and run groups have separate Harmony owners. Installation checks declared signatures and ownership, logs errors, disables dependent purchases and attempts group rollback. Run-group failure disables all non-chest gameplay, including earnings. Chest-group failure leaves other gameplay available. Diagnostics default off.

The local build and automated tests cover compilation and shared logic. An offline Harmony instruction check bound the floor-data delegate and rewrote exactly one native call, rejecting a repeated rewrite. Full detour installation in desktop .NET failed preparing Unity internal calls (ECall). A baseline smoke test subsequently confirmed both patch groups in Unity. Generation coverage, inventory and controller behavior remain pending in [QA](QA.md).
