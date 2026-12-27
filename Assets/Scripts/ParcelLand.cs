using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;

// One metre per integer cell, lower corner inclusive. Numbers are save IDs.
internal enum Piece : byte {
    Empty, Grass, Earth, Rock, Sand, Chalk, Paving, RedBrick, BlueBrick,
    Cedar, Birch, Walnut, Whitewash, GreenTile, RoseTile, Hedge, Glow,
    Stairs, Roof, Window, Fence, Gate, Lantern, Bench, Desk,
    Bed, Wheat, Carrot, Pumpkin, Berry, Water, Tulip, Daisy,
    Pine, Peach, Pear, Hare, Deer, Fox, Finch, Owl,
    Cottage, Pavilion, Bridge, Pen, Garden, Grove, Tower, Gazebo
}
internal enum Make : byte { Place, Erase, Tend, Follow, Breed, Paint }
internal struct Order {
    internal Make verb;
    internal Piece kind;
    internal Cell a,b;
    internal byte turn,offset;
    internal Order(Cell p,Piece k,Make op=Make.Place,int facing=0){
        a=b=p;kind=k;verb=op;turn=(byte)facing;offset=0;
    }
}
internal readonly struct TileData : IEquatable<TileData> {
    internal readonly Piece kind;
    internal readonly byte turn,level,offset;
    internal readonly int start;
    internal TileData(Piece k,int facing=0,int status=0,int time=0,int lift=0){
        kind=k;turn=(byte)facing;level=(byte)status;start=time;offset=(byte)lift;
    }
    public bool Equals(TileData x)=>kind==x.kind && turn==x.turn && level==x.level && start==x.start && offset==x.offset;
    internal bool Animal=>kind>=Piece.Hare && kind<=Piece.Owl;
    internal bool Crop=>kind>=Piece.Wheat && kind<=Piece.Berry;
    internal bool Tree=>kind>=Piece.Pine && kind<=Piece.Pear;
    internal bool Block=>kind>0 && kind<=Piece.Glow;
    internal bool Grounded=>kind>=Piece.Bed || kind==Piece.Bench || kind==Piece.Desk;
    internal bool Tall=>kind==Piece.Gate;
    internal bool Valid=>kind<=Piece.Owl && turn<4 && offset<=99 && level<=6 && start>=0 &&
        (kind!=Piece.Empty || Equals(default)) && (offset==0 || Grounded);
    internal Vector3 Foot(Cell p)=>(Vector3)p+new Vector3(.5f,offset*.01f,.5f);
    internal int Seconds=>Tree?(kind==Piece.Pine?85:65):kind==Piece.Wheat?25:kind==Piece.Carrot?35:kind==Piece.Pumpkin?55:42;
    internal int Stage(int time){
        if(Animal)return level;
        if(!Tree && !Crop || Crop && level==0)return 0;
        return Clamp((int)((long)Max(0,time-start)*3/Seconds),0,3);
    }
}
internal sealed partial class ParcelLand {
    internal static readonly Cell Centre=new Cell(104,94,-105);
    internal static readonly Cell Port=Centre+new Cell(0,0,-9);
    internal static readonly Cell[] Sides={Cell.right,Cell.left,Cell.forward,Cell.back,Cell.up,Cell.down};
    internal static readonly string[] Titles={"空","青草","土坯","山岩","细沙","白石","青石路","红砖","黛砖",
        "杉木","桦木","胡桃木","粉墙","青瓦","绯瓦","树篱","萤石",
        "台阶","斜屋面","花窗","篱笆","双扇门","庭灯","长椅","书案",
        "耕地","金麦","胡萝卜","南瓜","红莓","水渠","郁金香","雏菊",
        "青松","桃树","梨树","雪耳兔","小鹿","赤尾狐","青羽雀","月眼鸮",
        "云间小屋","茶亭","拱桥","牧栏","菜圃","果林","望楼","花架"};
    internal static readonly int[] Colors={0,0x87b85b,0x99613d,0x7e8786,0xedd38c,0xeee1c4,0x859b9a,0xb85b45,0x52677a,
        0xb37645,0xe3ba79,0x76463c,0xffe6b7,0x387269,0xb44843,0x518447,0xffcf66,
        0xce8952,0x337a73,0x72b1b6,0xb07951,0x9a5543,0xf8b442,0x9e663f,0x845437,
        0x834829,0xeab63c,0xf88028,0xe6652c,0xdf395a,0x54bec8,0xf85b77,0xfff5e5,
        0x427755,0xff9ab8,0x98b84d,0xffeee3,0xda995a,0xee6e39,0x489dbc,0xb3a7d1,
        0xe8be78,0x86c0a0,0xe5915d,0xb37c52,0x8abd63,0xf5a8af,0x8ea4b8,0xaa96d1};
    internal static string Name(Piece k)=>Titles[(int)k];
    internal const int Limit=65536, MaxPets=96, MaxLiving=2048;
    internal const int SeedFood=8;
    internal int food=SeedFood,time,revision;
    internal bool dirty;
    internal int animals,plants;
    internal readonly Dictionary<Cell,TileData> all=new Dictionary<Cell,TileData>();
    internal readonly Dictionary<Cell,TileData> changes=new Dictionary<Cell,TileData>();
    internal readonly Dictionary<Cell,TileData> living=new Dictionary<Cell,TileData>();
    readonly Dictionary<Cell,TileData> original=new Dictionary<Cell,TileData>();
    internal event Action<Cell,TileData,TileData> Changed;
    internal static bool Inside(Cell q)=>q.x>=-3071 && q.x<=3070 && q.z>=-3071 && q.z<=3070 && q.y>=-12 && q.y<477;
    internal static bool Arrival(Cell q)=>Abs(q.x-Port.x)<=1 && Abs(q.z-Port.z)<=1 && q.y>=Port.y-1 && q.y<Port.y+4;
    internal static Cell Turn(Cell q,int facing){
        switch(facing&3){
            case 1:return new Cell(q.z,q.y,-q.x);
            case 2:return new Cell(-q.x,q.y,-q.z);
            case 3:return new Cell(-q.z,q.y,q.x);
            default:return q;
        }
    }
    internal TileData Get(Cell q)=>all.TryGetValue(q,out var v)?v:default;
    internal TileData Natural(Cell q)=>original.TryGetValue(q,out var v)?v:default;
    internal ParcelLand(){
        // The island seed is fixed across machines. Only altered cells go on disk.
        for(int x=-21;x<=21;x++)for(int z=-21;z<=21;z++){
            int n=unchecked((x*23617 ^ z*73597)*1879);
            int r=x*x+z*z+(x+z)*(x+z)/8;
            if(r>347+(n&31))continue;
            int high=(z>7 && x<7)?1+(z>11 && x<2?1:0):0;
            int depth=2+(353-r)/59+((n>>6)&1);
            for(int y=-depth;y<high;y++){
                var k=y==high-1?(r>327?Piece.Sand:Piece.Grass):y>=high-3?Piece.Earth:(n+y*17)%89==0?Piece.Glow:Piece.Rock;
                if(y==-1 && Abs(x)<=1 && Abs(z+9)<=1)k=Piece.Paving;
                original.Add(Centre+new Cell(x,y,z),new TileData(k));
            }
        }
        void Plant(int x,int y,int z,Piece kind)=>original.Add(Centre+new Cell(x,y,z),new TileData(kind));
        Plant(-11,0,-6,Piece.Peach);Plant(10,0,5,Piece.Pear);Plant(-7,2,12,Piece.Pine);
        Plant(-5,2,13,Piece.Pine);Plant(13,0,-4,Piece.Pine);Plant(-12,0,3,Piece.Pine);
        Plant(3,0,-9,Piece.Lantern);Plant(-3,0,-9,Piece.Lantern);
        for(int i=-7;i<=7;i+=2)Plant(i,0,-13,i%3==0?Piece.Tulip:Piece.Daisy);
        foreach(var item in original)Set(item.Key,item.Value);
    }
    internal void Set(Cell q,TileData v){
        var old=Get(q);
        if(old.Equals(v))return;
        if(v.kind==Piece.Empty)all.Remove(q);else all[q]=v;
        if(v.Equals(Natural(q)))changes.Remove(q);else changes[q]=v;
        if(v.Animal || v.Tree || v.Crop)living[q]=v;else living.Remove(q);
        if(old.Animal)animals--;if(v.Animal)animals++;
        if(old.Crop || old.Tree)plants--;if(v.Crop || v.Tree)plants++;
        Changed?.Invoke(q,old,v);
    }
    internal void Apply(Dictionary<Cell,TileData> patch,int stock){
        foreach(var pair in patch)Set(pair.Key,pair.Value);
        food=stock;revision++;dirty=true;
    }
    internal static void WriteCell(BinaryWriter w,Cell p){w.Write((short)p.x);w.Write((short)p.y);w.Write((short)p.z);}
    internal static Cell ReadCell(BinaryReader r)=>new Cell(r.ReadInt16(),r.ReadInt16(),r.ReadInt16());
    internal static void Write(BinaryWriter w,Cell p,TileData v){
        WriteCell(w,p);w.Write((byte)v.kind);w.Write(v.turn);w.Write(v.level);w.Write(v.offset);w.Write(v.start);
    }
    internal static void Read(BinaryReader r,out Cell q,out TileData tile){
        q=ReadCell(r);var k=(Piece)r.ReadByte();int facing=r.ReadByte(),level=r.ReadByte(),offset=r.ReadByte();
        tile=new TileData(k,facing,level,r.ReadInt32(),offset);
        if(!Inside(q) || Arrival(q) || !tile.Valid)throw new InvalidDataException("Invalid parcel");
    }
    const int Header=0x31504C4B;
    internal static int Now=>(int)(DateTime.UtcNow-new DateTime(2025,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
    internal static ParcelLand Load(string path,out string notice){
        notice=null;
        foreach(string name in new[]{path,path+".bak",path+".new"}){
            if(!File.Exists(name))continue;
            try{
                using var f=File.OpenRead(name);
                using var r=new BinaryReader(f);
                if(r.ReadInt32()!=Header)throw new InvalidDataException();
                var land=new ParcelLand{food=r.ReadInt32(),time=Now};
                int count=r.ReadInt32();
                if(count<0 || count>Limit || f.Length!=16L+14L*count || land.food<0 || land.food>99999)throw new InvalidDataException();
                for(int i=0;i<count;i++){
                    Read(r,out var q,out var v);
                    if(land.changes.ContainsKey(q))throw new InvalidDataException();
                    land.Set(q,v);
                }
                if(r.ReadInt32()!=~Header || land.animals>MaxPets || land.plants>MaxLiving)throw new InvalidDataException();
                if(name!=path){land.recovered=true;notice="已从备份恢复家园";}
                return land;
            }catch(Exception e)when(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException){
                notice="家园文件读取失败，已保留原文件";
            }
        }
        return new ParcelLand{time=Now,locked=notice!=null};
    }
    internal bool locked;
    bool recovered;
    internal bool Save(string path){
        if(!dirty)return true;
        if(locked)return false;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var f=new FileStream(path+".new",FileMode.Create,FileAccess.Write,FileShare.None))
            using(var w=new BinaryWriter(f)){
                w.Write(Header);w.Write(food);w.Write(changes.Count);
                foreach(var pair in changes)Write(w,pair.Key,pair.Value);
                w.Write(~Header);w.Flush();f.Flush(true);
            }
            if(File.Exists(path))File.Replace(path+".new",path,recovered?null:path+".bak");else File.Move(path+".new",path);
            recovered=false;
            dirty=false;return true;
        }catch(Exception e)when(e is IOException || e is UnauthorizedAccessException){return false;}
    }
}
