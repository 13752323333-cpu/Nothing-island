using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Physical geometry is independent of the distance-based renderer pool. A fast
// landing (or the first frame after a return) must already see the whole island.
public sealed class IslandContact {
    const int Layer=30;
    const int Mask=1<<Layer;
    const float EyeRadius=.21f;
    readonly Dictionary<string,Mesh> surfaces=new Dictionary<string,Mesh>();
    readonly Transform root=new GameObject("Island surfaces").transform;

    // The Blender exporter exchanges Y/Z. Reverse the winding for PhysX, except
    // for the hand-authored bridge deck and the separately baked landmark.
    public void Read(string name,Vector3[] points,int[] indices,Color32[] colors){
        bool elder=name=="Elder",tree=name=="Maple"||name=="Laurel"||name=="Cherry";
        bool study=name=="Path elder",bridge=name=="RootSpan";
        if(!elder&&!tree&&!study&&!bridge&&!name.StartsWith("Field")&&!name.StartsWith("Rock")&&
            name!="Stone"&&name!="Basalt"&&name!="Banks"&&name!="Mill"&&name!="Chimes"&&name!="Halo")return;
        var faces=new List<int>(indices.Length);
        for(int i=0;i<indices.Length;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(study && colors[a].a!=0 && colors[a].a!=4)continue;
            bool flip=!study;
            if(tree||elder||bridge){
                Vector3 x=points[a],y=points[b],z=points[c];
                Vector3 mid=(x+y+z)/3;
                float radius2=mid.x*mid.x+mid.z*mid.z;
                if(bridge){
                    // Keep the solid arch, including its underside, but skip
                    // decorative moss, small dangling leaves and vine threads.
                    float deck=1.16f+.087f*Mathf.Cos(1.1f*mid.x)-.019f*mid.x*mid.x-
                        Mathf.Max(0,Mathf.Abs(mid.x)-5.63f)*.18f;
                    Vector3 normal=Vector3.Cross(y-x,z-x);
                    if(normal.sqrMagnitude<.000075f)continue;
                    if(mid.y>deck-.1f && normal.y>.009f)flip=false;
                }else{
                    // Retain the bole, flared roots and load-bearing branches.
                    // Ignore the leaf clumps and thin hanging vines.
                    float longest=Mathf.Max((x-y).sqrMagnitude,Mathf.Max((x-z).sqrMagnitude,(y-z).sqrMagnitude));
                    if(elder){
                        if(radius2>11.9f || (mid.y>4.3f && radius2>1.1f && longest<1.45f))continue;
                    }else if(radius2>3.78f || (radius2>.42f && (longest<.62f||mid.y>3.25f)))continue;
                }
            }
            faces.Add(a);faces.Add(flip?c:b);faces.Add(flip?b:c);
        }
        var mesh=new Mesh{name=name+" | solid",indexFormat=points.Length>65534?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.vertices=points;mesh.SetTriangles(faces,0);
        surfaces.Add(name,mesh);
    }
    public void Build(Place[] props,Place landmark,System.Func<Place,Mesh> groveShape=null){
        foreach(var a in props){
            bool pool=a.n=="Pool";
            // Use the same seeded trunk bend and terrain-adjusted roots for physics at every LOD.
            Mesh shape=a.n=="Elder"&&a.isle==0?groveShape?.Invoke(a):null;
            if(!shape && !surfaces.TryGetValue(a==landmark?"Path elder":a.n,out shape)&&!pool)continue;
            var obj=new GameObject(a.n){layer=Layer};
            obj.transform.SetParent(root,false);
            obj.transform.SetPositionAndRotation(a.P,Quaternion.Euler(0,a.r,0));
            obj.transform.localScale=new Vector3(a.s,a.h,a.s);
            if(pool){
                // The spirit skims the water at the crests of the tiny waves.
                var water=obj.AddComponent<BoxCollider>();
                water.center=new Vector3(0,-.697f,0);water.size=new Vector3(16.71f,.1f,18.7f);
            }else obj.AddComponent<MeshCollider>().sharedMesh=shape;
        }
        Physics.SyncTransforms();
    }
    public static float Surface(Vector3 feet,float above=.26f){
        return Physics.Raycast(feet+Vector3.up*above,Vector3.down,out var hit,100,Mask,QueryTriggerInteraction.Ignore)
            ? hit.point.y : -100;
    }
    public static float Reach(Vector3 origin,Vector3 direction,float distance,float radius){
        return Physics.SphereCast(origin,radius,direction,out var hit,distance,Mask,QueryTriggerInteraction.Ignore)
            ? Mathf.Max(0,hit.distance-.035f):distance;
    }
    public static Vector3 CameraPosition(Vector3 focus,Vector3 back,float zoom,float dt,ref float boom){
        float safe=Reach(focus,back,zoom,EyeRadius);
        // Retract immediately, extend gradually. At a wall the boom can pivot
        // above the character instead of travelling through the back of its head.
        boom=boom<=0?safe:Mathf.Min(safe,Mathf.Lerp(boom,safe,1-Mathf.Exp(-dt*6)));
        var offset=back*boom;
        if(boom<2.2f){
            offset.y+=Mathf.Max(0,2.2f-boom)*1.14f;
            var ray=offset.normalized;
            offset=ray*Reach(focus,ray,offset.magnitude,EyeRadius);
        }
        return focus+offset.normalized*Mathf.Max(.04f,offset.magnitude);
    }
}

// Feet are the network and rendering origin. The capsule lives on a separate
// object so animation, wing beats and head tilt never change its physics pose.
public sealed class SpiritMotor {
    readonly CharacterController body;
    public SpiritMotor(Transform owner){
        var obj=new GameObject("Spirit capsule");
        obj.transform.SetParent(owner,false);
        body=obj.AddComponent<CharacterController>();
        body.height=1.94f;body.radius=.51f;body.center=Vector3.up*.97f;
        body.slopeLimit=51;body.stepOffset=.22f;body.skinWidth=.014f;body.minMoveDistance=0;
    }
    public Vector3 Reset(Vector3 spawn,bool land=true){
        float surface=IslandContact.Surface(spawn,1.36f);
        if(land && surface>-90)spawn.y=surface;
        body.enabled=false;
        body.transform.position=land?spawn+Vector3.up*.12f:spawn;
        body.enabled=true;
        if(land)body.Move(Vector3.down*.24f);
        return body.transform.position;
    }
    public Vector3 Move(Vector3 velocity,float dt,bool rise,bool sink,ref bool grounded,ref float up){
        if(dt<=0)return body.transform.position;
        if(rise&&grounded){grounded=false;up=6;}
        int count=Mathf.Max(1,Mathf.CeilToInt(dt*Mathf.Max(velocity.magnitude,Mathf.Abs(up))/.15f));
        float step=dt/count;
        for(int i=0;i<count;i++){
            if(!grounded)up=Mathf.MoveTowards(up,rise?6.8f:sink?-9:-1.28f,step*13);
            float dy=grounded?-.055f-velocity.magnitude*step*.72f:Mathf.Min(up*step,39-body.transform.position.y);
            var flags=body.Move(velocity*step+Vector3.up*dy);
            if((flags&CollisionFlags.Above)!=0 && up>0)up=0;
            grounded=!rise && (flags&CollisionFlags.Below)!=0;
            if(grounded)up=0;
        }
        return body.transform.position;
    }
}
