using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Action=RainRoute.Action;

public sealed partial class Spirit {
    internal Transform TaintedWing=>rig.sides[1].forewing.bone;
}

// One reusable set of scenery for all seven shores and their separate dives.
// Markers have no collision. The optional reef owns a separate movable solid.
internal sealed partial class RainVista : System.IDisposable {
    readonly Transform root=new GameObject("第三声 · 云锁与七海").transform;
    readonly Material metal=new Material(Resources.Load<Shader>("RainRelief"));
    readonly Material mist=new Material(Resources.Load<Shader>("RainSignal"));
    readonly MaterialPropertyBlock paint=new MaterialPropertyBlock();
    static readonly Vector3 Y=Vector3.up,X=Vector3.right,Z=Vector3.forward;
    readonly MeshRenderer[] sky=new MeshRenderer[7],locks=new MeshRenderer[7];
    readonly MeshRenderer[] rings=new MeshRenderer[3],props=new MeshRenderer[3],spots=new MeshRenderer[3];
    readonly Mesh[] devices=RainFoundry.ShoreDevices();
    readonly MeshRenderer[] crests=new MeshRenderer[3];
    readonly MeshRenderer[] squall=new MeshRenderer[3],tracers=new MeshRenderer[3];
    readonly BoxCollider reefBlock;
    readonly MeshRenderer distant,cage,shackle,taint,wall,prize;
    readonly Mesh pillar=RainFoundry.Pillar(),bell=RainFoundry.Beacon();
    readonly Mesh wheel=RainFoundry.Wheel(),shard=RainFoundry.Shard(),crystal=RainFoundry.Crystal();
    readonly Vector3[] sources=new Vector3[7];
    internal readonly Vector3 Crown;
    readonly Color honey=C(0xffcb66);
    readonly Vector3[] lockAngles=new Vector3[7];
    static readonly int Chorus=Shader.PropertyToID("_Chorus"),Dye=Shader.PropertyToID("_Dye");
    static readonly int Bond=Shader.PropertyToID("_Bond"),Lustre=Shader.PropertyToID("_Lustre");
    float age;
    MeshRenderer Cast(Mesh mesh,Material material=null){
        var o=new GameObject(mesh.name);
        o.transform.SetParent(root,false);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=material?material:metal;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;r.enabled=false;
        return r;
    }
    internal RainVista(Meadow world){
        var chart=world.chart;
        var cloud=new ForestMesh(54).Upstream();
        var links=RainFoundry.Knot();
        var start=chart.Home(0);
        var face=world.wild.ShoreSite(0,0)-start;face.y=0;
        Crown=start+Quaternion.Euler(0,-20,0)*face.normalized*352+Y*92;
        for(int i=0;i<7;i++){
            var site=i==HiddenCove.Index?HiddenCove.Center:chart.islands[i].P;
            foreach(var pool in world.pools.all)if(pool.isle==i && !pool.shallow){site=pool.At(0,0);break;}
            sources[i]=site;
            sky[i]=Cast(cloud,mist);
            locks[i]=Cast(links);
            lockAngles[i]=new Vector3(0,i*51.43f,0);
        }
        distant=Cast(RainFoundry.SkyBell());
        cage=Cast(RainFoundry.Cage());shackle=Cast(RainFoundry.Chain());
        taint=Cast(WingInk());wall=Cast(Grotto());prize=Cast(shard);
        wall.gameObject.layer=IslandContact.MovingLayer;
        reefBlock=wall.gameObject.AddComponent<BoxCollider>();
        reefBlock.enabled=false;reefBlock.size=new Vector3(10.45f,5.86f,1.34f);
        reefBlock.center=new Vector3(0,-.83f,-.15f);
        for(int j=0;j<3;j++){crests[j]=Cast(devices[1]);rings[j]=Cast(wheel);props[j]=Cast(bell);spots[j]=Cast(shard);squall[j]=Cast(wheel);}
        SetupWeather();
        metal.SetVector(Bond,new Vector4(0,0,0,1));
    }
    static Mesh Grotto(){
        var m=new ForestMesh(622);
        for(int k=-6;k<=6;k++){
            float h=m.Range(1.6f,3.8f),x=k*.82f;
            var p=X*x+Z*m.Range(-.63f,.18f);
            var top=p+Y*h+X*m.Range(-.62f,.62f);
            m.Tube(p-Y*4,p,.61f,.79f,C(0x230f31),6,2);
            m.Tube(p,top,.79f,.025f,C(0x713684),6,2);
            m.Tube(p-Z*.79f,Vector3.Lerp(p,top,.56f)-Z*.35f,.061f,.012f,C(0xff6541),5,3);
        }
        return m.Bake("藏珠 · 暗礁");
    }
    static Mesh WingInk(){
        var m=new ForestMesh(602);
        Vector3 q=Vector3.zero;
        for(int i=1;i<=14;i++){
            float f=i/14f;
            Vector3 t=new Vector3(.26f*f,.078f*Sin(f*8),-.39f*f);
            m.Tube(q,t,.038f-.019f*f,.038f-.021f*f,C(0x3c1c53),6,2);
            if(i%4==0)m.Tube(t,t+new Vector3(.085f,.078f,-.008f),.018f,.002f,C(0x291324),5,2);
            q=t;
        }
        m.Oval(q,new Vector3(.027f,.052f,.031f),C(0x421a47),2,7,4);
        return m.Bake("初醒 · 沾墨");
    }
    void Set(MeshRenderer r,Vector3 p,Quaternion spin,float size,Color tint,float cleared=0,float lit=0){
        if(size<.006f){r.enabled=false;return;}
        r.enabled=true;
        var tr=r.transform;tr.SetPositionAndRotation(p,spin);tr.localScale=Vector3.one*size;
        paint.Clear();paint.SetColor(Lustre,tint);paint.SetVector(Bond,new Vector4(age,cleared,lit,1));r.SetPropertyBlock(paint);
    }
    // Mist Fir has four deep pools. Keep the jet over the one that
    // actually returned the player, rather than the first in the chart.
    internal void RestoreAt(int shore,Vector3 surface){
        if((uint)shore<7)sources[shore]=surface;
    }
    internal void Above(RainStory story,Vector3 player,float time,int sunrise=-1,float progress=0,bool hidden=false){
        age=time;
        float lift=1-InverseLerp(75,130,player.y);
        bool far=!hidden && !story.Healed && lift>0 && (player-Crown).sqrMagnitude<870*870;
        Quaternion tilt=Quaternion.Euler(0,28,Sin(time*.41f)*1.8f);
        float size=far?6.8f*lift:0;
        Set(distant,Crown,tilt,size,honey);
        for(int i=0;i<7;i++){
            var r=sky[i];float a=i==sunrise?SmoothStep(0,1,progress/1.7f):story.Free(i)?1:0;
            float flash=i==sunrise?Sin(PI*Clamp01(progress/3.6f)):0;
            Set(locks[i],Crown,tilt*Quaternion.Euler(lockAngles[i]),size*(1-a),honey);
            r.enabled=!hidden && lift>0 && (player-sources[i]).sqrMagnitude<1120*1120;
            if(!r.enabled)continue;
            var height=Lerp(185,130,a)+flash*109;
            float width=Lerp(9.5f,5.9f,a)+9*flash;
            r.transform.localScale=new Vector3(width,height*lift,width);
            r.transform.position=sources[i]-Y*1.3f;
            paint.Clear();paint.SetColor(Dye,C(RainBell.Pigment(i)));
            paint.SetVector(Chorus,new Vector4(time,a,flash,i*.83f));
            r.SetPropertyBlock(paint);
        }
    }
    internal void Landmarks(RainRoute route,RainStory story,Vector3 player,Vector3 heart,
        Vector3 encounter,int selection,float time,bool muted,bool snapped=false){
        age=time;
        int shore=route.Island;
        bool show=!muted && shore>=0;
        bool sea=route.Sea;
        float bright=.71f+.29f*Sin(time*3.75f);
        Color dye=show?C(RainBell.Pigment(shore)):honey;
        bool guardian=show && !sea && !story.Restored(shore,ShoreVisit.Heart(shore));
        float radius=guardian?(shore==0?.79f:1.14f):0;
        Set(cage,heart+Y*(radius*.9f),Quaternion.Euler(0,time*7,0),radius,dye,0,bright);
        FieldAt(heartGlow,sea?encounter:heart+Y*.97f,3,guardian?.98f:show && sea && !story.Free(shore)?.58f:0,0,guardian?honey:dye);
        Set(shackle,encounter,Quaternion.Euler(14,0,11),show && sea && !snapped && !story.Free(shore)?(shore==5?1.84f:.86f):0,dye);
        for(int j=0;j<3;j++){
            var ring=rings[j];var prop=props[j];var mote=spots[j];
            ring.enabled=prop.enabled=mote.enabled=sparks[j].enabled=crests[j].enabled=false;
            if(!show || (sea?story.Free(shore):story.StageReady(shore)))continue;
            bool lit=(story.Chord(shore,sea)&(1<<j))!=0;
            if(sea && ((route.Centre(j)-player).sqrMagnitude>18*18 || (encounter-player).sqrMagnitude<10*10))continue;
            var at=route.Spot(j,time);var q=route.Centre(j);
            var task=route.Task(j);
            var face=Quaternion.LookRotation(route.Facing(j,at,player));
            var spin=Quaternion.Euler(0,time*44+67*j,0);
            bool through=task==Action.Through || task==Action.Rise;
            bool rising=task==Action.Rise;
            bool echo=task==Action.Echo;
            bool lens=task==Action.Reflect;
            bool chase=task==Action.Catch;
            bool strike=task==Action.Strike;
            bool focus=selection==j;
            float gold=lit || (echo?RainRoute.Pulse(time,j):focus)?1:0;
            var hue=gold>0?honey:dye;
            bool flower=shore==3 && rising;
            bool device=shore>0 && !strike && (!through || flower);
            if(sea || !through && !device){
                var shape=sea?pillar:strike?crystal:bell;
                var filter=prop.GetComponent<MeshFilter>();
                if(filter.sharedMesh!=shape)filter.sharedMesh=shape;
                float drop=through?2.74f:device?1.49f:0;
                Set(prop,q-Y*drop,spin,sea?1.13f:1,hue,lit?1:0,gold);
            }
            if(device && !lit){
                var crest=crests[j];var asset=devices[shore];
                var filter=crest.GetComponent<MeshFilter>();
                if(filter.sharedMesh!=asset)filter.sharedMesh=asset;
                var turn=lens?Quaternion.LookRotation(at-q):shore==4 || shore==6?
                    Quaternion.LookRotation(-route.Facing(j,at,player)):spin;
                if(shore==3 && chase)turn*=Quaternion.Euler(39,0,0);
                float size=flower?2.38f:chase?shore==3?.45f:.74f:1;
                Set(crest,chase?at:q,turn,size,hue,0,gold*bright);
            }
            FieldAt(sparks[j],at,3,lit?.62f:through?.34f:gold>0?1:.57f,0,hue);
            if(lit)continue;
            var xy=rising || lens?Quaternion.Euler(90,time*19,0):face*Quaternion.Euler(0,0,time*20);
            float scale=through?2.4f:lens?1.41f:echo?1.4f-.53f*Cos((time+j*.29f)*3.8f):chase?.67f:1.02f;
            Set(ring,at,xy,scale,hue,0,gold*bright);
            if(lens || sea && strike || chase && (!device || shore==3))Set(mote,at,spin,chase?1.36f:.86f,hue,0,1);
        }
    }
    internal void CastWing(Spirit hero,bool active,float time){
        taint.enabled=false;
        if(!active || hero==null || !hero.root.gameObject.activeInHierarchy)return;
        var wing=hero.TaintedWing;
        Set(taint,wing.position,wing.rotation,1+Sin(time*4)*.04f,honey);
    }
    internal void Storm(bool active,int step,Vector3 player){
        for(int j=0;j<3;j++){
            var gate=squall[j];gate.enabled=tracers[j].enabled=false;
            if(!active || j<step)continue;
            FieldAt(tracers[j],BellStorm.Gate(player,j),3,j==step?1.13f:.63f,0,j==step?honey:C(0xbde8ff));
            Set(gate,BellStorm.Gate(player,j),Quaternion.Euler(0,0,age*26+j*40),4.84f,j==step?honey:C(0xbde8ff),0,j==step?1:0);
        }
    }
    internal void Cache(Vector3 q,bool show,bool cracked){
        wall.enabled=prize.enabled=false;
        if(!show){reefBlock.enabled=false;return;}
        Set(wall,q,Quaternion.identity,cracked?0:1,honey);
        reefBlock.enabled=!cracked;
        Set(prize,q+Z*3.3f+Y*Sin(age*1.56f)*.51f,Quaternion.Euler(0,age*46,0),2.35f,honey,0,1);
    }
    public void Dispose(){
        // A different shore may have replaced any of these shared meshes.
        for(int j=0;j<3;j++){
            if(props[j])props[j].GetComponent<MeshFilter>().sharedMesh=null;
            if(crests[j])crests[j].GetComponent<MeshFilter>().sharedMesh=null;
        }
        IslandResources.FreeMeshes(root);
        foreach(var mesh in devices)if(mesh)IslandResources.Free(mesh);
        // These mesh variants need not be attached at the time of exit.
        if(pillar)IslandResources.Free(pillar);
        if(crystal)IslandResources.Free(crystal);
        if(bell)IslandResources.Free(bell);
        IslandResources.Free(metal);IslandResources.Free(mist);
        IslandResources.Free(weather);IslandResources.Free(condensation);
    }
}
