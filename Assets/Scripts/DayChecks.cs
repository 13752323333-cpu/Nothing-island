#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;

public sealed partial class IslandGame {
    static int CheckRotations(){
        int checks=0;
        int[,] visits=new int[7,7];
        for(int d=0;d<14;d++){
            bool[] social=new bool[7];
            for(int slot=0;slot<4;slot++){
                var v=new DayPlan.Visit(d,slot);
                if(v.host==v.guest)throw new InvalidOperationException("Guest is host");
                visits[v.host,v.guest]++;
                social[v.host]=social[v.guest]=true;
                for(float t=v.start-DayPlan.Voyage;t<v.end+DayPlan.Voyage;t+=.25f){
                    var owner=new DayPlan.Moment(v.host,d*1440+t);
                    var friend=new DayPlan.Moment(v.guest,d*1440+t);
                    if(owner.state!=DayPlan.State.Hosting || owner.visit.guest!=v.guest ||
                       friend.visit.host!=v.host || owner.WithGuest && !friend.Abroad || v.Chat(t)!=owner.Chat)
                        throw new InvalidOperationException("Visit overlaps another duty "+d+" "+t);
                    checks++;
                }
            }
            for(int i=0;i<7;i++){
                if(!social[i])throw new InvalidOperationException("Nobody saw "+i+" on "+d);
                int hosted=DayPlan.NextHost(i,d*1440);
                if(hosted<0 || !new DayPlan.Moment(i,hosted%DayPlan.Cycle).Chat)throw new InvalidOperationException("Next host");
                for(int m=0;m<1440;m++){
                    var state=new DayPlan.Moment(i,d*1440+m);
                    if((m<300 || m>1420) && state.state!=DayPlan.State.Sleeping ||
                        m==630 && !state.OnDuty || m==930 && !state.OnDuty)
                        throw new InvalidOperationException("Shift "+i+" "+m);
                    checks++;
                }
            }
        }
        for(int i=0;i<7;i++)for(int j=0;j<7;j++){
            if(i!=j && visits[i,j]==0)throw new InvalidOperationException("Missing pair "+i+" "+j);
        }
        return checks;
    }
    public static void CheckVillageDays(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var test=new GameObject("岛民作息验证");test.SetActive(false);
        var g=test.AddComponent<IslandGame>();
        g.meadow=new Meadow();
        g.cove=new HiddenCove(g.meadow.pools,g.meadow.canopy);
        g.motor=new SpiritMotor(new GameObject("林间试走").transform,g.meadow.pools);
        g.self=new Spirit(g.meadow,false);
        using var relics=new Keepsakes(g.meadow,g.deep);
        g.hearths=new HearthMap(g.meadow);
        g.kin=new ShoreKin();g.villagers=new IslandFolk();
        int passed=CheckRotations();
        for(int i=0;i<7;i++){
            var h=g.hearths.addresses[i];
            void Test(bool ok,string detail){
                if(!ok)throw new InvalidOperationException("Village days "+i+" "+detail);
                passed++;
            }
            g.current=i;g.rain=new RainStory(false,(1<<i)-1);
            g.kin.Bind(g.meadow,i,g.rain);
            relics.Step(h.center,0,false);
            Physics.SyncTransforms();
            var folk=g.villagers;folk.Bind(g.meadow,g.kin,i);
            Test(folk.Actor!=null,"work missing");
            var work=folk.Actor.Foot;
            folk.Actor.root.gameObject.SetActive(false);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var road=new DayPath(new WalkRoute(true),g.meadow,i,h,work,0);
            timer.Stop();
            int wet=0,blocked=0,jump=0;
            string first=null;
            for(float z=0;z<road.Length;z+=.11f){
                var q=road.At(z);
                var lake=g.meadow.pools.At(q);
                if(lake!=null && q.y<lake.level)wet++;
                float y=IslandContact.Surface(q,.68f);
                if(Mathf.Abs(q.y-y)>.192f)jump++;
                q.y=y;
                if(Physics.CheckCapsule(q+Vector3.up*.794f,q+Vector3.up*1.946f,.53f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)){
                    blocked++;
                    if(first==null)first=q+"@"+z.ToString("F1");
                }
            }
            Debug.Log("Day road "+i+" clear="+road.clear+" length="+road.Length+" cost="+timer.ElapsedMilliseconds+"ms blocked="+blocked+" first="+first+" wet="+wet+" jump="+jump);
            folk.Actor.root.gameObject.SetActive(true);
            Test(road.clear && jump==0 && blocked==0 && wet==0,"impassable commute");
            var job=DayPlan.Jobs[i];
            var onlooker=h.At(new Vector3(8,0,-7));
            var actor=folk.Actor;
            float t=0;
            void Frame(float when,Vector3 eye,bool seek=false,bool seat=false,Vector3? companion=null){
                const float dt=.05f;
                t+=dt;
                folk.Live(g.meadow,h,when,t,dt,eye,companion,seat,null,0,seek);
                folk.Tick(eye,t,dt,!seat,companion);
                g.hearths.Doors(eye,companion,dt,null,folk);
            }
            void Road(float start,bool outwards){
                var previous=actor.Foot;
                float span=job.commute+5;
                bool doorOpened=false;
                for(int n=0;n<=span/(.05f*DayPlan.Rate);n++){
                    float minute=start+n*(.05f*DayPlan.Rate);
                    Frame(minute,onlooker,n==0);
                    var foot=actor.Foot;
                    var q=h.origin.InverseTransformPoint(foot);
                    if(Mathf.Abs(q.z+2.23f)<.55f && Mathf.Abs(q.x)<1){
                        Test(h.swing>.97f,"walked into closed panels");
                        doorOpened=true;
                    }
                    if(n>0)Test(Vector3.Distance(foot,previous)<.244f,"jump "+minute+" "+previous+" to "+foot);
                    Test(Mathf.Abs(foot.y-IslandContact.Surface(foot,.52f))<.224f,"visible feet off ground");
                    previous=foot;
                }
                Test(doorOpened,"no passage");
                Test(outwards?folk.AtWorkshop && actor.Equipped && (actor.Foot-work).sqrMagnitude<.04f:
                    folk.AtResidence && !actor.Equipped && (actor.Foot-road.At(0)).sqrMagnitude<.04f,"late arrival");
            }
            Road(job.leave-1,true);
            Road(job.home-job.commute-1,false);
            // Wait for either traveller at the sill. Regain the route by
            // walking, never by snapping to the clock's current position.
            var doorway=h.At(Vector3.back*2.22f);
            float depart=job.leave;
            Frame(depart,onlooker,true);
            for(int k=0;k<82;k++)Frame(depart+.075f*k,onlooker,false,false,doorway);
            Test(folk.WaitingForRoom==actor && Vector3.Distance(actor.Foot,doorway)>1.21f,"did not yield to companion");
            for(int k=82;k<182;k++){
                var prior=actor.Foot;
                Frame(depart+.075f*k,onlooker);
                Test(Vector3.Distance(actor.Foot,prior)<.245f,"jump after a wait");
            }
            Test(h.origin.InverseTransformPoint(actor.Foot).z< -4.5f,"still waiting after door cleared");
            Frame(630,work,true);
            Test(Vector3.Distance(actor.Foot,work)>1.2f,"spawned on the player");
            if(i==5){
                // One new wall can be walked around. If a whole lane is
                // closed, never walk blindly along the blocked chord.
                var fence=new GameObject("院外临时施工"){layer=IslandContact.Layer};
                var block=fence.AddComponent<BoxCollider>();
                block.size=new Vector3(1.6f,3,1.6f);
                actor.root.gameObject.SetActive(false);
                var middle=road.At(road.Length*.61f);
                fence.transform.position=middle+Vector3.up*1.37f;
                Physics.SyncTransforms();
                var lane=new WalkRoute(true);
                var detour=new DayPath(lane,g.meadow,i,h,work,1);
                Test(detour.clear,"no lane around a new building");
                for(float f=0;f<detour.Length;f+=.14f)
                    Test(Vector3.Distance(middle,detour.Foot(f))>1.28f,"cut through new wall");
                fence.transform.position=h.At(new Vector3(0,.6f,-6.45f));
                Physics.SyncTransforms();
                var closed=new DayPath(lane,g.meadow,i,h,work,2);
                Test(!closed.clear && closed.Bypass(closed.Length*.5f)>.99f,"walked through a sealed lane");
                UnityEngine.Object.DestroyImmediate(fence);
                actor.root.gameObject.SetActive(true);
            }
            // A passer-by at the house does not teleport the worker.
            Frame(623,h.At(Vector3.back*3.4f),true);
            Test(!folk.AtResidence && Vector3.Distance(actor.Foot,work)<.14f,"summoned worker");
            for(int n=0;n<110;n++)Frame(job.bed-6+n*.075f,onlooker,n==0);
            var head=h.origin.InverseTransformPoint(actor.Face);
            Test(folk.Sleeping && !actor.Equipped && folk.BedTaken(h) && !folk.CanSpeak &&
                Mathf.Abs(head.x+2.263f)<.28f && Mathf.Abs(head.z-1.58f)<.29f && head.y>.82f,"sleeping "+head);
            var byBed=h.At(new Vector3(-.845f,0,.5f));
            Frame(10,byBed,true,true);
            Test(h.origin.InverseTransformPoint(actor.Face).x> -1.2f,"occupied mattress");
            for(int n=0;n<80;n++)Frame(11+n*.075f,onlooker);
            Test(h.origin.InverseTransformPoint(actor.Face).x< -1.8f,"never settled");
            for(int n=0;n<95;n++)Frame(job.rise-1+n*.075f,onlooker,n==0);
            Test(!folk.Sleeping && folk.AtResidence && !folk.BedTaken(h) &&
                Vector3.Dot(actor.root.up,Vector3.up)>.99f,"failed to wake");
            int start=DayPlan.NextHost(i,0);
            var invite=new DayPlan.Moment(i,start);
            int guest=invite.visit.guest,other=-1;
            bool both=false;
            var alone=h.At(new Vector3(0,0,-.921f));
            Frame(start-17,onlooker,true);
            bool saw=false;
            for(int k=0;k<440;k++){
                float when=start-17+k*.075f;
                Frame(when,onlooker);
                if(when>=start-11 && when<start)Test(folk.Guest!=null,"guest vanished");
                if(folk.Guest!=null){
                    var q=h.origin.InverseTransformPoint(folk.Guest.Foot);
                    if(Mathf.Abs(q.z+2.24f)<.42f && Mathf.Abs(q.x)<1.06f){
                        Test(h.swing>.97f,"closed door on arrival");
                        saw=true;
                    }
                }
                if(folk.Speaker<0)continue;
                Test(folk.Chatting && (folk.Speaker==i || folk.Speaker==guest) && !string.IsNullOrEmpty(folk.Said),"speech");
                if(other>=0 && other!=folk.Speaker)both=true;
                other=folk.Speaker;
            }
            Test(both && saw && folk.Guest!=null && folk.Guest!=actor,"missing visit");
            var visitor=folk.Guest;
            Test(Vector3.Dot(actor.Forward,visitor.Forward)<-.76f,"not looking at one another");
            Frame(start+17,alone);
            Test(folk.CanSpeak && folk.Choose(IslandFolk.Choice.Next,g.rain),"player joins chat");
            Test(!folk.CanEscort,"left a guest alone");
            var frozen=actor.Foot;
            Frame(start+99,alone);
            Test(folk.Speaking && actor.Foot==frozen,"dialogue cut off");
            folk.Close();
            Frame(start+122,onlooker);
            Test(folk.Guest==null && !visitor.root.gameObject.activeSelf && folk.Said==null,"guest did not leave");
            for(int slot=0;slot<4;slot++){
                var call=new DayPlan.Visit(0,slot);
                if(call.guest!=i)continue;
                Frame(call.start+1,onlooker,true);
                Test(folk.OffIsland && !actor.root.gameObject.activeSelf && !folk.CanSpeak &&
                    (folk.GuidePoint-h.center).magnitude<4,"working and visiting at once");
                Frame(call.end+DayPlan.Voyage+1,onlooker,true);
                Test(folk.AtResidence && actor.root.gameObject.activeSelf,"guest did not come home");
            }
            Frame(627,work+folk.WorkForward*2.45f,true);
            Test(folk.CanSpeak && folk.Choose(IslandFolk.Choice.Next,g.rain),"talk at work");
            folk.Close();folk.MoveToAddress(true);
            Frame(628,alone);
            Test(folk.AtResidence && folk.Invited && folk.CanSpeak,"explicit visit");
            folk.MoveToAddress(false);
            Frame(629,work+folk.WorkForward*2.45f);
            Test(!folk.AtResidence && folk.AtWorkshop && folk.CanSpeak,"return to work");
            Frame(1430,onlooker,true);
            Test(folk.Sleeping && folk.Actor==actor,"return at night");
            folk.LeaveAddress();folk.Bind(g.meadow,g.kin,-1);
        }
        Debug.Log("Village days: "+passed+" passed.");
        g.villagers.Dispose();g.kin.Dispose();
        IslandFolk.CheckResidents(g.meadow,g.motor);
        g.hearths.Dispose();
    }
}

internal sealed partial class IslandFolk {
    // Optional Windows smoke test on machines with the game's Mandarin voice.
    // Exercise every generated phrase in memory. Never save voice samples.
    public static void CheckVillageSpeech(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode.");
        int count=0;
        float longest=0,peak=0;
        string slow="";
        void Test(int id,string line){
            var pcm=DayVoice.Render(id,line);
            if(pcm==null || pcm.Length<2000)throw new InvalidOperationException("Missing Mandarin speech "+id);
            float amplitude=0;
            foreach(float f in pcm)amplitude=Mathf.Max(amplitude,Mathf.Abs(f));
            if(!(amplitude>.005f && amplitude<=1))throw new InvalidOperationException("Silent phrase "+line);
            float length=pcm.Length/(IslandVoice.Rate*DayVoice.Pitch(id));
            if(length>longest){longest=length;slow=line;}
            peak=Mathf.Max(peak,amplitude);
            count++;
        }
        for(int b=1;b<7;b++)for(int a=0;a<b;a++){
            var chat=Neighbours[b*(b-1)/2+a];
            for(int n=0;n<chat.Length;n++)Test(n%2==0?a:b,chat[n]);
        }
        for(int i=0;i<7;i++){
            Test(i,Gifts[i][0]);Test(4,Gifts[i][1]);
        }
        foreach(var pair in Farewell)foreach(var line in pair)Test(4,line);
        Debug.Log("Village speech: "+count+" phrases, peak "+peak+", longest "+longest+" s ("+slow+")");
        if(longest>3.95f)throw new InvalidOperationException("Slow phrase "+slow);
    }
}
#endif
