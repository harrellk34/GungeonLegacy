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
            runHooks.Patch(Native(typeof(GameManager),"QuickRestart",typeof(void),typeof(QuickRestartOptions)),
                prefix:Hook("RestartPrefix"));
            runHooks.Patch(Native(typeof(GameManager),"DelayedLoadMidgameSave",typeof(void),typeof(float),
                typeof(MidGameSaveData)),prefix:Hook("ResumePrefix"));
            runHooks.Patch(Native(typeof(GameManager),"GeneratePlayersFromMidGameSave",typeof(void),
                typeof(MidGameSaveData)),prefix:Hook("ResumePrefix"));
        });
    }

    public static void RestartPrefix() {
        var mod = Instance;
        if (mod == null || !mod.runPatch) return;
        mod.SaveIfDirty();
        mod.newRunPending = true;
        mod.resumePending = false;
    }

    public static void ResumePrefix() {
        var mod = Instance;
        if (mod == null || !mod.runPatch) return;
        mod.resumePending = true;
        mod.newRunPending = false;
    }

    private bool Available(Upgrade u) {
        if (u.Id == "loot" || u.Id == "rainbow") return chestPatch;
        return runPatch || (u.Id != "starting" && u.Id != "keys" && u.Id != "health");
    }
}
}
