using Dungeonator;
using UnityEngine;

namespace GungeonLegacy {
public sealed class Vendor : MonoBehaviour,IPlayerInteractable {
    private Legacy mod;private RoomHandler room;private Dungeon owningDungeon;private bool registered;
    private readonly Sprite[] frames=new Sprite[3];private readonly Texture2D[] textures=new Texture2D[3];private SpriteRenderer render;
    internal bool BelongsTo(Dungeon dungeon) { return registered && owningDungeon==dungeon; }
    internal void Setup(Legacy owner,RoomHandler r,Dungeon d){mod=owner;room=r;owningDungeon=d;room.RegisterInteractable(this);registered=true;MakeArt();}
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
    private void Update(){if(render==null)return;float t=Time.realtimeSinceStartup%3.8f;render.sprite=frames[t>3.6f?2:((int)(t*3)%2)];}
    internal void Release(){
        if(!registered)return;registered=false;
        // Deregister only while the room still belongs to the live foyer. RoomHandler itself
        // accesses GameManager.Instance, which creates a manager if called during teardown.
        if(mod==null||mod.ShuttingDown||!GameManager.HasInstance||room==null)return;
        var g=GameManager.Instance;if(g==null||g.IsLoadingLevel||!g.IsFoyer||g.Dungeon!=owningDungeon)return;
        var list=room.GetRoomInteractables();if(list!=null&&list.Contains(this))room.DeregisterInteractable(this);
    }
    public float GetDistanceToPoint(Vector2 point){return Vector2.Distance(point,new Vector2(transform.position.x,transform.position.y+.35f));}
    public float GetOverrideMaxDistance(){return 1.8f;}
    public void OnEnteredRange(PlayerController p){}
    public void OnExitRange(PlayerController p){}
    public void Interact(PlayerController p){if(mod!=null)mod.OpenShop(p);}
    public string GetAnimationState(PlayerController p,out bool shouldBeFlipped){shouldBeFlipped=false;return string.Empty;}
    private void OnDestroy(){Release();foreach(var sp in frames)if(sp!=null)Destroy(sp);foreach(var tex in textures)if(tex!=null)Destroy(tex);}
}
}
