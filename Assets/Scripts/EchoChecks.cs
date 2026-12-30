#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static EchoPassage;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class EchoChecks {
    static void Need(bool ok,string message){
        if(!ok)throw new InvalidOperationException("Echo: "+message);
    }
    static void Gifts(){
        long monday=3129*Week-3*86400;
        Need(Cycle(monday-1)==3128 && Cycle(monday)==3129 && Cycle(monday+Week-1)==3129,"Monday boundary");
        Need(NextMonday(3129)==monday+Week && Cycle(NextMonday(3129))==3130,"weekly recommendation clock");
        var legacy=JsonUtility.FromJson<DewLedger>("{\"dew\":31}");
        legacy.ValidateVaults();
        Need(legacy.vaultMask==0 && legacy.vaultWeek==0 && legacy.dew==31,"legacy ledger");
        for(long w=3129;w<3129+Count;w++){
            int id=Featured(w);
            Need(legacy.CompleteVault(id,w)==27 && legacy.CompleteVault(id,w)==0,"once per week "+id);
            legacy=JsonUtility.FromJson<DewLedger>(JsonUtility.ToJson(legacy));
            legacy.ValidateVaults();
            Need(legacy.VaultCount==w-3128 && legacy.VaultClear(id) && legacy.VaultValue(id,w)==0,"reload "+id);
        }
        Need(legacy.vaultMask==(1<<Count)-1 && legacy.dew==31+27*Count,"whole atlas");
        Need(legacy.CompleteVault(Featured(3129),3129)==0,"backward clock");
        Need(legacy.CompleteVault(Featured(3521),3521)==9,"one reprise after skipped weeks");
        var rich=new DewLedger{dew=999998};
        var route=new EchoPassage(0,3136);
        for(int i=0;i<Chambers;i++)route.Attune(route.stones[route.Answer(i)],rich);
        Need(route.Attune(route.stones[Heart],rich)==Result.Full && !route.Done && !rich.VaultClear(0),"wallet cap");
        rich.dew-=30;
        Need(route.Attune(route.stones[Heart],rich)==Result.Bloom && route.Done,"retry after cap");
        Need(route.Attune(route.stones[Heart],rich)==Result.Distant,"no repeat interaction");
    }
    static long Rotation(int id,int turn){
        long w=Count*230;
        while(Featured(w)!=id)w++;
        return w+turn*Count;
    }
    static void Orders(){
        var seen=new System.Collections.Generic.HashSet<int>();
        for(int id=0;id<Count;id++){
            long w=Rotation(id,0);
            var first=new EchoPassage(id,w);
            var same=new EchoPassage(id,w+1,true);
            var encore=new EchoPassage(id,w,true);
            var later=new EchoPassage(id,w+Count,true);
            int code=0;
            for(int i=0;i<Chambers;i++){
                int a=first.Answer(i),b=encore.Answer(i),c=later.Answer(i);
                Need(same.Answer(i)==a && a!=b && b!=c && c!=a,"different weekly notes "+id);
                Need(first.Mark(a)==encore.Mark(a) && first.stones[a]==encore.stones[a],"fixed lamp "+id);
                code=code*3+a%3;
            }
            Need(seen.Add(code),"duplicate path "+id);
        }
    }
    // Walk to the threshold on the ordinary controller. A player looking
    // down the aisle should be able to count all three dials side by side.
    static void Inspect(EchoPilot pilot,Camera camera,int hall,float dt){
        var plan=pilot.plan;
        var dir=plan.Ground(0,Depth(hall))-pilot.Local;
        pilot.yaw=Atan2(dir.x,dir.z)*Rad2Deg;
        pilot.pitch=7.5f;
        for(float t=0;t<.65f;t+=dt)pilot.Frame(camera,dt);
        var eye=camera.transform.position;
        Vector3 Project(Vector3 p)=>camera.WorldToViewportPoint(p+EchoGrotto.Origin);
        var head=Project(pilot.Local+Vector3.up*1.47f);
        Need(head.z>.73f && head.x>.16f && head.x<.56f && head.y>.18f && head.y<.81f,
            "framing "+plan.id+" "+hall+" "+head);
        for(int j=0;j<3 && hall<Chambers;j++){
            int id=hall*3+j;
            var center=plan.stones[id]+Vector3.up*2.37f;
            var dial=Project(center);
            var side=Project(center+Vector3.right*.82f);
            var width=Abs(side.x-dial.x);
            float d=Abs(dial.x-head.x);
            bool clear=dial.x-width>.032f && dial.x+width<.968f &&
                       dial.y>.12f && dial.y<.865f && dial.z>0 && d>width+.044f;
            Need(clear,$"DIAL missed {plan.id} {id} head {head:F3} dial {dial:F3} w {width:F3}");
            Need(!Physics.Linecast(eye,EchoGrotto.Origin+center,IslandContact.Obstacles,
                QueryTriggerInteraction.Ignore),"occluded lamp "+plan.id+" "+id);
        }
    }
    static int moves;
    static float Cruise(EchoGrotto room,IslandPools pools,int hz,bool reprise){
        var plan=room.plan;
        var pilot=new EchoPilot(room,pools);
        var camera=new GameObject("Cave view").AddComponent<Camera>();
        camera.enabled=false;camera.aspect=16f/9;
        camera.transform.SetParent(room.Owner.transform,false);
        var book=new DewLedger();
        if(reprise)book.vaultMask=1<<plan.id;
        float dt=1f/hz,length=0;
        void Go(float lateral,float z,float slack){
            var target=plan.Ground(lateral,z);
            for(int frame=0;frame<hz*12;frame++){
                var p=pilot.Local;
                Vector3 q=target-p;q.y=0;
                if(q.sqrMagnitude<slack*slack)return;
                var dir=Vector3.ClampMagnitude(q*5.3f,9.5f);
                pilot.Move(dir,0,dt);moves++;
                float step=Vector3.Distance(p,pilot.Local);
                Need(step<.86f,"cut through wall "+plan.id+" "+p);
                length+=step;
            }
            Need(false,"stalled "+plan.id+" hall "+plan.Stage+" at "+pilot.Local+" heading to "+target);
        }
        for(int i=0;i<Chambers+1;i++){
            float z=Depth(i);
            for(float walk=pilot.Local.z+4;walk<z-10;walk+=4)Go(0,walk,.74f);
            Go(0,z-10,.53f);
            Inspect(pilot,camera,i,dt);
            Need(plan.Attune(pilot.Local,book)==Result.Distant,"remote trigger");
            int right=plan.Answer(i);
            if(i<Chambers){
                int wrong=i*3+((right%3+1)%3);
                Need(plan.Attune(plan.stones[wrong],book)==Result.Listen && plan.Stage==i,"wrong lamp "+i);
                Need(plan.Mark(right)==plan.Wanted(i),"constellation "+i);
            }
            var lamp=plan.stones[right];
            Go(lamp.x-plan.Spine(lamp.z),lamp.z,right==Heart?3.19f:2.69f);
            Need(plan.Nearest(pilot.Local)==right,"nearest "+right);
            Need(plan.Nearest(lamp+Vector3.up*4.12f+Vector3.back*3.37f)==right,"high glide "+right);
            Need(plan.Nearest(lamp+Vector3.back*4.11f)<0,"out of range "+right);
            Need(plan.Attune(pilot.Local,book)==(i<Chambers?Result.Lit:Result.Bloom),"resonance "+right);
            room.Step(i*7,.14f);
            if(i<Chambers){
                int sign=right%3==0?-1:1;
                Go(sign*3.54f,z+1,.47f);
                Go(sign*3.34f,z+8,.46f);
                Go(0,z+12,.54f);
            }
        }
        Need(plan.Done && book.VaultClear(plan.id) && book.dew==plan.Award && book.dew==(reprise?WeeklyGift:FirstGift+WeeklyGift),"reward "+plan.id);
        return length;
    }
    public static void Wind(){
        EchoReview.Setup();
        var pools=EchoReview.Pools();
        int flights=0;
        float farthest=0;
        for(int id=0;id<Count;id++){
            Need(!new EchoPassage(id,3129).HasWind && new EchoPassage(id,3129,true).HasWind,"return entrance");
            var plan=new EchoPassage(id,3129,openWind:true);
            var book=new DewLedger();
            using var room=new EchoGrotto(plan);
            var pilot=new EchoPilot(room,pools);
            for(int stage=0;stage<=Chambers;stage++){
                Need(plan.HasWind && plan.InWind(plan.WindEye-Vector3.up) &&
                    !plan.InWind(plan.WindEye-Vector3.up+Vector3.left*2) &&
                    !plan.InWind(plan.Ground(0,plan.WindDoor)),"ring reach");
                foreach(int hz in new[]{24,60,120}){
                    float dt=1f/hz;
                    void Launch(){
                        pilot.Reset();
                        pilot.motor.Reset(EchoGrotto.Origin+plan.Ground(0,plan.WindDoor-3));
                        for(int k=0;k<hz*.86f;k++)pilot.Move(Vector3.zero,1,dt);
                        var gate=plan.WindEye;
                        for(int i=0;i<hz && !pilot.Drifting;i++){
                            var towards=gate-pilot.Local;towards.y=0;
                            pilot.Move(towards.normalized*9.5f,0,dt,true);
                        }
                        Need(pilot.Drifting,"catch "+id+" "+stage+" "+hz+" at "+pilot.Local+" for "+gate);
                    }
                    if(hz==60){
                        Launch();pilot.Move(Vector3.zero,0,dt);
                        Need(!pilot.Drifting,"let go");
                        Launch();pilot.Move(Vector3.zero,-1,dt,true);
                        Need(!pilot.Drifting,"descend");
                    }
                    Launch();
                    int moves=0;
                    float best=0;
                    while(pilot.Drifting && moves++<hz*3){
                        var before=pilot.Local;
                        pilot.Move(Vector3.zero,0,dt,true);
                        float distance=Vector3.Distance(pilot.Local,before);
                        farthest=Max(farthest,distance);
                        Need(distance<20*dt,"capsule jump");
                        Need(Abs(pilot.Local.x-plan.Spine(pilot.Local.z))<plan.Radius(pilot.Local.z)-1,"left tunnel");
                        best=Max(best,distance/dt);
                    }
                    Need(!pilot.Drifting && best>12 && Abs(pilot.Local.z-plan.WindEnd)<1 &&
                        plan.Nearest(pilot.Local)<0 && plan.Stage==stage && book.dew==0,
                        "glide exit "+id+" "+stage+" "+hz+" at "+pilot.Local);
                    flights++;
                }
                Need(plan.Attune(plan.stones[plan.Answer(stage)],book)==
                    (stage==Chambers?Result.Bloom:Result.Lit),"attune after travel");
                room.Step(stage,.15f);
            }
            Need(!plan.HasWind && plan.Done && book.dew==plan.Award,"wind after bloom");
        }
        Debug.Log($"PASS echo wind: {flights} flights, {Count*4*2} voluntary exits, maximum step {farthest:F3} m.");
    }
    public static void Run(){
        EchoReview.Setup();
        Gifts();Orders();
        moves=0;
        var pools=EchoReview.Pools();
        float total=0;int flights=0;
        for(int id=0;id<Count;id++)for(int variant=0;variant<3;variant++){
            bool reprise=variant>0;
            var build=System.Diagnostics.Stopwatch.StartNew();
            var plan=new EchoPassage(id,Rotation(id,Max(0,variant-1)),reprise);
            using(var room=new EchoGrotto(plan)){
                build.Stop();
                Need(room.Triangles<270000 && room.Hulls<25000,"budget "+id);
                int rate=(id+variant)%3;
                int hz=rate==0?24:rate==1?60:120;
                total+=Cruise(room,pools,hz,reprise);flights++;
                var pilot=new EchoPilot(room,pools);
                for(int k=0;k<185;k++)pilot.Move(Vector3.forward*9.5f,1,1f/30);
                Need(pilot.Local.z<=End-1.96f && pilot.Local.y<plan.Rise(pilot.Local.z)+4.7f,"exit wall");
                Debug.Log($"ECHO {id} build {build.Elapsed.TotalMilliseconds:F1}ms, {room.Triangles} triangles, {room.Hulls} collision faces, {hz}Hz");
            }
            Physics.SyncTransforms();
            Need(!Physics.CheckSphere(EchoGrotto.Origin,300,1<<IslandContact.Layer),"leftover collision "+id);
        }
        Debug.Log($"ECHO PASS {flights} full flights, {total:F1}m, {moves} capsule steps, {flights*Chambers} wrong attempts and {flights} blooms. {flights*Heart} lamp views. Weekly rewards, cap, save and rollback checked.");
    }
}
#endif
