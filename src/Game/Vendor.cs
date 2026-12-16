using Dungeonator;
using UnityEngine;

namespace GungeonLegacy {
public sealed class Vendor : MonoBehaviour,IPlayerInteractable {
    private Legacy mod;private RoomHandler room;private Dungeon owningDungeon;private bool registered;
    private readonly Sprite[] frames=new Sprite[3];private readonly Texture2D[] textures=new Texture2D[3];private SpriteRenderer render;
    internal bool BelongsTo(Dungeon dungeon) { return registered && owningDungeon==dungeon; }
    internal bool UsingFallback { get { return render!=null; } }
    private tk2dSprite body;
    private tk2dSpriteAnimator animator;
    private Texture2D atlas;
    private Transform voice;
    private bool highlighted;
    private bool greetingPending, speaking;
    private float nextGreeting, idleAt;
    private int greeting;
    private static readonly string[] Greetings={
        "Knowledge is ammunition.",
        "I keep a record of your pasts. Both copies.",
        "No late fees. Just shards."
    };

    internal void Setup(Legacy owner,RoomHandler r,Dungeon d) {
        mod=owner; room=r; owningDungeon=d;
        gameObject.layer=GameManager.Instance.PrimaryPlayer.sprite.gameObject.layer;
        voice=Child(transform,"Reading voice",0,2.125f);
        var stand=Child(transform,"Reading stand",0,0);
        try {
            var bundle=ResourceManager.LoadAssetBundle("shared_auto_001");
            var native=bundle.LoadAsset<GameObject>("assets/data/prefabs/npcs/npc_old_man.prefab");
            if(native!=null) stand.gameObject.layer=native.layer;
            MakeScholar(bundle,stand);
            owner.DebugLog("Archivist using native idle and talk frames.");
            try { DressStand(bundle,stand); }
            catch(System.Exception e) { Debug.LogWarning("Archivist decoration unavailable: "+e.Message); }
        } catch(System.Exception e) {
            stand.gameObject.SetActive(false);
            Destroy(stand.gameObject);
            body=null; animator=null;
            Debug.LogWarning("Archivist using backup art: "+e);
            MakeArt();
        }
        room.RegisterInteractable(this);
        registered=true;
    }

    private static Transform Child(Transform parent,string name,float x,float y) {
        var obj=new GameObject(name);
        obj.layer=parent.gameObject.layer;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=new Vector3(x,y,0);
        return obj.transform;
    }

    // Use frame UV axes (including rotated packing), never edit the source atlas.
    private static Texture2D ReadSheet(Texture source) {
        var previous=RenderTexture.active;
        var buffer=RenderTexture.GetTemporary(source.width,source.height,0);
        Texture2D copy=null;
        try {
            Graphics.Blit(source,buffer);
            RenderTexture.active=buffer;
            copy=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            copy.ReadPixels(new Rect(0,0,source.width,source.height),0,0,false);
            return copy;
        } catch { if(copy!=null) Destroy(copy); throw; }
        finally { RenderTexture.active=previous; RenderTexture.ReleaseTemporary(buffer); }
    }

    // Only the new accessories and hood are authored here. The native pose supplies
    // sleeve contours, hands, folds and beard, recolored in ink, teal and parchment.
    private static readonly string[] Cowl={
        "       #######        ###",
        "     ##ttttttt##    ##ww#",
        "    #thhhhhttttt#  #wwp#",
        "   #thttttttttddd##wwp#",
        "   #tttttttttdddd#wp##",
        "  #ddddddddddddd#pg#",
        "  #gggggggWgggggWg#",
        " #tbbbbbggWggbbbbbd#",
        " #td#############dd#",
        "#td#######ggggg###dd#",
        "#dd##WW##gWccctg##dd#",
        "#dd##WW##gcctttg##dd#",
        " #d##gg##gttttdg##d#",
        " #d######bgggggb##d#",
        "  ##pp######bb#pp##",
        "    #wwwppppwww#"
    };
    private static readonly string[] Ledger={
        "  ##########",
        " #WWwwwwwpg#",
        " #gbbbbbbbb#",
        " #grrrrrrgR#",
        " #grrrWrrrR#",
        " #grrWgWrrR#",
        " #grrrWrrrR#",
        " #grrrrrrgR#",
        " #bbbbbbbbb#",
        "  ####r####"
    };
    private static Color32 Ink(char c) {
        switch(c) {
            case 'h':return new Color32(99,202,186,255);
            case 't':return new Color32(44,128,143,255);
            case 'd':return new Color32(42,56,91,255);
            case 'g':return new Color32(235,159,58,255);
            case 'b':return new Color32(122,65,46,255);
            case 'w':return new Color32(249,225,175,255);
            case 'p':return new Color32(179,135,119,255);
            case 'W':return new Color32(255,249,174,255);
            case 'c':return new Color32(125,249,248,255);
            case 'r':return new Color32(184,52,66,255);
            case 'R':return new Color32(100,35,58,255);
            default:return new Color32(21,16,35,255);
        }
    }
    private static void Stamp(Color32[] pixels,string[] design,int x,int top) {
        for(int j=0;j<design.Length;j++)
            for(int i=0;i<design[j].Length;i++)
                if(design[j][i]!=' ') pixels[32*(top-j)+x+i]=Ink(design[j][i]);
    }
    private static Color32[] Pose(Texture2D sheet,tk2dSpriteDefinition def,bool talking) {
        var pixels=new Color32[32*36];
        int top=Mathf.RoundToInt(def.position3.y*16);
        int lift=Mathf.Clamp(top-26,0,3);
        var span=(def.position3-def.position0)*16;
        for(int y=0;y<15+lift;y++) for(int x=0;x<32;x++) {
            float u=(x+.5f-def.position0.x*16)/span.x, v=(y+.5f-def.position0.y*16)/span.y;
            if(u<0 || v<0 || u>=1 || v>=1) continue;
            var uv=def.uvs[0]+u*(def.uvs[1]-def.uvs[0])+v*(def.uvs[2]-def.uvs[0]);
            Color32 c=sheet.GetPixel((int)(uv.x*sheet.width),(int)(uv.y*sheet.height));
            if(c.a<128) continue;
            pixels[y*32+x]=Ink(c.b>215?'w':c.b>135?'p':c.g>120?'g':
                                c.r>170?'t':c.r>95?'d':'#');
        }
        Stamp(pixels,Cowl,5,28+lift);
        Stamp(pixels,Ledger,talking?14:15,(talking?12:10)+lift/2);
        return pixels;
    }

    private void MakeScholar(AssetBundle bundle,Transform stand) {
        var asset=bundle.LoadAsset<GameObject>("assets/sprites/npcs/animations/npc_oldman_animation.prefab");
        var library=asset.GetComponent<tk2dSpriteAnimation>();
        var source=new[]{library.GetClipByName("idle"),library.GetClipByName("talk")};
        var first=source[0].frames[0];
        var material=first.spriteCollection.spriteDefinitions[first.spriteId].material;
        int count=source[0].frames.Length+source[1].frames.Length;
        if(count<2 || count>32 || !material.shader.isSupported) throw new System.InvalidOperationException("Unexpected animation library");
        // Leave transparent gutters for the native outline shader's adjacent samples.
        atlas=new Texture2D(40*count,40,TextureFormat.RGBA32,false);
        atlas.SetPixels32(new Color32[atlas.width*atlas.height]);
        atlas.filterMode=FilterMode.Point; atlas.wrapMode=TextureWrapMode.Clamp;
        var names=new string[count]; var rects=new Rect[count]; var pivots=new Vector2[count];
        var sheet=ReadSheet(material.mainTexture);
        try {
            int i=0;
            foreach(var clip in source) foreach(var frame in clip.frames) {
                var def=frame.spriteCollection.spriteDefinitions[frame.spriteId];
                if(def.material.mainTexture!=material.mainTexture || def.uvs.Length!=4)
                    throw new System.InvalidOperationException("Unsupported frame packing");
                atlas.SetPixels32(i*40+4,2,32,36,Pose(sheet,def,clip==source[1]));
                names[i]="Archivist_"+i;
                rects[i]=new Rect(i*40+4,2,32,36);
                pivots[i++]=new Vector2(15,36);
            }
        } finally { Destroy(sheet); }
        atlas.Apply(false,true);
        var data=tk2dSpriteCollectionData.CreateFromTexture(atlas,tk2dSpriteCollectionSize.PixelsPerMeter(16),names,rects,pivots);
        data.transform.SetParent(stand,false);
        // Reskin Switcher keys on the Unity name. MtG normalizes spriteCollectionName
        // before SetSprite runs, but CreateFromTexture leaves that field null.
        data.name=data.spriteCollectionName=data.assetName="GungeonLegacyArchivist";
        data.spriteCollectionGUID="2c6741eae68b4b729b619bc11b8ff05e";
        // Keep the factory's atlas, materials and definitions. Resolve their IDs,
        // material instances and name lookup before replacement hooks see them.
        data.material.shader=material.shader;
        data.InitMaterialIds();
        data.inst.InitDictionary();
        var clips=new tk2dSpriteAnimationClip[2];
        int index=0;
        for(int i=0;i<clips.Length;i++) {
            var framesForClip=new tk2dSpriteAnimationFrame[source[i].frames.Length];
            for(int j=0;j<framesForClip.Length;j++) framesForClip[j]=new tk2dSpriteAnimationFrame {spriteCollection=data,spriteId=index++};
            clips[i]=new tk2dSpriteAnimationClip {name=source[i].name,frames=framesForClip,
                fps=source[i].fps,wrapMode=tk2dSpriteAnimationClip.WrapMode.Loop};
        }
        body=Visual(stand,"Archivist",data,0,0,0,-1);
        var animations=body.gameObject.AddComponent<tk2dSpriteAnimation>();
        animations.clips=clips;
        animator=body.gameObject.AddComponent<tk2dSpriteAnimator>();
        animator.Library=animations;
        animator.Play("idle");
    }

    private static tk2dSprite Visual(Transform parent,string label,tk2dSpriteCollectionData data,int id,float x,float y,float height) {
        var node=Child(parent,label,x,y);
        var sprite=node.gameObject.AddComponent<tk2dSprite>();
        sprite.SetSprite(data,id);
        sprite.HeightOffGround=height;
        sprite.UpdateZDepth();
        return sprite;
    }

    private static void DressStand(AssetBundle bundle,Transform stand) {
        const string path="assets/data/prefabs/stamp objects/";
        var books=bundle.LoadAsset<GameObject>(path+"pile of books.prefab").GetComponentInChildren<tk2dSprite>().Collection;
        var candles=bundle.LoadAsset<GameObject>(path+"candle.prefab").GetComponentInChildren<tk2dSprite>().Collection;
        Prop(stand,books,"Book_Stack_tower_001",-30,1);
        Prop(stand,books,"Book_Stack_pile_001",-31,-6);
        Prop(stand,books,"Book_Stack_pile_002",14,-5);
        Prop(stand,books,"Book_Stack_tower_003",18,3);
        foreach(int x in new[]{-36,29,33}) {
            int y=x==29?-6:0;
            Prop(stand,candles,"candle_001",x,y);
            Prop(stand,candles,"candle_halo_001",x+2,y+6);
        }
    }
    private static void Prop(Transform stand,tk2dSpriteCollectionData data,string name,int x,int y) {
        int id=data.GetSpriteIdByName(name,-1);
        if(id>=0) Visual(stand,name,data,id,x/16f,y/16f,-1);
    }
    private void MakeArt(){
        string[][] art={new string[]{"........................",".........OOOOOO.........","........OOPPPPOO........",".......OOPPHHPPOO.......","......OOPHHPPHHPOO......","......OPHPPDDDPVPO......",".....OOPHPDDDDDVPO......",".....OPHPDFFFFDDVOO.....",".....OPPPDEFFWFDVPO.....","......PPDDEFFWFDPPO.....","......OPDDFFFFFDPO......","......OPPDDDFDDPPO......","......OOPPDDDDPPOO......",".....OOGPPPPPPPPGOO.....",".....OODGGPPDDGGVOO.....","....OODDPPGOEOVVVGGGG...","....OODPVPPOEOBVHVDOG...","....OODPVPPPPBVVHVGGGGG.","....OOOOOOOBBVVVHVOLLLO.","....OOOGGGBOPVVVHVOLELO.","....OOOTTETOPVVVHVOLELO.","....OOOTTTTOPVVVHVOLELO.","....OOOOOOOOPVVVVVOLLLO.","....OODPPPPPPDVVVVGGGGG.","....OOOOBBODDOOBBODOO...","...SSSOOOOODOOOOOOOSSS..","...SSSSOOOOOOOOOOOSSSS..","......SSSSSSSSSSSSS....."},
            new string[]{"........................",".........OOOOOO.........","........OOPPPPOO........",".......OOPPHHPPOO.......","......OOPHHPPHHPOO......","......OPHPPDDDPVPO......",".....OOPHPDDDDDVPO......",".....OPHPDFFFFDDVOO.....",".....OPPPDEFFWFDVPO.....","......PPDDEFFWFDPPO.....","......OPDDFFFFFDPO......","......OPPDDDFDDPPO......","......OOPPDDDDPPOO......",".....OOGPPPPPPPPGOO.....",".....OODGGPPDDGGVOO.....","....OODDPPGOEOVVVGGGG...","....OODPVPPOEOBVHVDOG...","....OODPVPPPPBVVHVGGGGG.","....OOOOOOOBBVVVHVOLLLO.","....OOOGGGBOPVVVHVOLWLO.","....OOOTTETOPVVVHVOLWLO.","....OOOTTTTOPVVVHVOLWLO.","....OOOOOOOOPVVVVVOLLLO.","....OODPPPPPPDVVVVGGGGG.","....OOOOBBODDOOBBODOO...","...SSSOOOOODOOOOOOOSSS..","...SSSSOOOOOOOOOOOSSSS..","......SSSSSSSSSSSSS....."},
            new string[]{"........................",".........OOOOOO.........","........OOPPPPOO........",".......OOPPHHPPOO.......","......OOPHHPPHHPOO......","......OPHPPDDDPVPO......",".....OOPHPDDDDDVPO......",".....OPHPDFFFFDDVOO.....",".....OPPPDFFFFFDVPO.....","......PPDDGFFGFDPPO.....","......OPDDFFFFFDPO......","......OPPDDDFDDPPO......","......OOPPDDDDPPOO......",".....OOGPPPPPPPPGOO.....",".....OODGGPPDDGGVOO.....","....OODDPPGOEOVVVGGGG...","....OODPVPPOEOBVHVDOG...","....OODPVPPPPBVVHVGGGGG.","....OOOOOOOBBVVVHVOLLLO.","....OOOGGGBOPVVVHVOLELO.","....OOOTTETOPVVVHVOLELO.","....OOOTTTTOPVVVHVOLELO.","....OOOOOOOOPVVVVVOLLLO.","....OODPPPPPPDVVVVGGGGG.","....OOOOBBODDOOBBODOO...","...SSSOOOOODOOOOOOOSSS..","...SSSSOOOOOOOOOOOSSSS..","......SSSSSSSSSSSSS....."}};
        for(int f=0;f<3;f++){
            var tex=new Texture2D(24,28,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<28;y++)for(int x=0;x<24;x++){char c=art[f][y][x];Color col=Color.clear;switch(c){case 'O':col=new Color32(29,22,36,255);break;case 'D':col=new Color32(54,35,70,255);break;case 'P':col=new Color32(91,53,119,255);break;case 'V':col=new Color32(134,81,155,255);break;case 'H':col=new Color32(173,111,179,255);break;case 'F':col=new Color32(37,29,49,255);break;case 'E':col=new Color32(242,195,96,255);break;case 'W':col=new Color32(255,240,174,255);break;case 'T':col=new Color32(103,69,56,255);break;case 'G':col=new Color32(181,123,65,255);break;case 'B':col=new Color32(76,48,48,255);break;case 'C':col=new Color32(237,178,83,255);break;case 'L':col=new Color32(111,69,139,255);break;case 'S':col=new Color32(29,20,36,120);break;}tex.SetPixel(x,27-y,col);}tex.Apply();textures[f]=tex;
            frames[f]=Sprite.Create(tex,new Rect(0,0,24,28),new Vector2(.5f,2f/28f),16);
        }
        render=gameObject.AddComponent<SpriteRenderer>();render.sprite=frames[0];render.sortingOrder=20;
    }
    private void Update(){
        if(registered && (greetingPending || speaking) && mod!=null && !mod.ShuttingDown &&
           GameManager.HasInstance) UpdateGreeting(GameManager.Instance);
        if(animator!=null && idleAt>0 && Time.time>=idleAt) { idleAt=0; animator.Play("idle"); }
        if(render==null)return;
        float t=Time.realtimeSinceStartup%3.8f;
        render.sprite=frames[t>3.6f?2:((int)(t*3)%2)];
    }

    private void Highlight(bool on) {
        if(body==null || highlighted==on) return;
        // The generic overload uses four one-pixel offsets. Single-pass outlines
        // leave a gap along the left edge of this runtime collection.
        if(on) SpriteOutlineManager.AddOutlineToSprite<tk2dSprite>(body,Color.white);
        else SpriteOutlineManager.RemoveOutlineFromSprite(body,false);
        highlighted=on;
    }

    private void Quiet() {
        greetingPending=speaking=false;
        if(voice!=null && TextBoxManager.HasTextBox(voice)) TextBoxManager.ClearTextBox(voice);
    }

    public void OnEnteredRange(PlayerController p) {
        if(!registered) return;
        Highlight(true);
        if(Time.time>=nextGreeting && !mod.ShopOpen) greetingPending=true;
    }

    private void UpdateGreeting(GameManager game) {
        if(game==null || game.IsLoadingLevel || !game.IsFoyer || game.Dungeon!=owningDungeon ||
           game.IsPaused || mod.ShopOpen || voice==null) return;
        // Mouse aim pans the camera. Reserve room for two lines above the quill.
        var controller=game.MainCameraController;
        if(controller==null || controller.Camera==null) return;
        var point=controller.Camera.WorldToViewportPoint(voice.position);
        if(point.y>.8f || point.x<.27f || point.x>.73f) {
            if(speaking) Quiet();
            return;
        }
        if(!greetingPending) { speaking=TextBoxManager.HasTextBox(voice); return; }
        greetingPending=false;
        speaking=true;
        nextGreeting=Time.time+8;
        if(animator!=null) { animator.Play("talk"); idleAt=Time.time+1.5f; }
        TextBoxManager.ShowTextBox(voice.position,voice,2.8f,Greetings[greeting++%Greetings.Length],
            "",false,TextBoxManager.BoxSlideOrientation.NO_ADJUSTMENT,false,false);
    }
    public void OnExitRange(PlayerController p) {
        if(!registered) return;
        Highlight(false);
        Quiet();
    }
    public void Interact(PlayerController p) {
        if(!registered || mod==null || mod.ShopOpen) return;
        mod.OpenShop(p);
        if(!mod.ShopOpen) return;
        Quiet();
        AkSoundEngine.PostEvent("Play_UI_page_turn_01",gameObject);
    }
    internal void Release(){
        if(!registered)return;registered=false;
        // Deregister only while the room still belongs to the live foyer. RoomHandler itself
        // accesses GameManager.Instance, which creates a manager if called during teardown.
        if(mod==null||mod.ShuttingDown||!GameManager.HasInstance||room==null)return;
        var g=GameManager.Instance;if(g==null||g.IsLoadingLevel||!g.IsFoyer||g.Dungeon!=owningDungeon)return;
        Highlight(false); Quiet();
        var list=room.GetRoomInteractables();if(list!=null&&list.Contains(this))room.DeregisterInteractable(this);
    }
    public float GetDistanceToPoint(Vector2 point){return Vector2.Distance(point,new Vector2(transform.position.x,transform.position.y+.35f));}
    public float GetOverrideMaxDistance(){return 1.8f;}
    public string GetAnimationState(PlayerController p,out bool shouldBeFlipped){shouldBeFlipped=false;return string.Empty;}
    private void OnDestroy(){Release();if(atlas!=null)Destroy(atlas);foreach(var sp in frames)if(sp!=null)Destroy(sp);foreach(var tex in textures)if(tex!=null)Destroy(tex);}
}
}
