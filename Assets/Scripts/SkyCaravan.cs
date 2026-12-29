using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static CloudSaddle;
using Frame=RayVoyage.Frame;

internal sealed partial class SkyShoal {
    internal SkyCaravan riders;
    internal Material FishPaint=>dye;
    internal Mesh FishMesh(int pattern,bool fine)=>shapes[(pattern%2)*2+(fine?1:0)];
    internal static Color Colour(int livery)=>tints[livery];
    internal int OfferRide(Vector3 feet,ref float distance,out Frame pose){
        int found=-1;
        pose=default;
        foreach(var family in active){
            if(family.route<0)continue;
            for(int j=0;j<Size;j++){
                var fish=family.fish[j];
                if(!fish.view.enabled || !fish.body.gameObject.activeInHierarchy || fish.body.lossyScale.x<.44f)continue;
                float d=Vector3.Distance(feet,fish.position);
                if(d>=distance || d>32)continue;
                int id=Shoal+family.route*Size+j;
                if(riders!=null && riders.Wild(id)<.99f)continue;
                found=id;pose=Read(fish.body);distance=d;
            }
        }
        return found;
    }
}

public sealed partial class WindGarden {
    internal SkyCaravan riders;
    internal Mesh RiderMesh {
        get{if(!root)Create();return animal;}
    }
}

// The travelling meshes use the existing skin, eye, fin and wing shaders.
// Free flight borrows a body from the school. The school keeps simulating in
// the background, so there is no respawn of an entire pod on dismount.
internal sealed partial class SkyCaravan : IDisposable {
    readonly SkyShoal shoal;
    readonly WindGarden wind;
    readonly Transform root;
    readonly Material mantle;
    readonly Mesh ray;
    readonly MaterialPropertyBlock variations=new MaterialPropertyBlock();
    static readonly int phase=Shader.PropertyToID("_SaddleBeat");
    static readonly int tail=Shader.PropertyToID("_Shoal"),colour=Shader.PropertyToID("_KoiTint");
    internal sealed class Body {
        internal readonly Transform at;
        internal readonly MeshFilter model;
        internal readonly MeshRenderer view;
        internal Body(Transform parent,string name){
            var o=new GameObject(name);at=o.transform;at.SetParent(parent,false);
            model=o.AddComponent<MeshFilter>();view=o.AddComponent<MeshRenderer>();
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.lightProbeUsage=LightProbeUsage.Off;
            view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            view.enabled=false;
        }
        internal void Set(Frame pose,Material material,Mesh mesh){
            if(!view.enabled)view.enabled=true;
            if(model.sharedMesh!=mesh)model.sharedMesh=mesh;
            if(view.sharedMaterial!=material)view.sharedMaterial=material;
            at.SetPositionAndRotation(pose.center,pose.rotation);
            at.localScale=Vector3.one*pose.scale;
        }
        internal void Hide(){if(view.enabled)view.enabled=false;}
    }
    sealed class Flyer {
        internal int id=-1;
        internal Frame pose;
        internal readonly Body body;
        internal float leave,beat,wave;
        internal Flyer(Transform parent){body=new Body(parent,"随风同行");}
        internal float Visible(int which)=>id!=which?1:VistaFade.Rise(1.63f,3.1f,leave);
        internal void Follow(int next,Frame now,float delta,float speed,float t){
            if(next>=0 && id!=next)wave=Repeat(t*1.75f+now.center.x*.09f,2*PI);
            else wave=Repeat(wave+delta*(1.75f+.01f*speed),2*PI);
            if(next>=0){
                if(id!=next)beat=next%6;
                leave=0;pose=now;id=next;
            }else if(id>=0){
                leave+=delta;
                // Glide out and peel away from the traveller. Do not snap the
                // ridden mesh back to its old place when the pilot lets go.
                float a=Clamp01(leave/2.7f);
                pose.rotation=Quaternion.Slerp(pose.rotation,
                    Quaternion.Euler(-14,pose.Heading+33,14),1-Exp(-delta*1.72f));
                pose.center+=pose.rotation*Vector3.forward*(delta*(11+13*a));
                if(leave>=3.15f)id=-1;
            }
            beat=Repeat(beat+delta*(4.9f+.063f*speed),PI*2);
        }
    }
    readonly Body[] wardens=new Body[7];
    readonly Flyer self,friend;
    readonly SkySignals signals;
    internal int Local=>self.id;
    internal int Guest=>friend.id;
    internal Transform Ridden=>self.body.at;
    internal SkyCaravan(SkyShoal shoal,WindGarden wind){
        this.shoal=shoal;this.wind=wind;
        root=new GameObject("七庭 · 云游").transform;
        ray=wind.RiderMesh;
        mantle=new Material(Resources.Load<Shader>("WindSilk"));
        mantle.SetFloat("_Reveal",1);
        for(int i=0;i<wardens.Length;i++)wardens[i]=new Body(root,"守庭锦鲤");
        self=new Flyer(root);friend=new Flyer(root);
        signals=new SkySignals(this,root);
        wind.riders=shoal.riders=this;
    }
    internal float Wild(int id)=>Min(self.Visible(id),friend.Visible(id));
    internal void Fish(Body fish,Frame pose,int livery,float beat,float effort,bool fine){
        if(pose.scale<.005f){fish.Hide();return;}
        fish.Set(pose,shoal.FishPaint,shoal.FishMesh(livery,fine));
        variations.Clear();
        variations.SetVector(tail,new Vector4(beat,beat*2,.5f+effort*.4f,1));
        variations.SetColor(colour,SkyShoal.Colour(livery));
        fish.view.SetPropertyBlock(variations);
    }
    void Draw(Flyer flyer,Vector3 near){
        if(flyer.id<0){flyer.body.Hide();return;}
        var frame=flyer.pose;
        frame.center=CloudFlight.Nearest(frame.center,near,2*CloudFlight.HalfSpan);
        frame.scale*=1-VistaFade.Rise(1.15f,2.94f,flyer.leave);
        float distance=(frame.center-near).magnitude;
        frame.scale*=1-VistaFade.Rise(219,322,distance);
        if(frame.scale<.005f){flyer.body.Hide();return;}
        if(Carp(flyer.id))Fish(flyer.body,frame,Livery(flyer.id),flyer.beat,.64f,distance<86);
        else{
            flyer.body.Set(frame,mantle,ray);
            variations.Clear();
            variations.SetVector(phase,new Vector4(flyer.wave,1,0,0));
            flyer.body.view.SetPropertyBlock(variations);
        }
    }
    // Both pilots can take independent paths. An idle rider on the original
    // two-seat flight must keep seeing that animal if their partner steers off.
    int passenger=-1,otherPassenger=-1;
    internal float OnCourse(int id)=>id==passenger || id==otherPassenger?1:Wild(id);
    internal void Step(Vector3 p,float t,float dt,RayVoyage ride,int guestId,Frame guest,float guestSpeed,
        int guestSeat,SkyJourney plan,DewLedger ledger,Vector3 velocity,bool clear){
        if(clear){
            if(!root.gameObject.activeSelf)return;
            self.id=friend.id=passenger=otherPassenger=-1;
            signals.Reset();
            root.gameObject.SetActive(false);
            return;
        }
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        mantle.SetFloat("_WindClock",t);
        passenger=ride.Active && !ride.MovingSeat?ride.Index:-1;
        otherPassenger=guestSeat;
        self.Follow(ride.MovingSeat?ride.Index:-1,ride.Saddle,dt,ride.reins.Speed,t);
        friend.Follow(guestId,guest,dt,guestSpeed,t);
        Draw(self,p);Draw(friend,p);
        for(int i=0;i<7;i++){
            int id=i+Upper;
            var pose=Orbit(id,t,p);
            float d=Vector3.Distance(pose.center,p);
            pose.scale*=OnCourse(id)*(1-VistaFade.Rise(209,315,d));
            Fish(wardens[i],pose,Livery(id),t*3.2f+i,.22f,d<88);
        }
        signals.Step(p,t,dt,plan,ride,velocity,ledger);
    }
    internal void Celebrate(Vector3 point,Color tint)=>signals.Celebrate(point,tint);
    public void Dispose(){
        if(shoal.riders==this)shoal.riders=null;
        if(wind.riders==this)wind.riders=null;
        ClosePortrait();
        signals.Dispose();
        if(root)IslandResources.Free(root.gameObject);
        if(saddle)IslandResources.Free(saddle);
        IslandResources.Free(mantle);
    }
}
