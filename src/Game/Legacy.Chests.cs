using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Dungeonator;
using HarmonyLib;
using Quality = PickupObject.ItemQuality;
using Tileset = GlobalDungeonData.ValidTilesets;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private delegate FloorRewardData FloorData(RewardManager manager, Tileset tile);
    private static FloorData floorData;
    private readonly OncePerFloor<FloorChestPlacer> placements = new OncePerFloor<FloorChestPlacer>();
    private Dungeon placementDungeon;
    // Bonus checks should not consume the RNG used for native special decisions.
    private readonly Random chestRolls = new Random();

    // Replace only the one ordinary generation call. MirrorController also calls
    // GenerationSpawnRewardChestAt, but sets IsMirrorChest AFTER the call.
    public static IEnumerable<CodeInstruction> ScopePlacement(IEnumerable<CodeInstruction> instructions) {
        var spawn = Native(typeof(RewardManager), "GenerationSpawnRewardChestAt", typeof(Chest),
            typeof(IntVector2), typeof(RoomHandler), typeof(Quality?), typeof(float));
        var code = new List<CodeInstruction>(instructions);
        int index = code.FindIndex(i => i.opcode == OpCodes.Callvirt && spawn.Equals(i.operand));
        if (index < 0 || code.FindAll(i => spawn.Equals(i.operand)).Count != 1)
            throw new InvalidOperationException("Expected exactly one floor reward chest call");
        // Keep branch labels on the first instruction of the replacement.
        code[index].opcode = OpCodes.Ldarg_0;
        code[index].operand = null;
        code.Insert(index + 1, new CodeInstruction(OpCodes.Call, typeof(Legacy).GetMethod("PlaceChest")));
        return code;
    }

    public static Chest PlaceChest(RewardManager manager, IntVector2 cell, RoomHandler room,
                                   Quality? target, float mimic, FloorChestPlacer placer) {
        var mod = Instance;
        bool eligible = false;
        Quality? original = null;
        bool questPossible = true;
        if (mod != null && mod.chestPatch && GameManager.HasInstance) {
            try {
                var g = GameManager.Instance;
                if (mod.Rules(g,true).Chests && placer != null && room != null && room.area != null) {
                    var tile = g.BestGenerationDungeonPrefab.tileIndices.tilesetId;
                    if (mod.placementDungeon != g.Dungeon) {
                        mod.placements.Reset();
                        mod.placementDungeon = g.Dungeon;
                    }
                    eligible = ChestRules.OrdinarySource(room.area.PrototypeRoomCategory == PrototypeDungeonRoom.RoomCategory.REWARD,
                        target.HasValue || mimic >= 0 || placer.UseOverrideChest || placer.OverrideItemQuality,
                        manager.SeededRunManifests.ContainsKey(tile)) && mod.placements.First(placer);
                    if (eligible) {
                        questPossible = tile != Tileset.CASTLEGEON &&
                            !GameStatsManager.Instance.GetFlag(GungeonFlags.RESOURCEFUL_RAT_COMPLETE);
                        int rank = mod.Rank("loot");
                        if (rank > 0 && !PassiveItem.IsFlagSetAtAll(typeof(SevenLeafCloverItem))) {
                            // Match the two vanilla D limits before the one-tier roll.
                            // Supplying target prevents a second native quality draw.
                            original = floorData(manager,tile).GetRandomTargetQuality(true,
                                StaticReferenceManager.DChestsSpawnedInTotal >= 2);
                            if (original == Quality.D && StaticReferenceManager.DChestsSpawnedOnFloor >= 1 &&
                                tile != Tileset.CASTLEGEON) original = Quality.C;
                            target = (Quality)ChestRules.Upgrade((int)original.Value,rank,mod.chestRolls.NextDouble()*100,mod.run.Effects);
                        }
                    }
                }
            } catch (Exception error) {
                eligible = false;
                mod.DisableChests(error);
            }
        }

        // Never retry this call. Native code owns prefab, positioning, loot,
        // magnificence, special rolls and room registration.
        Chest chest = manager.GenerationSpawnRewardChestAt(cell,room,target,mimic);
        if (eligible && chest != null && mod.chestPatch) {
            try {
                mod.FinishChest(manager,chest,original,target,questPossible,placer.OverrideLockChance);
            } catch (Exception error) { mod.DisableChests(error); }
        }
        return chest;
    }

    private void FinishChest(RewardManager manager, Chest chest, Quality? original, Quality? target,
                             bool questPossible, bool lockOverride) {
        bool special = chest.IsOpen || chest.IsBroken || chest.IsRainbowChest || chest.IsMirrorChest || chest.IsTruthChest || chest.IsMimic ||
            chest.IsGlitched || chest.ForceGlitchChest || chest.ChestIdentifier != Chest.SpecialChestIdentifier.NORMAL ||
            chest.lootTable == null || chest.lootTable.CompletesSynergy;
        bool fixedContents = (chest.forceContentIds != null && chest.forceContentIds.Count > 0) ||
            (chest.contents != null && chest.contents.Count > 0);
        Quality actual = chest.lootTable == null ? Quality.EXCLUDED : manager.GetQualityFromChest(chest);
        if (Rank("rainbow") > 0 && ChestRules.CanConvert((int)actual,special || lockOverride,fixedContents,questPossible)
            && ChestRules.Rainbow(Rank("rainbow"),chestRolls.NextDouble()*100,run.Effects))
            chest.BecomeRainbowChest();
        if (!diagnostics.Value) return;
        DebugLog("Floor chest base=" + original + " requested=" + target + " native=" + actual +
            " special=" + special + " forced=" + fixedContents + " questRisk=" + questPossible +
            " lockOverride=" + lockOverride + " final=" + (chest.IsRainbowChest ? "Rainbow" : actual.ToString()));
    }

    private void DisableChests(Exception error) {
        chestPatch = false;
        Logger.LogError("Treasure Hunter and Prismatic Luck disabled after placement failure: " + error);
    }
}
}
