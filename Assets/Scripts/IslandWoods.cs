using UnityEngine;
using System.Collections.Generic;
using static ForestMesh;

internal sealed class IslandWoods {
    public static readonly string[] Names={"雾杉岛","白桦岛","榕树岛","樱雨岛","红杉岛","枯海岛"};
    public static readonly string[] Themes={"等待","回忆","思念","告别","陪伴","自我"};
    static readonly int[] Bark={0x584f40,0xe4ddd0,0x625640,0x554346,0x87462d,0x586270};
    static readonly int[] Leaf={0x315c4b,0xe3b454,0x416b38,0xc69193,0x396048,0x46434b};
    readonly Dictionary<Place,int> variants=new Dictionary<Place,int>();
    readonly Mesh[] close=new Mesh[18],far=new Mesh[18],solid=new Mesh[18];
    public readonly Material wood;
    public bool Owns(Place a)=>variants.ContainsKey(a);
    public Mesh Collision(Place a)=>variants.TryGetValue(a,out int i)?solid[i]:null;
    public void Bind(Transform obj,Place a,bool distant){
        int id=variants[a];
        var mr=obj.GetComponent<MeshRenderer>();mr.SetPropertyBlock(null);mr.sharedMaterial=wood;
        mr.shadowCastingMode=distant?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        obj.GetComponent<MeshFilter>().sharedMesh=distant?far[id]:close[id];
    }
    public IslandWoods(Chart chart){
        wood=new Material(Resources.Load<Shader>("IslandWood")){enableInstancing=true};
        wood.SetTexture("_Fiber",Resources.Load<Texture2D>("OldElder/BarkColor"));
        wood.SetTexture("_Grain",Resources.Load<Texture2D>("OldElder/BarkNormal"));
        wood.SetTexture("_Rough",Resources.Load<Texture2D>("OldElder/BarkMask"));
        var props=new List<Place>(chart.props);
        var rng=new System.Random(276);
        foreach(var a in chart.props){
            if(a.isle<=0 || (a.n!="Maple"&&a.n!="Laurel"&&a.n!="Cherry"&&a.n!="Elder"))continue;
            variants[a]=a.isle*3+rng.Next(3);
        }
        // Retain the sculpted old growth and fill the gaps with much taller firs.
        for(int j=0;j<148;j++){
            float d=9+66*(float)rng.NextDouble();
            var q=Rad(j*2.39996f)*d;
            if(Mathf.Abs(q.x)<3 || new Vector2(q.x,q.z+13).magnitude<12 || new Vector2(q.x,q.z-25).magnitude<12 ||
               new Vector2(q.x-17,q.z+19).magnitude<9 || new Vector2(q.x-19,q.z+43).magnitude<11)continue;
            bool clear=true;
            foreach(var a in props){
                if(a.isle!=0 || (a.n!="Elder"&&a.n!="Fir"&&a.n!="Mill"))continue;
                if(new Vector2(q.x-a.x,q.z-a.z).sqrMagnitude<(a.n=="Mill"?49:16)){clear=false;break;}
            }
            foreach(var a in chart.seeds)if(new Vector2(q.x-a.x,q.z-a.z).sqrMagnitude<12)clear=false;
            if(!clear)continue;
            var fir=new Place{n="Fir",isle=0,x=q.x,z=q.z,y=chart.islands[0].Floor(q),r=j*137.5f,
                s=.81f+(float)rng.NextDouble()*.51f,h=.84f+(float)rng.NextDouble()*.54f};
            props.Add(fir);variants.Add(fir,rng.Next(3));
        }
        chart.props=props.ToArray();
        for(int j=0;j<18;j++){
            int i=j/3;
            var high=Tree(i,j%3,false);
            close[j]=high.Bake(Names[i]+" "+j);
            solid[j]=high.Bake(Names[i]+" trunk",true);
            far[j]=Tree(i,j%3,true).Bake(Names[i]+" silhouette");
        }
    }

    public static ForestMesh Tree(int isle,int variant,bool distant,bool flowering=false){
        var m=new ForestMesh(1331+variant*81+isle);
        var y=Vector3.up;
        float h=new[]{24f,13.4f,10.1f,7.1f,32f,7.6f}[isle]*(.94f+variant*.07f);
        float r=new[]{.57f,.225f,.96f,.57f,1.83f,.42f}[isle]*(1.09f-variant*.083f);
        int kind=isle==1?4:0;
        bool tall=isle==0||isle==4;
        float bend=tall?.37f:isle==1?.65f:1.09f;
        Vector3 Stem(float f)=>y*h*f+bend*(Rad(.72f+variant)*Mathf.Sin(f*4.3f)*f+Rad(variant+2)*f*f*.63f);
        Color bark=C(Bark[isle]),leaves=C(Leaf[isle]);
        int bands=distant?3:7;
        for(int j=0;j<bands;j++){
            float a=j/(float)bands,b=(j+1)/(float)bands;
            m.Tube(j==0?-y*.68f:Stem(a),Stem(b),r*(1-a*.92f)*(j==0?1.24f:1),r*(1-b*.92f),
                bark,distant?6:tall?16:12,kind);
        }
        if(!distant && isle!=1){
            for(int j=0;j<7;j++){
                var d=Rad(j*.893f+variant*.4f);
                var bendPoint=d*r*m.Range(1.1f,1.52f)+y*r*.23f;
                m.Tube(y*r*1.99f+d*r*.53f,bendPoint,r*.36f,r*.27f,bark,7);
                m.Tube(bendPoint,d*r*m.Range(1.61f,2.48f)-y*.53f,r*.275f,r*.027f,bark,7);
            }
        }
        if(tall){
            // Whorls of downward-pointing sprays with a much higher crown on redwoods.
            int rows=distant?5:12;
            for(int k=0;k<rows;k++){
                float f=k/(float)rows;
                float level=Mathf.Lerp(isle==4?.57f:.27f,1,f);
                var basePos=Stem(level);
                float width=(isle==4?5.5f:3.18f)*(1-.77f*f);
                if(distant){m.Crown(basePos,new Vector3(width,h*.107f,width),leaves,6);continue;}
                for(int j=0;j<7;j++){
                    var d=Rad(.898f*j+k*2.4f+variant*.63f);
                    var side=Vector3.Cross(y,d);
                    var tip=basePos+width*(d*m.Range(.78f,1.14f)-y*m.Range(.11f,.37f));
                    m.Tube(basePos,tip,.104f,.023f,bark,5,0,false);
                    for(int b=0;b<6;b++){
                        float u=.06f+b*.145f;
                        var p=Vector3.Lerp(basePos,tip,u);var t=Vector3.Lerp(basePos,tip,u+.24f);
                        var wing=side*width*(.29f-.21f*u);
                        var drop=y*width*m.Range(.083f,.21f);
                        var shade=leaves*m.Range(.74f,1.32f);
                        m.Quad(p,p+wing-drop,t+wing*.4f-drop,t,shade,1);
                        m.Quad(p,t,t-wing*.4f-drop,p-wing-drop,shade,1);
                    }
                }
            }
            m.Crown(Stem(1),new Vector3(.73f,1.7f,.73f),leaves);
            return m;
        }
        bool dead=isle==5,oldCherry=isle==3;
        // A separate random stream keeps the reflected petals on the exact
        // same twigs and avoids drawing a second trunk at the same depth.
        var buds=flowering?new ForestMesh(883+variant):m;
        for(int j=0;j<(distant?6:11);j++){
            float f=.37f+j/(distant?11f:20f);
            var a=Stem(f);var d=Rad(j*2.399f+variant);
            float width=isle==2?4.56f:isle==1?2.07f:2.94f;
            float reach=width*(1.02f-.49f*f);
            Vector3 b=a+d*reach*.66f+y*m.Range(.44f,1.62f);
            Vector3 c=b+d*reach*.54f+y*m.Range(.1f,1.62f);
            m.Tube(a,b,r*.38f,r*.189f,bark,6,kind);
            m.Tube(b,c,r*.193f,r*.055f,bark,5,kind,false);
            if(!distant){
                for(int k=-1;k<=1;k++){
                    var off=Rad(j*2.399f+variant+.88f*k);
                    var twig=Vector3.Lerp(b,c,.72f-.27f*k);
                    var end=twig+off*.77f+y*m.Range(.35f,1.21f);
                    m.Tube(twig,end,.066f,.014f,bark,5,kind,false);
                    if(dead||oldCherry)m.Tube(end,end+off*.38f+Vector3.Cross(off,y)*.33f+y*.52f,.022f,.004f,bark,4,0,false);
                }
                if(isle==2){
                    for(int k=0;k<4;k++){
                        var root=Vector3.Lerp(b,c,.14f+k*.21f);
                        var mid=root*.5f+new Vector3(root.x,0,root.z)*.5f+Rad(j+k)*.16f;
                        var foot=new Vector3(root.x,-.85f,root.z)+Rad(j+k)*.25f;
                        float size=k==0?.129f:.036f;
                        m.Tube(root,mid,size*.82f,size,bark,6,0,false);
                        m.Tube(mid,foot,size,1.31f*size,bark,6,0,k==0);
                    }
                }
            }
            if(!dead && (!oldCherry||flowering)){
                float w=isle==2?2.74f:isle==1?1.28f:1.32f;
                buds.Crown(c,new Vector3(w,w*.63f,w*.91f),flowering?C(0xffcbd4):leaves*m.Range(.81f,1.11f),distant?5:9);
                if(!distant)for(int k=0;k<5;k++){
                    var off=Rad(j+2.4f*k)*w*.82f;
                    buds.Crown(c+off+y*(k*.16f-.27f),new Vector3(.62f,.46f,.68f)*w*.85f,
                        flowering?Color.Lerp(C(0xd48196),C(0xffede4),k*.23f):leaves*m.Range(.73f,1.16f),6);
                }
            }
        }
        return buds;
    }
}
