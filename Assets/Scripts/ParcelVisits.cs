#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;

public sealed partial class IslandGame {
    public static void CheckVillageHomes(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var test=new GameObject("岛民住处验证");test.SetActive(false);
        var g=test.AddComponent<IslandGame>();
        g.meadow=new Meadow();
        g.cove=new HiddenCove(g.meadow.pools,g.meadow.canopy);
        g.motor=new SpiritMotor(new GameObject("院子试走").transform,g.meadow.pools);
        g.self=new Spirit(g.meadow,false);
        using var relics=new Keepsakes(g.meadow,g.deep);
        g.hearths=new HearthMap(g.meadow);
        g.kin=new ShoreKin();g.villagers=new IslandFolk();
        g.privateLand=new ParcelLand{time=ParcelLand.Now};
        int passed=0;
        for(int i=0;i<7;i++){
            var h=g.hearths.addresses[i];
            void Test(bool ok,string detail){
                if(!ok)throw new InvalidOperationException("Village homes "+i+" "+detail);
                passed++;
            }
            g.current=i;g.rain=new RainStory(false,(1<<i)-1);
            g.kin.Bind(g.meadow,i,g.rain);
            relics.Step(h.center,0,false);
            Physics.SyncTransforms();
            var folk=g.villagers;folk.Bind(g.meadow,g.kin,i);
            var worker=folk.Actor;
            Test(worker!=null,"work missing");
            Test(h.origin && h.items.Count==4 && h.name.Contains(IslandFolk.Names[i]),"initial ownership");
            Test(g.hearths.InYard(new Bounds(h.center,Vector3.one)),"yard protection");
            foreach(var light in g.meadow.chart.seeds){
                var local=h.origin.InverseTransformPoint(light.P);
                Test(Mathf.Abs(local.x)>3.64f || local.z< -2.83f || local.z>2.95f,"light inside a room");
            }
            if(i==2){
                var seed=g.meadow.chart.seeds[6].P;
                var approach=g.motor.Reset(h.At(new Vector3(1.18f,0,-3.19f)));
                Test((approach+Vector3.up-seed).sqrMagnitude<2.65f,"porch pickup");
                Test(!Physics.CheckSphere(seed-Vector3.up*.18f,.615f,IslandContact.Obstacles,
                    QueryTriggerInteraction.Ignore),"light lacks room to drift");
            }
            // Probe the actual exterior mesh. Work stays to the left of
            // the clear aisle. A ring should block at its rim, not in mid-air.
            var walls=h.origin.GetComponent<Collider>();
            bool Exterior(float x,float y,float z,Vector3 dir,float range)=>
                walls.Raycast(new Ray(h.At(new Vector3(x,y,z)),h.origin.TransformDirection(dir)),out _,range);
            for(int side=-1;side<=1;side+=2){
                Test(Exterior(side*2.779f,2.394f,-3.76f,Vector3.forward,.58f),"porch lamp");
                Test(Exterior(side*2.34f,.654f,4.64f,Vector3.back,.8f),"rear rail");
                Test(Exterior(side*4.222f,.37f,1.295f,Vector3.down,.39f),"stone edge");
                Test(!Exterior(side*.606f,1.11f,-5.08f,Vector3.forward,2.56f),"doorway approach");
            }
            float shelf=i switch {0 or 3=>.213f,1=>.362f,2=>.916f,4=>.943f,5=>1.526f,_=>.834f};
            Test(Exterior(-2.35f,shelf,-3.836f,Vector3.forward,.649f),"outdoor craft");
            if(i==2){
                Test(!Exterior(-2.35f,.564f,-3.836f,Vector3.forward,.656f),"life ring filled");
            }
            int shapes=worker.root.GetComponentsInChildren<Collider>().Length;
            var street=h.At(Vector3.back*3.68f);
            var path=h.At(Vector3.back*6.34f);
            var work=worker.Foot;
            folk.Address(h);
            foreach(var bystander in new[]{work,h.At(Vector3.left*3.6f),h.At(Vector3.right*3.6f),
                h.At(Vector3.up*5.1f),h.At(Vector3.forward*2.95f),path}){
                folk.Tick(bystander,.1f,.016f,true);
                Test(!folk.AtResidence && (worker.Foot-work).sqrMagnitude<.00001f,"premature move");
            }
            bool PanelAt(float x){
                var ray=new Ray(h.At(new Vector3(x,1.33f,-3.8f)),h.origin.forward);
                foreach(var door in h.doors){
                    var collider=door.GetComponent<BoxCollider>();
                    if(collider && !collider.isTrigger && collider.gameObject.layer==IslandContact.MovingLayer &&
                        collider.Raycast(ray,out _,2))return true;
                }
                return false;
            }
            g.hearths.Doors(path,null,1,null);
            Test(PanelAt(-.44f) && PanelAt(.44f) && !PanelAt(1.58f),"closed panels");
            g.hearths.Doors(path,street,1,null);
            Test(PanelAt(-1.58f) && PanelAt(1.58f) && !PanelAt(-.44f) && !PanelAt(.44f),"second traveller opens door");
            g.hearths.Doors(path,null,1,null);
            g.p=g.motor.Reset(path);
            for(int j=0;j<40;j++)g.p=g.motor.Displace(h.origin.forward*.067f-Vector3.up*.045f);
            Test(h.origin.InverseTransformPoint(g.p).z> -4.16f,"walk to porch "+h.origin.InverseTransformPoint(g.p));
            g.p=g.motor.Reset(street);
            Test(Mathf.Abs(g.p.y-h.center.y)<.09f,"porch "+g.p);
            folk.Tick(g.p,.2f,.016f,true);
            Test(!folk.AtResidence,"porch must not summon a working resident");
            folk.MoveToAddress(true);
            Test(folk.AtResidence && folk.Actor==worker,"owner arrives");
            g.hearths.Doors(g.p,null,1,null);
            foreach(var door in h.doors){
                var frame=door.GetComponent<BoxCollider>();
                var centre=h.origin.InverseTransformPoint(frame.bounds.center);
                Test(centre.z< -2.1f && Mathf.Abs(centre.x)>1.5f,"panel swings through the room");
            }
            for(int j=0;j<48;j++){
                g.p=g.motor.Displace(h.origin.forward*.07f-Vector3.up*.035f);
                folk.Tick(g.p,j/30f,1f/30,true);
                g.hearths.Doors(g.p,null,.033f,null);
            }
            Test(h.origin.InverseTransformPoint(g.p).z>-.79f,"entry "+g.p);
            Test(folk.CanSpeak && folk.Choose(IslandFolk.Choice.Next,g.rain),"speak inside "+g.p+" "+worker.Foot);
            Test(!g.CanBuyPlan,"early trade");
            var first=folk.Line;
            var homeQuestion=folk.Ask;
            int snapshot=g.rain.Snapshot;
            foreach(var action in new[]{IslandFolk.Choice.Guide,IslandFolk.Choice.Next,IslandFolk.Choice.Next}){
                var before=folk.Line;
                Test(folk.Choose(action,g.rain) && !string.IsNullOrWhiteSpace(folk.Line) && folk.Line!=before &&
                    folk.Line.Length<=44 && snapshot==g.rain.Snapshot,"visit dialogue "+action);
            }
            Test(folk.Showing==IslandFolk.Page.Memory,"shelf story");
            g.rain=new RainStory(false,255,0,4);
            folk.Close();
            g.rain.FinishHome();
            Test(folk.Choose(IslandFolk.Choice.Next,g.rain) && folk.Ask==homeQuestion && folk.Line!=first,
                "house revisit");
            Test(g.CanBuyPlan && BuildingTrade.Stock(i)>=0,"trade after story");
            g.VisitAddress(i);
            Test(!folk.AtResidence && !folk.Speaking,"back to work");
            folk.Tick(g.p,5,.033f,true);
            Test(folk.CanSpeak && folk.Choose(IslandFolk.Choice.Next,g.rain),"talk at work "+g.p+" "+worker.Foot);
            Test(folk.Ask!=homeQuestion && folk.Line!=first,"workshop story");
            g.VisitAddress(i);
            Test(folk.AtResidence && Vector3.Distance(g.p,street)<.15f,"visit");
            Test(worker.root.GetComponentsInChildren<Collider>().Length==shapes,"duplicate colliders");
            folk.LeaveAddress();folk.Bind(g.meadow,g.kin,-1);
        }
        Debug.Log("Village homes: "+passed+" passed, 7 original addresses, conversation, workshop, trade and visits.");
        g.villagers.Dispose();g.kin.Dispose();g.hearths.Dispose();
    }
}
#endif
