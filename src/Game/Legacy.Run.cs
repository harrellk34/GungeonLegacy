using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Dungeonator;
using UnityEngine;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private readonly Dictionary<PlayerController,List<StatModifier>> players = new Dictionary<PlayerController,List<StatModifier>>();
    private readonly OncePerFloor<HealthHaver> killed = new OncePerFloor<HealthHaver>();
    private readonly OncePerFloor<RoomHandler> cleared = new OncePerFloor<RoomHandler>();
    private readonly RunLifecycle run = new RunLifecycle();
    private PlayerController economyOwner;
    private float nextTick;
    private ConfigEntry<float> rewardScale;
    private Gun diagnosticGun;
    private int diagnosticClip = -1;
    private bool diagnosticCapBypass;
    private readonly HashSet<Gun> diagnosticRefills=new HashSet<Gun>();

    private bool Playing(GameManager g) { return runPatch && Rules(g,false).Active; }
    private static bool Alive(PlayerController p) {
        return p != null && p.healthHaver != null && !p.healthHaver.IsDead && !p.IsGhost;
    }

    private void Update() {
        if (shuttingDown) return;
        if (Time.realtimeSinceStartup < nextTick) return;
        nextTick = Time.realtimeSinceStartup + .2f;
        if (dirty && Time.realtimeSinceStartup >= nextSave) Save();
        if (!GameManager.HasInstance) return;
        var g = GameManager.Instance;
        if (g == null || g.IsLoadingLevel) { CloseShop(); return; }
        var p = g.PrimaryPlayer;
        if (g.IsFoyer) {
            run.LeaveRun();
            if (players.Count > 0) { DetachPlayers(); ResetFloor(); SaveIfDirty(); }
            notice = "";
            noticeUntil = 0;
            lastNoticeBalance = progress.Balance;
            if (vendor != null && !vendor.BelongsTo(g.Dungeon)) { vendor.Release(); Destroy(vendor.gameObject); vendor=null; }
            if (shopOpen && (shopper == null || (shopper != p && shopper != g.SecondaryPlayer) ||
                             vendor == null || !vendor.BelongsTo(g.Dungeon))) CloseShop();
            if (p != null && p.AcceptingAnyInput && p.CurrentRoom != null && vendor == null) CreateVendor(g);
            return;
        }
        CloseShop();
        if (vendor != null) { vendor.Release(); Destroy(vendor.gameObject); vendor = null; }
        var rules = Rules(g,false);
        if (!runPatch || !rules.Active) {
            if (players.Count > 0) { DetachPlayers(); SaveIfDirty(); }
            return;
        }
        if (p == null || p.stats == null || p.healthHaver == null) return;
        if (Alive(p) && (p.CurrentRoom == null || p.inventory == null || p.carriedConsumables == null)) return;
        var arrival = run.Enter(g.Dungeon);
        if (arrival == Arrival.Waiting) return;
        if (arrival != Arrival.SameFloor) {
            ResetFloor();
            noticeUntil = 0;
            lastNoticeBalance = progress.Balance;
            if (progress.Arrive(arrival,rules.Grants,p.characterIdentity == PlayableCharacters.Robot,run.Effects.Scale)) dirty = true;
            DebugLog(arrival + " floor=" + g.CurrentFloor + " tile=" + g.Dungeon.tileIndices.tilesetId +
                " mode=" + g.CurrentGameMode + " effectiveness=" + run.Effects.Scale + " grants=" + rules.Grants + " chests=" + rules.Chests);
            nextGrant = 0;
        }
        AttachPlayers(g,arrival == Arrival.Resume);
        if (rules.Grants && p.carriedConsumables != null && Time.realtimeSinceStartup >= nextGrant)
            GrantFloor(g,p);
        if (Rank("infinite") > 0)
            foreach (var player in players.Keys)
                if (Alive(player) && player.inventory != null) ApplyAmmo(player);
        if(diagnostics.Value&&Alive(p)&&p.inventory!=null&&p.CurrentGun!=null&&(p.CurrentGun!=diagnosticGun||p.CurrentGun.ClipCapacity!=diagnosticClip)){
            diagnosticGun=p.CurrentGun;diagnosticClip=diagnosticGun.ClipCapacity;
            DebugLog("Gun: "+diagnosticGun.name+" | magazine="+diagnosticClip+" | total ammo="+diagnosticGun.AdjustedMaxAmmo+" | current ammo="+diagnosticGun.CurrentAmmo+" | clip multiplier="+p.stats.GetStatValue(PlayerStats.StatType.AdditionalClipCapacityMultiplier));
        }
    }
    private void RestoreVitality(PlayerController p, MidGamePlayerData data) {
        if (Rank("health") == 0 || data == null || data.CurrentHealth <= 0 || !Alive(p) ||
            p.characterIdentity == PlayableCharacters.Robot || !players.ContainsKey(p)) return;
        var hp = p.healthHaver;
        // ForceSetCurrentHealth clamps to the pre-Legacy maximum during native load.
        float restored = Grants.RestoredHealth(data.CurrentHealth,hp.GetMaxHealth());
        if (hp.GetCurrentHealth() < restored) hp.ForceSetCurrentHealth(restored);
        DebugLog("Resume " + p.characterIdentity + " saved=" + data.CurrentHealth +
            " current=" + hp.GetCurrentHealth() + " maximum=" + hp.GetMaxHealth());
    }

    private void AttachPlayers(GameManager g, bool resume) {
        var current = g.AllPlayers;
        if (current == null) return;
        var primary = g.PrimaryPlayer;
        var stale = new List<PlayerController>();
        foreach (var p in players.Keys)
            if (p == null || Array.IndexOf(current,p) < 0 || (p == economyOwner) != (p == primary)) stale.Add(p);
        foreach (var p in stale) Detach(p);
        economyOwner = primary;
        foreach (var p in current) {
            if (p == null || p.stats == null || p.healthHaver == null || p.ownerlessStatModifiers == null) continue;
            List<StatModifier> mods;
            if (players.TryGetValue(p,out mods)) {
                bool missing = false;
                foreach (var mod in mods) if (!p.ownerlessStatModifiers.Contains(mod)) {
                    p.ownerlessStatModifiers.Add(mod);
                    missing = true;
                }
                if (missing) p.stats.RecalculateStats(p,true,false);
                continue;
            }
            mods = new List<StatModifier>();
            players.Add(p,mods);
            try {
                Add(p,mods,"damage",PlayerStats.StatType.Damage,run.Effects.Damage(Rank("damage")));
                Add(p,mods,"fire",PlayerStats.StatType.RateOfFire,run.Effects.FireRate(Rank("fire")));
                Add(p,mods,"reload",PlayerStats.StatType.ReloadSpeed,run.Effects.ReloadTime(Rank("reload")));
                if(p.characterIdentity!=PlayableCharacters.Robot)Add(p,mods,"health",PlayerStats.StatType.Health,run.Effects.Hearts(Rank("health")),true,resume || !Alive(p) || stale.Contains(p));
                Add(p,mods,"speed",PlayerStats.StatType.MovementSpeed,run.Effects.MovementSpeed(Rank("speed")));
                Add(p,mods,"accuracy",PlayerStats.StatType.Accuracy,run.Effects.Spread(Rank("accuracy")));
                Add(p,mods,"bossdamage",PlayerStats.StatType.DamageToBosses,run.Effects.BossDamage(Rank("bossdamage")));
                Add(p,mods,"money",PlayerStats.StatType.MoneyMultiplierFromEnemies,UpgradeEffects.EconomyFactor(p == primary,run.Effects.EnemyMoney(Rank("money"))));
                Add(p,mods,"ammo",PlayerStats.StatType.AdditionalClipCapacityMultiplier,run.Effects.MagazineCapacity(Rank("ammo")));
                Add(p,mods,"discount",PlayerStats.StatType.GlobalPriceMultiplier,UpgradeEffects.EconomyFactor(p == primary,run.Effects.ShopPrice(Rank("discount"))));
                Add(p,mods,"projectiles",PlayerStats.StatType.ShadowBulletChance,run.Effects.ShadowBulletChance(Rank("projectiles")),true);
                if(mods.Count>0)p.stats.RecalculateStats(p,true,false);
                if(diagnostics.Value){DebugLog("Attached "+mods.Count+" modifiers to "+p.characterIdentity);foreach(var mod in mods)DebugLog("Stat "+mod.statToBoost+" actual="+p.stats.GetStatValue(mod.statToBoost));}
                p.OnKilledEnemyContext += OnKill;
                p.PostProcessProjectile += OnProjectile;
            } catch (Exception error) {
                Logger.LogError("Player attachment failed; retrying: " + error);
                Detach(p);
            }
        }
    }
    private void Add(PlayerController p,List<StatModifier> list,string id,PlayerStats.StatType stat,
                     float amount,bool additive=false,bool processed=false) {
        if (Rank(id) == 0 || (!additive && amount == 1f)) return;
        var mod = StatModifier.Create(stat,additive ? StatModifier.ModifyMethod.ADDITIVE :
            StatModifier.ModifyMethod.MULTIPLICATIVE,amount);
        mod.ignoredForSaveData = true;
        mod.hasBeenOwnerlessProcessed = processed;
        p.ownerlessStatModifiers.Add(mod);
        list.Add(mod);
    }
    private void Detach(PlayerController p) {
        List<StatModifier> mods;
        if (!players.TryGetValue(p,out mods)) return;
        players.Remove(p);
        if (p == null) return;
        p.OnKilledEnemyContext -= OnKill;
        p.PostProcessProjectile -= OnProjectile;
        if (p.ownerlessStatModifiers == null) return;
        foreach (var mod in mods) p.ownerlessStatModifiers.Remove(mod);
        if (mods.Count > 0 && p.stats != null && Alive(p)) {
            try { p.stats.RecalculateStats(p,true,false); }
            catch (Exception error) { Logger.LogError("Stat cleanup failed: " + error); }
        }
    }
    private void DetachPlayers() {
        foreach (var p in new List<PlayerController>(players.Keys)) Detach(p);
        economyOwner = null;
    }
    private void ResetFloor(){killed.Reset();cleared.Reset();diagnosticGun=null;diagnosticClip=-1;diagnosticCapBypass=false;diagnosticRefills.Clear();}
    private void ApplyAmmo(PlayerController p) {
        if(saveBlocked||p.inventory.AllGuns==null)return;
        foreach(var gun in p.inventory.AllGuns)if(gun!=null&&gun.CanGainAmmo&&!gun.InfiniteAmmo&&gun.GetBaseMaxAmmo()>0){
            if(gun.CurrentAmmo<gun.AdjustedMaxAmmo){int before=gun.CurrentAmmo;gun.CurrentAmmo=gun.AdjustedMaxAmmo;if(diagnostics.Value&&diagnosticRefills.Add(gun))DebugLog("Reserve refill: "+gun.name+" "+before+" -> "+gun.CurrentAmmo);}
        }
    }
    private bool EarnAllowed() {
        if (!GameManager.HasInstance) return false;
        var g = GameManager.Instance;
        return Playing(g) && run.Owns(g.Dungeon);
    }
    private void OnKill(PlayerController p,HealthHaver target) {
        if(!EarnAllowed()||target==null||target.aiActor==null)return;var enemy=target.aiActor;
        if(enemy.IsHarmlessEnemy||enemy.CompanionOwner!=null||(!enemy.IsNormalEnemy&&!target.IsBoss&&!target.IsSubboss)||!killed.First(target))return;
        bool boss=target.IsBoss||target.IsSubboss;progress.RecordKill(boss);
        Award(boss?35+10*Math.Max(1,GameManager.Instance.CurrentFloor):1,boss?"Boss defeated":"",boss);
    }
    private void OnClear(RoomHandler room) {
        if(!EarnAllowed()||room==null||!cleared.First(room))return;
        progress.RecordRoom();Award(3,"Room cleared",false);
        int rank=Rank("regen");if(rank<=0){SaveIfDirty();return;}progress.RegenRooms++;dirty=true;
        if(progress.RegenRooms<run.Effects.HealingInterval(rank)){SaveIfDirty();return;}progress.RegenRooms=0;DebugLog("Field medic triggered after "+(run.Effects.HealingInterval(rank))+" cleared rooms");
        foreach(var player in players.Keys)if(player!=null&&player.healthHaver!=null&&!player.healthHaver.IsDead&&!player.IsGhost){
            if(player.characterIdentity==PlayableCharacters.Robot){float cap=6+run.Effects.Armor(Rank("health"));if(player.healthHaver.Armor<cap)player.healthHaver.Armor=Math.Min(cap,player.healthHaver.Armor+1);}
            else if(player.healthHaver.GetCurrentHealth()<player.healthHaver.GetMaxHealth())player.healthHaver.ApplyHealing(.5f);
        }
        SaveIfDirty();
    }
    private void OnProjectile(Projectile p,float scale){if(Rank("boss")>0&&p!=null&&EarnAllowed()){p.ignoreDamageCaps=true;if(diagnostics.Value&&!diagnosticCapBypass){diagnosticCapBypass=true;DebugLog("Projectile cap bypass applied: "+p.ignoreDamageCaps);}}}
    private void Award(int amount,string text,bool immediately) {
        int n=progress.Earn(amount,rewardScale.Value);
        dirty=true;
        if (text.Length > 0 && progress.Balance > lastNoticeBalance) {
            notice = text + "  +" + (progress.Balance - lastNoticeBalance);
            lastNoticeBalance = progress.Balance;
            noticeUntil = Time.realtimeSinceStartup + duration.Value;
        }
        if(diagnostics.Value)DebugLog((text.Length==0?"Enemy defeated":text)+" | reward="+n+" | balance="+progress.Balance+" | remainder="+progress.ShardRemainder);
        if(immediately)Save();
    }
}
}
