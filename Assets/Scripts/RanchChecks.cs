#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cell=UnityEngine.Vector3Int;

public sealed partial class IslandGame {
    // Batch-only. No writes to PlayerPrefs or to the player's plot file.
    public static void CheckRanch(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run CheckRanch in batch mode.");
        WildlifeChecks.Run();
        AnimalChecks.Run();
        CheckBackpack();
        int checks=0;
        void Need(bool ok,string message){
            if(!ok)throw new InvalidOperationException("RANCH "+message);
            checks++;
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var probe=new GameObject("林间牧场测试");probe.SetActive(false);
        var g=probe.AddComponent<IslandGame>();
        var book=g.dew=new DewLedger{inkSeed=17};
        var life=g.wildlife=new AnimalDays(book);
        var world=g.meadow=new Meadow();
        using var bay=new HiddenCove(world.pools,world.canopy);
        using var hearth=g.hearths=new HearthMap(world);
        using var art=g.craft=new DewCraft();
        g.rain=new RainStory(false,255,0,4);
        Physics.SyncTransforms();
        var types=new HashSet<AnimalKind>();
        void Step(int island){
            life.Begin(.05f,g.p);
            life.pasture.Step(world,art,book,life,island,true);
        }
        for(int i=HiddenCove.Index;i>=0;i--){
            g.p=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
            Step(i);
            int near=0;
            var keys=new HashSet<int>();
            foreach(var a in life.nearby){
                Need(WildPasture.Resident(a.key) && keys.Add(a.key) && (a.key&7)==(int)a.kind,"identity");
                types.Add(a.kind);
                if((a.point-g.p).sqrMagnitude<24*24)near++;
            }
            Debug.Log("RANCH island "+i+" active "+keys.Count+" within 24m "+near);
            Need(near>=2 && keys.Count<=25,"landing "+i);
        }
        Need(types.Count==5,"all five species");
        var target=life.nearby[0];
        foreach(var a in life.nearby)if((a.point-g.p).sqrMagnitude<(target.point-g.p).sqrMagnitude)target=a;
        int kind=(int)target.kind,herb=DewLedger.Favorite(kind);
        Need(book.Lure(life.pasture,g.p,kind)!=null && book.lured==0,"no herbs");
        book.herbs[herb]=2;book.OpenBag(false);
        Need(book.Lure(life.pasture,g.p+Vector3.up*90,kind)!=null && book.herbs[herb]==2,"out of reach");
        var stained=DewLedger.Decode(JsonUtility.ToJson(book));
        foreach(var animal in life.nearby)stained.inkLives.Add(new DewLedger.InkFate{key=animal.key,mood=1});
        stained=DewLedger.Decode(JsonUtility.ToJson(stained));
        Need(stained.Lure(life.pasture,g.p,kind)!=null && stained.herbs[herb]==2,"needs purification");
        Need(book.Lure(life.pasture,g.p,kind)==null && book.herbs[herb]==1,"single herb");
        int id=book.lured;
        Need(book.Lure(life.pasture,g.p,kind)!=null && book.herbs[herb]==1,"one follower");
        Need(DewLedger.Decode(JsonUtility.ToJson(book)).lured==id,"follow reload");
        for(int j=0;j<240;j++)Step(0);
        target=life.Get(id,(AnimalKind)kind);
        Need((target.point-g.p).magnitude<4,"approach "+(target.point-g.p).magnitude);
        var shop=new DewLedger();
        for(int i=0;i<6;i++){
            int product=i==5?(int)Piece.Pen:(int)Piece.Hare+i;
            int vendor=VillageMarket.Seller(product);
            shop.dew=VillageMarket.Price(product)-1;
            Need(shop.Exchange(vendor,product,false)!=null && !shop.Owns(product),"poor");
            shop.dew++;
            Need(shop.Exchange(vendor,product,false)==null && shop.Owns(product) && shop.dew==0,"price");
            shop.dew=100;
            Need(shop.Exchange(vendor,product,false)!=null && shop.dew==100,"duplicate");
        }
        var land=g.privateLand=new ParcelLand{plans=shop.drawings,time=100};
        using var link=g.parcelRoom=new ParcelLink(g.room,land,g.GuestOrder,g.ParcelNotice);
        using var view=g.plots=new ParcelView(land,world.trees.wood,art,hearth,g.LeaveFurniture);
        var front=ParcelLand.Centre+Cell.right*8+Cell.back*6;
        g.p=(Vector3)front+Vector3.back*3;
        g.landscaping=g.grounded=true;
        Step(-1);
        view.Roam(0,g.p,g.p,life);
        Need(g.SettleWild()!=null && book.lured==id,"missing pen");
        Need(g.CarryOut(new Order(front,Piece.Pen),g.p)==null,"construct");
        view.Flush();
        var gate=front+Cell.up;
        Need(g.CarryOut(new Order(gate,Piece.Gate,Make.Tend),g.p)==null && g.SettleWild()!=null,"open gate");
        Need(g.CarryOut(new Order(gate,Piece.Gate,Make.Tend),g.p)==null,"close gate");
        var result=g.SettleWild();
        Need(result==null && book.lured==0 && land.animals==3 && book.Housed(id),"settle "+result);
        Need(!book.Owns((int)Piece.Hare+kind) && g.SettleWild()!=null,"no licence or second copy");
        var cell=book.nests.Find(n=>n.key==id).cell;
        void CheckAdult(AnimalDays active){
            active.Begin(.05f,g.p);
            view.Roam(1,g.p,g.p,active);
            var adult=active.Get(id,(AnimalKind)kind);
            Need(land.wildHomes.Count==1 && land.wildHomes.Contains(cell) &&
                Mathf.Abs(adult.radius-WildSize.Radius(kind))<.0001f,"adult retained in pen");
        }
        CheckAdult(life);
        var guest=new ParcelLand();
        var followed=new TileData(land.Get(cell).kind,1,1,100);
        guest.SetFromHost(cell,land.ForVisitor(cell,followed));
        Need(guest.wildHomes.Contains(cell) && guest.Get(cell).Equals(followed),"visitor size and follow");
        guest.SetFromHost(cell,default);
        Need(!guest.wildHomes.Contains(cell),"clear visitor size");
        Need(land.Recall(false,null,out _)==null && !book.Housed(id) && land.animals==2,"undo");
        Need(land.Recall(true,null,out _)==null && book.Housed(id) && land.animals==3,"redo");
        CheckAdult(life);
        land.time+=4;
        Need(g.CarryOut(new Order(cell,land.Get(cell).kind,Make.Tend),g.p)==null && land.food==7,"feed");
        Need(ReferenceEquals(target,life.Get(id,(AnimalKind)kind)),"original habits");
        var saved=DewLedger.Decode(JsonUtility.ToJson(book));
        Need(saved.Housed(id) && saved.lured==0 && saved.herbs[herb]==1,"nest reload");
        CheckAdult(new AnimalDays(saved));
        CheckAdult(life);
        g.p=world.chart.Home(0);
        Step(0);
        Need(!life.nearby.Exists(a=>a.key==id),"no duplicate");
        Need(g.CarryOut(new Order(cell,Piece.Empty,Make.Erase),(Vector3)front)==null,"release");
        Step(0);
        Need(life.nearby.Exists(a=>a.key==id) && !land.wildHomes.Contains(cell),"wild again");
        for(int r=0;r<4;r++){
            var turn=new ParcelLand{plans=shop.drawings};
            Need(turn.Plan(new Order(front,Piece.Pen,Make.Place,r),out var blueprint)==null,"rotation");
            turn.Commit(blueprint);
            Need(turn.Stall(front,id,null,out _) ==null,"rotated pen");
            Need(turn.Stall((Vector3)front+Vector3.up*25,id,null,out _)!=null,"distant pen");
            for(int n=0;n<7;n++){
                Need(turn.Stall(front,id,null,out var free)==null,"interior");
                turn.Commit(free);
            }
            Need(turn.Stall(front,id,null,out _)!=null,"full pen");
            Need(turn.Recall(false,null,out _)==null && turn.Stall(front,id,null,out _)==null,"one free space");
            turn.Set(gate+ParcelLand.Turn(Cell.left*3,r),default);
            Need(turn.Stall(front,id,null,out _)!=null,"gap in fence");
        }
        InkChecks.Clearings(world,art);
        Debug.Log("RANCH passed "+checks+" checks");
    }
}
#endif
