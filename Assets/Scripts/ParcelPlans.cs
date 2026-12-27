using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;
using Block=Piece;

internal sealed partial class ParcelLand {
    internal sealed class Edit {
        internal readonly Dictionary<Cell,TileData> after=new Dictionary<Cell,TileData>(),before=new Dictionary<Cell,TileData>();
        internal int stock,was;
        internal string label;
        internal Dictionary<Cell,int> residents;
        internal void Put(Cell q,TileData v)=>after[q]=v;
    }
    readonly List<Edit> undo=new List<Edit>(),redo=new List<Edit>();
    internal bool CanUndo=>undo.Count!=0;
    internal bool CanRedo=>redo.Count!=0;
    internal bool Watered(Cell p){
        for(int j=0;j<4;j++)for(int k=1;k<=2;k++)if(Get(p+Sides[j]*k).kind==Piece.Water)return true;
        return false;
    }
    internal static bool Solid(TileData v)=>v.Block || v.kind==Piece.Fence || v.kind==Piece.Window ||
        v.kind==Piece.Stairs || v.kind==Piece.Roof || v.kind==Piece.Gate && v.level==0 || v.Tree || v.kind==Piece.Bench || v.kind==Piece.Desk;
    internal static Bounds Shape(Cell q,TileData v){
        Vector3 p=v.Foot(q);bool sideways=(v.turn&1)!=0;
        Vector3 size=new Vector3(1,1,1);
        if(v.Animal)size=new Vector3(.84f,.72f,.84f);
        else if(v.Tree)size=new Vector3(.58f,3.85f,.58f);
        else if(v.Tall){
            p+=(Vector3)Turn(Cell.right,v.turn)*.5f;
            size=new Vector3(2,2.82f,.24f);
        }else if(v.kind==Piece.Fence || v.kind==Piece.Window)size=new Vector3(1,1,.18f);
        else if(v.kind==Piece.Lantern)size=new Vector3(.56f,1.53f,.56f);
        else if(v.kind==Piece.Bench)size=new Vector3(1,.78f,.54f);
        else if(v.kind==Piece.Desk)size=new Vector3(.99f,.93f,.72f);
        else if(v.kind==Piece.Bed || v.kind==Piece.Water)size.y=.19f;
        else if(v.Crop || v.kind==Piece.Tulip || v.kind==Piece.Daisy)size.y=.66f;
        if(sideways)(size.x,size.z)=(size.z,size.x);
        return new Bounds(p+Vector3.up*size.y*.5f,size);
    }
    // The hinge occupies a two-wide opening. A sapling reserves its trunk.
    internal Cell Owner(Cell q){
        if(Get(q).kind!=0)return q;
        for(int y=0;y<4;y++){
            var test=q-y*Cell.up;
            var at=Get(test);
            if(at.Tree || y<3 && at.Tall || y==1 && at.kind==Piece.Lantern)return test;
            if(y==3)break;
            for(int i=0;i<4;i++){
                var adj=test-Sides[i];var v=Get(adj);
                if(v.Tall && Turn(Cell.right,v.turn)==Sides[i])return adj;
            }
        }
        return q;
    }
    static int Height(TileData v)=>v.Tree?4:v.Tall?3:v.kind==Piece.Lantern?2:1;
    internal string Plan(Order cmd,out Edit e){
        e=new Edit{stock=food,was=food,label="放置"+Name(cmd.kind<=Piece.Gazebo?cmd.kind:0)};
        Cell a=cmd.a,b=cmd.b;
        if(locked)return "家园只读，请先保留并检查存档";
        if(!Inside(a) || !Inside(b) || cmd.turn>=4 || cmd.offset>99 || cmd.kind>Piece.Gazebo || cmd.verb>Make.Paint)return "超出群岛边界";
        if(cmd.verb==Make.Tend || cmd.verb==Make.Follow || cmd.verb==Make.Breed)return Care(cmd,e);
        if(cmd.verb!=Make.Erase && cmd.kind==0)return "先选一件材料";
        if(cmd.kind>=Piece.Cottage && cmd.verb==Make.Place){
            int plan=(int)cmd.kind-(int)Piece.Cottage;
            if(!HasPlan(plan))return BuildingTrade.Hint(plan);
            if(a!=b)return "图纸一次搭一座";
            Pattern(cmd,e);
        }else{
            var lo=Cell.Min(a,b);var hi=Cell.Max(a,b);var size=hi-lo+Cell.one;
            if(size.x>32 || size.y>32 || size.z>32 || size.x*size.y*size.z>512)return "一次最多 512 格，单边最多 32 格";
            if(cmd.verb==Make.Erase)e.label="收回";
            if(cmd.verb==Make.Paint)e.label="换材质";
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)for(int z=lo.z;z<=hi.z;z++){
                var q=new Cell(x,y,z);
                var old=Get(q);
                if(cmd.verb==Make.Erase){
                    if(old.kind!=0)e.Put(q,default);
                }else if(cmd.verb==Make.Paint){
                    if(cmd.kind>Piece.Glow)return "选一种地块或墙面材料";
                    if(old.Block)e.Put(q,new TileData(cmd.kind,cmd.turn));
                }else{
                    var baseTile=new TileData(cmd.kind);
                    var v=new TileData(cmd.kind,baseTile.Animal?0:cmd.turn,0,baseTile.Block?0:time,baseTile.Grounded?cmd.offset:0);
                    if(v.Crop && Watered(q))v=new TileData(v.kind,cmd.turn,1,time,cmd.offset);
                    if(old.kind==Piece.Bed && v.Crop)v=new TileData(v.kind,cmd.turn,v.level,time,old.offset);
                    e.Put(q,v);
                }
            }
        }
        if(cmd.kind==Piece.Water && cmd.verb==Make.Place){
            var canals=new List<Cell>(e.after.Keys);
            foreach(var pos in canals)for(int j=0;j<4;j++)for(int k=1;k<=2;k++){
                var field=pos+Sides[j]*k;var crop=Get(field);
                if(crop.Crop && crop.level==0 && !e.after.ContainsKey(field))
                    e.Put(field,new TileData(crop.kind,crop.turn,1,time,crop.offset));
            }
        }
        return null;
    }
    string Care(Order cmd,Edit e){
        var q=cmd.a;var v=Get(q);int age=Max(0,time-v.start);
        if(cmd.b!=q || v.kind==0 || v.kind!=cmd.kind)return "物件有变化，请重新对准";
        int growth=v.Stage(time);
        if(v.Animal){
            if(cmd.verb==Make.Follow){
                int mode=v.turn==1?0:1;
                e.Put(q,new TileData(v.kind,mode,v.level,v.start,v.offset));
                e.label=Name(v.kind)+(mode==1?"会跟着岛主走":"回到小窝旁");
            }else if(cmd.verb==Make.Breed){
                if(v.level<3 || age<10)return "先养到三颗心，休息十秒再繁育";
                if(food<2)return "繁育需要两份收成";
                Cell mate=q;
                foreach(var item in living){
                    if(item.Value.kind==v.kind && item.Key!=q && item.Value.level>=3 &&
                        time-item.Value.start>=10 && (item.Key-q).sqrMagnitude<=36){mate=item.Key;break;}
                }
                if(mate==q)return "六格内还需要一只长大的同伴";
                Cell nest=q;
                for(int i=0;i<4;i++){
                    var pos=q+Sides[i];if(Get(pos).kind!=0 || !Get(pos+Cell.down).Block)continue;
                    nest=pos;break;
                }
                if(nest==q)return "在小窝旁留一格空地，下方铺好地块";
                var partner=Get(mate);
                e.Put(mate,new TileData(v.kind,partner.turn,partner.level,time,partner.offset));
                e.Put(q,new TileData(v.kind,v.turn,v.level,time,v.offset));
                e.Put(nest,new TileData(v.kind,0,0,time));
                e.stock-=2;e.label="迎来一只小"+Name(v.kind);
            }else if(v.level>=3){
                e.Put(q,new TileData(v.kind,v.turn,v.level,time,v.offset));e.label=Name(v.kind)+"靠过来蹭了蹭";
            }else{
                if(age<3)return "等它歇一会儿再喂";
                if(food<=0)return "收割麦子或摘果子，就有饲料了";
                e.stock--;e.label=Name(v.kind)+(v.level==2?"长大了":"吃饱了");
                e.Put(q,new TileData(v.kind,v.turn,v.level+1,time,v.offset));
            }
        }else if(cmd.verb!=Make.Tend)return "请对准小动物";
        else if(v.kind==Piece.Gate || v.kind==Piece.Lantern){
            e.Put(q,new TileData(v.kind,v.turn,1-v.level));
            e.label=v.Tall?(v.level==0?"推开双扇门":"合上双扇门"):(v.level==0?"熄灯":"点灯");
        }else if(v.Crop || v.Tree){
            if(growth>=3){
                if(v.kind==Piece.Pine)return "松树已长成，可用收回工具移除";
                int amount=v.Tree?4:v.kind==Piece.Pumpkin?5:3;
                if(food>99999-amount)return "粮仓已满";
                e.stock+=amount;e.label="收获"+Name(v.kind)+"   +"+amount;
                if(v.Tree)e.Put(q,new TileData(v.kind,v.turn,1,time,v.offset));
                else if(v.kind==Piece.Berry)e.Put(q,new TileData(v.kind,v.turn,Watered(q)?1:0,time,v.offset));
                else e.Put(q,new TileData(Piece.Bed,v.turn,0,0,v.offset));
            }else if(v.Crop && v.level==0){
                e.Put(q,new TileData(v.kind,v.turn,1,time,v.offset));e.label="浇透了土壤";
            }else return "还要 "+Max(1,v.Seconds-age)+" 秒";
        }else return "请选择作物、果树、动物、门或灯";
        return null;
    }
    internal string Check(Edit e,Make verb,Func<Cell,TileData,bool> clear){
        if(e.after.Count==0)return "这里没有可改动的格子";
        int total=changes.Count,pets=animals,green=plants;
        var occupied=new HashSet<Cell>();
        foreach(var item in e.after){
            Cell q=item.Key;var v=item.Value;var old=Get(q);
            if(Arrival(q))return "请给家园落脚点留出空间";
            if(!Inside(q) || !v.Valid)return "超出可建范围";
            if(verb==Make.Place && old.kind!=0 && !(old.kind==Piece.Bed && v.Crop) &&
                !(old.Crop && v.kind==old.kind && v.level==1 && old.level==0))return "已有物件，先收回或换一处";
            e.before[q]=old;
            if(changes.ContainsKey(q))total--;
            if(!v.Equals(Natural(q)))total++;
            if(v.Animal)pets++;if(old.Animal)pets--;
            if(v.Crop || v.Tree)green++;if(old.Crop || old.Tree)green--;
            if(v.kind==0){
                var above=q+Cell.up;
                if(old.Block && Get(above).Grounded && !e.after.ContainsKey(above))return "先收回上面的物件，或一起框选";
                continue;
            }
            for(int i=0;i<Height(v);i++)for(int j=0;j<(v.Tall?2:1);j++){
                var cell=q+Cell.up*i+Turn(Cell.right,v.turn)*j;
                if(!Inside(cell) || Arrival(cell) || !occupied.Add(cell))return "物件需要更多空间";
                if(cell!=q && Get(cell).kind!=0 || Owner(cell)!=cell && Owner(cell)!=q)return "门扇或树干需要留空";
            }
            if(clear!=null && (v.kind!=old.kind || v.Tall && v.level==0) && !clear(q,v))return "挡住了人或原有建筑，请挪开一点";
        }
        if(total>Limit)return "改建格数已满";
        if(pets>MaxPets)return "家园最多住 96 只小动物";
        if(green>MaxLiving)return "种植格数已满";
        return null;
    }
    // The same wild individual must return on undo/redo. The tile itself
    // remains compatible with existing plot files and visiting clients.
    internal Edit applying;
    void ApplyEdit(Edit e,bool forward){
        applying=e;
        try{Apply(forward?e.after:e.before,forward?e.stock:e.was);}
        finally{applying=null;}
    }
    internal void Commit(Edit e){
        ApplyEdit(e,true);redo.Clear();undo.Add(e);
        if(undo.Count>40)undo.RemoveAt(0);
    }
    internal string Recall(bool forward,Func<Cell,TileData,bool> clear,out Dictionary<Cell,TileData> patch){
        var src=forward?redo:undo;patch=null;
        if(src.Count==0)return forward?"没有可重做的操作":"没有可撤销的操作";
        var e=src[src.Count-1];
        var data=forward?e.after:e.before;
        foreach(var item in data)if(Solid(item.Value) && !clear(item.Key,item.Value))return "请先离开要恢复的位置";
        src.RemoveAt(src.Count-1);(forward?undo:redo).Add(e);
        patch=data;ApplyEdit(e,forward);
        return null;
    }
}
