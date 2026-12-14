using System;
using System.Globalization;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace GungeonLegacy {
[BepInPlugin(Id, "Gungeon Legacy", "0.1.0")]
public sealed partial class Legacy : BaseUnityPlugin {
    public const string Id = "kieran.gungeon.legacy";
    internal static Legacy Instance;
    internal static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private ProgressState progress = new ProgressState();
    private string savePath, status = "";
    private bool dirty, saveBlocked, shuttingDown;
    private float nextSave;
    private ConfigEntry<bool> diagnostics;

    internal bool ShuttingDown {get{return shuttingDown;}}
    internal int Rank(string id) {return progress.Rank(id);}
    private void Awake() {
        Instance=this;
        rewardScale=Config.Bind("Progression","RewardMultiplier",1f,"Scales permanent currency income, 0.1 to 10. Default is long progression.");
        hudEnabled=Config.Bind("Interface","ShowHud",true,"Enable the in-run shard display (see HudMode).");
        hudMode=Config.Bind("Interface","HudMode","Rewards","Rewards = show briefly after room/boss clears; Always = compact counter on right; Hidden = no in-run counter.");
        diagnostics=Config.Bind("Testing","Diagnostics",false,"Log applied stats, gun capacity and special upgrade events to LogOutput.log.");
        savePath=Path.Combine(Paths.ConfigPath,"GungeonLegacy.progress.txt");
        Load();lastNoticeBalance=progress.Balance;
        InstallPatches();
        Logger.LogInfo("Gungeon Legacy loaded. Progress file: "+savePath);
    }
    private void Load() {
        try { progress = ProgressSave.Load(savePath); }
        catch (Exception e) {
            saveBlocked = true;
            status = "Save unreadable. Restore a valid backup; progress is locked.";
            Logger.LogError(status + " " + e);
        }
    }

    private bool Save() {
        if (saveBlocked) return false;
        try {
            ProgressSave.Write(savePath, progress);
            dirty = false;
            nextSave = Time.realtimeSinceStartup + 2;
            return true;
        } catch (Exception e) {
            status = "Could not save. Purchase cancelled or rewards pending; check log.";
            Logger.LogError(e);
            nextSave = Time.realtimeSinceStartup + 5;
            return false;
        }
    }

    private void DebugLog(string text){if(diagnostics!=null&&diagnostics.Value)Logger.LogInfo("[Diagnostics] "+text);}
    private void SaveIfDirty(){if(dirty)Save();}
    private void OnApplicationQuit(){shuttingDown=true;SaveIfDirty();}
    private void OnDestroy() {
        runPatch = chestPatch = false;
        if (Instance == this) Instance = null;
        SaveIfDirty();
        try {
            if (!shuttingDown) {
                CloseShop();
                DetachPlayers();
                if (vendor != null) { vendor.Release(); Destroy(vendor.gameObject); }
            }
        } finally {
            RemoveGroup(chestHooks);
            RemoveGroup(runHooks);
            foreach (var tex in uiTextures) if (tex != null) Destroy(tex);
        }
    }
}
}
