using System.Collections.Generic;
using UnityEngine;
using Cell=UnityEngine.Vector3Int;
using I=IslandItems;

internal sealed partial class DewLedger {
    static readonly int[] favorites={1,3,0,2,1};
    internal static int Favorite(int kind)=>favorites[kind];
    internal string Lure(WildPasture pasture,Vector3 player,int kind){
        if(lured!=0)return "已有动物同行，先送入牧栏或放归";
        int id=pasture.Closest(this,player,kind,out _,out bool ink);
        if(id==0)return ink?"先净化它身上的墨，再带它同行":"附近没有这种动物，靠近一些再试";
        int type=Favorite(kind);
        if(Packed(type)<1)return "背包里还没有"+Herbs[type];
        herbs[type]--;
        bag?.Sync(this,false);
        lured=id;
        return null;
    }
}

internal sealed partial class ParcelLand {
    // Match the actual seven-by-seven enclosure, including the two-wide
    // doorway. A gate on a cottage or a broken fence is not a pen.
    bool Enclosed(Cell gate,int turn){
        for(int x=-3;x<=3;x++)for(int z=0;z<=6;z++){
            if(z==0 && (x==0 || x==1))continue;
            if(x!=3 && x!= -3 && z>0 && z<6)continue;
            if(Get(gate+Turn(new Cell(x,0,z),turn)).kind!=Piece.Fence)return false;
        }
        return true;
    }
    internal string Stall(Vector3 player,int id,System.Func<Cell,TileData,bool> clear,out Edit stall){
        stall=null;
        float best=18*18;
        string reason="走到自家完整的牧栏门口，关好门再试";
        foreach(var item in changes){
            if(item.Value.kind!=Piece.Gate || item.Value.level!=0)continue;
            Cell gate=item.Key;
            float distance=((Vector3)gate-player).sqrMagnitude;
            int turn=item.Value.turn;
            if(distance>best || !Enclosed(gate,turn))continue;
            reason="牧栏里没有空位，请腾出中间的草地或另建牧栏";
            // The inner nine spaces leave a full tile of roaming room.
            for(int i=0;i<9;i++){
                int j=(i+4)%9;
                var q=gate+Turn(new Cell(j%3-1,0,2+j/3),turn);
                if(Get(q).kind!=Piece.Empty || !Get(q-Cell.up).Block || Get(q+Cell.up).kind!=Piece.Empty)continue;
                var error=Plan(new Order(q,(Piece)((int)Piece.Hare+(id&7))),out var edit);
                if(error!=null)return error;
                error=Check(edit,Make.Place,clear);
                if(error!=null){reason=error;continue;}
                edit.residents=new Dictionary<Cell,int>{{q,id}};
                stall=edit;best=distance;break;
            }
        }
        return stall==null?reason:null;
    }
}

public sealed partial class IslandGame {
    void OpenRanch(){
        if(!CanPack)return;
        OpenPack(false);
        packMode=PackMode.Ranch;
    }
    void RanchShop(int id){
        if(dew.Owns(id)){
            if(PackLock(id)==null)area=false;
            ChooseItem(id);return;
        }
        if(id==(int)Piece.Pen && (privateLand==null || Site!=privateLand || privateLand.locked)){
            PackNote("净化雾杉岛后，在自己可营造的世界购买图纸");return;
        }
        string reason=dew.Exchange(VillageMarket.Seller(id),id,false);
        if(reason!=null){PackNote(reason);return;}
        if(privateLand!=null)privateLand.plans=dew.drawings&255;
        previewUntil=0;
        dew.Save();
        PackNote("已购入"+I.Name(id)+(CanPackBuild?"，再次点击即可安置":"，主线完成后可在家园安置"));
    }
    void RanchLure(int kind){
        if(!NearGround || swimming || deep.Active || aloft){PackNote("靠近岛上的地面再唤它");return;}
        string reason=dew.Lure(wildlife.pasture,p,kind);
        if(reason!=null){PackNote(reason);return;}
        dew.Save();
        EndPack();
        if(dewOpen)CloseDew();
        CloseParcel();
        Say(DewLedger.Animals[kind]+"闻香而来    ·    走到牧栏旁按 F6 送入栏内");
    }
    string SettleWild(){
        int id=dew.lured;
        if(id==0)return "先用一株药草引来动物";
        if(dew.StainOf(id)>=0)return "先净化它身上的墨";
        if(!CanPackBuild || Site==null)return "净化雾杉岛后，在岸上建造牧栏";
        if(parcelRoom.Guest || Site!=privateLand || Site.locked)return "请回到自己可营造的家园";
        if(!NearGround || swimming || deep.Active)return "请在牧栏附近落地";
        if(Site.animals>=ParcelLand.MaxPets)return "家园已经住满 96 只动物";
        string error=Site.Stall(p,id,ParcelClear,out var edit);
        if(error!=null)return error;
        Site.Commit(edit);
        boxStart=null;previewUntil=0;
        return null;
    }
    void RanchSettle(){
        string error=SettleWild();
        if(error!=null){PackNote(error);return;}
        KeepPlots();dew.Save();
        PackNote(privateLand.dirty?"家园存盘失败，请检查磁盘空间":"已住进牧栏    ·    营造时对准它按 E 喂食，按 T 跟随或回窝");
    }
    void ReleaseWild(){
        wildlife.pasture.Withdraw(dew.lured);
        dew.lured=0;dew.Save();PackNote("它已经回到了原来的林地");
    }
}
