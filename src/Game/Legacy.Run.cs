using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Dungeonator;
using UnityEngine;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private readonly Dictionary<PlayerController,List<StatModifier>> players = new Dictionary<PlayerController,List<StatModifier>>();
    private readonly HashSet<HealthHaver> killed = new HashSet<HealthHaver>();
    private readonly HashSet<RoomHandler> cleared = new HashSet<RoomHandler>();
    private bool wasFoyer, activeFloor, newRunPending, resumePending;
    private float nextTick;
    private Dungeon floor;
    private ConfigEntry<float> rewardScale;
    private Gun diagnosticGun;
    private int diagnosticClip = -1;
    private bool diagnosticCapBypass;
    private readonly HashSet<Gun> diagnosticRefills=new HashSet<Gun>();

    private bool Playing(GameManager g) {if(g==null||g.IsFoyer||g.IsLoadingLevel||g.Dungeon==null)return false;var state=g.CurrentLevelOverrideState;return state==GameManager.LevelOverrideState.NONE||state==GameManager.LevelOverrideState.RESOURCEFUL_RAT;}
    private void Update() {
        if(shopOpen && Input.GetKeyDown(KeyCode.Escape)) CloseShop();
        if(Time.realtimeSinceStartup<nextTick)return;nextTick=Time.realtimeSinceStartup+.2f;
        if(dirty&&Time.realtimeSinceStartup>=nextSave)Save();
        if(!GameManager.HasInstance)return;var g=GameManager.Instance;
        if(g==null||g.IsLoadingLevel){CloseShop();return;}
        var p=g.PrimaryPlayer;
        if(g.IsFoyer) {
            if(!wasFoyer){notice="";noticeUntil=0;lastNoticeBalance=progress.Balance;ResetFloor();DetachPlayers();wasFoyer=true;activeFloor=false;floor=null;SaveIfDirty();}
            if(p!=null&&p.AcceptingAnyInput&&p.CurrentRoom!=null&&vendor==null)CreateVendor(p,g);
            if(shopOpen&&(shopper==null||vendor==null))CloseShop();
            return;
        }
        CloseShop();if(vendor!=null){vendor.Release();Destroy(vendor.gameObject);vendor=null;}
        if(!Playing(g)){if(activeFloor){DetachPlayers();ResetFloor();activeFloor=false;}wasFoyer=false;return;}
        if(p==null||p.stats==null||p.inventory==null||p.carriedConsumables==null||p.CurrentRoom==null)return;
        if(p.healthHaver!=null&&p.healthHaver.IsDead){SaveIfDirty();return;}
        if(g.Dungeon!=floor||!activeFloor) {
            bool cameFromFoyer=wasFoyer;wasFoyer=false;floor=g.Dungeon;activeFloor=true;ResetFloor();noticeUntil=0;
            bool resume=resumePending||Dungeon.ShouldAttemptToLoadFromMidgameSave;
            bool fresh=!resume&&(newRunPending||cameFromFoyer||(progress.RunKey.Length==0&&g.CurrentFloor==1));
            newRunPending=false;resumePending=false;
            if(fresh||progress.RunKey.Length==0){lastNoticeBalance=progress.Balance;progress.StartRun(Guid.NewGuid().ToString("N"));dirty=true;}
            AttachPlayers(g);GrantFloor(g,p,fresh);
        } else AttachPlayers(g);
        if(Rank("infinite")>0)foreach(var player in players.Keys) if(player!=null&&player.inventory!=null)ApplyAmmo(player);
        if(diagnostics.Value&&p.CurrentGun!=null&&(p.CurrentGun!=diagnosticGun||p.CurrentGun.ClipCapacity!=diagnosticClip)){
            diagnosticGun=p.CurrentGun;diagnosticClip=diagnosticGun.ClipCapacity;
            DebugLog("Gun: "+diagnosticGun.name+" | magazine="+diagnosticClip+" | total ammo="+diagnosticGun.AdjustedMaxAmmo+" | current ammo="+diagnosticGun.CurrentAmmo+" | clip multiplier="+p.stats.GetStatValue(PlayerStats.StatType.AdditionalClipCapacityMultiplier));
        }
    }
    private void AttachPlayers(GameManager g) {
        var current=g.AllPlayers;if(current==null)return;
        var stale=new List<PlayerController>();foreach(var p in players.Keys)if(p==null||Array.IndexOf(current,p)<0)stale.Add(p);
        foreach(var p in stale)Detach(p);
        foreach(var p in current) {
            if(p==null||p.stats==null||p.ownerlessStatModifiers==null)continue;
            if(players.ContainsKey(p)){var old=players[p];bool missing=false;foreach(var mod in old)if(!p.ownerlessStatModifiers.Contains(mod)){p.ownerlessStatModifiers.Add(mod);missing=true;}if(missing)p.stats.RecalculateStats(p,true,false);continue;}
            var mods=new List<StatModifier>();players.Add(p,mods);
            if(!saveBlocked){
                Add(p,mods,"damage",PlayerStats.StatType.Damage,UpgradeEffects.Damage(Rank("damage")));
                Add(p,mods,"fire",PlayerStats.StatType.RateOfFire,UpgradeEffects.FireRate(Rank("fire")));
                Add(p,mods,"reload",PlayerStats.StatType.ReloadSpeed,UpgradeEffects.ReloadTime(Rank("reload")));
                if(p.characterIdentity!=PlayableCharacters.Robot)Add(p,mods,"health",PlayerStats.StatType.Health,Rank("health"),true);
                Add(p,mods,"speed",PlayerStats.StatType.MovementSpeed,UpgradeEffects.MovementSpeed(Rank("speed")));
                Add(p,mods,"accuracy",PlayerStats.StatType.Accuracy,UpgradeEffects.Spread(Rank("accuracy")));
                Add(p,mods,"bossdamage",PlayerStats.StatType.DamageToBosses,UpgradeEffects.BossDamage(Rank("bossdamage")));
                Add(p,mods,"money",PlayerStats.StatType.MoneyMultiplierFromEnemies,UpgradeEffects.EnemyMoney(Rank("money")));
                Add(p,mods,"ammo",PlayerStats.StatType.AdditionalClipCapacityMultiplier,UpgradeEffects.MagazineCapacity(Rank("ammo")));
                Add(p,mods,"discount",PlayerStats.StatType.GlobalPriceMultiplier,UpgradeEffects.ShopPrice(Rank("discount")));
                Add(p,mods,"projectiles",PlayerStats.StatType.ShadowBulletChance,UpgradeEffects.ShadowBulletChance(Rank("projectiles")),true);
                if(mods.Count>0)p.stats.RecalculateStats(p,true,false);
                if(diagnostics.Value){DebugLog("Attached "+mods.Count+" modifiers to "+p.characterIdentity);foreach(var mod in mods)DebugLog("Stat "+mod.statToBoost+" actual="+p.stats.GetStatValue(mod.statToBoost));}
            }
            p.OnKilledEnemyContext+=OnKill;p.OnRoomClearEvent+=OnClear;p.PostProcessProjectile+=OnProjectile;
        }
    }
    private void Add(PlayerController p,List<StatModifier> list,string id,PlayerStats.StatType stat,float amount,bool additive=false) {
        if(Rank(id)==0)return;var mod=StatModifier.Create(stat,additive?StatModifier.ModifyMethod.ADDITIVE:StatModifier.ModifyMethod.MULTIPLICATIVE,amount);
        mod.ignoredForSaveData=true;p.ownerlessStatModifiers.Add(mod);list.Add(mod);
    }
    private void Detach(PlayerController p) {
        List<StatModifier> mods;if(!players.TryGetValue(p,out mods))return;
        if(p!=null){p.OnKilledEnemyContext-=OnKill;p.OnRoomClearEvent-=OnClear;p.PostProcessProjectile-=OnProjectile;
            if(p.ownerlessStatModifiers!=null){foreach(var mod in mods)p.ownerlessStatModifiers.Remove(mod);if(p.stats!=null&&p.healthHaver!=null&&!p.healthHaver.IsDead)p.stats.RecalculateStats(p,true,false);}}
        players.Remove(p);
    }
    private void DetachPlayers(){foreach(var p in new List<PlayerController>(players.Keys))Detach(p);}
    private void ResetFloor(){killed.Clear();cleared.Clear();diagnosticGun=null;diagnosticClip=-1;diagnosticCapBypass=false;diagnosticRefills.Clear();}
    private void ApplyAmmo(PlayerController p) {
        if(saveBlocked||p.inventory.AllGuns==null)return;
        foreach(var gun in p.inventory.AllGuns)if(gun!=null&&gun.CanGainAmmo&&!gun.InfiniteAmmo&&gun.GetBaseMaxAmmo()>0){
            if(gun.CurrentAmmo<gun.AdjustedMaxAmmo){int before=gun.CurrentAmmo;gun.CurrentAmmo=gun.AdjustedMaxAmmo;if(diagnostics.Value&&diagnosticRefills.Add(gun))DebugLog("Reserve refill: "+gun.name+" "+before+" -> "+gun.CurrentAmmo);}
        }
    }
    private void GrantFloor(GameManager g,PlayerController p,bool fromFoyer) {
        if(saveBlocked||g.IsSeeded||p.carriedConsumables==null||g.CurrentLevelOverrideState!=GameManager.LevelOverrideState.NONE)return;
        string fk=progress.RunKey+":"+(floor.tileIndices!=null?((int)floor.tileIndices.tilesetId).ToString(Inv):(floor.DungeonFloorName??"unknown").Replace(",","_"))+":"+g.CurrentFloor.ToString(Inv);
        if(!progress.FloorGrants.Contains(fk)) {
            progress.FloorGrants.Add(fk);dirty=true;
            if(Save()){if(p.carriedConsumables!=null){p.carriedConsumables.KeyBullets+=Rank("keys");DebugLog("Floor keys granted: "+Rank("keys")+" | total="+p.carriedConsumables.KeyBullets);}}else{progress.FloorGrants.Remove(fk);dirty=true;}
        }
        if(progress.StarterGrant!=progress.RunKey&&fromFoyer) {
            progress.StarterGrant=progress.RunKey;dirty=true;if(!Save()){progress.StarterGrant="";dirty=true;return;}
            if(p.characterIdentity==PlayableCharacters.Robot&&p.healthHaver!=null)p.healthHaver.Armor+=Rank("health")*2;
            int[] ids={15,134,131};for(int i=0;i<Rank("starting");i++){var item=PickupObjectDatabase.GetById(ids[i]);if(item!=null){LootEngine.GivePrefabToPlayer(item.gameObject,p);DebugLog("Starting item granted: "+item.name+" ("+ids[i]+")");}}
        }
    }
    private bool EarnAllowed(){return !saveBlocked&&GameManager.HasInstance&&Playing(GameManager.Instance)&&!GameManager.Instance.IsSeeded;}
    private void OnKill(PlayerController p,HealthHaver target) {
        if(!EarnAllowed()||target==null||target.aiActor==null)return;var enemy=target.aiActor;
        if(enemy.IsHarmlessEnemy||enemy.CompanionOwner!=null||(!enemy.IsNormalEnemy&&!target.IsBoss&&!target.IsSubboss)||!killed.Add(target))return;
        bool boss=target.IsBoss||target.IsSubboss;progress.RecordKill(boss);
        Award(boss?35+10*Math.Max(1,GameManager.Instance.CurrentFloor):1,boss?"Boss defeated":"",boss);
    }
    private void OnClear(PlayerController p) {
        if(!EarnAllowed()||p==null||p.CurrentRoom==null||!cleared.Add(p.CurrentRoom))return;
        progress.RecordRoom();Award(3,"Room cleared",false);
        int rank=Rank("regen");if(rank<=0){SaveIfDirty();return;}progress.RegenRooms++;dirty=true;
        if(progress.RegenRooms<14-2*rank){SaveIfDirty();return;}progress.RegenRooms=0;DebugLog("Field medic triggered after "+(14-2*rank)+" cleared rooms");
        foreach(var player in players.Keys)if(player!=null&&player.healthHaver!=null&&!player.healthHaver.IsDead&&!player.IsGhost){
            if(player.characterIdentity==PlayableCharacters.Robot){float cap=6+2*Rank("health");if(player.healthHaver.Armor<cap)player.healthHaver.Armor=Math.Min(cap,player.healthHaver.Armor+1);}
            else if(player.healthHaver.GetCurrentHealth()<player.healthHaver.GetMaxHealth())player.healthHaver.ApplyHealing(.5f);
        }
        SaveIfDirty();
    }
    private void OnProjectile(Projectile p,float scale){if(!saveBlocked&&Rank("boss")>0&&p!=null){p.ignoreDamageCaps=true;if(diagnostics.Value&&!diagnosticCapBypass){diagnosticCapBypass=true;DebugLog("Projectile cap bypass applied: "+p.ignoreDamageCaps);}}}
    private void Award(int amount,string text,bool immediately) {
        int n=ProgressState.ScaleReward(amount,rewardScale.Value);progress.Credit(n);dirty=true;
        if(text.Length>0){long gained=progress.Balance-lastNoticeBalance;notice=text+"  +"+Math.Max(n,gained);lastNoticeBalance=progress.Balance;noticeUntil=Time.realtimeSinceStartup+3;DebugLog(text+" | reward="+n+" | balance="+progress.Balance);}
        if(immediately)Save();
    }
}
}
