using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Single dynamic batch for the target, the two streamers and the dispersing
// flower. Everything is in world space and depth-tested against the landscape.
internal sealed class SkySignals : IDisposable {
    const float Tau=PI*2;
    static readonly Color Sun=new Color(1,.69f,.22f),Mint=new Color(.38f,1,.86f);
    readonly SkyCaravan owner;
    readonly SkyCaravan.Body[] young=new SkyCaravan.Body[3];
    readonly SkyCaravan.Body[] residents=new SkyCaravan.Body[3*SkyJourney.Gardens];
    readonly Vector3[] arrivals=new Vector3[3];
    readonly Quaternion[] arrivalTurns=new Quaternion[3];
    int settling=-1;
    float arrivalAge;
    readonly Vector3[] flock=new Vector3[3];
    readonly Mesh mesh=new Mesh{name="风带与花信"};
    readonly Material paint=new Material(Resources.Load<Shader>("SkyWeft"));
    readonly MeshRenderer renderer;
    readonly List<Vector3> points=new List<Vector3>(2400);
    readonly List<Vector2> uv=new List<Vector2>(2400);
    readonly List<Color> colours=new List<Color>(2400);
    readonly List<int> triangles=new List<int>(3600);
    int trip=-1,following;
    float age=5,focus;
    Color bloom;
    Vector3 origin;
    internal SkySignals(SkyCaravan owner,Transform parent){
        this.owner=owner;
        var o=new GameObject("花信风");
        o.transform.SetParent(parent,false);
        mesh.MarkDynamic();
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        renderer=o.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=paint;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        for(int i=0;i<young.Length;i++)young[i]=new SkyCaravan.Body(parent,"迷途小锦");
        for(int i=0;i<residents.Length;i++)residents[i]=new SkyCaravan.Body(parent,"归庭小锦");
    }
    internal void Reset(){
        trip=settling=-1;following=0;age=5;focus=0;
        foreach(var f in young)f.Hide();
        foreach(var f in residents)f.Hide();
        renderer.enabled=false;
    }
    internal void Celebrate(Vector3 point,Color tint){
        age=0;origin=point;bloom=tint;
    }
    void Pair(Vector3 centre,Vector3 side,Color tint,float alpha,bool first){
        int i=points.Count;
        points.Add(centre-side);points.Add(centre+side);
        uv.Add(Vector2.zero);uv.Add(Vector2.up);
        tint.a=alpha;colours.Add(tint);colours.Add(tint);
        if(first)return;
        triangles.Add(i-2);triangles.Add(i-1);triangles.Add(i);
        triangles.Add(i);triangles.Add(i-1);triangles.Add(i+1);
    }
    static Vector3 Rad(float a)=>right*Cos(a)+forward*Sin(a);
    void Arc(Vector3 c,Vector3 x,Vector3 y,float r,float start,float span,float width,Color colour,float alpha,int n){
        for(int i=0;i<=n;i++){
            float u=i/(float)n,a=start+span*u;
            Vector3 ray=x*Cos(a)+y*Sin(a);
            Pair(c+r*ray,ray*(width*(.24f+.76f*Sin(PI*u))),colour,alpha*Clamp01(9*Min(u,1-u)),i==0);
        }
    }
    void Rosette(Vector3 c,float radius,float time,Color tint,float lit){
        for(int k=0;k<8;k++){
            float start=k*Tau/8+time*.12f;
            Vector3 ray=Rad(start);
            for(int i=0;i<=10;i++){
                float u=i*.1f;
                var q=c+ray*(radius*(.12f+.88f*u))+up*(radius*(.11f+.19f*Cos(PI*u))+(1.36f*Sin(time*2+k))*.12f);
                Pair(q,Cross(ray,up)*(Sin(PI*u)*.259f*radius),tint,lit*(.47f+.4f*u),i==0);
            }
        }
        Arc(c,right,forward,radius*.71f,time,Tau,Max(.14f,.12f*radius),Sun,lit,48);
    }
    void Target(Vector3 p,float t,SkyJourney plan){
        var q=plan.Goal(p,t);
        float d=Distance(p,q);
        if(d>323)return;
        if(plan.Race){
            var n=plan.Normal;
            var x=Cross(up,n).normalized;
            var y=Cross(n,x);
            for(int k=0;k<3;k++){
                var a=t*.61f+Tau*k/3;
                Arc(q,x,y,11.76f,a,1.85f,.57f,Sun,focus,24);
                Arc(q,x,y,12.28f,a-.62f,1.55f,.22f,Mint,.81f*focus,22);
                Arc(q,x,y,SkyJourney.Heart,-a,1.31f,.163f,Mint,focus,16);
            }
            if(plan.ShowEddy){
                var eye=q+plan.EddyOffset();
                float pulse=.78f+.18f*Sin(5*t);
                Arc(eye,x,y,plan.EddyRadius,0,Tau,.30f,Sun,focus,32);
                for(int i=0;i<2;i++){
                    float a=t*2+PI*i;
                    Arc(eye,x,y,plan.EddyRadius+.39f,a,2.13f,.17f,Sun,focus*pulse,16);
                    var at=eye+x*(i==0?-.46f:.46f);
                    Pair(at-y*.83f,x*.01f,Sun,0,true);
                    Pair(at,x*.34f,Sun,focus*pulse,false);
                    Pair(at+y*.83f,x*.01f,Sun,0,false);
                }
            }
            // Three pairs of flowing arrowheads indicate the legal direction.
            for(int i=0;i<3;i++){
                float u=Repeat(t*.76f-i/3f,1);
                var at=q-n*((1-u)*27+1);
                for(int side=-1;side<=1;side+=2){
                    var rightOf=x*side;
                    for(int k=0;k<=4;k++){
                        float v=k*.25f;
                        Pair(at+rightOf*(1.81f+1.3f*v)-n*v*1.8f-y*2.94f,y*.31f,Sun,Sin(PI*u)*focus,k==0);
                    }
                }
            }
        }else{
            var tint=SkyIslands.Accent(plan.Garden+SkyIslands.HighGardens);
            float r=plan.AtHome?8:3.4f;
            if(plan.AtHome)Rosette(q-up*1.5f,r,t,tint,focus);
            for(int side=0;side<2;side++){
                float a=t*1.13f+side*PI;
                Arc(q-up*.54f,right,forward,r,a,2.91f,.32f,tint,focus,21);
                Arc(q-up*.46f,right,forward,r+.28f,a+.82f,1.72f,.127f,Sun,focus,16);
            }
            var to=Cross(up,(p-q).normalized).normalized;
            for(int i=0;i<9;i++){
                float u=Repeat(t*.52f+.117f*i,1);
                var dot=q+Rad(i*4.216f+u)*(r*.83f)+up*(u*5-1);
                Pair(dot-up*.44f,to*.035f,Sun,0,true);
                Pair(dot,to*.194f,Sun,Sin(PI*u),false);
                Pair(dot+up*.3f,to*.03f,Sun,0,false);
            }
        }
    }
    // Carry each fish's last position across the handoff instead of
    // despawning the escort and instantiating a different family.
    void Restored(Vector3 p,float t,float dt,SkyJourney plan,DewLedger book){
        if(following==3 && !plan.Active && plan.Id==trip && plan.Id>=SkyJourney.Races){
            settling=plan.Garden;arrivalAge=0;
            for(int k=0;k<3;k++){
                arrivals[k]=flock[k];arrivalTurns[k]=young[k].at.rotation;
            }
        }
        if(settling>=0 && (arrivalAge+=dt)>3)settling=-1;
        if(book==null || book.SkyHomes==0)return;
        for(int i=0;i<SkyJourney.Gardens;i++){
            var baseAt=CloudFlight.Nearest(SkyJourney.Home(i),p);
            float d=Distance(baseAt,p);
            bool show=book.SkyClear(SkyJourney.Races+i) && d<115;
            for(int k=0;k<3;k++){
                var f=residents[3*i+k];
                if(!show){f.Hide();continue;}
                float a=t*.58f+2*i+k*(Tau/3);
                var center=baseAt+Rad(a)*(8+1.3f*k)+up*(Sin(a*2)*2-3);
                var turn=Quaternion.LookRotation(Rad(a+PI/2)+up*(.27f*Cos(2*a)));
                float u=1;
                if(settling==i){
                    u=VistaFade.Rise(0,2.04f+.34f*k,arrivalAge);
                    var start=CloudFlight.Nearest(arrivals[k],p,2*CloudFlight.HalfSpan);
                    var travel=center-start;
                    if(travel.sqrMagnitude>.01f)
                        turn=Quaternion.Slerp(Quaternion.Slerp(arrivalTurns[k],Quaternion.LookRotation(travel),
                            Clamp01(6*u)),turn,VistaFade.Rise(.62f,1,u));
                    center=Lerp(start,center,u)+up*(Sin(u*PI)*2.48f);
                }
                var pose=new RayVoyage.Frame{center=center,rotation=turn,scale=(1.03f+.22f*u)*(1-VistaFade.Rise(69,115,d))};
                owner.Fish(f,pose,(i+k*2)%6,t*5.26f+k,.57f,d<54);
            }
        }
    }
    void Swimmers(Vector3 p,float t,float dt,SkyJourney plan,RayVoyage ride,DewLedger book){
        Restored(p,t,dt,plan,book);
        bool rescue=plan.Active && !plan.Race;
        if(trip!=plan.Id || !rescue){following=0;trip=plan.Id;}
        for(int i=0;i<young.Length;i++){
            var f=young[i];
            if(!rescue || i>plan.Step){f.Hide();continue;}
            var q=SkyJourney.Point(plan.Id,i,t,p);
            var travel=SkyJourney.Point(plan.Id,i,t+.06f,p)-q;
            if(i<plan.Found){
                var r=Quaternion.Euler(0,ride.Active?ride.Saddle.Heading:0,0);
                float side=i==1?-1:1;
                float reach=ride.Active && !ride.Fish?Min(11,ride.Saddle.scale*6f):3.9f;
                Vector3 dest=p+r*new Vector3(side*(reach+i*.89f+.54f*Sin(t+i)),
                    3.19f+.84f*Cos(t*2+i),4.1f-i*1.96f+Sin(t*.88f+i*2));
                Vector3 prev=i<following?CloudFlight.Nearest(flock[i],p,2*CloudFlight.HalfSpan):q;
                travel=dest-prev;
                q=travel.sqrMagnitude>80*80?dest:Lerp(prev,dest,1-Exp(-dt*5.7f));
                if(travel.sqrMagnitude<.28f)travel=r*forward;
            }
            flock[i]=q;
            float dist=Distance(q,p);
            float size=i<plan.Found?Lerp(1.48f,1.03f,i==plan.Found-1?Clamp01(plan.Since*2.2f):1):
                1.48f*VistaFade.Rise(0,.6f,plan.Since);
            var pose=new RayVoyage.Frame{center=q,scale=size*(1-VistaFade.Rise(163,226,dist)),
                rotation=Quaternion.LookRotation(travel.sqrMagnitude>.00001f?travel:forward)};
            if(f.view.enabled)pose.rotation=Quaternion.Slerp(f.at.rotation,pose.rotation,1-Exp(-dt*6));
            owner.Fish(f,pose,(plan.Garden+i*2)%6,t*5.26f+i,.91f,dist<54);
        }
        following=plan.Found;
    }
    // A translucent kite with two fading streamers, in the existing wind
    // mesh. No extra actor, collision, light, shadow or multiplayer identity.
    void Trace(Vector3 p,SkyJourney plan){
        var trace=plan.Ghost;
        float time=plan.Elapsed;
        if(trace==null || plan.Step==0 || time>=trace.End)return;
        var pose=trace.Sample(time);
        var q=CloudFlight.Nearest(pose.point,p);
        float d=Distance(p,q);
        float alpha=.74f*VistaFade.Rise(1.6f,7.3f,d)*(1-VistaFade.Rise(177,254,d))*
            Clamp01(time*4)*Clamp01((trace.End-time)*3);
        if(alpha<.01f)return;
        var tint=new Color(.71f,.72f,1);
        float span=trace.fish?1.4f:3.35f;
        var f=pose.rotation*forward;
        var r=pose.rotation*right;
        var u=pose.rotation*up;
        float beat=time*(trace.fish?5.3f:3.4f);
        for(int i=-8;i<=8;i++){
            float a=i/8f,v=Abs(a),b=Sin(beat-v*1.3f);
            var point=q+r*(span*a)-f*(v*.86f)+u*(.63f*v*v*b+.21f*v);
            Pair(point,f*(.06f+1.63f*Pow(1-v,.82f)),tint,alpha*(1-.65f*v),i==-8);
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<=16;i++){
                float a=i/16f;
                float behind=Max(0,time-.46f*a);
                var prev=trace.Sample(behind);
                var root=CloudFlight.Nearest(prev.point,q);
                var bend=prev.rotation*new Vector3(s*span*(.72f-.38f*a),.32f*Sin(beat-6*a),-1.1f);
                Pair(root+bend,(u+r*(s*.47f))*(.18f-.13f*a),tint,alpha*(1-a)*Clamp01(behind*6),i==0);
            }
        }
        Pair(q-f*2.8f,r*.02f,Mint,0,true);
        Pair(q,r*.31f,Mint,alpha,false);
        Pair(q+f*2,r*.01f,Mint,alpha*.22f,false);
    }
    void Wake(float t,RayVoyage ride,Vector3 speed,float power){
        if(!ride.Seated || !ride.FreeHelm)return;
        float wind=VistaFade.Rise(15,56,speed.magnitude);
        if(wind<.01f)return;
        var saddle=ride.Saddle;
        float x=ride.Fish?.75f:3.7f;
        for(int s=-1;s<=1;s+=2){
            var side=saddle.rotation*right*s;
            var dir=saddle.rotation*forward;
            Vector3 start=saddle.center+side*(x*saddle.scale)-dir*(ride.Fish?.28f:.85f)*saddle.scale;
            for(int i=0;i<=16;i++){
                float u=i/16f;
                var q=start-speed*(u*.23f)+up*(.45f+.58f*Sin(t*3-6*u)+.3f*u)+side*(.36f*Sin(4*u));
                Pair(q,up*(.04f+Sin(u*PI)*(.124f+power*.16f)),Color.Lerp(ride.Fish?Sun:Mint,Sun,power),
                    wind*Sin(PI*u)*(.81f+.19f*power),i==0);
            }
        }
    }
    internal void Step(Vector3 p,float t,float dt,SkyJourney plan,RayVoyage mount,Vector3 velocity,DewLedger ledger){
        points.Clear();uv.Clear();colours.Clear();triangles.Clear();
        if(trip!=plan.Id)focus=0;
        focus=MoveTowards(focus,plan.Active?1:0,dt*2.1f);
        Swimmers(p,t,dt,plan,mount,ledger);
        if(plan.Active)Target(p,t,plan);
        if(plan.Active && plan.Race)Trace(p,plan);
        Wake(t,mount,velocity,plan.Power);
        if(age<2.7f){
            age+=dt;
            Rosette(CloudFlight.Nearest(origin,p,2*CloudFlight.HalfSpan),2+12*VistaFade.Rise(0,2.55f,age),
                t,bloom,1-VistaFade.Rise(.33f,2.65f,age));
        }
        renderer.enabled=points.Count!=0;
        if(!renderer.enabled)return;
        mesh.Clear(false);mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colours);
        mesh.SetTriangles(triangles,0,true);
    }
    public void Dispose(){
        IslandResources.Free(mesh);IslandResources.Free(paint);
    }
}
