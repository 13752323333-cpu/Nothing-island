#if UNITY_EDITOR
using System;
using UnityEngine;

// Called inside ForestSmoke's additive scene. Keep this component inactive:
// no startup, controller polling loop, connection, audio or real save.
public sealed partial class IslandGame {
    public static void CheckSkiff(Meadow world,SpiritMotor rider){
        var probe=new GameObject("After rain · skiff check");
        probe.SetActive(false);
        try{
            var g=probe.AddComponent<IslandGame>();
            using var shore=new ShoreKin();
            using var craft=new DewCraft();
            g.rain=new RainStory(false,255,memory:4);
            g.ritual=new RainRitual(g.rain);
            g.meadow=world;g.motor=rider;g.kin=shore;g.craft=craft;
            g.dew=new DewLedger();
            g.dew.story[2]=3;g.tracking=2;
            craft.terrace=craft.root;
            shore.Bind(world,2,g.rain);
            Physics.SyncTransforms();
            g.current=g.home=2;
            g.CheckSkiffPassage();
            g.meadow=null;g.kin=null;g.dew=null;
        }finally{
            UnityEngine.Object.DestroyImmediate(probe);
        }
    }
    void CheckSkiffPassage(){
        void Need(bool ok,string label){
            if(!ok)throw new InvalidOperationException("Skiff: "+label);
        }
        var lake=Spring(2);
        var center=lake+Vector3.up*DewSkiff.Seat;
        const int mask=IslandContact.Obstacles;
        var boat=skiff=new DewSkiff(craft);
        for(int i=0;i<72;i++){
            Vector3 toward=Quaternion.Euler(0,5*i,0)*Vector3.forward;
            var at=lake+toward*DewSkiff.Reach;
            Need(!Physics.CheckCapsule(at+Vector3.up*.72f,at+Vector3.up*1.64f,.51f,mask),"rider "+i);
            for(int j=0;j<24;j++){
                var along=Quaternion.Euler(0,15*j,0)*Vector3.forward;
                var q=at+Vector3.up*.42f;
                Need(!Physics.CheckCapsule(q+along*1.52f,q-along*1.52f,.53f,mask) &&
                     !Physics.CheckSphere(at+along*1.78f,.28f,mask),"gunwale "+i+"/"+j);
            }
        }
        var dock=SkiffDock;
        Need(!boat.Moor(dock,dock,null) && !boat.Moor(dock,lake,dock),"spawned around swimmer");
        Need(boat.Moor(dock,lake,null),"missing berth");
        Physics.SyncTransforms();
        bool Blocked()=>Physics.CheckBox(dock+Vector3.up*.21f,new Vector3(.45f,.22f,.45f),
            Quaternion.identity,mask,QueryTriggerInteraction.Ignore);
        Need(Blocked(),"missing solid hull");
        BoardSkiff();
        Need(!Blocked(),"riding inside a solid hull");
        LeaveSkiff();
        Need(!DewSkiff.InsideBerth(p-dock) && boat.Moor(dock,p,null),"trapped at dock");
        Need(!Physics.CheckCapsule(p+Vector3.up*.51f,p+Vector3.up*1.43f,.51f,mask),"blocked exit");
        foreach(float dt in new[]{1/144f,1/60f,1/24f,.06f}){
            BoardSkiff();
            Need(!CanReplayTrial && !DewInput() && CanOpenJournal && !Within(TaskGoal(2)),"aboard");
            hidden=true;
            Need(DewPlaying,"HUD hid the quest");
            var rider=new BreezeRoom.Pose{x=p.x,y=p.y,z=p.z,mode=2};
            Need(DewSkiff.Aboard(rider,lake),"missing guest");
            rider.mode=1;
            Need(!DewSkiff.Aboard(rider,lake),"flying guest was seated");
            journalOpen=true;
            Need(!DewPlaying && JournalRoute(out _) && !CanReplayTrial,"journal");
            journalOpen=false;
            bool arrived=false;
            float t=0;
            for(int j=0;j<Mathf.CeilToInt(3.4f/dt);j++){
                t+=dt;
                p=motor.Reset(center+DewSkiff.Slide(p-center,Vector3.forward,ref velocity,dt),false);
                boat.Place(p-Vector3.up*DewSkiff.Seat,0,t,dt,true,null);
                Need((p-center).magnitude<DewSkiff.Reach+.001f && Mathf.Abs(p.y-center.y)<.001f,"bank");
                arrived|=DewPlaying && Within(TaskGoal(2));
            }
            Need(arrived && velocity.sqrMagnitude<.0001f,"missed flower or pushing into bank");
            p=center+DewSkiff.Slide(p-center,Vector3.back,ref velocity,dt);
            Need(velocity.z<0,"could not reverse");
            LeaveSkiff();
            Need(!sailing && !rest && leftSkiff && !Within(TaskGoal(2)),"disembark");
        }
        BoardSkiff();
        uiWantReturn=true;Travel(.02f);
        Need(!sailing && !uiWantReturn && current==2 && CanReplayTrial,"delayed return");
        BoardSkiff();
        uiWantCross=true;Travel(.02f);
        Need(!sailing && !uiWantCross && !rest && aloft,"delayed departure");
        Need(dew.story[2]==3 && dew.dew==0,"check granted a reward");
        Debug.Log("Skiff passed: 1728 turns, 4 crossing rates, companion pose, HUD, journal, return and departure");
    }
}
#endif
