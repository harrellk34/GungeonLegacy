using System;
using UnityEngine;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private dfPanel shopPanel, sheet;
    private dfGUIManager shopManager;
    private dfFontBase shopFont;
    private dfAtlas shopAtlas;
    private Vector2 shopSize;
    private float unit;
    private readonly ShopSelection selection=new ShopSelection();
    private readonly PurchaseGate purchaseGate=new PurchaseGate();
    private readonly dfButton[] sections=new dfButton[3], entries=new dfButton[ShopSelection.Rows];
    private readonly dfLabel[] ranks=new dfLabel[ShopSelection.Rows];
    private readonly dfTextureSprite[] bars=new dfTextureSprite[ShopSelection.Rows];
    private dfButton leave, purchase, previous, more;
    private dfLabel wallet, heading, description, current, following, cost, feedback, page, hints;
    private dfButton pressedControl, hovered;
    private bool controller;
    private static readonly Color32 Amber=new Color32(255,204,83,255), Ice=new Color32(124,239,230,255),
        Pale=new Color32(240,230,217,255), Dim=new Color32(163,157,170,255), Coral=new Color32(255,126,111,255);

    private void Place(dfControl c,int x,int y,int w,int h) {
        c.name="Legacy "+c.name;
        c.Pivot=dfPivotPoint.TopLeft;
        c.IsLocalized=false;
        c.CanFocus=false;
        c.IsInteractive=false;
        c.Size=new Vector2(w*unit,h*unit);
        c.RelativePosition=new Vector3(x*unit,y*unit,0);
    }

    private dfLabel Label(dfControl parent,int x,int y,int w,int h,string text,Color32 color,int scale=3,
                          TextAlignment align=TextAlignment.Left) {
        var c=parent.AddControl<dfLabel>();
        c.Font=shopFont;
        c.AutoSize=c.AutoHeight=false;
        c.WordWrap=true;
        c.ProcessMarkup=false;
        Place(c,x,y,w,h);
        c.TextAlignment=align;
        c.TextScale=scale*unit;
        c.Color=color;
        c.Text=text;
        return c;
    }

    private dfButton Button(int x,int y,int w,int h,string text) {
        var b=sheet.AddControl<dfButton>();
        b.Atlas=shopAtlas;
        b.Font=shopFont;
        b.AutoSize=false;
        b.WordWrap=false;
        Place(b,x,y,w,h);
        b.TextScale=3*unit;
        b.HoverTextColor=Color.white;
        b.PressedTextColor=Ice;
        b.HoverSprite="notification_box";
        b.PressedSprite="notification_box_purp_001";
        b.VerticalAlignment=dfVerticalAlignment.Middle;
        b.TextAlignment=TextAlignment.Center;
        b.Text=text;
        return b;
    }

    private dfTextureSprite Block(dfControl parent,int x,int y,int w,int h,Color32 color,Texture texture=null) {
        var c=parent.AddControl<dfTextureSprite>();
        c.Texture=texture ?? Texture2D.whiteTexture;
        Place(c,x,y,w,h);
        c.Color=color;
        return c;
    }

    private void RemoveNativeShop() {
        pressedControl=hovered=null;
        if(shopPanel!=null) {
            shopPanel.IsVisible=false;
            Destroy(shopPanel.gameObject);
        }
        shopPanel=null;
        shopManager=null;
        sheet=null;
        Array.Clear(entries,0,entries.Length);
        Array.Clear(ranks,0,ranks.Length);
        Array.Clear(bars,0,bars.Length);
        Array.Clear(sections,0,sections.Length);
        leave=purchase=previous=more=null;
        wallet=heading=description=current=following=cost=feedback=page=hints=null;
        shopFont=null;
        shopAtlas=null;
    }

    private void Fallback(Exception error) {
        RemoveNativeShop();
        Logger.LogWarning("Native Archivist UI unavailable. Using fallback. "+error);
    }

    private void OpenNativeShop() {
        selection.Switch(0);
        if(!saveBlocked) status="";
        purchaseGate.Reset(Time.realtimeSinceStartup);
        try { BuildShop(); } catch(Exception error) { Fallback(error); }
    }

    private void BuildShop() {
        EnsureShard();
        var coin=GameUIRoot.Instance.p_playerCoinLabel;
        shopManager=coin.GetManager();
        shopFont=coin.Font;
        shopAtlas=shopManager.DefaultAtlas;
        if(!shopFont || !shopAtlas || shopAtlas["notification_box"]==null)
            throw new InvalidOperationException("Missing HUD font or atlas.");
        shopSize=shopManager.GetScreenSize();
        unit=Mathf.Min(shopSize.x/1440f,shopSize.y/810f);
        if(unit<=0) throw new InvalidOperationException("No UI viewport.");
        shopPanel=shopManager.AddControl<dfPanel>();
        shopPanel.name="Legacy Shop";
        shopPanel.IsInteractive=false;
        shopPanel.Size=shopSize;
        shopPanel.RelativePosition=Vector3.zero;
        shopPanel.BringToFront();
        Block(shopPanel,0,0,Mathf.CeilToInt(shopSize.x/unit),Mathf.CeilToInt(shopSize.y/unit),new Color32(5,3,12,199));
        sheet=shopPanel.AddControl<dfPanel>();
        Place(sheet,0,0,1230,720);
        sheet.RelativePosition=new Vector3(Mathf.Round((shopSize.x-1230*unit)/2),Mathf.Round((shopSize.y-720*unit)/2),0);
        sheet.Atlas=shopAtlas;
        sheet.BackgroundSprite="Menu9Slice";
        Block(sheet,21,33,1188,654,new Color32(18,15,26,255));
        var book=sheet.AddControl<dfSprite>();
        book.Atlas=shopAtlas;
        book.SpriteName="diary_charselect_001";
        Place(book,48,48,54,54);
        Label(sheet,120,48,504,60,"THE ARCHIVIST",Amber,4);
        Block(sheet,642,54,36,44,Color.white,shardIcon);
        wallet=Label(sheet,696,54,315,48,"",Pale);
        leave=Button(1020,45,162,54,"LEAVE");
        for(int i=0;i<3;i++) sections[i]=Button(48+381*i,114,372,60,ShopSelection.Groups[i].ToUpperInvariant());
        for(int i=0;i<entries.Length;i++) {
            int y=189+66*i;
            var b=entries[i]=Button(48,y,558,63,"");
            b.TextAlignment=TextAlignment.Left;
            b.Padding=new RectOffset((int)(24*unit),0,0,(int)(6*unit));
            ranks[i]=Label(b,357,9,177,42,"",Pale,3,TextAlignment.Right);
            Block(b,24,51,510,3,new Color32(65,56,77,255));
            bars[i]=Block(b,24,51,510,3,Ice);
        }
        previous=Button(48,594,105,54,"<");
        page=Label(sheet,165,603,324,42,"",Dim,3,TextAlignment.Center);
        more=Button(501,594,105,54,">");
        Block(sheet,624,192,3,450,new Color32(89,70,87,255));
        heading=Label(sheet,654,189,522,54,"",Amber);
        description=Label(sheet,654,228,528,126,"",Pale);
        Label(sheet,654,357,138,42,"NOW",Dim);
        current=Label(sheet,789,357,393,84,"",Pale);
        Label(sheet,654,441,138,42,"NEXT",Dim);
        following=Label(sheet,789,441,393,84,"",Ice);
        cost=Label(sheet,654,534,528,48,"",Amber);
        purchase=Button(654,588,528,63,"");
        feedback=Label(sheet,45,654,1140,33,"",Pale,2,TextAlignment.Center);
        hints=Label(shopPanel,0,0,1230,42,"",Pale,3,TextAlignment.Center);
        hints.RelativePosition=sheet.RelativePosition+Vector3.up*(720*unit);
        RefreshShop();
    }

    private void RefreshShop() {
        string balance=progress.Balance.ToString("N0",Inv);
        wallet.Text=balance.Length>10?balance:balance+" SHARDS";
        wallet.TextScale=unit*(balance.Length>17?1.5f:balance.Length>9?2:3);
        for(int i=0;i<sections.Length;i++) {
            bool selected=i==selection.Group;
            sections[i].BackgroundSprite=selected?"notification_box_gold_001":"notification_box";
            sections[i].TextColor=selected?Amber:Pale;
        }
        for(int i=0;i<entries.Length;i++) {
            var b=entries[i];
            b.IsVisible=selection.First+i<selection.Count;
            if(!b.IsVisible)continue;
            var u=selection.At(i);
            var quote=Quote(u);
            bool selected=selection.Index==selection.First+i;
            b.BackgroundSprite=selected?"notification_box_purp_001":"";
            b.Text=(selected?"> ":"")+u.Name;
            b.TextColor=selected?Amber:Pale;
            ranks[i].Text=quote.State==PurchaseState.Unavailable?"N/A":quote.State==PurchaseState.Maxed?"MAX":quote.Rank+"/"+u.Cap;
            ranks[i].Color=StateColor(quote.State);
            bars[i].IsVisible=quote.Rank>0;
            if(quote.Rank>0) bars[i].Width=Mathf.Round(510*unit*quote.Rank/u.Cap);
        }
        page.Text=(selection.Index+1)+" / "+selection.Count;
        previous.TextColor=selection.Index==0?Dim:Pale;
        more.TextColor=selection.Index==selection.Count-1?Dim:Pale;
        var item=selection.Selected;
        var q=Quote(item);
        heading.Text=item.Name.ToUpperInvariant();
        description.Text=item.Desc;
        current.Text=q.Current;
        following.Text=q.Next;
        cost.Color=purchase.TextColor=StateColor(q.State);
        cost.Text=q.State==PurchaseState.Maxed?"RANK "+q.Rank+" / "+item.Cap:
            q.State==PurchaseState.Unavailable?"": "COST   "+q.Price.ToString("N0",Inv)+" SHARDS";
        purchase.Text=q.State==PurchaseState.Ready?"PURCHASE":q.State==PurchaseState.Maxed?"FULLY UPGRADED":
            q.State==PurchaseState.Short?"NOT ENOUGH SHARDS":"UNAVAILABLE";
        purchase.BackgroundSprite=q.State==PurchaseState.Ready?"notification_box_gold_001":"notification_box";
        feedback.Text=status.Length==0?"Permanent upgrades take effect on your next run.":status;
        hints.Text=controller?"D-PAD   Navigate      SELECT   Buy      CANCEL   Leave":
            "W/S  Select     A/D  Category     ENTER  Buy     ESC  Leave";
    }

    private static Color32 StateColor(PurchaseState state) {
        return state==PurchaseState.Ready?Amber:state==PurchaseState.Maxed?Ice:state==PurchaseState.Short?Coral:Dim;
    }

    private void Sound(string name) {
        if(vendor!=null) AkSoundEngine.PostEvent(name,vendor.gameObject);
    }

    private void UpdateNativeShop() {
        try {
            var input=BraveInput.GetInstanceForPlayer(shopper.PlayerIDX);
            var actions=input.ActiveActions;
            bool pad=!input.IsKeyboardAndMouse(true);
            if(pad && (actions.CancelAction.WasPressed || actions.PauseAction.WasPressed)) {
                CloseShop();
                return;
            }
            if(shopPanel==null) return;
            if(shopManager.GetScreenSize()!=shopSize) {
                RemoveNativeShop();
                BuildShop();
                return;
            }
            if(controller!=pad) { controller=pad; RefreshShop(); }
            var mouse=Input.mousePosition;
            mouse.y=Screen.height-mouse.y;
            var hit=pad?null:Hit(mouse);
            if(Input.GetMouseButtonDown(0)) pressedControl=hit;
            if(hovered!=hit && hovered!=null) hovered.State=dfButton.ButtonState.Default;
            hovered=hit;
            if(hit!=null) hit.State=Input.GetMouseButton(0) && pressedControl==hit ?
                dfButton.ButtonState.Pressed : dfButton.ButtonState.Hover;
            dfControl click=null;
            if(Input.GetMouseButtonUp(0)) {
                if(hit==pressedControl) click=hit;
                pressedControl=null;
            }
            if(click==leave) { CloseShop(); return; }
            int group=selection.Group, index=selection.Index;
            for(int i=0;i<sections.Length;i++) if(click==sections[i])group=i;
            for(int i=0;i<entries.Length;i++) if(click==entries[i])index=selection.First+i;
            if(actions.SelectLeft.WasPressed || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))group--;
            if(actions.SelectRight.WasPressed || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.Tab))group++;
            float wheel=Input.mouseScrollDelta.y;
            if(click==previous || wheel>0 || actions.SelectUp.WasPressed || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))index--;
            if(click==more || wheel<0 || actions.SelectDown.WasPressed || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))index++;
            bool changed=group!=selection.Group || index!=selection.Index;
            bool held=Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.Space) || (pad && actions.MenuSelectAction.IsPressed);
            bool confirm=click==purchase || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
                         (pad && actions.MenuSelectAction.WasPressed);
            bool accepted=purchaseGate.Accept(Time.realtimeSinceStartup,held,confirm);
            if(changed) {
                if(group!=selection.Group) selection.Switch(group);
                else selection.Select(index);
                if(!saveBlocked) status="";
                Sound("Play_UI_menu_select_01");
                RefreshShop();
            } else if(accepted) {
                bool ok=Quote(selection.Selected).State==PurchaseState.Ready && Buy(selection.Selected);
                Sound(ok?"Play_OBJ_item_purchase_01":"Play_OBJ_purchase_unable_01");
                RefreshShop();
            }
        } catch(Exception error) { Fallback(error); }
    }

    // Foyer input doesn't require activating the game's pause-menu event system.
    // Use Daikon Forge's projected rectangles, including letterbox and UI scaling.
    private dfButton Hit(Vector2 point) {
        if(leave.GetScreenRect().Contains(point))return leave;
        if(purchase.GetScreenRect().Contains(point))return purchase;
        if(previous.GetScreenRect().Contains(point))return previous;
        if(more.GetScreenRect().Contains(point))return more;
        foreach(var b in sections)if(b.GetScreenRect().Contains(point))return b;
        foreach(var b in entries)if(b.IsVisible && b.GetScreenRect().Contains(point))return b;
        return null;
    }
}
}
