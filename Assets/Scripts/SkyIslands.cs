using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The outer ridge, high terraces, aqueduct and gate are world geometry.
// Build once in three batches; only the distant ridge and water are passable.
public sealed class SkyIslands {
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color> colors=new List<Color>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> indices=new List<int>();
    readonly Material mat=new Material(Resources.Load<Shader>("SkyIslands"));
    readonly Color slate=new Color(.26f,.38f,.46f),jade=new Color(.28f,.64f,.46f),
        stone=new Color(.66f,.72f,.65f),gold=new Color(.94f,.72f,.35f),ice=new Color(.48f,.93f,.89f);
    static Vector3 Up=>Vector3.up;
    static Vector3 Circle(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,float kind=0){
        if(Vector3.Cross(b-a,c-a).sqrMagnitude<.0000001f)return;
        int first=points.Count;
        points.Add(a);points.Add(b);points.Add(c);
        for(int k=0;k<3;k++){colors.Add(tint);uv.Add(new Vector2(kind,0));indices.Add(first+k);}
    }
    void Band(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float kind=0){
        Tri(a,b,c,tint,kind);Tri(a,c,d,tint,kind);
    }
    void Spire(Vector3 a,Vector3 b,float bottom,float top,Color tint,int count=8,float kind=0){
        Vector3 axis=(b-a).normalized;
        Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.95f?Vector3.right:Up).normalized;
        Vector3 v=Vector3.Cross(axis,u);
        Vector3 Dir(float t)=>u*Mathf.Cos(t)+v*Mathf.Sin(t);
        for(int i=0;i<count;i++){
            var d=Dir(i*Mathf.PI*2/count);var e=Dir((i+1)*Mathf.PI*2/count);
            Band(a+bottom*d,a+bottom*e,b+top*e,b+top*d,tint,kind);
            Tri(a,a+bottom*e,a+bottom*d,tint,kind);
            Tri(b,b+top*d,b+top*e,tint,kind);
        }
    }
    void Terrace(Vector3 center,float r,float seed){
        const int n=35;
        Vector3 At(int j,float size,float h){
            float a=(j%n)*(2*Mathf.PI/n);
            float wave=.075f*Mathf.Sin(a*4+seed)+.062f*Mathf.Sin(9*a-seed)+.041f*Mathf.Cos(15*a+seed);
            return center+Circle(a)*((1+wave)*size*r)+Up*(h*r);
        }
        for(int j=0;j<n;j++){
            var a=At(j,1,0);var b=At(j+1,1,0);
            var c=At(j,.94f,-.13f);var d=At(j+1,.94f,-.13f);
            var e=At(j,.72f,-.47f+.112f*Mathf.Cos(j*1.56f));var f=At(j+1,.72f,-.47f+.112f*Mathf.Cos((j+1)%n*1.56f));
            Tri(center,b,a,Color.Lerp(jade,stone,.13f+.12f*Mathf.Sin(j)));
            Band(a,b,d,c,jade*.84f);
            Band(c,d,f,e,slate*(1+.18f*Mathf.Sin(j*4.73f)));
            Tri(e,f,center-Up*r*1.31f,slate*.77f);
            if(j%4==0)Spire(e-Up*r*(.23f+.22f*Mathf.Sin(j*3.6f)),e+Up*r*.12f,.04f,r*.113f,slate*.82f,6);
        }
        for(int i=0;i<6;i++){
            var foot=center+Circle(i*2.4f+seed)*(r*(.27f+.066f*i));
            float h=r*(i==0?1.54f:.31f+.047f*i);
            Spire(foot,foot+Up*h,r*.108f,r*.067f,stone,7);
            Spire(foot+Up*h,foot+Up*(h+r*.057f),r*.098f,r*.098f,gold,7);
            Spire(foot+Up*(h+r*.057f),foot+Up*(h+r*.39f),r*.079f,.02f,ice,7,1);
        }
    }
    void Gate(){
        var center=new Vector3(3,57,112);
        Vector3 Radial(float a)=>new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
        for(int i=0;i<48;i++){
            float a=i*Mathf.PI/24;
            var v=Radial(a);var w=Radial(a+Mathf.PI/24);
            Vector3 p=center+v*43,q=center+w*43;
            if(i!=5&&i!=18&&i!=19&&i!=30){
                Spire(p,q,2.33f,2.33f,stone,8);
                Spire(p+Vector3.back*2.27f,q+Vector3.back*2.27f,.24f,.24f,gold,5,1);
            }
            Spire(center+v*38,center+w*38,.32f,.32f,gold,6,1);
            if(i%4==0){
                Spire(p-v*5,p+v*4,1.46f,2.24f,slate,6);
                Spire(p+v*4,p+v*(i%12==0?15:8),2.18f,.043f,gold,6);
                Spire(p+Vector3.back*2,p+Vector3.back*4,1.56f,.05f,ice,6,1);
            }
        }
        Spire(center-Up*12,center,.08f,4.3f,ice,7,1);
        Spire(center,center+Up*10,4.3f,.08f,ice,7,1);
    }
    void Aqueduct(){
        var start=new Vector3(-54,26,-49);
        var along=new Vector3(-.71f,0,-.704f).normalized;
        for(int i=0;i<=6;i++){
            Vector3 p=start+along*(15*i);
            Spire(p-Up*44,p,2.07f,1.47f,slate);
            Spire(p-Up*1.3f,p,2.46f,2.56f,stone);
            if(i==6||i==3)continue;
            Spire(p,p+along*15,1.56f,1.56f,stone,8);
            Vector3 Arch(float u)=>p+along*(7.5f+7.5f*Mathf.Cos(u))+Up*(9*Mathf.Sin(u)-10);
            for(int j=0;j<10;j++)Spire(Arch(j*Mathf.PI/10),Arch((j+1)*Mathf.PI/10),.91f,.91f,stone,6);
        }
    }
    void Flush(string name,bool solid){
        var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        var obj=new GameObject(name);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
        if(solid){
            obj.layer=IslandContact.Layer;
            obj.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        points.Clear();colors.Clear();uv.Clear();indices.Clear();
    }
    public SkyIslands(){
        var ledges=new[]{new Vector3(-54,37,100),new Vector3(59,30,117),new Vector3(-82,62,-35),
            new Vector3(115,51,-3),new Vector3(-61,79,220),new Vector3(43,46,-139),new Vector3(225,65,32)};
        float[] radii={16,21,13,17,25,14,19};
        Gate();Aqueduct();
        for(int i=0;i<ledges.Length;i++)Terrace(ledges[i],radii[i],i*2.14f);
        Flush("The sky gate and hanging gardens",true);
        for(int i=0;i<ledges.Length;i++){
            var p=ledges[i];float r=radii[i];
            for(int j=-1;j<=1;j++){
                float a=-Mathf.PI*.5f+j*.215f;
                Vector3 Lip(float angle,float t)=>p+Circle(angle)*r*(.8f+.61f*(1-Mathf.Exp(-7*t)))+Up*(.09f-(p.y+42)*Mathf.Pow(Mathf.Max(0,t-.115f)*1.13f,2));
                float w=j==0?.104f:.045f;
                for(int k=0;k<28;k++){
                    float u=k/28f,v=(k+1)/28f;
                    Band(Lip(a-w,u),Lip(a+w,u),Lip(a+w,v),Lip(a-w,v),ice,2);
                }
            }
        }
        Flush("Sky rivers",false);
        for(int i=0;i<124;i++){
            float a=i*2.39996f,scale=.5f+.5f*Mathf.Sin(i*19.34f);
            var p=Circle(a)*(652+64*Mathf.Cos(13*i));
            float h=48+185*scale;
            Spire(p-Up*155,p+Up*(h*.68f),35+61*scale,21+17*scale,slate,8,3);
            Spire(p+Up*(h*.68f),p+Up*h+Vector3.right*(18*Mathf.Sin(i)),21+17*scale,1.3f,stone,8,3);
        }
        Flush("Outer peaks",false);
    }
}
