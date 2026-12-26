#if UNITY_EDITOR
using UnityEngine;

// Exercise the real capsule without teleporting between objectives. Both
// orders matter: players can reach a game before the chapter's first meeting.
internal static class WalkChecks {
    static void Assert(bool ok,string message){
        if(!ok)throw new System.InvalidOperationException("Walk: "+message);
    }
    internal static void Check(Meadow world,SpiritMotor motor){
        FarTrailChecks.Check(world.chart,motor);
        var route=new WalkRoute();
        var sites=new Vector3[9];
        for(int i=0;i<=HiddenCove.Index;i++){
            var home=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
            for(int j=0;j<sites.Length;j++)sites[j]=ShoreKin.Locate(world,i,j,sites);
            var trial=new BreezeTrial(i,false,sites);
            trial.FitToGround(world);
            int heart=ShoreVisit.Heart(i),site=BreezeTrial.Site(i);
            foreach(bool firstGame in new[]{false,true}){
                var p=motor.Reset(home);
                float up=0;
                bool grounded=true;
                const float dt=.033f;
                void Go(Vector3 q,float radius,string label){
                    route.Hide();
                    for(int k=0;k<1400;k++){
                        if((p-q).sqrMagnitude<=radius*radius)return;
                        route.Guide(world,i,p,q);
                        if(route.Searching)continue;
                        Assert(route.Ready,"cannot find a ground route to "+i+"/"+label+" from "+p);
                        Vector3 step=Vector3.ProjectOnPlane(route.Aim-p,Vector3.up).normalized;
                        p=motor.Walk(step*6,dt,false,false,false,ref grounded,ref up);
                    }
                    Assert(false,"stuck on "+i+"/"+label+" at "+p+" heading for "+route.Aim);
                }
                FarTrailChecks.Circuit(world,i,firstGame,(at,label)=>Go(at,2.52f,label));
                p=motor.Reset(home);grounded=true;up=0;
                for(int k=0;k<2;k++){
                    int id=(k==0)==firstGame?site:heart;
                    Go(sites[id],2.4f,id.ToString());
                    if(id==site && trial.ForestRun){
                        for(int j=0;j<trial.Gates.Length;j++)
                            Go(trial.Gates[j]-Vector3.up,2.7f,"gate "+j);
                    }
                }
                var pool=i==HiddenCove.Index?world.pools.secret:null;
                foreach(var lake in world.pools.all){
                    if(lake.isle!=i || lake.shallow)continue;
                    if(pool==null || (lake.At(0,0)-p).sqrMagnitude<(pool.At(0,0)-p).sqrMagnitude)pool=lake;
                }
                Go(pool.At(0,0),1.36f,"spring");
                for(int k=0;k<45;k++)p=motor.Walk(Vector3.zero,dt,false,false,true,ref grounded,ref up);
                Assert(DeepSea.CanDive(pool,p),"submerge "+i);
                for(int k=0;k<90;k++){
                    p=motor.Walk(Vector3.zero,dt,false,true,false,ref grounded,ref up);
                    Assert(p.y<=pool.level+.13f,"escaped water by holding Space "+i);
                }
                Assert(p.y>=pool.level-.14f,"failed to surface "+i);
            }
        }
        foreach(float dt in new[]{1/144f,1/60f,1/24f,.06f}){
            // Approach the threshold from the spring. Reaching the bottom
            // of the pool alone does not clear the game's swimming flag.
            var door=world.stories.spots[0];
            for(int lane=-2;lane<=2;lane++){
                var q=motor.Reset(door+Vector3.right*(lane*.5f)+Vector3.back*9);
                bool floor=false,wet=false,walked=false;
                float rise=0;
                for(int i=0;i*dt<2.4f;i++){
                    q=motor.Walk(Vector3.forward*6,dt,false,false,false,ref floor,ref rise);
                    var water=world.pools.At(q);
                    bool dipped=water!=null && q.y<water.level+.13f;
                    wet|=dipped;
                    if(q.z>door.z-3.27f && q.z<door.z-2.41f && floor && !dipped)walked=true;
                    if(q.z>door.z-1.32f)break;
                }
                Assert(wet && walked && q.z>door.z-1.32f,"sill from water "+lane+" at "+dt);
            }
            var p=motor.Reset(world.chart.Home(0));
            float baseY=p.y,peak=0,up=0;
            bool grounded=true;
            for(int j=0;j*dt<4;j++){
                p=motor.Walk(Vector3.zero,dt,j==0 || j*dt>.22f && j*dt<.31f,true,false,ref grounded,ref up);
                peak=Mathf.Max(peak,p.y-baseY);
                if(j*dt>1.1f)Assert(Mathf.Abs(p.y-baseY)<.12f,"Space held after landing");
            }
            Assert(peak>.78f && peak<1.42f && grounded,"jump height, gravity or repeated press");
        }
        Debug.Log("Walking passed: fourteen routes, four gates, seven dives and surfaces, twenty spring approaches and four jump rates.");
    }
}
#endif
