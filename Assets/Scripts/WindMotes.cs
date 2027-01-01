using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

// All surface encounters share one bounded dynamic mesh. The input model,
// progress, parry windows and story clocks are owned by the game.
internal sealed partial class WindMotes : System.IDisposable {
    static readonly int Track=Shader.PropertyToID("_WindTrack");
    static readonly int TrackAxis=Shader.PropertyToID("_WindTrackAxis");
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const float Tau=PI*2;
    readonly WispCanvas brush=new WispCanvas("风 · 引路的光",3584,"WindMotes");
    readonly Vector3[] line=new Vector3[41],strand=new Vector3[85];
    readonly float[] rise=new float[41];
    readonly Vector3[] trace=new Vector3[16],smooth=new Vector3[81];
    // Interpolate once in each interval of the ground-clearance samples.
    // The inserted points interpolate locally and stay above the lower end.
    void Flow(Vector3[] path,int length,float width,Color a,Color b,float alpha,float phase=0){
        for(int j=0;j<length-1;j++){
            var p=path[j];
            var q=path[j+1];
            var v=path[Max(0,j-1)];var w=path[Min(length-1,j+2)];
            smooth[2*j]=p;
            var mid=(p+q)*.5625f-(v+w)*.0625f;
            mid.y=Max(mid.y,Min(p.y,q.y));smooth[2*j+1]=mid;
        }
        smooth[2*length-2]=path[length-1];
        brush.Stroke(smooth,2*length-1,width,a,b,alpha,phase);
    }
    readonly Color light=C(0xffd36e),pale=C(0x92f7f3),ash=C(0x271931),shell=C(0xfff1c5);
    float refresh,hold,traceTime=-1;
    Vector3 last,goal,companion;
    Transform lens;
    internal int Count=>brush.Count;
    internal int Dropped=>brush.Dropped;
    void Dot(Vector3 p,float size,Color color,float opacity=1,Ink form=Ink.Glow,
        float angle=0,float aspect=1)=>brush.Mark(p,size,color,opacity,form,angle,aspect);
    void Ray(Vector3 a,Vector3 b,Vector3 bow,float width,Color from,Color to,float alpha,float phase=0,int segments=12){
        if(alpha<.002f || (a-b).sqrMagnitude<1e-5f)return;
        for(int k=0;k<=segments;k++){
            float u=k/(float)segments;
            strand[k]=Vector3.Lerp(a,b,u)+bow*Sin(PI*u);
        }
        brush.Stroke(strand,segments+1,width,from,to,alpha,phase);
    }
    void Smoke(ShoreKin kin,RainStory story,Vector3 player,float t,float fog,bool guide,Vector3 goal){
        for(int i=0;i<9;i++){
            if(story.Restored(kin.Island,i))continue;
            var at=kin.Sites[i];
            float range=(at-player).sqrMagnitude;
            if(range>58*58)continue;
            // Leave the silhouette legible through the ink. Distant sites
            // recede until the player turns toward them or comes close.
            bool focus=range<8*8 || (guide && (at-goal).sqrMagnitude<4);
            float weight=(focus?.9f:.49f)*(1-InverseLerp(30*30,58*58,range));
            int wisps=focus?10:5;
            for(int k=0;k<wisps;k++){
                float f=Repeat(k*.472f+t*.194f,1);
                var p=at+Rad(k*2.4f+f*2.74f)*(.95f+f*.24f)+Y*f*3.18f;
                Dot(p,.61f+f*.61f,ash,.57f*weight*Sin(f*PI),Ink.Fog);
                Dot(p,.051f+f*.059f,C(0xe05e8b),weight*Sin(PI*f),k%3==0?Ink.Feather:Ink.Spark,2.7f*f+k);
                if(focus && (k==1 || k==4 || k==7)){
                    var q=p-Y*.798f-Rad(k*2.4f+f)*.247f;
                    Ray(q,p,Rad(f*5+k)*.214f,.144f,ash,C(0x81345b),Sin(PI*f)*weight*.643f,k*.24f);
                }
            }
        }
        for(int j=0;j<32;j++){
            float f=Repeat(t*.052f+j*.3182f,1);
            Vector3 q=player+Rad(j*2.4f)*(10+j*.82f)+Y*(1+Sin(j*5.2f)*2+f*3);
            Dot(q,3.7f+f*3,C(0x362044),fog*.27f*Sin(PI*f),Ink.Fog);
        }
    }
    void Thread(Vector3 from,Vector3 to,float t,Meadow world,bool surface,WalkRoute route,DeepSea.GardenCourse swim){
        if(route!=null && route.Searching)return;
        bool guided=route!=null && route.For(to);
        bool diving=swim!=null && swim.Ready;
        var delta=(diving?swim.Aim+Y*1.08f:guided?route.Aim:to)-from;
        float distance=diving?swim.Distance:guided?route.Distance:delta.magnitude;
        if(distance<(guided?1.83f:4.1f))return;
        float length=Min(distance,34);
        var axis=delta.normalized;
        var side=Vector3.Cross(Y,axis).normalized;
        if(side.sqrMagnitude<.1f)side=Vector3.right;
        if(surface && axis.x*axis.x+axis.z*axis.z>.25f){
            Shader.SetGlobalVector(Track,new Vector4(from.x,from.z,t*.53f,guided?Min(delta.magnitude,length):length));
            Shader.SetGlobalVector(TrackAxis,new Vector4(axis.x,axis.z,side.x,side.z));
        }
        // Refresh ground clearance at walking intervals, never raycast each mote.
        bool sample=refresh<=t || t<refresh-.24f || (goal-to).sqrMagnitude>4 || (last-from).sqrMagnitude>1.56f;
        if(sample){refresh=t+.22f;last=from;goal=to;}
        for(int j=0;j<line.Length;j++){
            float u=j/(line.Length-1f),z=u*length,f=z/distance;
            float weight=SmoothStep(0,1,Min(z,distance-z)*.38f);
            var waypoint=diving?swim.Sample(from-Y*1.08f,z)+Y*1.08f:guided?route.Sample(from,z):from+axis*z;
            if(diving)weight*=.25f;
            var q=waypoint+weight*(side*(Sin(z*.49f+t*.53f)*.51f+Sin(z*.91f)*.18f)+
                Y*(.21f+.36f*Sin(z*.77f-t*.93f)));
            if(sample){
                rise[j]=-500;
                if(surface && j>0 && f<.99f){
                    float ground=world.pools.FlightFloor(q);
                    if(ground> -80){
                        q.y=Max(q.y,ground+1);
                        var at=q;at.y=ground+1.1f;
                        rise[j]=Max(ground,IslandContact.Surface(at,1.2f))+.91f;
                    }
                }
            }
            q.y=Max(q.y,rise[j]);line[j]=q;
        }
        // Intertwining filaments join the discrete sparks without
        // obscuring the next turn when the path doubles back on itself.
        float alpha=SmoothStep(0,1,(length-1.45f)*.34f);
        Flow(line,line.Length,.137f,light,C(0xffae4d),.76f*alpha);
        for(int i=0;i<line.Length;i++){
            float f=i/(line.Length-1f),a=f*length*1.42f-t*1.89f;
            strand[i]=line[i]+(side*Cos(a)+Y*Sin(a))*(.152f*Sin(PI*f));
        }
        Flow(strand,line.Length,.046f,pale,shell,alpha*.719f,.34f);
        int total=CeilToInt(length*2.38f);
        for(int k=0;k<total;k++){
            float u=Repeat((k+t*8.14f)/total,1);
            float v=u*(line.Length-1);int i=Min(line.Length-2,(int)v);
            float w=k*2.41f+t;
            float fade=Min(1,(1-u)*6)*SmoothStep(0,1,(distance-u*length-.85f)*.63f);
            fade*=SmoothStep(0,1,(u*length-.61f)*.83f);
            var q=Vector3.Lerp(line[i],line[i+1],v-i);
            Dot(q,.09f+.04f*Cos(w*.34f),light,fade*.79f,Ink.Spark,w*.24f);
            var p=q+(Y*Sin(w)+side*Cos(w))*(.167f+.12f*Sin(w*.4f));
            if(k%3==0)Dot(p,.114f,pale,fade*.92f,k%6==0?Ink.Star:Ink.Seed,w*.218f);
            if(k%13==0){
                Dot(q,.416f,light,fade*.31f);
                Dot(q+Y*.157f,.169f,shell,fade*.937f,Ink.Moth,.37f*Sin(w));
            }
        }
        if(distance<35){
            var at=to+Y*.246f;
            for(int i=0;i<2;i++){
                brush.Arc(at+Y*(.12f*Sin(t*2+i)),X,Z,.721f+i*.108f,t+i*PI,PI*.873f,
                    .049f,i==0?pale:light,.827f,i*.51f,18);
            }
            for(int i=0;i<13;i++){
                var q=at+Rad(t+i*2.4f)*.74f+Y*(.62f+.439f*Sin(t*.97f+i));
                Dot(q,.121f,i%2==0?pale:shell,.784f,i%3==0?Ink.Moth:Ink.Spark,Sin(i+t*.56f));
            }
        }
    }
    // Measure separation at the wisp's depth. The resident may stand on a
    // stair or behind the visitor, so comparing world X alone is misleading.
    static float FaceGap(Vector3 screen,Vector3 person,float radius){
        if(person.z<.12f || screen.z<.12f)return 10;
        var ratio=screen.z/person.z;
        var dx=screen.x-ratio*person.x;
        var dy=screen.y-ratio*person.y;
        return Sqrt(dx*dx+dy*dy)-radius*ratio;
    }
    float shoulder=1;
    void Wind(Vector3 from,Vector3 aim,float t,float dt,bool speaking,bool still,Islander resident){
        var inverse=Quaternion.Inverse(lens.rotation);
        var eye=lens.position;
        var face=Vector3.zero;
        var guest=Vector3.zero;
        if(resident!=null){
            face=inverse*(resident.Face-eye);
            guest=inverse*(from+Y*.618f-eye);
            if(face.z>.12f && guest.z>.12f){
                float side=guest.x-face.x*guest.z/face.z;
                if(Abs(side)>.294f)shoulder=Sign(side);
                float range=(from-resident.Foot).magnitude;
                var outside=from+Y*.605f+lens.right*(1.23f*shoulder)+lens.forward*.193f;
                aim=Vector3.Lerp(aim,outside,1-SmoothStep(0,1,InverseLerp(3.9f,7.38f,range)));
            }
        }else shoulder=1;
        // Retain the last half second of real travel. A warp resets the
        // curve instead of leaving a streak across the entire island.
        bool cut=traceTime<0 || (companion-aim).sqrMagnitude>64 || dt>.3f;
        if(cut){companion=aim;traceTime=0;}
        companion=Vector3.Lerp(companion,aim,1-Exp(-dt*7));
        hold=MoveTowards(hold,still?1:0,dt*3.96f);
        var w=companion+Y*((.176f-.139f*hold)*Sin(t*2.34f));
        if(cut)for(int i=0;i<trace.Length;i++)trace[i]=w;
        traceTime+=Min(.12f,dt);
        while(traceTime>=.032f){
            traceTime-=.032f;
            for(int i=trace.Length-1;i>0;i--)trace[i]=trace[i-1];
            trace[0]=w;
        }
        float glow=1,tail=1;
        if(resident!=null){
            var point=inverse*(w-eye);
            var room=Min(FaceGap(point,face,.356f),FaceGap(point,guest,.319f));
            glow=SmoothStep(0,1,InverseLerp(.414f,.779f,room));
            if(glow<=.003f)return;
            tail=glow;
        }
        var x=lens.right;var up=lens.up;
        var dir=Vector3.Lerp((from-w)*.284f,trace[trace.Length-1]-w,.391f);
        float flap=Sin(t*10.68f+.46f*Sin(t*3.41f));
        float tilt=.18f*Cos(t*2.78f)+.38f*Clamp(Vector3.Dot(dir,x),-.75f,.75f);
        var bank=Quaternion.AngleAxis(tilt*Rad2Deg,lens.forward);
        x=bank*x;up=bank*up;
        for(int side=-1;side<=1;side+=2){
            float phase=side*1.571f;
            for(int j=0;j<trace.Length;j++){
                float u=j/(trace.Length-1f);
                float a=Tau*u-t*3.83f+phase;
                var q=Vector3.Lerp(w,trace[j],.648f);
                q+=u*(dir*.918f-Y*(.336f+.33f*u));
                strand[j]=q+(x*Sin(a)+lens.forward*Cos(a))*(.147f*Sin(PI*u));
            }
            // Check the curling trail itself when the camera changes
            // shoulders. The wisp can be clear a few frames before its tail.
            if(resident!=null){
                float gap=10;
                for(int j=1;j<trace.Length;j++){
                    var sample=inverse*(strand[j]-eye);
                    gap=Min(gap,Min(FaceGap(sample,face,.413f),FaceGap(sample,guest,.353f)));
                }
                tail=Min(tail,glow*SmoothStep(0,1,InverseLerp(.102f,.557f,gap)));
            }
            Flow(strand,trace.Length,.048f,pale,side<0?light:C(0x5097d8),
                (side<0?.839f:.513f)*tail,phase);
            for(int j=1;j<trace.Length;j+=3){
                float u=j/(trace.Length-1f);
                Dot(strand[j],.078f,pale,(1-u)*.69f*tail,Ink.Spark,phase+u*4);
            }
            // A pair of articulated, veined translucent wings. Rotate
            // about the hinge in depth, with a lag in the shorter foil.
            var spread=x*(side*(.282f-.038f*flap));
            var sweep=lens.forward*(.127f*flap);
            var tip=spread+up*(.166f+.071f*flap)+sweep;
            brush.Lobe(w,tip,up*.042f,up*.079f,pale,C(0x6bc4ff),.906f*glow,phase,10);
            var hind=spread*.691f-up*(.092f-.047f*Sin(t*10.68f-.79f))+sweep*.38f;
            brush.Lobe(w,hind,-up*.018f,up*.058f,shell,C(0x72ffe1),.813f*glow,-phase,9);
            Dot(w+tip,.064f,shell,.851f*glow,Ink.Star,.213f);
        }
        float pulse=speaking?.5f+.5f*Sin(13*t):0;
        Dot(w,.438f+.084f*pulse,pale,(.271f+.174f*pulse)*glow);
        Dot(w,.174f+.038f*pulse,light,glow,Ink.Star,.142f);
        Dot(w,.093f,Color.white,glow);
        if(speaking)brush.Arc(w,x,up,.19f+.11f*pulse,t*3.12f,1.46f*PI,.021f,shell,.697f*glow);
    }
    readonly SpellFigures figures=new SpellFigures();
    public void Draw(Meadow world,ShoreKin kin,RainStory story,Vector3 p,Transform camera,float t,float dt,
        float fog,bool guide,Vector3 destination,bool surface,bool speaking,Vector3 flare,int isle,float age,bool wide,
        ShoreVisit scene=null,InkDuel fight=null,RainRitual ritual=null,bool resting=false,float replyAge=10,Spirit player=null,WalkRoute route=null,
        DeepSea water=null,Islander resident=null,Spirit guest=null){
        lens=camera;
        brush.Begin(camera.position,t);
        bool submerged=water!=null && water.Active;
        bool reading=submerged && water.ReadingPage;
        if(submerged){
            Currents(water,t);
            if(!reading && !water.Charting && (water.Encounter-p).sqrMagnitude<32*32)
                ReplayStroke(story,water.Isle,water.Encounter+Y*.54f,1.35f,t*.32f,true);
        }
        if(ritual!=null && (ritual.Raising || ritual.Stage==RainRitual.Act.Listen || ritual.Stage==RainRitual.Act.Choice)){
            for(int i=0;i<7;i++)if(story.Free(i)){
                var root=RainRitual.Start(p)+Rad(i*Tau/7+t*.23f)*3.1f+Y*(1.35f+10.5f*ritual.Pull);
                ReplayStroke(story,i,root,1.52f,t*.42f+i*.14f);
            }
        }
        if(fight==null || !fight.Active)lastDuel=null;
        bool portrait=world.Habits?.portrait!=null && fight?.Active!=true;
        figures.Show(!portrait && !reading);
        combatInk.Show(!portrait && !reading);
        if(portrait){
            traceTime=-1;
            DrawDays(world.Habits,p);
            brush.Flush();
            return;
        }
        if(!reading){
            combatInk.Draw(camera,t,p,player,fight,guest);
            figures.Draw(player,fight,t,guest,Wash);
        }
        DrawWash(fight,t,player);
        if(fight!=null && fight.Active)Clash(fight,p+Y);
        else if(scene!=null && scene.Active && scene.Site>=0 && kin.Island>=0)TraceScene(world,kin,scene,p,t,player);
        if(kin.Island>=0 && fog>.001f)Smoke(kin,story,p,t,fog,guide,destination);
        bool home=ritual!=null && ritual.Stage==RainRitual.Act.Reply;
        bool key=ritual!=null && ritual.AtKey;
        bool finale=ritual!=null && ritual.Performing;
        bool above=finale && RainFinale.Overhead(ritual.PageAge);
        if(finale)Skyfall(world,p,camera,ritual.PageAge,story,player);
        else if(home)DoorLight(flare,p,ritual.LightAge,story.FirstLight);
        else if(age>=0 && isle>=0)Burst(flare,isle,age,wide);
        Shader.SetGlobalVector(Track,Vector4.zero);
        if(guide && !reading)Thread(p+Y*1.08f,destination,t,world,surface,route,water?.Guidance);
        if(!above && !reading && (!story.Healed || speaking || age>=0 || home || finale || resting || kin.Island>=0)){
            var at=p+Y*1.57f+camera.right*1.38f+camera.forward*.32f;
            var hand=p+Y*1.14f+camera.right*.42f+camera.forward*.32f;
            bool still=key && !ritual.KeyAnswered;
            if(finale){
                float local=ritual.PageAge;
                if(local<RainFinale.Wide){
                    var striker=RainRitual.Bell(p)+Y*2.18f;
                    at=Vector3.Lerp(hand,striker,RainFinale.Ease(local,0,1.19f));
                    at+=Y*(RainFinale.Ease(local,1.5f,5)*11);
                }else at=Vector3.Lerp(p+Y*2.62f-camera.right*.78f,hand,RainFinale.Ease(local,18.55f,20.24f));
            }else if(key){
                bool palm=ritual.WaitingForWind || (ritual.KeyAnswered && story.KeyReply==RainStory.Manner.Listen);
                if(player!=null)hand=player.Palm(1)+Y*.113f;
                at=Vector3.Lerp(p+Y*1.4f-camera.right*.714f-camera.forward*.19f,hand,
                    !palm?0:ritual.KeyAnswered?1:RainFinale.Ease(ritual.PageAge,0,1.14f));
                if(ritual.KeyAnswered)Answer(palm?hand:p+Y*1.24f,camera,ritual.PageAge,palm?pale:light);
                else if(ritual.KeyKnocks){
                    Answer(at,camera,ritual.PageAge,pale);
                    if(ritual.PageAge>=.92f)Answer(at,camera,ritual.PageAge-.92f,light);
                }
            }
            else if(ritual!=null && (ritual.Stage==RainRitual.Act.Listen || ritual.Stage==RainRitual.Act.Choice)){
                at=hand;still=true;
            }else if(ritual!=null && ritual.Visiting && kin.Island>=0){
                var site=kin.Heart;
                at=Vector3.Lerp(at,site+Y*1.4f,.68f);
                if(kin.Island==6){at=site+Y*1.07f;still=true;}
            }else if(resting){
                at=p+camera.right*.71f+Y*.57f;still=true;
            }else if(scene!=null && scene.Active && kin.Island>=0){
                // Hover a little farther away when a creature needs space.
                var site=kin.Sites[scene.Site];
                at=Vector3.Lerp(at,site+Y*1.53f,story.KeyReply==RainStory.Manner.Unknown?.29f:.58f);
                if(scene.Drawing){at=site+scene.Trace.Echo+Y*.87f;still=true;}
                else if(scene.Choosing){at=hand;still=true;}
            }else if(guide && surface && (destination-p).sqrMagnitude>49){
                float lead=story.KeyReply==RainStory.Manner.Unknown?.23f:.78f;
                var onward=((route!=null && route.For(destination)?route.Aim:destination)-p).normalized;
                var scout=p+Y*1.61f+onward*(2.9f+Sin(t*1.63f))+.6f*camera.right;
                at=Vector3.Lerp(at,scout,lead*(.59f+.41f*Sin(t*.95f)));
            }
            if(replyAge<1.6f && kin.Island>=0){
                at=Vector3.Lerp(hand,at,RainFinale.Ease(replyAge,.26f,1.47f));
                Answer(at,camera,replyAge,pale);
            }
            Wind(p+Y*1.14f,at,t,dt,speaking,still,resident);
        }
        else traceTime=-1;
        if(!reading && !finale && fight?.Active!=true && world.Habits!=null)DrawDays(world.Habits,p);
        brush.Flush();
    }
    internal void Show(bool value){
        if(!value){traceTime=-1;Shader.SetGlobalVector(Track,Vector4.zero);}
        figures.Show(value);
        brush.Show(value);combatInk.Show(value);
    }
    public void Dispose(){
        Shader.SetGlobalVector(Track,Vector4.zero);
        figures.Dispose();
        brush.Dispose();combatInk.Dispose();
    }
}
