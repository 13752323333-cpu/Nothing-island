using UnityEngine;
using System.Collections.Generic;
using static ForestMesh;

internal sealed partial class IslandWoods {
    public static readonly string[] Names={"雾杉岛","白桦岛","榕树岛","樱雨岛","红杉岛","枯海岛"};
    public static string[] Themes=>DeepSea.Themes;
    static readonly int[] Bark={0x584f40,0xe4ddd0,0x625640,0x554346,0x87462d,0x586270};
    static readonly int[] Leaf={0x235e57,0xf0a12d,0x1a7255,0xc69193,0x924628,0x46434b};
    readonly Dictionary<Place,int> variants=new Dictionary<Place,int>();
    const int Forms=6,Models=3+5*Forms;
    readonly Mesh[] close=new Mesh[Models],middle=new Mesh[Models],far=new Mesh[Models],solid=new Mesh[Models];
    readonly List<BranchFlight.Limb>[] limbs=new List<BranchFlight.Limb>[Models];
    internal void Register(Place a,MeshCollider collider,BranchFlight canopy){
        if(variants.TryGetValue(a,out int id))canopy.Register(collider,limbs[id]);
        else if(a.n=="Elder")canopy.Register(collider,null);
    }
    public readonly Material wood;
    public readonly IslandPaths paths;
    public bool Owns(Place a)=>variants.ContainsKey(a);
    public Mesh Collision(Place a)=>variants.TryGetValue(a,out int i)?solid[i]:null;
    public void Bind(Transform obj,Place a,bool distant){
        int id=variants[a];
        var mr=obj.GetComponent<MeshRenderer>();mr.SetPropertyBlock(null);mr.sharedMaterial=wood;
        mr.shadowCastingMode=distant?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        obj.GetComponent<MeshFilter>().sharedMesh=distant?far[id]:close[id];
    }
    // All three tiers share the same pivot, species and seed.
    public void BindApproach(Transform obj,Place a){
        obj.GetComponent<MeshFilter>().sharedMesh=middle[variants[a]];
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=true;
    }
    // Five small R8 fields shared across the whole floor, one tile per island.
    public void BakeContact(Chart map,Vector3[] landmarks){
        const int n=512;
        const float metres=224*IslandRelief.Reach;
        var mask=new byte[6*n*n];
        void Stamp(int id,Vector3 point,float size){
            var p=(point-map.islands[id].P)*(n/metres);
            int x0=(id-1)%3*n,z0=(id-1)/3*n;
            float cx=n*.5f+p.x,cz=n*.5f+p.z;
            float r=size*(n/metres);
            int span=Mathf.CeilToInt(1.7f*r);
            for(int y=Mathf.Max(0,(int)cz-span);y<=Mathf.Min(n-1,(int)cz+span);y++)
            for(int x=Mathf.Max(0,(int)cx-span);x<=Mathf.Min(n-1,(int)cx+span);x++){
                float dx=x+.5f-cx,dz=y+.5f-cz;
                int k=(z0+y)*3*n+x0+x;
                byte shade=(byte)(255*Mathf.Exp(-(dx*dx+dz*dz)/(r*r)));
                if(shade>mask[k])mask[k]=shade;
            }
        }
        var sizes=new[]{0f,.78f,2.23f,1.29f,3.39f,1.01f};
        foreach(var pair in variants){
            var a=pair.Key;if(a.isle<=0)continue;
            Stamp(a.isle,a.P,sizes[a.isle]*a.s);
        }
        foreach(var a in map.props)
            if(a.isle>0&&a.n=="Stone")Stamp(a.isle,a.P,.63f*a.s+.2f);
        for(int i=1;i<=3;i++)Stamp(i,landmarks[i],sizes[i]);
        for(int i=0;i<18;i++)Stamp(4,landmarks[4]+Rad(i*Mathf.PI/9)*3.2f,1.57f);
        var atlas=new Texture2D(3*n,2*n,TextureFormat.R8,false,true){
            name="Under the roots",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        atlas.LoadRawTextureData(mask);atlas.Apply(false,true);
        Shader.SetGlobalTexture("_ForestOcclusion",atlas);
        Shader.SetGlobalFloat("_ForestUV",1/metres);
    }
    // Thin after drawing all variants so trees outside the paths keep
    // their original forms. No removed prop reaches rendering or physics.
    public void OpenPaths(Chart chart,OldElder grove){
        // Thin the original candidate sites in world metres. Trails, old
        // door trees and the spacing test all precede renderer and hull creation.
        var kept=new List<Place>[chart.islands.Length];
        for(int i=0;i<kept.Length;i++)kept[i]=new List<Place>();
        if(grove.reference!=null)kept[0].Add(grove.reference);
        bool Spaced(Place a,float meadow){
            float wood=a.isle==2?7.5f:a.isle==4?9:10.5f;
            float gap=Mathf.Lerp(wood,32,meadow);
            if(HearthMap.LotDistance(a.isle,a.x,a.z)<8.5f)return false;
            foreach(var other in kept[a.isle]){
                float dx=other.x-a.x,dz=other.z-a.z;
                if(dx*dx+dz*dz<gap*gap)return false;
            }
            kept[a.isle].Add(a);
            return true;
        }
        chart.props=System.Array.FindAll(chart.props,a=>{
            if(a.isle<0)return true;
            float meadow=OpenCountry.Glade(chart.islands[a.isle],a.P);
            // The smaller stones and ferns keep their independent patch pattern.
            float seed=Mathf.Repeat(a.r*.618034f+a.x*.431f+a.z*.371f,1);
            bool clear=meadow>.19f+.68f*seed && seed>.015f;
            if(a.n=="Stone")return !paths.Blocked(a.isle,a.P,1.36f*a.s) && (!clear || seed<.17f);
            if(clear && (a.n=="Sedge" || a.n=="Fern"))return false;
            if(a.n=="Sedge" || a.n=="Fern" || a.n=="Mistcap" || a.n=="Honeycap")return paths.KeepPlant(a);
            if(Owns(a)){
                if(!paths.BlocksTree(a) && Spaced(a,meadow))return true;
                variants.Remove(a);
                return false;
            }
            if(a.isle!=0 || a.n!="Elder" || !grove.Owns(a) || a==grove.reference)return true;
            // Preserve the door frame, but leave both ends of the bridge
            // open for the landing and the following camera.
            bool abutment=Mathf.Abs(a.x)<10.6f && Mathf.Abs(a.z+13)<3.6f;
            bool doorway=a.x*a.x+(a.z+6)*(a.z+6)<144;
            if(!abutment && !paths.Route(0).Contains(a.P,1.9f*a.s) &&
                (doorway || !paths.Contains(0,a.P,1.9f*a.s)) && Spaced(a,meadow))return true;
            grove.ClearRoots(a);
            return false;
        });
    }
    public IslandWoods(Chart chart){
        paths=new IslandPaths(chart);
        wood=new Material(Resources.Load<Shader>("IslandWood")){enableInstancing=true};
        wood.SetTexture("_Sprigs",Resources.Load<Texture2D>("OldElder/Sprigs"));
        wood.SetTexture("_Fiber",Resources.Load<Texture2D>("OldElder/BarkColor"));
        wood.SetTexture("_Grain",Resources.Load<Texture2D>("OldElder/BarkNormal"));
        wood.SetTexture("_Rough",Resources.Load<Texture2D>("OldElder/BarkMask"));
        var props=new List<Place>(chart.props);
        var rng=new System.Random(276);
        foreach(var a in chart.props){
            if(a.isle<=0 || (a.n!="Maple"&&a.n!="Laurel"&&a.n!="Cherry"&&a.n!="Elder"))continue;
            variants[a]=3+(a.isle-1)*Forms+rng.Next(Forms);
        }
        // Retain the sculpted old growth and fill the gaps with much taller firs.
        for(int j=0;j<148;j++){
            float d=9+(chart.islands[0].s/IslandRelief.Reach-14)*(float)rng.NextDouble();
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
        GrowFoothills(chart,props);
        chart.props=props.ToArray();
        for(int j=0;j<Models;j++){
            int i=j<3?0:1+(j-3)/Forms;
            int shape=j<3?j:(j-3)%Forms;
            var high=Tree(i,shape,false,orchard:i==3);
            close[j]=high.Bake(Names[i]+" "+j);
            limbs[j]=high.limbs;
            solid[j]=high.Bake(Names[i]+" trunk",true);
            middle[j]=Tree(i,shape,true,false,true,orchard:i==3).Bake(Names[i]+" approach");
            far[j]=Tree(i,shape,true,orchard:i==3).Bake(Names[i]+" silhouette");
#if UNITY_EDITOR
            if(close[j].GetIndexCount(0)>45000 || far[j].GetIndexCount(0)>1500 ||
               middle[j].GetIndexCount(0)>7500 || middle[j].GetIndexCount(0)<=far[j].GetIndexCount(0) ||
               !close[j].HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
                throw new System.Exception($"Invalid tree detail on {Names[i]} variant {shape}: {close[j].GetIndexCount(0)}, {middle[j].GetIndexCount(0)}, {far[j].GetIndexCount(0)}");
#endif
        }
    }

    public static ForestMesh Tree(int isle,int variant,bool distant,bool flowering=false,bool approach=false,bool orchard=false){
        var m=new ForestMesh(1331+variant*81+isle,distant||approach?Detail.Distant:Detail.World);
        int form=variant%3;
        var y=Vector3.up;
        float h=new[]{24f,13.4f,10.1f,7.1f,32f,7.6f}[isle]*(.94f+form*.07f);
        float r=new[]{.57f,.225f,.96f,.57f,1.83f,.42f}[isle]*(1.09f-form*.083f);
        int kind=isle==1?4:0;
        bool tall=isle==0||isle==4;
        float bend=tall?.37f:isle==1?.65f:1.09f;
        Vector3 Stem(float f){
            Vector3 lean=bend*(Rad(.72f+variant)*Mathf.Sin(f*4.3f)*f+Rad(variant+2)*f*f*.63f);
            if(isle==3)lean+=Rad(variant*.84f)*Mathf.Sin(f*3.7f)*1.21f*Mathf.SmoothStep(0,1,f*2.4f);
            if(isle==5)lean+=Rad(variant*1.41f)*Mathf.Pow(f,1.64f)*2.65f+Rad(variant)*Mathf.Sin(9*f)*f*.59f;
            return y*h*f+lean;
        }
        Color bark=C(Bark[isle]),leaves=C(Leaf[isle]);
        if(!distant && isle>0){
            int steps=tall?18:14;
            var spine=new Vector3[steps+2];var sizes=new float[steps+2];
            spine[0]=Vector3.down*(.67f+r*.33f);sizes[0]=r*1.51f;
            for(int k=0;k<=steps;k++){
                float t=k/(float)steps;
                spine[k+1]=Stem(t);
                sizes[k+1]=r*(1-.90f*t+.36f*Mathf.Exp(-t*21)+.043f*Mathf.Sin(4.8f*t+variant));
            }
            m.Sweep(spine,sizes,bark,tall?24:18,kind,true,isle==1?.026f:isle==4?.125f:.082f);
            Flare(m,isle,variant,r,bark);
            Undergrowth(m,isle,variant,r,bark);
        }else{
            int bands=approach?7:distant?3:7;
            for(int j=0;j<bands;j++){
                float a=j/(float)bands,b=(j+1)/(float)bands;
                m.Tube(j==0?-y*.68f:Stem(a),Stem(b),r*(1-a*.92f)*(j==0?1.24f:1),r*(1-b*.92f),
                    bark,approach?9:distant?6:tall?16:12,kind);
            }
            if(!distant)Flare(m,isle,variant,r,bark);
        }
        if(tall){
            // Whorls of downward-pointing sprays with a much higher crown on redwoods.
            int rows=approach?10:distant?5:12;
            for(int k=0;k<rows;k++){
                float f=k/(float)rows;
                float level=Mathf.Lerp(isle==4?.57f:.27f,1,f);
                var basePos=Stem(level);
                float width=(isle==4?5.5f:3.18f)*(1-.77f*f);
                if(distant){
                    // Strata of open, drooping boughs instead of five solid cones.
                    // Two sloped fans per limb still fit the 500-triangle distant budget.
                    for(int arm=0;arm<8;arm++){
                        var d=Rad(arm*.7854f+2.399f*k+variant);
                        var side=Vector3.Cross(y,d)*width*.49f;
                        var tip=basePos+width*(d*m.Range(.89f,1.27f)-y*m.Range(.18f,.56f));
                        var high=basePos+y*Mathf.Max(width*.94f,h*(isle==4?.135f:.17f));
                        var shade=leaves*m.Range(.9f,1.41f);
                        var left=Vector3.Lerp(basePos,tip,.61f)+side;
                        var right=Vector3.Lerp(basePos,tip,.61f)-side;
                        m.Quad(high,left,tip,basePos,shade,1);
                        m.Quad(high,basePos,tip,right,shade*.88f,1);
                        if(approach){
                            // Split the outer fringe into hanging, overlapping fans.
                            var fork=Vector3.Lerp(basePos,tip,.63f);
                            for(int sign=-1;sign<=1;sign+=2){
                                var end=tip+side*(.66f*sign)-y*(width*.24f);
                                m.Spray(fork,end-fork,side*.76f,shade*(sign<0?.86f:1.12f),(k+arm+1)%4);
                            }
                        }
                        m.Spray(Vector3.Lerp(high,basePos,.38f),tip-basePos-y*.74f,side*1.51f,shade,(k+arm)%4);
                    }
                    continue;
                }
                for(int j=0;j<7;j++){
                    var d=Rad(.898f*j+k*2.4f+variant*.63f);
                    var side=Vector3.Cross(y,d);
                    var tip=basePos+width*(d*m.Range(.78f,1.14f)-y*m.Range(.11f,.37f));
                    m.Tube(basePos,tip,.104f,.023f,bark,5,0,false);
                    if(!distant)m.limbs.Add(new BranchFlight.Limb(basePos,tip,.046f));
                    if(isle==4 || j%2==1){
                        for(int pair=-1;pair<=1;pair+=2){
                            var limb=Vector3.Lerp(basePos,tip,.62f);
                            m.Spray(limb,(d*.62f+pair*side*.26f-y*.37f)*width,side*width*.23f,leaves,(j+k+pair+1)%4);
                        }
                    }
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
        // Append the orchard only after the branch RNG has finished. The
        // winter cherry and its reflected blossom use the original two passes.
        var tips=orchard?new Vector3[distant&&!approach?6:11]:null;
        for(int j=0;j<(distant&&!approach?6:11);j++){
            float f=.37f+j/(distant&&!approach?11f:20f);
            var a=Stem(f);var d=Rad(j*2.399f+variant);
            float width=isle==2?4.56f:isle==1?2.07f:2.94f;
            float reach=width*(1.02f-.49f*f);
            Vector3 b=a+d*reach*.66f+y*m.Range(.44f,1.62f);
            Vector3 c=b+d*reach*.54f+y*m.Range(.1f,1.62f);
            if(dead){b+=d*.63f-y*(.81f+.36f*form);c+=d*.93f-y*.26f;}
            if(oldCherry){b+=d*.48f-y*.52f;c+=d*.88f-y*.76f;}
            if(orchard)tips[j]=c;
            if(distant){
                m.Tube(a,b,r*.38f,r*.189f,bark,6,kind);
                m.Tube(b,c,r*.193f,r*.055f,bark,5,kind,false);
                if(approach){
                    var side=Vector3.Cross(y,d);
                    for(int sign=-1;sign<=1;sign+=2){
                        var joint=Vector3.Lerp(b,c,sign<0?.42f:.83f);
                        var tip=joint+side*sign*.73f+d*.45f+y*(.52f+.37f*Mathf.Sin(j+sign));
                        m.Tube(joint,tip,.083f,.029f,bark,4,kind,false);
                        if(!dead&&!oldCherry)buds.Crown(tip,new Vector3(.92f,.66f,.86f)*(isle==2?1.38f:1),leaves*(sign<0?.85f:1.17f),5);
                        else if(!orchard)m.Tube(tip,tip+d*.42f+y*.61f,.036f,.008f,bark,3,kind,false);
                    }
                }
                if(!orchard && (dead||oldCherry))m.Tube(b,b+Rad(j+.83f)*.74f+y*1.16f,.087f,.012f,bark,4,kind,false);
            }else{
                var elbow=Vector3.Lerp(a,b,.49f)+Rad(j+1.3f)*.17f+y*(dead?-.26f:.09f);
                m.Bough(new[]{a,elbow,b,Vector3.Lerp(b,c,.46f)-y*.12f,c},
                    new[]{r*.44f,r*.31f,r*.21f,r*.128f,r*.052f},bark,8,kind,true);
            }
            if(!distant){
                for(int k=-1;k<=1;k++){
                    var off=Rad(j*2.399f+variant+.88f*k);
                    var twig=Vector3.Lerp(b,c,.72f-.27f*k);
                    var end=twig+off*.77f+y*m.Range(.35f,1.21f);
                    m.Tube(twig,end,.066f,.014f,bark,5,kind,false);
                    if(dead||oldCherry){
                        var cross=Vector3.Cross(off,y);
                        var fork=end+off*.38f+cross*.33f+y*.52f;
                        m.Tube(end,fork,.022f,.004f,bark,4,0,false);
                        // Terminal ramification. Keep the branch skeleton in the
                        // same random stream for the cherry and its reflection.
                        var joint=Vector3.Lerp(end,fork,.44f);
                        float phase=variant*.49f+j*2.88f+k;
                        var spur=joint+Rad(phase)*.47f+y*(.11f+.28f*Mathf.Cos(phase));
                        m.Tube(joint,spur,.015f,.003f,bark,3,0,false);
                        var split=Vector3.Lerp(twig,end,.7f);
                        var tip2=split+Rad(phase+2.21f)*.62f+y*.21f;
                        m.Tube(split,tip2,.026f,.006f,bark,4,0,false);
                        m.Tube(tip2,tip2+Rad(phase+1.7f)*.25f+y*.27f,.009f,.002f,bark,3,0,false);
                    }
                }
                Epiphytes(m,isle,variant,j,b,c,bark,leaves);
            }
            if(!dead && (!oldCherry||flowering)){
                float w=isle==2?2.74f:isle==1?1.62f:1.32f;
                // A second, drooping silhouette breaks the outline of each distant
                // crown. These cutouts share the near tree's existing sprig atlas.
                if(distant){
                    for(int u=0;u<(approach?6:2);u++){
                        var dir=Rad(variant+j*2.39996f+u*(approach?2.39996f:3.39f));
                        var shade=flowering?C(0xffb1c4):leaves*(u==0?1.19f:.86f);
                        buds.Spray(c+dir*w*.38f+y*w*.27f,(dir*1.07f-y*(u==0?.61f:.94f))*w,
                            Vector3.Cross(y,dir)*w*.58f,shade,(u+j)%4);
                    }
                }else{
                    for(int u=0;u<12;u++){
                        float phase=u*2.39996f+j+variant;
                        var dir=Rad(phase);
                        var start=c+dir*w*.54f+y*(w*.34f*Mathf.Sin(phase*4));
                        var spray=(dir*.97f-y*(.48f+.31f*Mathf.Cos(phase*3)))*w;
                        var shade=flowering?Color.Lerp(C(0xf480a5),C(0xffebe5),.52f+.46f*Mathf.Sin(phase)):
                            Color.Lerp(leaves,isle==1?C(0xffca4c):C(0x8ba442),.37f+.33f*Mathf.Sin(phase));
                        buds.Spray(start,spray,Vector3.Cross(y,dir)*w*.44f,shade,(u+j)%4);
                    }
                }
                if(flowering && !distant){
                    for(int n=0;n<8;n++){
                        var dir=Rad(n*2.4f+j);
                        buds.Spray(c+dir*.52f,(dir-.62f*y)*1.23f,Vector3.Cross(y,dir)*.63f,
                            Color.Lerp(C(0xd98198),C(0xffddce),n/8f),(n+j)%4);
                    }
                }
                buds.Crown(c,new Vector3(w,w*.63f,w*.91f),flowering?C(0xffaabc):leaves*m.Range(.81f,1.11f),distant?5:9);
                if(!distant)for(int k=0;k<5;k++){
                    var off=Rad(j+2.4f*k)*w*.82f;
                    buds.Crown(c+off+y*(k*.16f-.27f),new Vector3(.62f,.46f,.68f)*w*.85f,
                        flowering?Color.Lerp(C(0xd48196),C(0xffede4),k*.23f):leaves*m.Range(.73f,1.16f),6);
                }
            }
        }
        if(orchard){
            // Thin blossom shelves are soft foliage, never solid branch cores.
            var rose=C(variant%3==1?0xe07d9c:0xec87ad);
            var cream=C(variant%3==2?0xffcfdf:0xffe6dc);
            for(int j=0;j<tips.Length;j++){
                var at=tips[j]+y*.24f;
                float span=1.39f+.31f*Mathf.Sin(j*4.35f+variant);
                m.Crown(at,new Vector3(span,.36f,span*.88f),Color.Lerp(rose,cream,.31f),distant?(approach?5:4):8);
                int count=!distant?5:approach?1:0;
                for(int k=0;k<count;k++){
                    var lobe=at+Rad(j+k*2.4f)*(.63f*span)+y*(k*.19f-.32f);
                    m.Crown(lobe,new Vector3(.85f,.35f,.78f),Color.Lerp(rose,cream,(k+.5f)/count),distant?5:7);
                }
                int fans=distant?(approach?5:1):12;
                for(int k=0;k<fans;k++){
                    var d=Rad(j+variant+2.399f*k);
                    float lift=.36f+.63f*Mathf.Sin(k*4.6f+j);
                    var tip=(d*1.15f+y*(lift-.64f))*span;
                    var tint=Color.Lerp(rose,cream,Mathf.Clamp01(lift+.17f));
                    m.Spray(at+d*.22f+y*lift*.47f,tip,Vector3.Cross(y,d)*span*.51f,tint,(k+j)%4);
                }
            }
        }
        return buds;
    }
}
