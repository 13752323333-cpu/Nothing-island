using System;
using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;
using Object=UnityEngine.Object;

// A small seventh island with its own physical bowl. Keep it outside the
// Blender forest/seed indices so older saves still refer to the same 18 seeds.
public sealed class HiddenCove : IDisposable {
    public const int Index=TideMoment.Door;
    public const string Name="藏潮岛";
    public const float Size=35;
    public static readonly Vector3 Center=new Vector3(-207,5,-31);
    public static Vector3 Spawn=>Center+new Vector3(0,2,-18);
    public static bool Above(Vector3 p){
        var v=p-Center;
        return v.x*v.x+v.z*v.z<39*39;
    }
    public static IslandPools.Pool NewLake()=>new IslandPools.Pool{
        isle=Index,x=Center.x,z=Center.z,level=Center.y,rx=11,rz=11,depth=6,spring=true,
        color=new Color32(35,154,126,255)
    };
    static readonly Vector3 Y=Vector3.up;
    const float Tau=2*Mathf.PI;
    readonly Transform root;
    readonly Material paint;
    readonly IslandPools.Pool lake;
    static Vector3 Point(float a,float r){
        float coast=Mathf.InverseLerp(17,Size,r);
        float distance=r+coast*(2* Mathf.Sin(3*a)+1.35f*Mathf.Cos(7*a));
        float h=r<=11?Mathf.Lerp(-6,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,11,r))):
            Mathf.Min(1.35f,(r-11)*.27f)+coast*(Mathf.Sin(a*3)+.64f*Mathf.Cos(a*5));
        return Rad(a)*distance+Y*h;
    }
    public HiddenCove(IslandPools pools){
        lake=pools.secret;
        paint=new Material(Resources.Load<Shader>("Haven"));
        var m=new ForestMesh(497);
        const int sides=72;
        var bark=C(0x42504f);var leaf=C(0x278361);var warm=C(0xffda77);
        for(int j=0;j<sides;j++){
            float a=j*Tau/sides,b=(j+1)*Tau/sides;
            for(int k=0;k<35;k++){
                var tint=C(k<10?0x296e73:k<13?0x9eb889:0x4c9f74)*m.Range(.88f,1.07f);
                var u=Point(a,k);var v=Point(b,k);var w=Point(b,k+1);var z=Point(a,k+1);
                if(k>0)m.Facet(u,v,w,tint,0,true);
                m.Facet(u,w,z,tint,0,true);
            }
            var top=Point(a,35);var next=Point(b,35);
            var p=top*.83f-Y*(10+4*Mathf.Sin(a*5));var q=next*.83f-Y*(10+4*Mathf.Sin(b*5));
            m.Quad(top,next,q,p,bark,1,true);m.Facet(p,q,-Y*26,bark*.79f,1,true);
            if(j%3==0){
                var tip=top-Y*m.Range(5,15);
                m.StemArc(top,top+Rad(a)*2-Y*3,tip,.136f,.044f,leaf,6,2);
                for(int n=0;n<12;n++){
                    var r=Vector3.Lerp(top,tip,n/12f);
                    m.Facet(r,r+Rad(n*2.4f)*.81f,r-Y*.97f,leaf,2);
                }
            }
        }
        // Willow trees encircle a clear flight path from the south.
        for(int i=0;i<16;i++){
            float a=i*Tau/16;
            if(Mathf.Sin(a)<-.88f)continue;
            var foot=Point(a,m.Range(19,31));var head=foot+Y*m.Range(7,14)+Rad(a+1.9f)*2.3f;
            m.StemArc(foot-Y,foot+Y*4,head,.99f,.39f,bark,9,1,true);
            for(int k=0;k<6;k++){
                var b=head+Rad(k*2.4f)*m.Range(2.2f,4.8f)+Y*m.Range(-1.1f,2.6f);
                m.StemArc(head-Y,b+Y*1.6f,b,.35f,.073f,bark,7,1);
                m.Crown(b,new Vector3(3.12f,1.7f,3.31f),Color.Lerp(leaf,C(0x7abb6e),m.Range(.07f,.89f)),11);
                for(int f=0;f<6;f++){
                    var d=b+Rad(f*2.4f)*2.51f;
                    var end=d-Y*m.Range(2,6.5f);
                    m.Tube(d,end,.05f,.011f,leaf,4,2,false);
                    for(int n=0;n<8;n++){
                        var u=Vector3.Lerp(d,end,n/8f);
                        m.Facet(u,u+Rad(n*2.4f)*.32f,u-Y*.87f,leaf*1.26f,2);
                    }
                    if(k==1 && f==1)m.Oval(end,new Vector3(.19f,.43f,.19f),warm,3);
                }
            }
        }
        for(int i=0;i<1050;i++){
            float a=i*2.39996f;var q=Point(a,m.Range(11,34));
            for(int k=0;k<5;k++){
                var d=Rad(k*1.25f+a);
                m.Facet(q-Y*.052f,q+d*.21f,q+Y*m.Range(.27f,1.25f)+Rad(a)*.64f,leaf*m.Range(.91f,1.63f),2);
            }
            if(i%21==0)m.Oval(q,new Vector3(.77f,.5f,.63f),C(0x466267),1);
        }
        root=m.Place(Name,paint,Center);
        var water=new Mesh{name="藏潮 · 潭面"};
        var points=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var tris=new List<int>();
        for(int k=0;k<=12;k++)for(int j=0;j<sides;j++){
            float a=Tau*j/sides;int n=points.Count;
            points.Add(Rad(a)*k);colors.Add(lake.color);
            uv.Add(new Vector2(-Point(a,k).y,lake.depth));
            if(k==0)continue;
            int u=k*sides+(j+1)%sides;
            if(k>1){tris.Add(n-sides);tris.Add(u-sides);tris.Add(u);}
            tris.Add(n-sides);tris.Add(u);tris.Add(n);
        }
        water.SetVertices(points);water.SetUVs(0,uv);water.SetColors(colors);water.SetTriangles(tris,0);
        var obj=new GameObject("苇间潭"){layer=IslandMirror.WaterLayer};
        obj.transform.SetParent(root,false);
        obj.AddComponent<MeshFilter>().sharedMesh=water;
        lake.renderer=obj.AddComponent<MeshRenderer>();
        lake.renderer.sharedMaterial=pools.all[0].renderer.sharedMaterial;
        lake.renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Physics.SyncTransforms();
    }
    public void Step(float t){paint.SetFloat("_T",t);}
    public void Dispose(){
        void Release(Object a){
            if(!a)return;
            if(Application.isPlaying)Object.Destroy(a);else Object.DestroyImmediate(a);
        }
        if(root){
            foreach(var m in root.GetComponentsInChildren<MeshFilter>())Release(m.sharedMesh);
            Release(root.GetComponent<MeshCollider>().sharedMesh);Release(root.gameObject);
        }
        Release(paint);
    }
}
