using System;
using System.Reflection;
using Dungeonator;
using HarmonyLib;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private Harmony chestHooks, runHooks;
    private bool chestPatch, runPatch;

    private static MethodInfo Native(Type type, string name, Type result, params Type[] args) {
        var method = type.GetMethod(name,BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.DeclaredOnly,null,args,null);
        if (method == null || method.ReturnType != result)
            throw new MissingMethodException(type.FullName,name);
        return method;
    }

    private static HarmonyMethod Hook(string name) {
        var method = typeof(Legacy).GetMethod(name,BindingFlags.Public | BindingFlags.Static);
        if (method == null) throw new MissingMethodException(typeof(Legacy).FullName,name);
        return new HarmonyMethod(method);
    }

    private bool InstallGroup(Harmony group, Action install) {
        try {
            install();
            DebugLog("Installed " + group.Id);
            return true;
        } catch (Exception e) {
            Logger.LogError(group.Id + " disabled; patch installation failed: " + e);
            RemoveGroup(group);
            return false;
        }
    }

    private void RemoveGroup(Harmony group) {
        if (group == null) return;
        try { group.UnpatchSelf(); }
        catch (Exception e) { Logger.LogError("Could not remove " + group.Id + ": " + e); }
    }

    private void InstallPatches() {
        chestHooks = new Harmony(Id + ".chests");
        chestPatch = InstallGroup(chestHooks,delegate {
            var data = Native(typeof(RewardManager),"GetRewardDataForFloor",typeof(FloorRewardData),
                typeof(GlobalDungeonData.ValidTilesets));
            floorData = (FloorData)Delegate.CreateDelegate(typeof(FloorData),data);
            chestHooks.Patch(Native(typeof(FloorChestPlacer),"ConfigureOnPlacement",typeof(void),
                typeof(RoomHandler)),transpiler:Hook("ScopePlacement"));
        });
        runHooks = new Harmony(Id + ".run");
        runPatch = InstallGroup(runHooks,delegate {
            var restart = Native(typeof(GameManager),"QuickRestart",typeof(void),typeof(QuickRestartOptions));
            var generate = Native(typeof(Dungeon),"GeneratePlayerIfNecessary",typeof(void),typeof(MidGameSaveData));
            var restore = Native(typeof(MidGameSaveData),"LoadDataFromMidGameSave",typeof(void),
                typeof(PlayerController),typeof(PlayerController));
            var clear = Native(typeof(RoomHandler),"NotifyPlayerRoomCleared",typeof(void));
            runHooks.Patch(restart,postfix:Hook("Restarted"));
            runHooks.Patch(generate,prefix:Hook("Generating"));
            runHooks.Patch(restore,postfix:Hook("Restored"));
            runHooks.Patch(clear,postfix:Hook("RoomCleared"));
        });
    }

    private static Legacy Running {
        get {
            var mod = Instance;
            return mod != null && !mod.shuttingDown && mod.runPatch ? mod : null;
        }
    }

    public static void Restarted() {
        var mod = Running;
        if (mod == null) return;
        mod.SaveIfDirty();
        mod.run.LeaveRun();
        mod.DebugLog("Quick Restart; waiting for new dungeon");
    }

    public static void Generating(Dungeon __instance, MidGameSaveData __0) {
        var mod = Running;
        if (mod == null) return;
        mod.run.Generating(__instance,__0 != null);
        mod.DebugLog("Generating dungeon; native restore=" + (__0 != null));
    }

    public static void Restored(MidGameSaveData __instance, PlayerController __0, PlayerController __1) {
        var mod = Running;
        if (mod == null || !GameManager.HasInstance) return;
        var g = GameManager.Instance;
        if (!mod.run.Restored(g.Dungeon) || !mod.Rules(g,true).Active) return;
        try {
            mod.AttachPlayers(g,true);
            mod.RestoreVitality(__0,__instance.playerOneData);
            mod.RestoreVitality(__1,__instance.playerTwoData);
        } catch (Exception error) { mod.Logger.LogError("Vitality restore failed: " + error); }
    }

    public static void RoomCleared(RoomHandler __instance) {
        var mod = Running;
        if (mod == null) return;
        try { mod.OnClear(__instance); }
        catch (Exception error) { mod.Logger.LogError("Room reward failed: " + error); }
    }

    private bool Available(Upgrade u) {
        if (u.Id == "loot" || u.Id == "rainbow") return chestPatch;
        return runPatch;
    }
}
}
