using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Dungeonator;

namespace GungeonLegacy {
[BepInPlugin(Id, "Gungeon Legacy", "0.1.0")]
public sealed class Legacy : BaseUnityPlugin {
    public const string Id = "kieran.gungeon.legacy";
    internal static Legacy Instance;
    internal static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    internal sealed class Upgrade {
        public readonly string Id, Name, Group, Desc; public readonly int Cap, Base; public readonly double Growth;
        public Upgrade(string id,string name,string group,int cap,int cost,double growth,string desc) {Id=id;Name=name;Group=group;Cap=cap;Base=cost;Growth=growth;Desc=desc;}
        public long Cost(int level) { return (long)(Math.Ceiling(Base*Math.Pow(Growth,level)/5.0)*5); }
    }
    internal static readonly Upgrade[] Upgrades = {
        new Upgrade("damage","Ballistics","Combat",40,45,1.115,"+5% damage per rank (max +200%)"),
        new Upgrade("fire","Rapid fire","Combat",20,60,1.16,"+5% fire rate per rank (max +100%)"),
        new Upgrade("reload","Quick hands","Combat",20,55,1.15,"Faster reloads, up to 50% shorter reload time"),
        new Upgrade("health","Vitality","Combat",5,250,1.8,"+1 heart per rank; Robot gets +2 starting armor instead"),
        new Upgrade("speed","Footwork","Combat",20,65,1.14,"+3% movement speed per rank (max +60%)"),
        new Upgrade("accuracy","Precision","Combat",10,55,1.25,"Up to 40% less shot spread"),
        new Upgrade("bossdamage","Boss hunter","Combat",10,130,1.25,"+5% boss damage per rank (max +50%)"),
        new Upgrade("projectiles","Echo rounds","Combat",5,500,1.65,"+10 percentage points of native extra-shot chance per rank"),
        new Upgrade("boss","Limit breaker","Combat",1,5000,1,"Player projectiles ignore damage caps (not scripted invulnerability)"),
        new Upgrade("money","Scavenger","Utility",20,55,1.14,"+10% enemy money multiplier per rank (max +200%)"),
        new Upgrade("ammo","Deep pockets","Utility",20,45,1.13,"+10% max ammunition per rank (max +200%)"),
        new Upgrade("infinite","Bottomless reserves","Utility",1,4500,1,"Automatically refill ordinary guns reserve ammo; still reload"),
        new Upgrade("regen","Field medic","Utility",5,350,1.7,"Heal half a heart every 12/10/8/6/4 combat rooms; Robot repairs 1 armor"),
        new Upgrade("keys","Locksmith","Utility",2,650,2.5,"+1 key per floor per rank (max +2)"),
        new Upgrade("discount","Haggler","Utility",10,100,1.28,"-3% ordinary shop prices per rank (max -30%)"),
        new Upgrade("loot","Treasure hunter","Fortune",10,180,1.27,"4% chance per rank to upgrade an ordinary chest by one tier"),
        new Upgrade("rainbow","Prismatic luck","Fortune",5,900,1.7,"+1 percentage point rainbow chance per rank on eligible chest generation"),
        new Upgrade("starting","Prepared for war","Fortune",3,900,2.1,"Start with AK-47, then Ammo Belt, then Utility Belt (cumulative)")
    };
    private readonly Dictionary<string,int> ranks = new Dictionary<string,int>();
    private readonly Dictionary<PlayerController,List<StatModifier>> players = new Dictionary<PlayerController,List<StatModifier>>();
    private readonly HashSet<HealthHaver> killed = new HashSet<HealthHaver>();
    private readonly HashSet<RoomHandler> cleared = new HashSet<RoomHandler>();
    private readonly HashSet<string> floorGrants = new HashSet<string>();
    private long balance, earned, killCount, roomCount, bossCount;
    private string savePath, runKey = "", starterGrant = "", status = "";
    private int regenRooms; private bool dirty, saveBlocked, wasFoyer, activeFloor, shopOpen, lootPatch, rainbowPatch, newRunPending, resumePending, oldCursor;
    private float nextTick, nextSave, noticeUntil, lastOpen;
    private Dungeon floor; private Vendor vendor; private PlayerController shopper; private Vector2 scroll;
    private int tab; private Harmony harmony; private ConfigEntry<float> rewardScale; private ConfigEntry<bool> hudEnabled;
    private string notice = "";
    internal int Rank(string id) {int n;return ranks.TryGetValue(id,out n)?n:0;}
    private void Awake() {
        Instance=this;
        rewardScale=Config.Bind("Progression","RewardMultiplier",1f,"Scales permanent currency income, 0.1 to 10. Default is long progression.");
        hudEnabled=Config.Bind("Interface","ShowHud",true,"Show permanent currency and recent rewards during a run.");
        savePath=Path.Combine(Paths.ConfigPath,"GungeonLegacy.progress.txt");
        Load();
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
        Logger.LogInfo("Gungeon Legacy loaded. Progress file: "+savePath);
    }
    private bool Playing(GameManager g) {if(g==null||g.IsFoyer||g.IsLoadingLevel||g.Dungeon==null)return false;var state=g.CurrentLevelOverrideState;return state==GameManager.LevelOverrideState.NONE||state==GameManager.LevelOverrideState.RESOURCEFUL_RAT;}
    private void Patch(Type type,string name,string prefix,string postfix) {
        MethodInfo method=type.GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static);
        if(method==null)throw new MissingMethodException(type.Name+"."+name);
        harmony.Patch(method,prefix==null?null:new HarmonyMethod(typeof(Legacy).GetMethod(prefix)),postfix==null?null:new HarmonyMethod(typeof(Legacy).GetMethod(postfix)));
    }
    private bool CanRollLoot() {if(saveBlocked||!GameManager.HasInstance)return false;var g=GameManager.Instance;return (!g.IsFoyer||g.IsLoadingLevel)&&!g.IsSeeded&&g.GeneratingLevelOverrideState==GameManager.LevelOverrideState.NONE&&GameStatsManager.HasInstance&&!GameStatsManager.Instance.IsRainbowRun;}
    public static void QualityPostfix(ref PickupObject.ItemQuality __result) {
        var m=Instance;if(m==null||!m.lootPatch||!m.CanRollLoot())return;
        if(__result>=PickupObject.ItemQuality.D&&__result<PickupObject.ItemQuality.S && m.Rank("loot")>0 && UnityEngine.Random.value<m.Rank("loot")*.04f) __result=(PickupObject.ItemQuality)((int)__result+1);
    }
    public static void RainbowPostfix(RewardManager __instance,Chest __result) {
        var m=Instance;if(m==null||!m.rainbowPatch||!m.CanRollLoot()||m.Rank("rainbow")==0||__result==null)return;
        if(__result.IsRainbowChest||__result.IsMimic||__result.IsGlitched||__result.IsMirrorChest||__result.ChestIdentifier!=Chest.SpecialChestIdentifier.NORMAL||__result.lootTable==null||(__result.forceContentIds!=null&&__result.forceContentIds.Count>0))return;
        var quality=__instance.GetQualityFromChest(__result);
        if(quality<PickupObject.ItemQuality.D||quality>PickupObject.ItemQuality.S)return;
        if(UnityEngine.Random.value<m.Rank("rainbow")*.01f) __result.BecomeRainbowChest();
    }
    public static void RestartPrefix(){if(Instance!=null){Instance.SaveIfDirty();Instance.newRunPending=true;Instance.resumePending=false;}}
    public static void ResumePrefix(){if(Instance!=null){Instance.resumePending=true;Instance.newRunPending=false;}}
    private void Update() {
        if(shopOpen && Input.GetKeyDown(KeyCode.Escape)) CloseShop();
        if(Time.realtimeSinceStartup<nextTick)return;nextTick=Time.realtimeSinceStartup+.2f;
        if(dirty&&Time.realtimeSinceStartup>=nextSave)Save();
        if(!GameManager.HasInstance)return;var g=GameManager.Instance;
        if(g==null||g.IsLoadingLevel){CloseShop();return;}
        var p=g.PrimaryPlayer;
        if(g.IsFoyer) {
            if(!wasFoyer){notice="";noticeUntil=0;ResetFloor();DetachPlayers();wasFoyer=true;activeFloor=false;floor=null;SaveIfDirty();}
            if(p!=null&&p.AcceptingAnyInput&&p.CurrentRoom!=null&&vendor==null)CreateVendor(p,g);
            if(shopOpen&&(shopper==null||vendor==null))CloseShop();
            return;
        }
        CloseShop();if(vendor!=null)Destroy(vendor.gameObject);
        if(!Playing(g)){if(activeFloor){DetachPlayers();ResetFloor();activeFloor=false;}wasFoyer=false;return;}
        if(p==null||p.stats==null||p.inventory==null||p.carriedConsumables==null||p.CurrentRoom==null)return;
        if(p.healthHaver!=null&&p.healthHaver.IsDead){SaveIfDirty();return;}
        if(g.Dungeon!=floor||!activeFloor) {
            bool cameFromFoyer=wasFoyer;wasFoyer=false;floor=g.Dungeon;activeFloor=true;ResetFloor();
            bool resume=resumePending||Dungeon.ShouldAttemptToLoadFromMidgameSave;
            bool fresh=!resume&&(newRunPending||cameFromFoyer||(runKey.Length==0&&g.CurrentFloor==1));
            newRunPending=false;resumePending=false;
            if(fresh||runKey.Length==0){runKey=Guid.NewGuid().ToString("N");floorGrants.Clear();starterGrant="";regenRooms=0;dirty=true;}
            AttachPlayers(g);GrantFloor(g,p,fresh);
        } else AttachPlayers(g);
        if(Rank("infinite")>0)foreach(var player in players.Keys) if(player!=null&&player.inventory!=null)ApplyAmmo(player);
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
                Add(p,mods,"damage",PlayerStats.StatType.Damage,1+Rank("damage")*.05f);
                Add(p,mods,"fire",PlayerStats.StatType.RateOfFire,1+Rank("fire")*.05f);
                Add(p,mods,"reload",PlayerStats.StatType.ReloadSpeed,1f/(1+Rank("reload")*.05f));
                if(p.characterIdentity!=PlayableCharacters.Robot)Add(p,mods,"health",PlayerStats.StatType.Health,Rank("health"),true);
                Add(p,mods,"speed",PlayerStats.StatType.MovementSpeed,1+Rank("speed")*.03f);
                Add(p,mods,"accuracy",PlayerStats.StatType.Accuracy,1-Rank("accuracy")*.04f);
                Add(p,mods,"bossdamage",PlayerStats.StatType.DamageToBosses,1+Rank("bossdamage")*.05f);
                Add(p,mods,"money",PlayerStats.StatType.MoneyMultiplierFromEnemies,1+Rank("money")*.10f);
                Add(p,mods,"ammo",PlayerStats.StatType.AmmoCapacityMultiplier,1+Rank("ammo")*.10f);
                Add(p,mods,"discount",PlayerStats.StatType.GlobalPriceMultiplier,1-Rank("discount")*.03f);
                Add(p,mods,"projectiles",PlayerStats.StatType.ShadowBulletChance,Rank("projectiles")*.10f,true);
                if(mods.Count>0)p.stats.RecalculateStats(p,true,false);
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
    private void ResetFloor(){killed.Clear();cleared.Clear();}
    private void ApplyAmmo(PlayerController p) {
        if(saveBlocked||p.inventory.AllGuns==null)return;
        foreach(var gun in p.inventory.AllGuns)if(gun!=null&&gun.CanGainAmmo&&!gun.InfiniteAmmo&&gun.GetBaseMaxAmmo()>0){
            if(gun.CurrentAmmo<gun.AdjustedMaxAmmo)gun.CurrentAmmo=gun.AdjustedMaxAmmo;
        }
    }
    private void GrantFloor(GameManager g,PlayerController p,bool fromFoyer) {
        if(saveBlocked||g.IsSeeded||p.carriedConsumables==null||g.CurrentLevelOverrideState!=GameManager.LevelOverrideState.NONE)return;
        string fk=runKey+":"+(floor.tileIndices!=null?((int)floor.tileIndices.tilesetId).ToString(Inv):(floor.DungeonFloorName??"unknown").Replace(",","_"))+":"+g.CurrentFloor.ToString(Inv);
        if(!floorGrants.Contains(fk)) {
            floorGrants.Add(fk);dirty=true;
            if(Save()){if(p.carriedConsumables!=null)p.carriedConsumables.KeyBullets+=Rank("keys");}else{floorGrants.Remove(fk);dirty=true;}
        }
        if(starterGrant!=runKey&&fromFoyer) {
            starterGrant=runKey;dirty=true;if(!Save()){starterGrant="";dirty=true;return;}
            if(p.characterIdentity==PlayableCharacters.Robot&&p.healthHaver!=null)p.healthHaver.Armor+=Rank("health")*2;
            int[] ids={15,134,131};for(int i=0;i<Rank("starting");i++){var item=PickupObjectDatabase.GetById(ids[i]);if(item!=null)LootEngine.GivePrefabToPlayer(item.gameObject,p);}
        }
    }
    private bool EarnAllowed(){return !saveBlocked&&GameManager.HasInstance&&Playing(GameManager.Instance)&&!GameManager.Instance.IsSeeded;}
    private void OnKill(PlayerController p,HealthHaver target) {
        if(!EarnAllowed()||target==null||target.aiActor==null)return;var enemy=target.aiActor;
        if(enemy.IsHarmlessEnemy||enemy.CompanionOwner!=null||(!enemy.IsNormalEnemy&&!target.IsBoss&&!target.IsSubboss)||!killed.Add(target))return;
        bool boss=target.IsBoss||target.IsSubboss;killCount++;if(boss)bossCount++;
        Award(boss?35+10*Math.Max(1,GameManager.Instance.CurrentFloor):1,boss?"Boss defeated":"",boss);
    }
    private void OnClear(PlayerController p) {
        if(!EarnAllowed()||p==null||p.CurrentRoom==null||!cleared.Add(p.CurrentRoom))return;
        roomCount++;Award(3,"Room cleared",false);
        int rank=Rank("regen");if(rank<=0){SaveIfDirty();return;}regenRooms++;dirty=true;
        if(regenRooms<14-2*rank){SaveIfDirty();return;}regenRooms=0;
        foreach(var player in players.Keys)if(player!=null&&player.healthHaver!=null&&!player.healthHaver.IsDead&&!player.IsGhost){
            if(player.characterIdentity==PlayableCharacters.Robot){float cap=6+2*Rank("health");if(player.healthHaver.Armor<cap)player.healthHaver.Armor=Math.Min(cap,player.healthHaver.Armor+1);}
            else if(player.healthHaver.GetCurrentHealth()<player.healthHaver.GetMaxHealth())player.healthHaver.ApplyHealing(.5f);
        }
        SaveIfDirty();
    }
    private void OnProjectile(Projectile p,float scale){if(!saveBlocked&&Rank("boss")>0&&p!=null)p.ignoreDamageCaps=true;}
    private void Award(int amount,string text,bool immediately) {
        float scale=rewardScale.Value;if(float.IsNaN(scale)||float.IsInfinity(scale))scale=1f;int n=Math.Max(1,(int)Math.Round(amount*Mathf.Clamp(scale,.1f,10f)));balance+=n;earned+=n;dirty=true;
        if(text.Length>0){notice=text+"  +"+n+" shards";noticeUntil=Time.realtimeSinceStartup+3;}
        if(immediately)Save();
    }
    private void Load() {
        if(!File.Exists(savePath)&&!File.Exists(savePath+".bak"))return;
        try{ReadSave(File.Exists(savePath)?savePath:savePath+".bak");}
        catch(Exception e){saveBlocked=true;status="Save unreadable. Restore a valid backup; progress is locked.";Logger.LogError(status+" "+e);}
    }
    private void ReadSave(string path) {
        var data=new Dictionary<string,string>();foreach(string line in File.ReadAllLines(path)){int i=line.IndexOf('=');if(i<=0)throw new InvalidDataException("Malformed line");data.Add(line.Substring(0,i),line.Substring(i+1));}
        if(data["version"]!="1")throw new InvalidDataException("Unknown version");
        balance=ReadLong(data,"balance");earned=ReadLong(data,"earned");killCount=ReadLong(data,"kills");roomCount=ReadLong(data,"rooms");bossCount=ReadLong(data,"bosses");
        if(balance>earned)throw new InvalidDataException("Balance exceeds earned");runKey=data["run"];starterGrant=data["starter"];regenRooms=(int)Math.Min(12,ReadLong(data,"regenRooms"));
        foreach(string k in data["floors"].Split(new[]{','},StringSplitOptions.RemoveEmptyEntries))floorGrants.Add(k);
        foreach(var u in Upgrades){long n=ReadLong(data,"rank."+u.Id);if(n>u.Cap)throw new InvalidDataException("Rank exceeds cap: "+u.Id);ranks[u.Id]=(int)n;}
    }
    private static long ReadLong(Dictionary<string,string> d,string key){long n;if(!long.TryParse(d[key],NumberStyles.None,Inv,out n)||n<0)throw new InvalidDataException(key);return n;}
    private bool Save() {
        if(saveBlocked)return false;
        try {
            var lines=new List<string>{"version=1","balance="+balance,"earned="+earned,"kills="+killCount,"rooms="+roomCount,"bosses="+bossCount,"run="+runKey,"starter="+starterGrant,"regenRooms="+regenRooms,"floors="+string.Join(",",new List<string>(floorGrants).ToArray())};
            foreach(var u in Upgrades)lines.Add("rank."+u.Id+"="+Rank(u.Id));
            string tmp=savePath+".tmp";Directory.CreateDirectory(Path.GetDirectoryName(savePath));File.WriteAllLines(tmp,lines.ToArray());
            if(File.Exists(savePath))File.Replace(tmp,savePath,savePath+".bak");else File.Move(tmp,savePath);
            dirty=false;nextSave=Time.realtimeSinceStartup+2;return true;
        }catch(Exception e){status="Could not save. Purchase cancelled or rewards pending; check log.";Logger.LogError(e);nextSave=Time.realtimeSinceStartup+5;return false;}
    }
    private void SaveIfDirty(){if(dirty)Save();}
    private void OnApplicationQuit(){SaveIfDirty();}
    private void OnDestroy(){CloseShop();SaveIfDirty();DetachPlayers();if(vendor!=null)Destroy(vendor.gameObject);if(harmony!=null)harmony.UnpatchSelf();if(Instance==this)Instance=null;}
    private bool Available(Upgrade u){return (u.Id!="loot"||lootPatch)&&(u.Id!="rainbow"||rainbowPatch);}
    private void Buy(Upgrade u) {
        int n=Rank(u.Id);if(saveBlocked||n>=u.Cap||balance<u.Cost(n)||!shopOpen||!GameManager.HasInstance||!GameManager.Instance.IsFoyer)return;
        if(!Available(u))return;
        long cost=u.Cost(n);balance-=cost;ranks[u.Id]=n+1;dirty=true;
        if(!Save()){balance+=cost;ranks[u.Id]=n;dirty=true;return;}status=u.Name+" upgraded to rank "+(n+1)+". Applies on next run.";
    }
    private void CreateVendor(PlayerController p,GameManager g) {
        if(g.Dungeon==null||g.Dungeon.data==null)return;
        Vector2 center=p.CenterPosition;Vector2 place=center;bool found=false;
        Vector2[] offsets={new Vector2(3,0),new Vector2(-3,0),new Vector2(0,3),new Vector2(0,-3),new Vector2(2,2),new Vector2(-2,2),new Vector2(2,-2),new Vector2(-2,-2)};
        foreach(var offset in offsets){var pt=center+offset;int x=Mathf.FloorToInt(pt.x),y=Mathf.FloorToInt(pt.y);var d=g.Dungeon.data;var cell=d.GetCellSafe(x,y);if(cell==null||cell.type!=CellType.FLOOR||cell.isOccupied||d.GetAbsoluteRoomFromPosition(new IntVector2(x,y))!=p.CurrentRoom)continue;
            if(p.CurrentRoom.GetNearestInteractable(pt,1.5f,p)!=null)continue;place=new Vector2(x+.5f,y+.5f);found=true;break;}
        if(!found)return;
        var obj=new GameObject("Legacy Archivist");obj.transform.position=new Vector3(place.x,place.y,p.transform.position.z);obj.layer=p.sprite!=null?p.sprite.gameObject.layer:p.gameObject.layer;
        vendor=obj.AddComponent<Vendor>();vendor.Setup(this,p.CurrentRoom);
    }
    internal void OpenShop(PlayerController p) {
        if(p==null||!GameManager.HasInstance||!GameManager.Instance.IsFoyer||vendor==null||vendor.GetDistanceToPoint(p.CenterPosition)>2.1f||shopOpen||Time.realtimeSinceStartup-lastOpen<.3f)return;
        shopper=p;shopOpen=true;lastOpen=Time.realtimeSinceStartup;scroll=Vector2.zero;p.SetInputOverride(Id);oldCursor=Cursor.visible;Cursor.visible=true;
    }
    private void CloseShop(){if(!shopOpen)return;shopOpen=false;Cursor.visible=oldCursor;if(shopper!=null)shopper.ClearInputOverride(Id);shopper=null;}
    private string CurrentBonus(Upgrade u,int n) {
        switch(u.Id){case "damage":return "+"+(n*5)+"%";case "fire":return "+"+(n*5)+"%";case "reload":return "-"+Math.Round(100-100/(1+n*.05))+"% reload time";case "health":return "+"+n+" hearts / "+(n*2)+" Robot armor";case "speed":return "+"+(n*3)+"%";case "accuracy":return "-"+(n*4)+"% spread";case "bossdamage":return "+"+(n*5)+"%";case "projectiles":return "+"+(n*10)+"% chance";case "money":case "ammo":return "+"+(n*10)+"%";case "regen":return n==0?"Locked":"Every "+(14-2*n)+" rooms";case "keys":return "+"+n+" keys";case "discount":return "-"+(n*3)+"%";case "loot":return (n*4)+"% chance";case "rainbow":return "+"+n+"% chance";case "starting":return new[]{"None","AK-47","AK-47 + Ammo Belt","AK-47 + Ammo Belt + Utility Belt"}[n];default:return n==0?"Locked":"Unlocked";}
    }
    private void OnGUI() {
        if(!GameManager.HasInstance)return;var g=GameManager.Instance;if(g==null||g.IsLoadingLevel||g.PrimaryPlayer==null)return;
        float scale=Mathf.Max(.6f,Mathf.Min(Screen.width/1100f,Screen.height/720f));Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));float w=Screen.width/scale,h=Screen.height/scale;
        try {
            if(shopOpen){Cursor.visible=true;DrawShop(w,h);return;}
            if(g.IsFoyer&&vendor!=null&&vendor.GetDistanceToPoint(g.PrimaryPlayer.CenterPosition)<3f){GUI.Box(new Rect(w/2-220,h-105,440,62),"THE ARCHIVIST  |  "+balance+" Legacy Shards\nInteract to purchase permanent upgrades");}
            if(hudEnabled.Value&&Playing(g)){GUI.Box(new Rect(12,12,230,58),"LEGACY SHARDS  "+balance+"\n"+(Time.realtimeSinceStartup<noticeUntil?notice:"Lifetime earned: "+earned));}
        } finally {GUI.matrix=old;}
    }
    private void DrawShop(float w,float h) {
        GUI.Box(new Rect(0,0,w,h),"");float ww=Math.Min(880,w-30),hh=Math.Min(650,h-30);GUILayout.BeginArea(new Rect((w-ww)/2,(h-hh)/2,ww,hh),GUI.skin.box);
        GUILayout.BeginHorizontal();GUILayout.Label("THE ARCHIVIST  /  GUNGEON LEGACY");if(GUILayout.Button("Close [Esc]",GUILayout.Width(120)))CloseShop();GUILayout.EndHorizontal();
        GUILayout.Label("Legacy Shards: "+balance+"    Lifetime earned: "+earned+"    Kills: "+killCount+"    Rooms: "+roomCount+"    Bosses: "+bossCount);
        GUILayout.Label("Permanent upgrades apply to your next dungeon run. Earn shards in normal unseeded runs.");
        tab=GUILayout.Toolbar(tab,new[]{"Combat","Utility","Fortune"});string group=new[]{"Combat","Utility","Fortune"}[tab];
        scroll=GUILayout.BeginScrollView(scroll,GUILayout.ExpandHeight(true));
        foreach(var u in Upgrades){if(u.Group!=group)continue;int n=Rank(u.Id);bool available=Available(u);GUILayout.BeginVertical(GUI.skin.box);GUILayout.BeginHorizontal();GUILayout.Label(u.Name+"   "+n+" / "+u.Cap);GUI.enabled=!saveBlocked&&available&&n<u.Cap&&balance>=u.Cost(n);if(GUILayout.Button(!available?"Unavailable":n>=u.Cap?"MAX":u.Cost(n)+" shards",GUILayout.Width(140)))Buy(u);GUI.enabled=true;GUILayout.EndHorizontal();GUILayout.Label(u.Desc);GUILayout.Label("Current: "+CurrentBonus(u,n)+(n<u.Cap?"   |   Next: "+CurrentBonus(u,n+1):""));GUILayout.EndVertical();}
        GUILayout.EndScrollView();GUILayout.Label(status.Length>0?status:"Your progress survives death. Vanilla Hegemony Credits are not used.");GUILayout.EndArea();
    }
}
public sealed class Vendor : MonoBehaviour,IPlayerInteractable {
    private Legacy mod;private RoomHandler room;private Sprite sprite;private Texture2D texture;
    internal void Setup(Legacy owner,RoomHandler r){mod=owner;room=r;room.RegisterInteractable(this);MakeArt();}
    private void MakeArt(){
        string[] art={"................","......GGGG......",".....GHHHHG.....","....GHHHHHHG....","...GHHHHHHHHG...","...GHHHHHHHHG...","..GGGGGGGGGGGG..","....GSSSSG......","....GSWSWG......","....GSSSSG......",".....GSSG.......","....GTTTTG......","...GTTYYTTG.....","..GTTTYYTTTG....","..GTTTTTTTTG....","..GTTTTTTTTG....","..GTTTGGTTTG....","..GTTG..GTTG....","..GGG....GGG....","...GG....GG....."};
        texture=new Texture2D(16,20,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<20;y++)for(int x=0;x<16;x++){char c=art[y][x];Color col=Color.clear;switch(c){case 'G':col=new Color32(30,25,40,255);break;case 'H':col=new Color32(84,62,120,255);break;case 'S':col=new Color32(209,171,130,255);break;case 'W':col=new Color32(250,234,170,255);break;case 'T':col=new Color32(44,104,111,255);break;case 'Y':col=new Color32(239,190,65,255);break;}texture.SetPixel(x,19-y,col);}texture.Apply();
        sprite=Sprite.Create(texture,new Rect(0,0,16,20),new Vector2(.5f,0),16);var render=gameObject.AddComponent<SpriteRenderer>();render.sprite=sprite;render.sortingOrder=20;
    }
    public float GetDistanceToPoint(Vector2 point){return Vector2.Distance(point,new Vector2(transform.position.x,transform.position.y+.35f));}
    public float GetOverrideMaxDistance(){return 1.8f;}
    public void OnEnteredRange(PlayerController p){}
    public void OnExitRange(PlayerController p){}
    public void Interact(PlayerController p){if(mod!=null)mod.OpenShop(p);}
    public string GetAnimationState(PlayerController p,out bool shouldBeFlipped){shouldBeFlipped=false;return string.Empty;}
    private void OnDestroy(){if(room!=null)room.DeregisterInteractable(this);if(sprite!=null)Destroy(sprite);if(texture!=null)Destroy(texture);}
}
}
