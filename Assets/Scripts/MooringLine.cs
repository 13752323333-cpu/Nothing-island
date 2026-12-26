using UnityEngine;
using static UnityEngine.Mathf;

// Flexible cord between a fixed peg and a moving ring. Positions are
// relative to the peg, even when the two mounts use different parents.
// A visitor can displace the span without unseating either end.
internal sealed class MooringLine {
    const int Links=14,Sides=6;
    readonly Vector3[] point=new Vector3[Links+1],old=new Vector3[Links+1];
    readonly Vector3[] shell=new Vector3[(Links+1)*Sides],normal=new Vector3[(Links+1)*Sides];
    readonly Vector2[] circle=new Vector2[Sides];
    readonly Mesh mesh;
    readonly Transform mount;
    readonly float radius,slack;
    bool ready;

    internal MooringLine(Transform parent,Material material,int kind,Color color,float radius,float slack){
        this.radius=radius;this.slack=slack;
        mount=new GameObject("活扣 · 旧绳").transform;
        mount.SetParent(parent,false);
        mesh=new Mesh{name="细绳"};
        mesh.MarkDynamic();
        var tint=new Color32[shell.Length];
        var uv=new Vector2[shell.Length];
        var faces=new int[Links*Sides*6];
        for(int k=0;k<Sides;k++){
            float a=2*PI*k/Sides;
            circle[k]=new Vector2(Cos(a),Sin(a));
            for(int j=0;j<=Links;j++){
                int v=j*Sides+k;
                tint[v]=color*(.86f+.14f*Cos(2*a-2.29f*j));
                uv[v]=new Vector2(kind,0);
                if(j>=Links)continue;
                int w=j*Sides+(k+1)%Sides,n=v*6;
                faces[n]=v;faces[n+1]=w;faces[n+2]=w+Sides;
                faces[n+3]=v;faces[n+4]=w+Sides;faces[n+5]=v+Sides;
            }
        }
        mesh.vertices=shell;mesh.uv=uv;mesh.colors32=tint;mesh.triangles=faces;
        mount.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var rend=mount.gameObject.AddComponent<MeshRenderer>();
        rend.sharedMaterial=material;
        rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    internal void Hide(){mount.gameObject.SetActive(false);ready=false;}
    static void Give(ref Vector3 a,Vector3 feet,float weight){
        var d=a-feet;
        d.y-=Clamp(d.y,.34f,1.63f);
        if(d.sqrMagnitude>=.575f)return;
        if(d.sqrMagnitude<1e-5f)d=Vector3.forward*.01f;
        a+=d.normalized*((.76f-d.magnitude)*weight);
    }
    internal void Step(Vector3 start,Vector3 end,Vector3 feet,Vector3? guest,float dt,Vector3 force){
        if(!mount.gameObject.activeSelf)mount.gameObject.SetActive(true);
        mount.position=start;
        feet-=start;guest-=start;end-=start;
        float spacing=(end.magnitude+slack)/Links;
        bool jump=!ready || dt<0 || dt>.2f || (point[Links]-end).sqrMagnitude>1.44f;
        if(jump){
            for(int j=0;j<=Links;j++){
                float f=(float)j/Links;
                old[j]=point[j]=end*f+Vector3.down*(slack*5*f*(1-f));
            }
            ready=true;
        }
        int steps=Clamp(CeilToInt(dt*90),1,14);
        float h=jump?0:dt/steps;
        var tip=point[Links];
        for(int k=0;k<steps;k++){
            point[Links]=Vector3.Lerp(tip,end,(k+1f)/steps);
            if(h>0)for(int j=1;j<Links;j++){
                var v=point[j]-old[j];
                old[j]=point[j];
                point[j]+=Vector3.ClampMagnitude(v,.036f)*Exp(-6*h)+force*(h*h);
            }
            for(int pass=0;pass<6;pass++){
                for(int j=0;j<Links;j++){
                    Vector3 d=point[j+1]-point[j];
                    float length=d.magnitude;
                    if(length<.0001f)continue;
                    var fix=d*((length-spacing)/length);
                    if(j!=0)point[j]+=fix*(j==Links-1?1:.5f);
                    if(j!=Links-1)point[j+1]-=fix*(j==0?1:.5f);
                }
                for(int j=1;j<Links;j++){
                    float weight=Min(1,Min(j,Links-j)*.39f);
                    Give(ref point[j],feet,weight);
                    if(guest.HasValue)Give(ref point[j],guest.Value,weight);
                }
            }
        }
        var axis=Vector3.right;
        for(int j=0;j<=Links;j++){
            var dir=(point[Min(Links,j+1)]-point[Max(0,j-1)]).normalized;
            if(Abs(Vector3.Dot(dir,axis))>.96f)axis=Abs(dir.y)>.8f?Vector3.right:Vector3.up;
            var side=Vector3.Cross(dir,axis).normalized;
            axis=Vector3.Cross(side,dir);
            for(int k=0;k<Sides;k++){
                int i=j*Sides+k;
                normal[i]=axis*circle[k].x+side*circle[k].y;
                shell[i]=point[j]+radius*normal[i];
            }
        }
        mesh.SetVertices(shell);mesh.SetNormals(normal);
    }
}
