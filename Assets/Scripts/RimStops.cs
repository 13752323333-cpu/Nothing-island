using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Fx=IslandSound.Fx;
using Ink=WispCanvas.Ink;
using Feature=WildAtlas.Feature;

internal sealed partial class WildPlaces {
    internal readonly Scene[] posts=new Scene[RimSurface.Count];
    readonly ForestFriends.Body[] rimFlock=new ForestFriends.Body[8];
    readonly float[] alarm=new float[8];
    readonly Transform[] rimShade=new Transform[3];
    int flockAt=-1;
    void BuildRims(Meadow world,List<Scene[]> regions){
        foreach(var r in atlas.rims){
            var group=new Scene[r.sites.Count+1];
            var stop=new WildAtlas.Stop(r.lodge,r.rotation,Feature.Refuge,r.season,12994+157*r.index,r.PostScale);
            group[0]=posts[r.index]=new Scene{stop=stop,where=r.lodge,post=r.index};
            Install(group[0]);
            for(int j=0;j<r.sites.Count;j++){
                var site=r.sites[j];
                group[j+1]=new Scene{stop=site,where=site.point};
                Install(group[j+1]);
            }
            regions.Add(group);
        }
        // The nearest two outer shores are more than 300 m apart. Keep a
        // single flock, with individual phase, gait and alarm histories.
        for(int j=0;j<rimFlock.Length;j++){
            var body=rimFlock[j]=world.friends.Spawn(j<=4?3:j-5,Vector3.zero);
            body.root.SetParent(root,false);
            body.root.gameObject.SetActive(false);
            if(j>=5){
                var shade=rimShade[j-5]=world.Panel(true);
                shade.SetParent(root,false);
                shade.gameObject.SetActive(false);
            }
        }
    }
    static void PostSound(IslandSound audio,Scene s){
        var voice=(s.post%6) switch {
            0=>Fx.Chimes,1=>Fx.Rigging,2=>Fx.Cloth,3=>Fx.Clock,4=>Fx.Fire,_=>Fx.Swift
        };
        audio.Play(voice,s.where+Y*2.3f,.206f,21,.81f,1+s.post/6*.079f);
    }
    void Roam(Vector3 eye,Vector3 feet,MeadowWake wake,float t){
        int id=-1;
        foreach(var rim in atlas.rims){
            if((eye-rim.Center).sqrMagnitude<89*89){id=rim.index;break;}
        }
        bool change=id!=flockAt;
        if(!change && id<0)return;
        flockAt=id;
        var r=id<0?null:atlas.rims[id];
        for(int i=0;i<rimFlock.Length;i++){
            var animal=rimFlock[i];
            bool bird=i<5;
            if(change){
                alarm[i]=0;
                animal.root.gameObject.SetActive(id>=0);
                if(!bird)rimShade[i-5].gameObject.SetActive(id>=0);
                if(id>=0)animal.root.localScale=Vector3.one*(bird?.904f+.089f*i:1.052f);
            }
            if(id<0)continue;
            float phase=i*2.39996f+.723f*id;
            float size=r.radius;
            Vector3 q,dir;
            float hop=0;
            if(bird){
                float w=4.16f/(size*.819f)+.012f*i;
                float a=phase+t*w;
                // Birds pass in front of the houses, outside the roof line.
                float circle=Max(10.62f,size*(.729f+.061f*i));
                var radial=r.facing*Cos(a)+r.east*Sin(a);
                q=r.Center+radial*circle+Y*(5.364f+.49f*i+.873f*Sin(3*a+phase));
                dir=r.east*Cos(a)-r.facing*Sin(a)+Y*(.214f*Cos(3*a+phase));
                var player=wake.Nearest(q,feet,out _);
                float lift=1-InverseLerp(2.16f,10.91f,(q-player).magnitude);
                float since=t-posts[id].blessed;
                float run=Sin(PI*Clamp01((since-i*.1f)*.197f));
                alarm[i]=MoveTowards(alarm[i],Max(lift,run),wake.Delta*1.256f);
                q+=Y*(alarm[i]*(2.91f+i*.41f))+radial*(alarm[i]*1.83f);
                animal.root.SetPositionAndRotation(q,Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,-14+6*Cos(a*3)));
            }else{
                // Pollinators and small animals share the clear inner lane.
                int k=i-5;
                float a=PI*.593f+.931f*k+Sin(t*.271f+phase)*.253f;
                var radial=r.facing*Cos(a)+r.east*Sin(a);
                var tangent=Vector3.Cross(Y,radial);
                q=r.OnGround(r.Center+radial*size*.53f);
                var player=wake.Nearest(q,feet,out _);
                float fear=1-InverseLerp(.81f,4.12f,(q-player).magnitude);
                alarm[i]=MoveTowards(alarm[i],fear,wake.Delta*(fear>alarm[i]?3.67f:.653f));
                float u=Repeat(t*.752f+phase,1);
                if(k==0){
                    hop=Sin(PI*Clamp01(u*2.13f));
                    q+=tangent*(.636f*(u-Clamp01(u*2.13f)));
                }
                q=r.OnGround(q-radial*(alarm[i]*(k==2?.095f:.741f)));
                var sign=Cos(t*.271f+phase);
                var normal=Vector3.Cross(r.OnGround(q+Z*.1f)-r.OnGround(q-Z*.1f),r.OnGround(q+X*.1f)-r.OnGround(q-X*.1f)).normalized;
                dir=Vector3.ProjectOnPlane(tangent*Clamp(sign*7,-1,1)-radial*(.086f+alarm[i]),normal);
                rimShade[k].SetPositionAndRotation(q+normal*.029f,Quaternion.FromToRotation(Vector3.back,normal));
                rimShade[k].localScale=Vector3.one*(1.59f-.5f*hop);
                q+=Y*(.013f+hop*.331f);
                animal.root.SetPositionAndRotation(q,Quaternion.LookRotation(dir,normal));
            }
            animal.Pose(t+phase,hop,alarm[i],(q-eye).sqrMagnitude);
        }
    }
    void PostAir(Scene s,float t,float d){
        if(!s.showing || d>135*135)return;
        int id=s.post,design=id/6;
        float w=s.response,z=s.stop.size;
        var r=s.stop.rotation;
        Vector3 At(float x,float y,float depth)=>s.where+r*new Vector3(x,y,depth)*z;
        float fade=1-InverseLerp(44*44,86*86,d);
        float age=t-s.blessed;
        float answer=Sin(PI*Clamp01(age*.198f));
        float clock=t+id*1.85f;
        var amber=C(0xffd771);var paper=C(0xfff1be);
        var sky=C(0x81f3f4);var poppy=C(0xff8878);
        var ink=Color.Lerp(C(RainBell.Pigment(s.stop.island)),paper,.217f);
        int craft=id%6;
        if(craft==0){
            var source=At(0,5.225f+.671f*design,-.453f);
            var beam=Rad(clock*.63f+s.turn*1.49f);
            float range=11.1f+design*2.463f+8*answer;
            wind.Mark(source,z*(2.73f+answer*2),amber,.55f+.21f*answer);
            wind.Mark(source,1.67f*z,paper,.814f,Ink.Star,.33f*t);
            // Narrow at the lens. Three overlapping sheets soften the beam.
            for(int j=-1;j<=1;j++){
                var delta=beam*range-Y*2.079f;
                var offset=Y*(j*.487f);
                wind.Lobe(source,delta+offset,Y*.178f,Vector3.Cross(Y,beam)*2.67f+Y*1.066f,
                    paper,amber,.083f+.061f*w+.054f*answer,j*.31f,9);
            }
        }
        if(fade<=0)return;
        var letter=At(0,1.366f,1.74f);
        wind.Mark(letter,z*.73f,s.crowned?sky:amber,.216f*fade);
        wind.Mark(letter+Y*(.736f+.064f*Sin(t*2.7f)),.231f*z,s.crowned?sky:paper,
            .81f*fade,s.crowned?Ink.Moth:Ink.Scroll,Sin(clock*2)*.23f);
        if(craft==3){
            var pivot=At(0,2.841f,-.557f);
            wind.Mark(pivot,2.23f*z,amber,fade*.367f);
            for(int j=0;j<3;j++){
                var spin=r*Quaternion.Euler(29+j*42,37*j+design*24,j*53);
                float a=clock*(1+j*.237f)+s.turn*1.49f+2.4f*answer;
                float radius=(.79f+.258f*j)*z;
                var q=pivot+spin*Rad(a)*radius;
                var hue=j==2?sky:j==1?amber:poppy;
                wind.Mark(q,.292f*z,hue,fade,Ink.Star,a);
                wind.Arc(pivot,spin*X,spin*Z,radius,a-1.976f,1.976f,.06f*z,hue,.823f*fade,a,16);
            }
        }else if(craft==4){
            for(int j=0;j<=design;j++){
                var pipe=At(-.745f+(j-design*.5f)*.579f,4.679f-.617f*j,-.78f);
                for(int i=0;i<12;i++){
                    float u=Repeat(clock*.461f+i*.298f+j*.157f,1);
                    var q=pipe+Y*(2.747f*u)+X*(u*u*1.799f)+Rad(t*1.79f+i+u*6.81f)*(.246f*u);
                    wind.Mark(q,(.203f+u*.357f)*z,paper,(.383f+.303f*w)*Sin(u*PI)*fade,Ink.Fog);
                }
            }
            wind.Mark(At(-.745f,.67f,.652f),1.186f*z,amber,(.47f+.18f*Sin(clock*7.37f))*fade);
        }
        for(int i=0;i<18;i++){
            float u=Repeat(clock*(.176f+.011f*(i%5))+i*.317f,1);
            float a=clock*1.679f+2.4f*i;
            float f=Sin(PI*u)*fade;
            Vector3 q;
            if(craft==0 || craft==1){
                q=At(-2.97f+u*5.99f,1.11f+.2f*i+.34f*Sin(a+u*3),1.28f+.927f*Cos(a));
                wind.Mark(q,(.043f+.047f*u)*z,paper,f*.67f,craft==0?Ink.Spark:Ink.Bubble);
            }else if(craft==2){
                q=At(Sin(a*.179f)*1.53f,2.76f-2.3f*u+.19f*Sin(a),.489f+u*.857f);
                wind.Mark(q,.088f*z,i%2==0?poppy:paper,.78f*f,Ink.Petal,a);
            }else if(craft==3){
                q=At(1.98f*Cos(a*.24f),1.47f+u*3.79f,.976f*Sin(a*.27f));
                wind.Mark(q,.149f*z,paper,f*.63f,Ink.Star,a);
            }else if(craft==4){
                q=At(-.745f+.339f*Sin(a)*u,.618f+u*1.27f,.621f+u*.71f);
                wind.Mark(q,.059f*z,i%3==0?poppy:amber,f,Ink.Spark);
            }else{
                q=At(1.281f*Cos(a*.217f)+u*.593f,4.183f-4.09f*u,.24f+Sin(a)*.514f+u*1.59f);
                wind.Mark(q,.193f*z,i%4==0?sky:paper,f*.864f,Ink.Feather,Sin(a)*.81f);
            }
        }
        if(answer<.001f)return;
        // The open letter separates into strips of ink. They rise around
        // the actual mailbox and rejoin above the craft's highest point.
        for(int j=0;j<5;j++){
            Vector3 Point(float u){
                float a=j*Tau/5+u*6.11f;
                var axis=r*Rad(a);
                return letter+axis*(2.437f*Sin(PI*u))+Y*(5.334f*u)+r*Z*(.942f*u);
            }
            float u=Clamp01((age-.23f*j)*.28f);
            for(int k=0;k<thread.Length;k++)thread[k]=Point(Max(.002f,u-.195f+k*.195f/(thread.Length-1)));
            wind.Stroke(thread,thread.Length,.052f,ink,paper,Sin(PI*u)*.951f,j*.36f);
            wind.Mark(Point(u),.338f,z>.9f?paper:sky,Sin(PI*u),Ink.Scroll,Sin(u*9+j)*.673f);
        }
        for(int j=0;j<22;j++){
            float a=Tau*j/22+t*.96f;
            var q=letter+Y*(age*1.063f+Sin(2*a)*.731f)+Rad(a)*(1.336f+age*.58f);
            wind.Mark(q,.129f+.069f*Sin(5*a),j%3==0?amber:ink,answer,j%2==0?Ink.Moth:Ink.Star,Sin(a));
        }
    }
}
