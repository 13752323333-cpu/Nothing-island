using System;

// The catalogue and its page order may change. Saved IDs never depend on
// page order. The first 48 match Piece, including the eight learned plans.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static class IslandItems {
    internal const int Home=49, Clear=60, Wear=61, Herb=73, Flower=77, Pet=81;
    internal const int Bell=88, Compass=89, Chart=90, Camera=91, Florist=92,
        Memories=93, Trails=94, Ink=95, Erase=96, Paint=97, Tend=98, Follow=99, Breed=100, Port=101;
    internal const int SeaHerb=102,Last=SeaHerb+DewLedger.SeaKinds-1;
    internal const int TravelPage=1, PlantsPage=2, OutfitPage=3, PetPage=4,
        BuildPage=5, FarmPage=6, PlanPage=7, HomePage=8, ToolPage=9;
    internal static readonly string[] Categories={"随身","旅具","花草","法器","伙伴","建材","田园","图纸","花园","工具"};
    internal readonly struct Section {
        internal readonly int first,count;
        internal readonly string name;
        internal Section(string name,int first,int count){
            this.name=name;this.first=first;this.count=count;
        }
        internal int At(int slot)=>slot>=0 && slot<count?first+slot:0;
    }
    // One section = one wheel. The same sections form the rows of a bag tab.
    internal static readonly Section[][] Pages={
        Array.Empty<Section>(),
        new[]{new Section("随行旅具",Bell,8)},
        new[]{new Section("花草与花露",Herb,8),new Section("海底草药",SeaHerb,DewLedger.SeaKinds)},
        new[]{new Section("手饰与发饰",Wear,6),new Section("胸针与翼饰",Wear+6,6)},
        new[]{new Section("动物伙伴",Pet,7)},
        new[]{new Section("地形",1,8),new Section("木石",9,8),new Section("构件",17,8)},
        new[]{new Section("种植",25,8),new Section("生灵",33,8)},
        new[]{new Section("整座营造",41,8)},
        new[]{new Section("花木与灯饰",Home,6),new Section("陈设与收起",Home+6,6)},
        new[]{new Section("营造工具",Erase,6)}
    };
    static readonly string[] Tools={"风铃","引路针","岛屿地图","留影机","花草笺","光种与信物","雨后篇","净墨录",
        "收回","换材质","照料","跟随","繁育","家园岛"};
    internal static bool Valid(int id)=>id>=1 && id<=Last;
    internal static bool Marine(int id)=>id>=SeaHerb && id<=Last;
    internal static bool Stackable(int id)=>id>=Herb && id<Flower || Marine(id);
    internal static int PlantItem(int type)=>type<DewLedger.Varieties?Herb+type:SeaHerb+type-DewLedger.Varieties;
    internal static int PlantType(int id)=>Marine(id)?DewLedger.Varieties+id-SeaHerb:id-Herb;
    internal static bool Terrain(int id)=>id>=1 && id<Home;
    internal static bool Garden(int id)=>id>=Home && id<Wear;
    internal static bool Construction(int id)=>Terrain(id) || id>=Erase && id<=Port;
    internal static int Page(int id){
        if(!Valid(id))return 0;
        if(id<Home)return id<25?BuildPage:id<41?FarmPage:PlanPage;
        if(id<Wear)return HomePage;
        if(id<Herb)return OutfitPage;
        if(id<Pet || Marine(id))return PlantsPage;
        if(id<Bell)return PetPage;
        return id<Erase?TravelPage:ToolPage;
    }
    internal static string Name(int id){
        if(!Valid(id))return "空位";
        if(id<Home)return ParcelLand.Name((Piece)id);
        if(id<Wear)return id==Clear?"收起摆件":DewLedger.Furniture[id-Home+1];
        if(id<Herb)return DewLedger.Clothes[id-Wear];
        if(Stackable(id))return DewLedger.HerbName(PlantType(id));
        if(id<Pet)return DewLedger.Rouge[id-Flower];
        if(id<Bell)return DewLedger.Animals[id-Pet];
        return Tools[id-Bell];
    }
    internal static int Furniture(int id)=>id==Clear?0:id-Home+1;
}

internal sealed partial class DewLedger {
    public Satchel bag;
    internal Satchel OpenBag(bool building){
        bag??=new Satchel();
        bag.Sync(this,building);
        return bag;
    }
}

[Serializable]
internal sealed class Satchel {
    internal const int Hot=9,Size=36,Limit=64;
    [Serializable]
    internal struct Stack {
        public int id,count;
        internal Stack(int id,int count=1){this.id=id;this.count=count;}
        internal bool Loose=>IslandItems.Stackable(id);
    }
    public Stack[] cells;
    public int seenDress;
    [NonSerialized] DewLedger owner;
    internal static bool InRange(int i)=>i>=0 && i<Size;
    internal Stack At(int i)=>InRange(i)?cells[i]:default;
    internal int Find(int id){
        for(int i=0;i<Size;i++)if(cells[i].id==id)return i;
        return -1;
    }
    int Vacancy(int from,int to){
        for(int i=from;i<to;i++)if(cells[i].id==0)return i;
        return -1;
    }
    int Free(){
        int i=Vacancy(Hot,Size);
        return i>=0?i:Vacancy(0,Hot);
    }
    // A catalogue shortcut can always be pinned again. Never throw away a
    // harvested plant, even if every slot has been filled with split stacks.
    int MakeRoom(){
        int open=Free();
        if(open>=0)return open;
        for(int j=Size-1;j>0;j--){
            if(!cells[j].Loose)continue;
            for(int i=0;i<j;i++){
                if(cells[i].id!=cells[j].id || cells[i].count+cells[j].count>Limit)continue;
                cells[i].count+=cells[j].count;cells[j]=default;return j;
            }
        }
        for(int i=Size-1;i>=0;i--)if(!cells[i].Loose)return i;
        throw new InvalidOperationException("花草数量超过存档上限");
    }
    internal void Sync(DewLedger ledger,bool canBuild){
        owner=ledger;
        if(cells==null || cells.Length==0){
            cells=new Stack[Size];
        }else if(cells.Length!=Size)Array.Resize(ref cells,Size);
        for(int i=0;i<Size;i++){
            int id=cells[i].id;
            if(!ledger.Owns(id) || cells[i].Loose && cells[i].count<=0){cells[i]=default;continue;}
            if(cells[i].Loose)cells[i].count=Math.Min(cells[i].count,Limit);
            else if(Find(id)!=i)cells[i]=default;
            else cells[i].count=1;
        }
        for(int type=0;type<DewLedger.PlantKinds;type++){
            int id=IslandItems.PlantItem(type),left=Math.Clamp(ledger.Packed(type),0,99);
            // Spend from the back before touching a quick slot.
            for(int i=0;i<Size;i++)if(cells[i].id==id){
                int kept=Math.Min(left,cells[i].count);
                cells[i]=kept>0?new Stack(id,kept):default;
                left-=kept;
            }
        }
        for(int type=0;type<DewLedger.PlantKinds;type++){
            int id=IslandItems.PlantItem(type),left=Math.Clamp(ledger.Packed(type),0,99);
            for(int i=0;i<Size;i++)if(cells[i].id==id)left-=cells[i].count;
            for(int i=0;i<Size && left>0;i++)if(cells[i].id==id){
                int added=Math.Min(Limit-cells[i].count,left);
                cells[i].count+=added;left-=added;
            }
            while(left>0){
                int amount=Math.Min(left,Limit);
                cells[MakeRoom()]=new Stack(id,amount);left-=amount;
            }
        }
        // Older saves may not yet have shortcuts for acquired jewelry.
        int unlocked=(ledger.owned&4095)|((ledger.pigments&15)<<12);
        for(int i=0;i<16;i++)if((unlocked&~seenDress&(1<<i))!=0){
            int id=i<12?IslandItems.Wear+i:IslandItems.Flower+i-12;
            int slot=Vacancy(Hot,Size);
            if(slot>=0 && Find(id)<0)cells[slot]=new Stack(id);
        }
        seenDress=unlocked;
    }
    internal void Receive(int id){
        if(Find(id)>=0 || !owner.Owns(id))return;
        int slot=Free();
        if(slot>=0)cells[slot]=new Stack(id);
    }
    internal bool Move(int from,int to,int amount=int.MaxValue){
        if(!InRange(from) || !InRange(to) || from==to || amount<=0)return false;
        var src=cells[from];var dst=cells[to];
        if(src.id==0)return false;
        if(dst.id!=0 && dst.id!=src.id){
            if(amount<src.count)return false;
            cells[to]=src;cells[from]=dst;return true;
        }
        int n=Math.Min(Math.Min(amount,src.count),(src.Loose?Limit:1)-dst.count);
        if(n<=0)return false;
        cells[to]=new Stack(src.id,dst.count+n);
        cells[from]=src.count==n?default:new Stack(src.id,src.count-n);
        return true;
    }
    internal bool QuickMove(int from){
        var item=At(from);
        if(item.id==0)return false;
        int a=from<Hot?Hot:0,b=from<Hot?Size:Hot;
        bool moved=false;
        if(item.Loose)for(int i=a;i<b && cells[from].id!=0;i++)
            if(cells[i].id==item.id)moved|=Move(from,i);
        if(cells[from].id!=0)moved|=Move(from,Vacancy(a,b));
        return moved;
    }
    internal bool Pin(int id,int dest){
        if(!InRange(dest) || owner==null || !owner.Owns(id))return false;
        if(cells[dest].id==id)return true;
        int from=Find(id);
        if(from>=0)return Move(from,dest);
        if(IslandItems.Stackable(id))return false;
        if(cells[dest].id!=0){
            int space=Free();
            if(space>=0)cells[space]=cells[dest];
            else if(cells[dest].Loose)return false;
        }
        cells[dest]=new Stack(id);return true;
    }
    internal bool Unpin(int i){
        if(At(i).id==0 || cells[i].Loose)return false;
        cells[i]=default;return true;
    }
    internal void Tidy(){
        // The nine quick slots stay exactly where their owner put them.
        int next=Hot;
        for(int id=1;id<=IslandItems.Last;id++){
            for(int i=next;i<Size;i++)if(cells[i].id==id){
                if(next>Hot && cells[next-1].id==id)Move(i,next-1);
                if(cells[i].id==0)continue;
                if(next!=i)Move(i,next);
                next++;
            }
        }
    }
}
