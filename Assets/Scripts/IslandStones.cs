using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// One rock has one surface. Keep the rigid mesh for contact and assemble
// the same transformed vertices in small terrain cells for rendering.
// Unlike loose grasses these silhouettes must survive a long camera boom.
internal sealed class IslandStones : MonoBehaviour {
    const int Variants=8;
    static readonly int[] shale={0x667268,0x98866b,0x6a7162,0x88777a,0x826759,0x646871};
    static readonly int[] lichen={0x547e47,0x99944f,0x487e40,0x778448,0x896437,0x416261};
    readonly Dictionary<int,Mesh> forms=new Dictionary<int,Mesh>();
    readonly List<Mesh> batches=new List<Mesh>();
    Material stone;

    internal void Settle(IslandContact land,Place[] props,System.Func<int,Vector3,float,bool> blocked,
                         System.Action<Place,MeshCollider> register){
        var cells=new Dictionary<Vector3Int,List<CombineInstance>>();
        var ground=new MeshCollider[shale.Length];
        for(int i=0;i<ground.Length;i++)ground[i]=land.Field(i);
        int index=0;
        foreach(var a in props){
            if(a.n!="Stone" || a.isle<0)continue;
            var field=ground[a.isle];
            if(!Plant(field,a,blocked,out var normal))continue;
            var turn=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,a.r,0);
            int v=FloorToInt((index++*.618034f%1)*Variants);
            int key=a.isle*Variants+v;
            if(!forms.TryGetValue(key,out var mesh))forms[key]=mesh=Build(v,a.isle);
            var rock=new GameObject(a.n){layer=IslandContact.Layer};
            var t=rock.transform;
            t.SetParent(transform,false);
            t.SetPositionAndRotation(a.P,turn);
            t.localScale=new Vector3(a.s,a.h,a.s);
            var solid=rock.AddComponent<MeshCollider>();
            solid.sharedMesh=mesh;
            register?.Invoke(a,solid);
            var cell=new Vector3Int(FloorToInt(a.x/55),a.isle,FloorToInt(a.z/55));
            if(!cells.TryGetValue(cell,out var list))cells[cell]=list=new List<CombineInstance>();
            list.Add(new CombineInstance{mesh=mesh,transform=t.localToWorldMatrix});
        }
        stone=new Material(Resources.Load<Shader>("TrailSetting"));
        foreach(var pair in cells){
            var label="林石 · "+pair.Key;
            var mesh=new Mesh{name=label};
            if(pair.Value.Count*140>65534)mesh.indexFormat=IndexFormat.UInt32;
            mesh.CombineMeshes(pair.Value.ToArray(),true,true);
            mesh.UploadMeshData(true);
            var group=new GameObject(label);
            group.transform.SetParent(transform,false);
            group.AddComponent<MeshFilter>().sharedMesh=mesh;
            group.AddComponent<MeshRenderer>().sharedMaterial=stone;
            batches.Add(mesh);
        }
    }

    // Do not use Chart.Floor at a tessellated coast. It can report a
    // height outside the last triangle, or above a cut made by a pool.
    static bool Plant(MeshCollider field,Place rock,System.Func<int,Vector3,float,bool> blocked,out Vector3 normal){
        normal=Vector3.up;
        var bounds=field.bounds;
        float start=bounds.max.y+2,depth=bounds.size.y+4;
        bool Sample(Vector3 p,out RaycastHit hit){
            p.y=start;
            return field.Raycast(new Ray(p,Vector3.down),out hit,depth);
        }
        var origin=rock.P;
        var inward=bounds.center-origin;
        inward.y=0;inward.Normalize();
        var tangent=Vector3.Cross(Vector3.up,inward);
        float span=Max(.42f,rock.s);
        var chosen=origin;
        var slope=Vector3.up;
        float best=float.NegativeInfinity;
        // Beyond a concave coast the nearest ledge can be to the side.
        // Widen the arc only if the local inward search found no full seat.
        for(int k=0;k<513;k++){
            int step=k<=80?(k+3)/4:8+(k-81)/9;
            float spread=k==0?0:k%4==1?0:k%4==2?.57f:k%4==3?-.57f:.29f;
            if(k>80)spread=((k-81)%9-4)*.243f;
            var p=origin+(inward+tangent*spread)*(step*Max(.91f,span*.63f));
            if(!Sample(p,out var center))continue;
            p=center.point;
            if(k!=0 && blocked(rock.isle,p,1.36f*rock.s))continue;
            float support=center.normal.y;
            var average=center.normal*2;
            int count=0;
            for(int i=0;i<6;i++){
                var foot=p+ForestMesh.Rad(PI*i/3)*(.92f*span);
                if(!Sample(foot,out var other) || Abs(p.y-other.point.y)>.98f*span+.23f)continue;
                average+=other.normal;
                support+=other.normal.y;
                count++;
            }
            float score=count+support*.18f-.027f*step;
            if(score<=best)continue;
            best=score;chosen=p;slope=average.normalized;
            if(count==6 && slope.y>.68f)break;
        }
        if(float.IsNegativeInfinity(best))return false;
        // Put the waist just inside the field. A little of the upper
        // shoulder remains exposed even on a small, flat chip.
        rock.x=chosen.x;rock.z=chosen.z;rock.y=chosen.y-.063f*rock.h;
        normal=Vector3.RotateTowards(Vector3.up,slope,.69f,0);
        return true;
    }

    // Uneven bedding planes, a chipped shoulder and a much narrower
    // broken top. Adjacent contours share vertices down to the buried toe.
    static Mesh Build(int variant,int island){
        const int sides=16,rings=7;
        var verts=new Vector3[rings*sides+2];
        var tint=new Color32[verts.Length];
        var uv=new Vector2[verts.Length];
        var tris=new int[rings*sides*6];
        float seed=variant*2.61f+.83f*island;
        float aspect=.83f+.121f*Cos(seed);
        var lean=ForestMesh.Rad(seed)*.223f;
        var baseTone=ForestMesh.C(shale[island])*(.88f+.15f*Sin(seed));
        var moss=ForestMesh.C(lichen[island]);
        for(int i=0;i<sides;i++){
            float a=2*PI*i/sides;
            float r=1+.077f*Sin(a*3+seed)+.068f*Cos(a*5-seed)+.043f*Cos(a*7+seed);
            var dir=new Vector3(Cos(a),0,aspect*Sin(a));
            float bed=.069f*Cos(a+seed)+.039f*Sin(2*a+seed);
            float split=.5f+.5f*Sin(4*a-seed);
            for(int j=0;j<rings;j++){
                int id=j*sides+i;
                float f=j/(rings-1f);
                float height=j switch {0=>-.67f,1=>-.32f,2=>.018f,3=>.164f,4=>.322f,5=>.433f,_=>.478f};
                height+=bed*(.69f+.31f*f)+.018f*Sin(j*2.11f+a*5-seed);
                float cut=j switch {0=>.709f,1=>.962f,2=>1.021f,3=>.951f,4=>.786f,5=>.551f,_=>.274f};
                cut-=split*.063f*Cos(j*.85f+seed);
                verts[id]=dir*(r*cut)+lean*(height+.24f)+Vector3.up*height;
                float stain=InverseLerp(.382f,.87f,split*.76f+.17f*Sin(j+seed)+.31f*f);
                tint[id]=Color.Lerp(baseTone,moss,.42f*stain)*Lerp(.43f,1.14f,f);
                uv[id]=new Vector2(-1,f);
            }
        }
        int top=sides*rings,bottom=top+1;
        verts[top]=lean*.721f+Vector3.up*.502f;verts[bottom]=Vector3.down*.68f;
        tint[top]=baseTone*1.092f;tint[bottom]=baseTone*.412f;
        uv[top]=new Vector2(-1,1);uv[bottom]=new Vector2(-1,0);
        int n=0;
        void Face(int a,int b,int c){tris[n++]=a;tris[n++]=b;tris[n++]=c;}
        for(int i=0;i<sides;i++){
            int next=(i+1)%sides;
            Face(bottom,i,next);
            Face(top,top-sides+next,top-sides+i);
            for(int j=0;j<rings-1;j++){
                int a=j*sides+i,b=j*sides+next;
                Face(a,a+sides,b);Face(b,a+sides,b+sides);
            }
        }
        var mesh=new Mesh{name="岛石 · "+island+"/"+variant,vertices=verts,triangles=tris,colors32=tint,uv2=uv};
        mesh.RecalculateNormals();
        return mesh;
    }
    void OnDestroy(){
        foreach(var form in forms.Values)IslandResources.Free(form);
        foreach(var cell in batches)IslandResources.Free(cell);
        IslandResources.Free(stone);
    }
}
