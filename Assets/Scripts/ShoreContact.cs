using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // Extract the structural pieces of a particular toy after it has been
    // seated. The cut-paper trails, petals and steam do not become walls.
    internal static Mesh ShoreShape(Mesh source,Vector4 feet,float pivot,bool swing){
        var m=new ForestMesh(0);
        source.GetVertices(m.p);
        source.GetUVs(0,m.uv);
        for(int i=0;i<m.p.Count;i++){
            var q=m.p[i];
            if(swing)q.y-=pivot;
            else if(q.y<.348f){
                float delta=feet[(q.x<0?0:1)+(q.z<0?0:2)];
                q.y+=delta*(1-SmoothStep(0,1,InverseLerp(.017f,.348f,q.y)));
            }
            m.p[i]=q;
        }
        var triangles=source.triangles;
        for(int j=0;j<triangles.Length;j+=3){
            var tag=m.uv[triangles[j]];
            if(tag.x<25.5f || tag.x>39.5f || tag.y==3)continue;
            bool hanging=pivot>0 && tag.y>.5f && tag.y<2.5f;
            if(hanging!=swing)continue;
            m.ids.Add(triangles[j]);m.ids.Add(triangles[j+1]);m.ids.Add(triangles[j+2]);
        }
        m.SolidSkin(0,Skin.Structure,.039f);
        return m.hard.Count==0?null:m.Bake(source.name+" · "+(swing?"坠饰":"骨架"),true);
    }
}

internal sealed partial class ShoreKin {
    sealed class Frame {
        internal MeshCollider fixedPart,mobile;
        internal WaterBody pendulum;
        internal float angle;
        internal void Clear(){
            if(fixedPart)fixedPart.enabled=false;
            if(mobile)mobile.enabled=false;
            angle=0;
        }
    }
    sealed class Fitted {
        internal Mesh shell,swing;
        internal Vector4 feet;
        internal void Release(){IslandResources.Free(shell);IslandResources.Free(swing);}
    }
    readonly Frame[] frame=new Frame[9];
    readonly Dictionary<Mesh,Fitted> hulls=new Dictionary<Mesh,Fitted>();
    readonly SwimCourse[] animals=new SwimCourse[4];
    readonly float[] footingY=new float[4],lastStep=new float[4];
    CapsuleCollider gauge;
    Vector3 smallHare;
    static readonly int Hinge=Shader.PropertyToID("_Hinge");

    void Unseat(){
        foreach(var part in frame)part?.Clear();
        System.Array.Clear(animals,0,animals.Length);
        System.Array.Clear(lastStep,0,lastStep.Length);
    }
    void FreeHulls(){
        Unseat();
        foreach(var shape in hulls.Values)shape.Release();
        hulls.Clear();
    }
    static MeshCollider Fixture(Transform owner){
        owner.gameObject.layer=IslandContact.MovingLayer;
        var c=owner.gameObject.AddComponent<MeshCollider>();
        c.enabled=false;
        return c;
    }
    Fitted Hull(Transform owner,Vector4 floor,float pivot){
        var source=owner.GetComponent<MeshFilter>().sharedMesh;
        if(!hulls.TryGetValue(source,out var shape)){
            shape=new Fitted();
            hulls.Add(source,shape);
        }else if(shape.feet==floor)return shape;
        else shape.Release();
        shape.feet=floor;
        shape.shell=ForestMesh.ShoreShape(source,floor,pivot,false);
        if(pivot>0)shape.swing=ForestMesh.ShoreShape(source,floor,pivot,true);
        return shape;
    }
    void Settle(){
        for(int i=0;i<frame.Length;i++){
            if(Living(i) || !Toy(i) && i%3!=2)continue;
            var tr=models[i];
            var parts=frame[i]??=new Frame();
            float pivot=Toy(i)?0:i==2?2.153f:i==5?2.035f:0;
            var shape=Hull(tr,footing[i],pivot);
            if(!parts.fixedPart)parts.fixedPart=Fixture(tr);
            parts.fixedPart.sharedMesh=shape.shell;
            parts.fixedPart.enabled=shape.shell!=null;
            if(!shape.swing)continue;
            if(!parts.mobile){
                var hinge=new GameObject("风里 · 吊钩").transform;
                hinge.SetParent(tr,false);
                hinge.localPosition=Y*pivot;
                parts.mobile=Fixture(hinge);
                // Unit world scale. This trigger only measures a swept turn.
                if(!gauge)gauge=WaterBody.Gauge(tr);
                parts.pendulum=new WaterBody(hinge,gauge,1.99f,IslandContact.MovingLayer);
            }
            parts.mobile.sharedMesh=shape.swing;
            parts.mobile.transform.localRotation=Quaternion.identity;
            parts.mobile.enabled=true;
        }
        if(HasVisit(Island)){
            var tr=returned[Island];
            if(Island==0)smallHare=tr.position;
            else{
                if(!tr.TryGetComponent<MeshCollider>(out var c))c=Fixture(tr);
                c.sharedMesh=Hull(tr,homeFeet,0).shell;
                c.enabled=c.sharedMesh!=null;
            }
        }
        Physics.SyncTransforms();
    }
    // The vertex shader and swept collision use the very same angle.
    // A shoulder touching the lamp pushes it away from the visitor.
    float Swing(int i,float t,float dt,Vector3 player,Vector3? guest){
        var parts=frame[i];
        if(parts==null || !parts.mobile || !parts.mobile.enabled)return 0;
        var pivot=parts.mobile.transform;
        float Pressure(Vector3 at){
            var d=models[i].InverseTransformPoint(at+Y);
            float f=1-SmoothStep(0,1,InverseLerp(.72f,1.92f,d.sqrMagnitude));
            return -Clamp(d.x*3,-1,1)*f;
        }
        float answer=Pressure(player)+(guest.HasValue?Pressure(guest.Value):0);
        float wave=Sin(t*(i==5?2.715f:1.643f)+.37f);
        float goal=wave*((i==5?.053f:.029f)+.067f*bloom[i])+.295f*Clamp(answer,-1,1);
        float next=MoveTowards(parts.angle,goal,dt*1.32f);
        var rotation=models[i].rotation*Quaternion.AngleAxis(next*Rad2Deg,Z);
        if(parts.pendulum.TurnTo(rotation,player,guest)){
            parts.angle=next;
            pivot.rotation=rotation;
        }
        return parts.angle;
    }

    // Startled witnesses move aside and settle on the nearby ground.
    // Their story markers stay put so an interaction never becomes a chase.
    Vector3 GiveRoom(int i,Vector3 home,float lift,float time,Vector3 feet,Vector3? guest){
        bool bird=i==3,small=i==9;
        int species=bird?3:i==6?1:0;
        float growth=small?WildSize.Kit/WildSize.Rabbit:1;
        float h=WildSize.Centre(species)*growth;
        float reach=WildSize.Radius(species)*growth;
        // Trace from above the last step, including a descent across the
        // edge of the old probe. Losing the floor used to snap a deer or
        // hare back to its spawn altitude halfway through the sidestep.
        int slot=i/3;
        float dt=time-lastStep[slot];
        if(lastStep[slot]==0 || dt<0 || dt>.32f)footingY[slot]=home.y;
        lastStep[slot]=time;
        var target=new Vector3(home.x,footingY[slot]+h+lift,home.z);
        var q=animals[slot].Follow(time,target,feet,guest,ForestMesh.Rad(i+Island),reach,
            reach*(i==6?.48f:.4f),true,shore:true)-Y*h;
        float y=home.y;
        if((q-target+Y*h).sqrMagnitude>.0001f || Abs(footingY[slot]-home.y)>.01f){
            float ground=IslandContact.Surface(q-Y*lift,1.09f);
            y=Abs(ground-footingY[slot])<=1.26f?ground:footingY[slot];
        }
        footingY[slot]=MoveTowards(footingY[slot],y,Max(0,dt)*8.1f);
        q.y=footingY[slot]+lift;
        return q;
    }
}
