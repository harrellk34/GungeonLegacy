using System;
using System.Reflection;
using UnityEngine;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private dfPanel shardHud;
    private dfLabel shardCount, shardGain;
    private long shownBalance=-1;
    private bool hudFailed;
    private static readonly FieldInfo CoreHidden=typeof(GameUIRoot).GetField("CoreUIHidden",
        BindingFlags.Instance|BindingFlags.NonPublic);

    private void RemoveShardHud() {
        if(shardHud!=null) {
            shardHud.IsVisible=false;
            Destroy(shardHud.gameObject);
        }
        shardHud=null;
        shardCount=shardGain=null;
    }

    private static dfLabel HudText(dfPanel parent,dfLabel coin,int x,int y,Color32 color) {
        var text=parent.AddControl<dfLabel>();
        text.name="Legacy Counter";
        text.Font=coin.Font;
        text.IsLocalized=false;
        text.IsInteractive=false;
        text.AutoSize=text.AutoHeight=false;
        text.WordWrap=false;
        text.Size=new Vector2(540,45);
        text.RelativePosition=new Vector3(x,y,0);
        text.TextScale=coin.TextScale;
        text.Color=color;
        text.Shadow=true;
        return text;
    }

    private void UpdateShardHud() {
        if(hudFailed)return;
        try {
            bool recent=Time.realtimeSinceStartup<noticeUntil;
            bool show=hudEnabled.Value && hudMode.Value!="Hidden" && (recent || hudMode.Value=="Always");
            var game=GameManager.HasInstance?GameManager.Instance:null;
            if(!show || game==null || game.IsLoadingLevel || game.IsFoyer || game.IsPaused || GameManager.IsBossIntro ||
               !GameUIRoot.HasInstance || !Alive(game.PrimaryPlayer) || !game.PrimaryPlayer.AcceptingAnyInput ||
               (Minimap.HasInstance && Minimap.Instance.HeldOpen) ||
               (AmmonomiconController.HasInstance && (AmmonomiconController.Instance.IsOpen || AmmonomiconController.Instance.IsOpening)) ||
               !Playing(game)) {
                if(shardHud!=null)shardHud.IsVisible=false;
                return;
            }
            var root=GameUIRoot.Instance;
            var coin=root.p_playerCoinLabel;
            var key=root.p_playerKeyLabel;
            var hidden=CoreHidden==null?null:CoreHidden.GetValue(root) as OverridableBool;
            if((hidden!=null && hidden.Value) || !coin || !key || !coin.IsVisible || !key.IsVisible ||
               !key.gameObject.activeInHierarchy || !key.Parent || !key.Parent.IsVisible) {
                if(shardHud!=null)shardHud.IsVisible=false;
                return;
            }
            if(shardHud==null || shardHud.Parent!=key.Parent) {
                RemoveShardHud();
                EnsureShard();
                shardHud=key.Parent.AddControl<dfPanel>();
                shardHud.name="Legacy Shards";
                shardHud.IsInteractive=false;
                shardHud.Size=new Vector2(560,84);
                shardHud.RelativePosition=new Vector3(0,45,0);
                var icon=shardHud.AddControl<dfTextureSprite>();
                icon.Texture=shardIcon;
                icon.Size=new Vector2(27,33);
                icon.RelativePosition=new Vector3(6,3,0);
                icon.IsInteractive=false;
                shardCount=HudText(shardHud,coin,42,0,Color.white);
                shardGain=HudText(shardHud,coin,6,39,new Color32(222,176,255,255));
                shownBalance=-1;
            }
            shardHud.IsVisible=true;
            if(shownBalance!=progress.Balance) {
                shownBalance=progress.Balance;
                shardCount.Text=shownBalance.ToString("N0",Inv);
            }
            shardGain.IsVisible=recent;
            if(recent && shardGain.Text!=notice) shardGain.Text=notice;
        } catch(Exception e) {
            hudFailed=true;
            RemoveShardHud();
            Logger.LogWarning("Legacy Shard HUD disabled: "+e);
        }
    }
}
}
