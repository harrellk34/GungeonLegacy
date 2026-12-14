using System;
using System.Reflection;
using HarmonyLib;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private Harmony harmony;
    private bool lootPatch, rainbowPatch;

    private void InstallPatches() {
        harmony=new Harmony(Id);
        try {
            Patch(typeof(FloorRewardData),"GetRandomTargetQuality",null,"QualityPostfix");
            Patch(typeof(FloorRewardData),"GetRandomRoomTargetQuality",null,"QualityPostfix");
            lootPatch=true;
        } catch(Exception e) {Logger.LogWarning("Chest quality upgrades unavailable: "+e);}
        try {
            Patch(typeof(RewardManager),"GenerationSpawnRewardChestAt",null,"RainbowPostfix");
            rainbowPatch=true;
        } catch(Exception e) {Logger.LogWarning("Rainbow upgrades unavailable: "+e);}
        try {
            Patch(typeof(GameManager),"QuickRestart","RestartPrefix",null);
            Patch(typeof(GameManager),"DelayedLoadMidgameSave","ResumePrefix",null);
            Patch(typeof(GameManager),"GeneratePlayersFromMidGameSave","ResumePrefix",null);
        } catch(Exception e) {Logger.LogWarning("Run tracking patch incomplete: "+e);}
    }
    private void Patch(Type type,string name,string prefix,string postfix) {
        MethodInfo method=type.GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static);
        if(method==null)throw new MissingMethodException(type.Name+"."+name);
        harmony.Patch(method,prefix==null?null:new HarmonyMethod(typeof(Legacy).GetMethod(prefix)),postfix==null?null:new HarmonyMethod(typeof(Legacy).GetMethod(postfix)));
    }
    private bool CanRollLoot() {if(saveBlocked||!GameManager.HasInstance)return false;var g=GameManager.Instance;return (!g.IsFoyer||g.IsLoadingLevel)&&!g.IsSeeded&&g.GeneratingLevelOverrideState==GameManager.LevelOverrideState.NONE&&GameStatsManager.HasInstance&&!GameStatsManager.Instance.IsRainbowRun;}
    public static void QualityPostfix(ref PickupObject.ItemQuality __result) {
        var m=Instance;if(m==null||!m.lootPatch||!m.CanRollLoot())return;
        if(__result>=PickupObject.ItemQuality.D&&__result<PickupObject.ItemQuality.S && m.Rank("loot")>0 && UnityEngine.Random.value<m.Rank("loot")*.04f) {var old=__result;__result=(PickupObject.ItemQuality)((int)__result+1);m.DebugLog("Loot quality roll: "+old+" -> "+__result);}
    }
    public static void RainbowPostfix(RewardManager __instance,Chest __result) {
        var m=Instance;if(m==null||!m.rainbowPatch||!m.CanRollLoot()||m.Rank("rainbow")==0||__result==null)return;
        if(__result.IsRainbowChest||__result.IsMimic||__result.IsGlitched||__result.IsMirrorChest||__result.ChestIdentifier!=Chest.SpecialChestIdentifier.NORMAL||__result.lootTable==null||(__result.forceContentIds!=null&&__result.forceContentIds.Count>0))return;
        var quality=__instance.GetQualityFromChest(__result);
        if(quality<PickupObject.ItemQuality.D||quality>PickupObject.ItemQuality.S)return;
        if(UnityEngine.Random.value<m.Rank("rainbow")*.01f) {__result.BecomeRainbowChest();m.DebugLog("Reward chest rainbow conversion; IsRainbowChest="+__result.IsRainbowChest);}
    }
    public static void RestartPrefix(){if(Instance!=null){Instance.SaveIfDirty();Instance.newRunPending=true;Instance.resumePending=false;}}
    public static void ResumePrefix(){if(Instance!=null){Instance.resumePending=true;Instance.newRunPending=false;}}
    private bool Available(Upgrade u){return (u.Id!="loot"||lootPatch)&&(u.Id!="rainbow"||rainbowPatch);}
}
}
