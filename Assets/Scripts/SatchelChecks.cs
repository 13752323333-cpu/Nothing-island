#if UNITY_EDITOR
using System;
using UnityEngine;
using I=IslandItems;
using G=PackGeometry;

// unity run . -- -executeMethod IslandGame.CheckBackpack
// This check never touches PlayerPrefs, the player's world or their inventory.
public sealed partial class IslandGame {
    public static void CheckBackpack(){
        int count=0;
        void Require(bool condition,string why){
            if(!condition)throw new InvalidOperationException("Backpack: "+why);
            count++;
        }
        var press=new PackPress();
        Require(press.Read(false,false,0)==PackKey.None,"flight without B");
        Require(press.Read(true,true,1)==PackKey.Waiting && press.Read(false,false,1.1f)==PackKey.Tap,"tap B for bag");
        Require(press.Read(true,true,2)==PackKey.Waiting && press.Read(false,true,2.12f)==PackKey.Waiting,"wait for hold");
        Require(press.Read(false,true,2.23f)==PackKey.Hold && press.Read(false,true,3)==PackKey.None,"one wheel per hold");
        Require(press.Read(false,false,4)==PackKey.None,"release cannot open bag");
        press.Read(true,true,5);press=default;
        Require(press.Read(false,true,6)==PackKey.None && press.Read(false,false,7)==PackKey.None,"cancel across contexts");
        Require(press.Read(true,false,8)==PackKey.Tap,"fast tap");
        int Total(Satchel b,int id){
            int sum=0;
            foreach(var s in b.cells)if(s.id==id)sum+=s.count;
            return sum;
        }
        void Validate(Satchel b,DewLedger data){
            var seen=new bool[I.Port+1];
            foreach(var stack in b.cells){
                if(stack.id==0){Require(stack.count==0,"empty count");continue;}
                Require(I.Valid(stack.id) && data.Owns(stack.id),"unowned item");
                Require(stack.count>0 && stack.count<=(stack.Loose?Satchel.Limit:1),"stack limit");
                Require(stack.Loose || !seen[stack.id],"duplicate reference");seen[stack.id]=true;
            }
            for(int i=0;i<4;i++)Require(Total(b,I.Herb+i)==data.Packed(i),"lost or duplicated stock");
        }
        var inherited=DewLedger.Decode("{\"story\":[1],\"chart\":4,\"garden\":[1,2],\"herbs\":[3]}");
        Require(inherited.CanCall(0) && inherited.CanCall(1) && inherited.Owns(I.Home) &&
            inherited.Owns(I.Home+1) && inherited.Packed(0)==3,"honour existing rights");
        inherited.Explore(4);
        inherited=DewLedger.Decode(JsonUtility.ToJson(inherited));
        Require(!inherited.CanCall(2),"legacy migration runs only once");
        var fresh=new DewLedger();
        var pack=fresh.OpenBag(true);
        var shops=new bool[I.Port+1];
        for(int who=0;who<7;who++)foreach(int id in VillageMarket.Stock(who)){
            Require(!shops[id] && VillageMarket.Seller(id)==who,"single seller");
            shops[id]=true;
        }
        for(int id=1;id<=I.Port;id++){
            Require(shops[id] && !fresh.Owns(id) && pack.Find(id)<0 && !pack.Pin(id,0),"no free item "+id);
            int who=VillageMarket.Seller(id),n=VillageMarket.Count(id),k=VillageMarket.Plant(id);
            int cost=VillageMarket.Price(id);
            var purse=new DewLedger{dew=cost-1};
            Require(cost>0 && n>0 && purse.Exchange(who,id,false)!=null && purse.dew==cost-1,"short purse");
            purse.dew++;
            Require(purse.Exchange((who+1)%7,id,false)!=null && purse.dew==cost,"wrong seller");
            Require(purse.Exchange(who,id,false)==null && purse.dew==0 && purse.Owns(id),"coin route "+id);
            purse=DewLedger.Decode(JsonUtility.ToJson(purse));
            Require(purse.Owns(id) && purse.OpenBag(true).Find(id)>=0,"reload "+id);
            purse.dew=cost;
            if(!I.Stackable(id))Require(purse.Exchange(who,id,false)!=null && purse.dew==cost,"duplicate");
            else{
                purse.herbs[id-I.Herb]=99;
                Require(purse.Exchange(who,id,false)!=null && purse.dew==cost,"full stack");
            }
            var raw=new DewLedger{dew=73};
            if(VillageMarket.Plan(id))raw.herbs[BuildingTrade.Second[id-41]]=1;
            for(int j=0;j<n-1;j++)Require(raw.Pick(k+4*j),"gather");
            Require(raw.Exchange(who,id,true)!=null && raw.herbs[k]==n-1,"short herbs");
            Require(raw.Pick(k+4*(n-1)) && raw.OpenBag(true).Find(I.Herb+k)<0,"wild purse separate");
            int beforePayment=raw.dew; // An outer patch awards dew when first harvested.
            Require(raw.Exchange(who,id,true)==null && raw.herbs[k]==0 && raw.dew==beforePayment &&
                raw.Owns(id) && raw.bag.Find(id)>=0,"barter "+id);
            Validate(raw.bag,raw);
        }
        var listed=new bool[I.Port+1];
        for(int page=1;page<I.Pages.Length;page++){
            Require(I.Pages[page].Length<=3,"grid height");
            foreach(var section in I.Pages[page]){
                Require(section.count<=9,"wheel capacity");
                for(int i=0;i<section.count;i++){
                    int id=section.At(i);
                    Require(!listed[id] && I.Page(id)==page && I.Name(id).Length>0,"catalogue identity");
                    listed[id]=true;
                }
            }
        }
        for(int i=1;i<=I.Port;i++)Require(listed[i],"missing catalogue entry");
        for(int id=1;id<49;id++)Require(I.Name(id)==ParcelLand.Name((Piece)id),"piece mapping");
        for(int n=6;n<=9;n++)for(int i=0;i<n;i++){
            var ray=G.Ray(i,n);
            Require(G.Sector(G.Dial+ray*G.Orbit,n)==i,"wheel direction");
            for(int side=-1;side<=1;side+=2){
                float a=(i+side*.495f)*Mathf.PI*2/n;
                var edge=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                Require(G.Sector(G.Dial+edge*(G.Inner+1),n)==i &&
                    G.Sector(G.Dial+edge*(G.Radius-1),n)==i,"wedge edges");
            }
            Require(G.Sector(G.Dial+ray*70,n)<0,"centre dead zone");
            Require(G.Sector(G.Dial+ray*600,n)<0 && G.Sector(G.Dial+ray*600,n,true)==i,"held flick");
        }
        for(int page=0;page<I.Pages.Length;page++)for(int i=0;i<Satchel.Size+27;i++){
            if(page==0 && i>=G.Library || page>0 && i>=9 && i<G.Library)continue;
            Rect r=G.Slot(i,page);
            if(r.width==0)continue;
            Require(G.Hit(r.center,page)==i && G.Hit(new Vector2(r.xMax+1,r.center.y),page)<0,"slot hit");
        }
        foreach(var screen in new[]{new Vector2(1280,720),new Vector2(1024,768),new Vector2(2560,1080),new Vector2(1600,900)}){
            // Screen coordinates have a bottom-left origin, IMGUI a top-left one.
            float scale=Mathf.Min(screen.x/1280f,screen.y/720f);
            var frame=new G.Frame(screen.x/scale,screen.y/scale);
            Vector2 Mouse(Vector2 c)=>new Vector2(c.x*scale,screen.y-c.y*scale);
            Require((frame.Box(0,0,1280,720).center*scale-screen*.5f).sqrMagnitude<.001f,"centred canvas");
            for(int i=0;i<Satchel.Size;i++){
                var point=G.ToCanvas(Mouse(frame.Slot(i).center),screen.x,screen.y);
                Require(G.Hit(point,0)==i,"scaled bag slot");
            }
            for(int n=6;n<=9;n++)for(int i=0;i<n;i++){
                var point=G.ToCanvas(Mouse(frame.origin+G.Dial+G.Ray(i,n)*G.Orbit),screen.x,screen.y);
                Require(G.Sector(point,n)==i,"scaled wheel");
            }
            Require(G.Hit(G.ToCanvas(Vector2.zero,screen.x,screen.y),0)<0,"margin");
        }
        var data=DewLedger.Decode("{\"dew\":40,\"herbs\":[99,64,33,1],\"owned\":1,\"drawings\":5}");
        var b=data.OpenBag(false);
        Require(b.At(0).id==0 && b.Find(I.Wear)>=0 && b.Find(1)<0,"legacy defaults");
        data.dew+=VillageMarket.Price(5);
        Require(data.Exchange(VillageMarket.Seller(5),5,false)==null,"buy paving");
        for(int i=0;i<6;i++){
            int id=I.Bell+i;
            data.dew+=VillageMarket.Price(id);
            Require(data.Exchange(VillageMarket.Seller(id),id,false)==null && b.Pin(id,i),"buy shortcut");
        }
        Validate(b,data);
        int first=b.Find(I.Herb);
        Require(b.At(first).count==64 && b.At(first+1).count==35,"auto stack");
        int to=Satchel.Size-1;
        Require(b.At(to).id==0,"empty inventory cell");
        Require(b.Move(first,to,32) && b.At(first).count==32 && b.At(to).count==32,"split");
        Require(!b.Move(to,0,1) && b.At(0).id==I.Bell,"reject partial swap");
        Require(b.Move(to,first,1) && b.At(first).count==33 && b.At(to).count==31,"deposit one");
        Require(b.Move(to,first+1) && b.At(to).count==2,"bounded merge");
        Require(b.QuickMove(to) && b.At(6).count==2,"quick move to hotbar");
        Require(!b.Unpin(6) && !b.Pin(I.Herb+4+1000,0),"no discard");
        Require(b.Pin(5,2) && b.Move(2,3) && b.At(3).id==5,"pin and swap");
        b.Tidy();
        Require(b.At(6).count==2 && b.At(3).id==5,"tidy must leave quick slots alone");
        Validate(b,data);
        string before=JsonUtility.ToJson(b);
        data=DewLedger.Decode(JsonUtility.ToJson(data));b=data.OpenBag(false);
        Require(JsonUtility.ToJson(b)==before && data.dew==40 && data.drawings==5,"save reload");
        Require(data.BuyDrawing(BuildingTrade.Seller[1],1,true)==null,"drawing purchase");
        int paid=data.dew;
        Require(data.BuyDrawing(BuildingTrade.Seller[1],1,false)!=null && data.dew==paid,"no repeated spend");
        b=data.OpenBag(true);Validate(b,data);
        Require(data.Exchange(VillageMarket.Seller(I.Flower),I.Flower,true)==null && data.ApplyMakeup(0),"flower trade");
        b.Sync(data,true);Validate(b,data);
        int stock=Total(b,I.Herb);
        Require(data.ApplyMakeup(0),"disable");
        b.Sync(data,true);Require(stock==Total(b,I.Herb),"no repeated recipe cost");
        Require(data.Pick(0),"harvest");b.Sync(data,true);Validate(b,data);
        data.herbs=new[]{0,0,0,0};
        for(int i=0;i<Satchel.Size;i++)b.cells[i]=new Satchel.Stack(i+1);
        data.herbs=new[]{99,99,99,99};
        b.Sync(data,true);Validate(b,data);
        for(int i=0;i<Satchel.Size;i++)b.cells[i]=new Satchel.Stack(I.Herb,2);
        b.Sync(data,true);Validate(b,data);
        b.cells=new[]{new Satchel.Stack(-1,int.MaxValue),new Satchel.Stack(I.Bell),new Satchel.Stack(I.Bell),
            new Satchel.Stack(I.Herb,-12),new Satchel.Stack(9999),new Satchel.Stack(I.Herb+1,int.MaxValue)};
        b.Sync(data,true);Validate(b,data);
        var rng=new System.Random(7341);
        for(int j=0;j<1600;j++){
            int a=rng.Next(Satchel.Size),c=rng.Next(Satchel.Size);
            switch(rng.Next(9)){
                case 0:b.Tidy();break;
                case 1:b.QuickMove(a);break;
                case 2:b.Pin(rng.Next(1,I.Port+1),a);break;
                case 3:b.Unpin(a);break;
                case 4:b.Move(a,c,1);break;
                case 5:b.Move(a,c,(b.At(a).count+1)/2);break;
                case 6:data.herbs[rng.Next(4)]=rng.Next(100);b.Sync(data,true);break;
                default:b.Move(a,c);break;
            }
            Validate(b,data);
        }
        DewChecks.Run();
        Debug.Log("SATCHEL "+count+" assertions passed, "+I.Port+" items, 1600 random interactions, old saves, 202 payment routes and reloading.");
    }
}
#endif
