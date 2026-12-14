using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Dungeonator;
using UnityEngine;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private bool shopOpen, oldCursor;
    private float noticeUntil, lastOpen;
    private Vendor vendor;
    private PlayerController shopper;
    private Vector2 scroll;
    private int tab;
    private ConfigEntry<bool> hudEnabled;
    private string notice = "";
    private ConfigEntry<string> hudMode;
    private long lastNoticeBalance;
    private GUIStyle titleStyle, labelStyle, smallStyle, goldStyle, buttonStyle, tabStyle, panelStyle, cardStyle;
    private readonly List<Texture2D> uiTextures=new List<Texture2D>();
    private Texture2D shardIcon;
    private static readonly Color Gold=new Color32(239,193,105,255), Cream=new Color32(237,222,191,255), Muted=new Color32(182,166,177,255);

    private void Buy(Upgrade u) {
        if (saveBlocked || !shopOpen || !GameManager.HasInstance || !GameManager.Instance.IsFoyer || !Available(u)) return;
        if (!progress.TryPurchase(u, delegate { dirty = true; return Save(); })) return;
        lastNoticeBalance = progress.Balance;
        status = u.Name + " upgraded to rank " + Rank(u.Id) + ". Applies on next run.";
    }

    private void CreateVendor(PlayerController p,GameManager g) {
        if(g.Dungeon==null||g.Dungeon.data==null)return;
        Vector2 center=p.CenterPosition;Vector2 place=center;bool found=false;
        Vector2[] offsets={new Vector2(3,0),new Vector2(-3,0),new Vector2(0,3),new Vector2(0,-3),new Vector2(2,2),new Vector2(-2,2),new Vector2(2,-2),new Vector2(-2,-2)};
        foreach(var offset in offsets){var pt=center+offset;int x=Mathf.FloorToInt(pt.x),y=Mathf.FloorToInt(pt.y);var d=g.Dungeon.data;var cell=d.GetCellSafe(x,y);if(cell==null||cell.type!=CellType.FLOOR||cell.isOccupied||d.GetAbsoluteRoomFromPosition(new IntVector2(x,y))!=p.CurrentRoom)continue;
            if(p.CurrentRoom.GetNearestInteractable(pt,1.5f,p)!=null)continue;place=new Vector2(x+.5f,y+.5f);found=true;break;}
        if(!found)return;
        var obj=new GameObject("Legacy Archivist");obj.transform.position=new Vector3(place.x,place.y,p.transform.position.z);obj.layer=p.sprite!=null?p.sprite.gameObject.layer:p.gameObject.layer;
        vendor=obj.AddComponent<Vendor>();vendor.Setup(this,p.CurrentRoom,g.Dungeon);
    }
    internal void OpenShop(PlayerController p) {
        if(p==null||!GameManager.HasInstance||!GameManager.Instance.IsFoyer||vendor==null||vendor.GetDistanceToPoint(p.CenterPosition)>2.1f||shopOpen||Time.realtimeSinceStartup-lastOpen<.3f)return;
        shopper=p;shopOpen=true;lastOpen=Time.realtimeSinceStartup;scroll=Vector2.zero;p.SetInputOverride(Id);oldCursor=Cursor.visible;Cursor.visible=true;
    }
    private void CloseShop(){if(!shopOpen)return;shopOpen=false;Cursor.visible=oldCursor;if(shopper!=null)shopper.ClearInputOverride(Id);shopper=null;}
    private string CurrentBonus(Upgrade u,int n) {
        switch(u.Id){case "damage":return "+"+(n*5)+"%";case "fire":return "+"+(n*5)+"%";case "reload":return "-"+Math.Round(100-100/(1+n*.05))+"% reload time";case "health":return "+"+n+" hearts / "+(n*2)+" Robot armor";case "speed":return "+"+(n*3)+"%";case "accuracy":return "-"+(n*4)+"% spread";case "bossdamage":return "+"+(n*5)+"%";case "projectiles":return "+"+UpgradeEffects.ShadowBulletChance(n).ToString(Inv)+"% chance";case "money":return "+"+(n*10)+"%";case "ammo":return "+"+(n*10)+"% magazine size";case "regen":return n==0?"Locked":"Every "+(14-2*n)+" rooms";case "keys":return "+"+n+" keys";case "discount":return "-"+(n*3)+"%";case "loot":return (n*4)+"% chance";case "rainbow":return "+"+n+"% chance";case "starting":return new[]{"None","AK-47","AK-47 + Ammo Belt","AK-47 + Ammo Belt + Utility Belt"}[n];default:return n==0?"Locked":"Unlocked";}
    }
    private Texture2D Swatch(int width,int height,Color edge,Color inside,Color highlight) {
        var t=new Texture2D(width,height,TextureFormat.RGBA32,false);t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)t.SetPixel(x,y,x==0||y==0||x==width-1||y==height-1?edge:y==height-2?highlight:inside);
        t.Apply();uiTextures.Add(t);return t;
    }
    private GUIStyle TextStyle(int size,Color color,bool bold) {
        var st=new GUIStyle(GUI.skin.label);st.fontSize=size;st.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;st.normal.textColor=color;st.wordWrap=true;return st;
    }
    private GUIStyle FrameStyle(Texture2D t,int pad) {var st=new GUIStyle(GUI.skin.box);st.normal.background=t;st.border=new RectOffset(2,2,2,2);st.padding=new RectOffset(pad,pad,pad,pad);return st;}
    private void InitUI() {
        if(titleStyle!=null)return;
        titleStyle=TextStyle(25,Gold,true);labelStyle=TextStyle(15,Cream,true);smallStyle=TextStyle(12,Muted,false);goldStyle=TextStyle(15,Gold,true);
        panelStyle=FrameStyle(Swatch(8,8,new Color32(132,93,59,255),new Color32(33,26,43,250),new Color32(194,142,75,255)),18);
        cardStyle=FrameStyle(Swatch(8,8,new Color32(80,61,77,255),new Color32(49,39,57,255),new Color32(97,71,84,255)),8);
        buttonStyle=new GUIStyle(GUI.skin.button);buttonStyle.fontSize=14;buttonStyle.fontStyle=FontStyle.Bold;buttonStyle.border=new RectOffset(2,2,2,2);buttonStyle.padding=new RectOffset(8,8,6,6);
        buttonStyle.normal.background=Swatch(8,8,new Color32(136,96,54,255),new Color32(76,53,46,255),new Color32(171,117,59,255));buttonStyle.normal.textColor=Gold;
        buttonStyle.hover.background=Swatch(8,8,new Color32(245,199,116,255),new Color32(104,70,54,255),Gold);buttonStyle.hover.textColor=Cream;
        buttonStyle.active.background=buttonStyle.normal.background;buttonStyle.active.textColor=Cream;
        tabStyle=new GUIStyle(buttonStyle);tabStyle.onNormal.background=buttonStyle.hover.background;tabStyle.onNormal.textColor=Cream;tabStyle.onHover.background=buttonStyle.hover.background;tabStyle.onHover.textColor=Cream;
        shardIcon=new Texture2D(9,11,TextureFormat.RGBA32,false);shardIcon.filterMode=FilterMode.Point;shardIcon.wrapMode=TextureWrapMode.Clamp;
        string[] pixels={"....o....","...olo...","..olhlo..",".olhhmlo.","olhhmmddo","olhmmdddo",".olmdddo.","..omddo..","...odo...","....o....","........."};
        // Fixed-width original crystal icon; transparent pixels outside the silhouette.
        for(int y=0;y<11;y++)for(int x=0;x<9;x++){char c=pixels[y][x];Color col=Color.clear;switch(c){case 'o':col=new Color32(39,24,52,255);break;case 'l':col=new Color32(191,139,244,255);break;case 'h':col=new Color32(237,218,255,255);break;case 'm':col=new Color32(139,84,201,255);break;case 'd':col=new Color32(83,45,134,255);break;}shardIcon.SetPixel(x,10-y,col);}shardIcon.Apply();uiTextures.Add(shardIcon);
    }
    private void Fill(Rect r,Color c){Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    private void Frame(Rect r){Fill(r,new Color32(16,12,24,230));Fill(new Rect(r.x,r.y,r.width,2),new Color32(173,120,69,255));Fill(new Rect(r.x,r.yMax-2,r.width,2),new Color32(91,63,61,255));}
    private void OnGUI() {
        if(shuttingDown||!GameManager.HasInstance)return;var g=GameManager.Instance;if(g==null||g.IsLoadingLevel||g.PrimaryPlayer==null)return;
        float scale=Mathf.Max(.35f,Mathf.Min(Screen.width/1100f,Screen.height/720f));Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));float w=Screen.width/scale,h=Screen.height/scale;
        try {
            InitUI();
            if(shopOpen){Cursor.visible=true;DrawShop(w,h);return;}
            if(g.IsPaused)return;
            if(g.IsFoyer&&vendor!=null&&vendor.GetDistanceToPoint(g.PrimaryPlayer.CenterPosition)<2.2f){var r=new Rect(w/2-160,h-100,320,50);Frame(r);GUI.DrawTexture(new Rect(r.x+9,r.y+9,24,29),shardIcon);GUI.Label(new Rect(r.x+42,r.y+5,270,22),"THE ARCHIVIST   |   "+progress.Balance.ToString("N0",Inv),goldStyle);GUI.Label(new Rect(r.x+42,r.y+25,270,20),"Interact to trade Legacy Shards",smallStyle);}
            bool recent=Time.realtimeSinceStartup<noticeUntil;
            bool always=string.Equals(hudMode.Value,"Always",StringComparison.OrdinalIgnoreCase);
            bool hidden=string.Equals(hudMode.Value,"Hidden",StringComparison.OrdinalIgnoreCase);
            if(hudEnabled.Value&&!hidden&&Playing(g)&&g.PrimaryPlayer.healthHaver!=null&&!g.PrimaryPlayer.healthHaver.IsDead&&(always||recent)){
                // A compact right-center toast, away from hearts, blanks and minimap corners.
                var r=new Rect(w-202,h*.46f,190,recent?48:30);Frame(r);GUI.DrawTexture(new Rect(r.x+8,r.y+4,18,22),shardIcon);GUI.Label(new Rect(r.x+31,r.y+4,154,24),progress.Balance.ToString("N0",Inv)+" shards",goldStyle);
                if(recent)GUI.Label(new Rect(r.x+9,r.y+26,176,20),notice,smallStyle);
            }
        } finally {GUI.matrix=old;}
    }
    private void DrawShop(float w,float h) {
        Fill(new Rect(0,0,w,h),new Color32(11,8,18,175));float ww=Math.Min(870,w-24),hh=Math.Min(650,h-24);GUILayout.BeginArea(new Rect((w-ww)/2,(h-hh)/2,ww,hh),panelStyle);
        GUILayout.BeginHorizontal();GUILayout.BeginVertical();GUILayout.Label("THE ARCHIVIST",titleStyle);GUILayout.Label("LEGACY  /  PERMANENT UPGRADES",smallStyle);GUILayout.EndVertical();GUILayout.FlexibleSpace();GUILayout.BeginVertical(GUILayout.Width(160));GUILayout.Label(progress.Balance.ToString("N0",Inv)+" SHARDS",goldStyle);if(GUILayout.Button("LEAVE  [ESC]",buttonStyle))CloseShop();GUILayout.EndVertical();GUILayout.EndHorizontal();
        GUILayout.Space(5);GUILayout.Label("Lifetime: "+progress.Earned.ToString("N0",Inv)+" shards   |   "+progress.Kills+" kills   |   "+progress.Rooms+" rooms   |   "+progress.Bosses+" bosses",smallStyle);
        GUILayout.Label("Spend shards now. Permanent upgrades take effect on your next dungeon run.",smallStyle);
        GUILayout.Space(5);int selected=GUILayout.Toolbar(tab,new[]{"COMBAT","UTILITY","FORTUNE"},tabStyle,GUILayout.Height(32));if(selected!=tab){tab=selected;scroll=Vector2.zero;}
        string group=new[]{"Combat","Utility","Fortune"}[tab];GUILayout.Space(4);
        scroll=GUILayout.BeginScrollView(scroll,GUILayout.ExpandHeight(true));
        foreach(var u in UpgradeCatalog.All){if(u.Group!=group)continue;int n=Rank(u.Id);bool available=Available(u);GUILayout.BeginVertical(cardStyle);
            GUILayout.BeginHorizontal();GUILayout.Label(u.Name.ToUpperInvariant(),labelStyle);GUILayout.FlexibleSpace();GUILayout.Label(n+" / "+u.Cap,goldStyle,GUILayout.Width(65));bool oldEnabled=GUI.enabled;GUI.enabled=!saveBlocked&&available&&n<u.Cap&&progress.Balance>=u.Cost(n)&&shopOpen;if(GUILayout.Button(!available?"UNAVAILABLE":n>=u.Cap?"MAXED":u.Cost(n).ToString("N0",Inv)+" SHARDS",buttonStyle,GUILayout.Width(145)))Buy(u);GUI.enabled=oldEnabled;GUILayout.EndHorizontal();
            GUILayout.Label(u.Desc,smallStyle);Rect bar=GUILayoutUtility.GetRect(10,6,GUILayout.ExpandWidth(true));Fill(bar,new Color32(24,19,32,255));Fill(new Rect(bar.x,bar.y,bar.width*n/u.Cap,bar.height),new Color32(172,118,207,255));
            GUILayout.Label("NOW: "+CurrentBonus(u,n)+(n<u.Cap?"   |   NEXT: "+CurrentBonus(u,n+1):"   |   FULLY UPGRADED"),goldStyle);GUILayout.EndVertical();GUILayout.Space(4);}
        GUILayout.EndScrollView();GUILayout.Label(status.Length>0?status:"The past is never lost. Your progress survives death.",smallStyle);GUILayout.EndArea();
    }
}
}
