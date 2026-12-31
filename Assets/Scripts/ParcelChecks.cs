#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cell=UnityEngine.Vector3Int;
using K=Piece;

// Run in a clean Unity batch process. The test never opens a user's save.
public sealed partial class IslandGame {
    public static void CheckParcels(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run CheckParcels in batch mode.");
        int count=0;
        void Require(bool ok,string why){
            if(!ok)throw new InvalidOperationException("Parcel checks: "+why);
            count++;
        }
        Require(!new RainStory().Wander && new RainStory(false,1).Wander,"mist unlocks a parcel");
        Require(!FlightRules.Free(new RainStory(false,1)),"plot before high flight");
        foreach(int snapshot in new[]{255,383})Require(FlightRules.Free(new RainStory(false,snapshot,0,4)),"old epilogue");
        var world=new ParcelLand{time=111};
        // Check the same drawing path used by the inventory and placed pieces.
        // A boundary has two triangles, independent of the decorative geometry.
        for(int id=1;id<=(int)K.Desk;id++){
            var v=new TileData((K)id);
            var model=new ForestMesh(17,ForestMesh.Detail.Distant);
            ParcelArt.Draw(model,world,Cell.zero,v,Vector3.zero);
            Require(model.VertexCount>24,"missing shaped material "+v.kind);
            if(!v.Block)continue;
            Require(model.CollisionFaces==12,"single contact "+v.kind);
            var edge=new Cell(7,10,0);
            world.all.Add(edge+Cell.right,new TileData(K.Rock));
            var joined=new ForestMesh(17,ForestMesh.Detail.Distant);
            ParcelArt.Draw(joined,world,edge,v,Vector3.zero);
            Require(joined.CollisionFaces==10,"hidden seam "+v.kind);
            world.all.Remove(edge+Cell.right);
        }
        for(int turn=0;turn<2;turn++){
            var q=new Cell(8,16,8);
            var d=turn==0?Cell.forward:Cell.right;
            var cap=new TileData(K.GreenTile);
            var left=q+Cell.down-d;var right=q+Cell.down+d;
            world.all.Add(left,new TileData(K.Roof,turn));
            world.all.Add(right,new TileData(K.Roof,turn+2));
            var ridge=new ForestMesh(1,ForestMesh.Detail.Distant);
            ParcelArt.Draw(ridge,world,q,cap,q);
            Require(ridge.CollisionFaces>12,"pitched ridge "+turn);
            world.all.Remove(right);
            var loose=new ForestMesh(1,ForestMesh.Detail.Distant);
            ParcelArt.Draw(loose,world,q,cap,q);
            Require(loose.CollisionFaces==12,"detached ridge "+turn);
            world.all.Remove(left);
        }
        var ledger=new DewLedger();
        var denied=world.Plan(new Order(ParcelLand.Centre,K.Cottage),out _);
        Require(denied!=null,"free blueprint");
        Require(ledger.BuyDrawing(6,0,false)!=null && ledger.drawings==0,"no free purchase");
        ledger.dew=120;
        Require(ledger.BuyDrawing(6,0,true)!=null && ledger.dew==120,"missing plants");
        for(int i=0;i<4;i++)ledger.herbs[i]=30;
        for(int i=0;i<8;i++){
            int seller=BuildingTrade.Seller[i],cost=BuildingTrade.Price[i],before=ledger.dew;
            Require(ledger.BuyDrawing((seller+1)%7,i,false)!=null && ledger.dew==before,"seller");
            Require(ledger.BuyDrawing(seller,i,true)!=null && ledger.dew==before &&
                System.Array.TrueForAll(ledger.herbs,n=>n==30),"medicine is not payment");
            Require(ledger.BuyDrawing(seller,i,false)==null && ledger.dew==before-cost,"pay dew");
            Require(ledger.BuyDrawing(seller,i,false)!=null && ledger.dew==before-cost,"duplicate");
            var purse=new DewLedger{dew=cost};
            Require(purse.BuyDrawing(seller,i,false)==null && purse.dew==0,"pay only dew");
        }
        world.plans=DewLedger.Decode(JsonUtility.ToJson(ledger)).drawings;
        Require(world.plans==255 && DewLedger.Decode("{}").drawings==0,"plan saves");
        var c=ParcelLand.Centre;
        string TryPlace(Order cmd){
            var error=world.Plan(cmd,out var change)??world.Check(change,cmd.verb,null);
            if(error==null)world.Commit(change);
            return error;
        }
        void Put(Cell q,K kind,Make op=Make.Place){
            var result=TryPlace(new Order(q,kind,op));
            Require(result==null,kind+" "+op+" "+q+" "+result);
        }
        Require(TryPlace(new Order(ParcelLand.Port+Cell.down,0,Make.Erase))!=null,"landing excavation");
        Require(TryPlace(new Order(c,K.Cedar){b=c+Cell.right*32})!=null,"large fill");
        for(int k=(int)K.Cottage;k<=(int)K.Gazebo;k++)for(int r=0;r<4;r++){
            var issue=TryPlace(new Order(c+Cell.up*16,(K)k,Make.Place,r));
            Require(issue==null,"blueprint "+(K)k+" rot "+r+" "+issue);
            Require(world.Recall(false,(q,v)=>true,out _)==null && world.changes.Count==0,"blueprint undo");
        }
        var pad=new Order(c+Cell.up*5,K.Paving){b=c+new Cell(7,12,7)};
        Require(TryPlace(pad)==null && world.changes.Count==512,"512 cells");
        pad.verb=Make.Paint;pad.kind=K.RoseTile;
        Require(TryPlace(pad)==null && world.Get(pad.a).kind==K.RoseTile,"replace");
        pad.verb=Make.Erase;
        Require(TryPlace(pad)==null && world.changes.Count==0,"clear");
        Require(world.Recall(false,(q,v)=>false,out _)!=null && world.changes.Count==0,"occupied undo");
        Require(world.Recall(false,(q,v)=>true,out _)==null && world.changes.Count==512,"undo");
        Require(world.Recall(true,(q,v)=>true,out _)==null && world.changes.Count==0,"redo");
        Put(c+Cell.down,K.Empty,Make.Erase);
        Put(c+Cell.down,K.Grass);
        Require(world.changes.Count==0,"regenerated grass");
        Put(c,K.Bed);Put(c,K.Wheat);
        Require(world.Get(c).level==0,"dry field");
        Put(c+Cell.right*2,K.Water);
        Require(world.Get(c).level==1,"irrigate existing");
        Put(c+Cell.right,K.Pumpkin);
        Require(world.Get(c+Cell.right).level==1,"irrigate new");
        Put(c+Cell.left,K.Peach);
        world.time+=66;
        Put(c,K.Wheat,Make.Tend);Put(c+Cell.left,K.Peach,Make.Tend);
        Require(world.food==15 && world.Get(c).kind==K.Bed,"stock");
        var hare=c+Cell.forward*3;
        Put(hare,K.Hare);Put(hare+Cell.right,K.Hare);
        for(int f=0;f<3;f++){
            world.time+=4;Put(hare,K.Hare,Make.Tend);Put(hare+Cell.right,K.Hare,Make.Tend);
        }
        world.time+=12;
        Put(hare,K.Hare,Make.Follow);Put(hare,K.Hare,Make.Breed);
        Require(world.food==7 && world.animals==3 && world.Get(hare).turn==1,"baby");
        Put(c+Cell.down*2,K.Empty,Make.Erase);
        string path=Path.GetFullPath("Temp/ParcelTest-"+Guid.NewGuid().ToString("N")+".bin");
        Require(world.Save(path),"first save");
        Put(c+Cell.forward,K.Daisy);
        Require(world.Save(path),"second save");
        var loaded=ParcelLand.Load(path,out var msg);
        Require(msg==null && loaded.changes.Count==world.changes.Count && loaded.food==world.food,"load");
        foreach(var pair in world.changes)Require(pair.Value.Equals(loaded.Get(pair.Key)),"roundtrip "+pair.Key);
        File.WriteAllBytes(path,new byte[]{1});
        loaded=ParcelLand.Load(path,out msg);
        Require(msg!=null && loaded.animals==3 && !loaded.locked && loaded.Get(c+Cell.forward).kind==0,"recover previous save");
        File.WriteAllBytes(path+".bak",new byte[]{2});
        loaded=ParcelLand.Load(path,out msg);
        Require(msg!=null && loaded.locked,"invalid save protection");

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var unit=new GameObject("营造测试");unit.SetActive(false);
        var game=unit.AddComponent<IslandGame>();
        game.meadow=new Meadow();game.cove=new HiddenCove(game.meadow.pools,game.meadow.canopy);
        game.motor=new SpiritMotor(new GameObject("营造测试 · 行走").transform,game.meadow.pools);
        game.hearths=new HearthMap(game.meadow);game.craft=new DewCraft();game.dew=new DewLedger();
        game.rain=new RainStory(false,255,0,4);
        world=game.privateLand=new ParcelLand{time=ParcelLand.Now,plans=ledger.drawings};
        game.plots=new ParcelView(world,game.meadow.trees.wood,game.craft,game.hearths,game.LeaveFurniture);
        var plot=game.plots;
        int start=game.hearths.houses.Count;
        game.p=game.motor.Reset((Vector3)ParcelLand.Port+new Vector3(.5f,.1f,.5f));
        Require(Mathf.Abs(game.p.y-c.y)<.08f,"landing "+game.p);
        Require(game.Draft(new Order(ParcelLand.Port+Cell.forward*2,K.Cedar),game.p,out _)==null,"open ground");
        Require(game.Draft(new Order(c+Cell.forward*64,K.Cedar),game.p,out _)!=null,"reach");
        var front=c-Cell.forward*2;
        void Real(Cell at,K k,Make op=Make.Place){
            string problem=game.CarryOut(new Order(at,k,op),game.p);
            Require(problem==null,"build "+k+" "+problem);
            plot.Flush();
        }
        Real(front,K.Cottage);
        Require(game.hearths.houses.Count==start+2,"bench and book");
        var gate=front+Cell.up;
        Vector3 entry=(Vector3)front+new Vector3(1,1.14f,-1.4f);
        Require(plot.Pick(new Ray(entry+Vector3.up,Vector3.forward),K.Cedar,out var door) && door.target==gate,"door picking");
        game.p=game.motor.Reset(entry,false);
        void Walk(float seconds){
            for(int i=0;i<(int)(60*seconds);i++)
                game.p=game.motor.Displace(new Vector3(0,-.045f,.067f));
        }
        Walk(.8f);
        Require(game.p.z<front.z+.1f,"closed door "+game.p);
        Real(gate,K.Gate,Make.Tend);
        Walk(.18f);
        Require(game.Draft(new Order(gate,K.Gate,Make.Tend),game.p,out _)!=null,"unsafe door close "+game.p);
        Walk(.6f);
        Require(game.p.z>front.z+2 && Mathf.Abs(game.p.y-front.y-1)<.13f,"walk inside "+game.p);
        Real(gate,K.Gate,Make.Tend);
        for(int i=start;i<game.hearths.houses.Count;i++){
            var seat=game.hearths.houses[i].items[0];
            Require(seat.volume>=0 && seat.volume<HearthBooks.Shelf.Length,"book ID");
            game.p=game.motor.Reset(seat.at);
            game.FindOffers();
            Require(game.offer==seat,"furniture "+seat.verb+" "+game.p);
        }
        Real(c+Cell.right*8+Cell.back*6,K.Pen);
        Real(c+Cell.left*8+Cell.back*4,K.Garden);
        plot.Roam(2,game.p,game.p);
        world.time+=72;plot.Flush();
        Require(world.animals==2 && world.plants>20,"farm draw");
        Debug.Log("Parcel checks: "+count+" passed, "+world.changes.Count+" placed, "+plot.Count+" chunks, two endings, 32 plans, crops, pets, contacts, save recovery.");
        plot.Dispose();
        Require(game.hearths.houses.Count==start,"detach");
        game.hearths.Dispose();game.craft.Dispose();
    }
}
#endif
