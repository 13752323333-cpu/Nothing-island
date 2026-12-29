using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static ForestMesh;

// One reusable world mesh for folded petals, cut stones, scrolls and
// solid projectile cores. The ribbon pass remains behind the hard edges.
// Use world directions so steep projections still have a folded profile.
internal sealed class SpellFigures : IDisposable {
    const int Capacity=24576;
    static readonly Vector3 Y=Vector3.up,Z=Vector3.forward;
    const MeshUpdateFlags Upload=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
    [StructLayout(LayoutKind.Sequential)]
    struct Vertex {
        public Vector3 position;
        public Color32 ink;
        public Vector2 uv;
    }
    static readonly Color gold=C(0xfbb342),ivory=C(0xfff2ce),glass=C(0x84f5ff),teal=C(0x13baac),
        scarlet=C(0xe04430),jade=C(0x47d582),blue=C(0x2678ce),ink=C(0x412953),iris=C(0x8160ef),
        rose=C(0xfa639a),azure=C(0x38c8ff),sun=C(0xff851e);
    static readonly int clock=Shader.PropertyToID("_SpellTime"),face=Shader.PropertyToID("_SpellFace");
    readonly Vertex[] points=new Vertex[Capacity];
    readonly GameObject root;
    readonly MeshRenderer view;
    readonly Mesh mesh;
    readonly Material paint;
    internal int Count{get;private set;}
    internal int Dropped{get;private set;}
    Vector3 lower,upper;
    float time;
    internal SpellFigures(){
        root=new GameObject("铃光 · 立体法相");
        paint=new Material(Resources.Load<Shader>("SpellGlass"));
        mesh=new Mesh{name="天光折面"};mesh.MarkDynamic();
        mesh.SetVertexBufferParams(Capacity,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
        var indices=new ushort[Capacity];
        for(int k=0;k<Capacity;k++)indices[k]=(ushort)k;
        mesh.SetIndexBufferParams(Capacity,IndexFormat.UInt16);
        mesh.SetIndexBufferData(indices,0,0,Capacity,Upload);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,0),Upload);
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        view=root.AddComponent<MeshRenderer>();view.enabled=false;
        view.sharedMaterial=paint;view.shadowCastingMode=ShadowCastingMode.Off;
        view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
        view.receiveShadows=false;
    }
    internal void Show(bool enabled){
        if(root.activeSelf!=enabled)root.SetActive(enabled);
    }
    public void Dispose(){
        IslandResources.Free(mesh);IslandResources.Free(paint);IslandResources.Free(root);
    }
    void Point(Vector3 p,Color tone,float across,float along){
        points[Count++]=new Vertex{position=p,ink=tone,uv=new Vector2(across,along)};
        lower=Vector3.Min(lower,p);upper=Vector3.Max(upper,p);
    }
    void Fold(Vector3 a,Vector3 b,Vector3 c,Color tint,Color end,float s=.76f){
        if(Count+3>Capacity){Dropped++;return;}
        Point(a,tint,-s,0);Point(b,tint,s,.27f);Point(c,end,0,1);
    }
    static Vector3 R(Vector3 x,Vector3 y,float a)=>x*Cos(a)+y*Sin(a);
    static void Axes(Vector3 direction,out Vector3 right,out Vector3 up){
        right=Vector3.Cross(Abs(direction.y)>.93f?Z:Y,direction).normalized;
        up=Vector3.Cross(direction,right);
    }
    // A solid tapered bicone, flexible enough for seeds, needles and bells.
    void Cut(Vector3 tail,Vector3 tip,float width,Color tint,Color end,float split=.5f,int sides=6){
        var axis=(tip-tail).normalized;
        Axes(axis,out var x,out var y);
        var mid=Vector3.Lerp(tail,tip,split);
        var p=mid+x*width;
        for(int i=1;i<=sides;i++){
            var q=mid+R(x,y,2*PI*i/sides)*width;
            Fold(p,q,tip,tint,end);Fold(q,p,tail,tint,Color.Lerp(tint,end,.28f));
            p=q;
        }
    }
    // A cambered blade with a raised spine, curved edges and a gilt tip.
    void Leaf(Vector3 start,Vector3 delta,Vector3 half,Vector3 bow,Color a,Color b,int n=5,float ridge=.28f){
        var crest=Vector3.Cross(delta,half).normalized*(half.magnitude*ridge);
        var left=start;var right=start;var last=start;
        for(int j=1;j<=n;j++){
            float t=(float)j/n;
            float u=t*(1-t)*4;
            var at=start+delta*t+bow*u;
            var wing=half*(u*(.59f+.87f*t));
            var mid=at+crest*u;
            var tint=Color.Lerp(a,b,t);
            var old=Color.Lerp(a,b,t-1f/n);
            var shadow=Color.Lerp(old,a,.21f);
            // Keep the silk coordinates continuous across each whole
            // blade. Values 2..4 select the etched edge in the shader.
            int needed=(j>1 && j<n)?12:6;
            if(Count+needed>Capacity){Dropped++;return;}
            float before=(j-1f)/n;
            if(j>1){
                Point(left,old,2,before);Point(last,old,3,before);Point(mid,tint,3,t);
                Point(last,shadow,3,before);Point(right,shadow,4,before);Point(mid,tint,3,t);
            }
            if(j<n){
                Point(left,old,2,before);Point(at-wing,tint,2,t);Point(mid,tint,3,t);
                Point(at+wing,tint,4,t);Point(right,shadow,4,before);Point(mid,tint,3,t);
            }
            left=at-wing;right=at+wing;last=mid;
        }
    }
    void Ring(Vector3 center,Vector3 x,Vector3 y,float radius,float width,Color tint,float angle=0,float span=2*PI,int n=22){
        var d=R(x,y,angle);
        var last=center+d*radius;
        for(int j=1;j<=n;j++){
            float u=(float)j/n;
            var next=R(x,y,angle+span*u);
            var p=center+next*radius;
            var c=Color.Lerp(tint,ivory,.44f*Max(0,Cos(angle+span*u-2*time)));
            Fold(last-d*width,last+d*width,p+next*width,tint,c);
            Fold(last-d*width,p+next*width,p-next*width,c,tint);
            last=p;d=next;
        }
    }
    void Star(Vector3 center,Vector3 x,Vector3 y,float length,Color tint,float spin,int arms=4){
        var depth=Vector3.Cross(x,y)*length*.22f;
        for(int j=0;j<arms;j++){
            float a=spin+2*PI*j/arms;
            var dir=R(x,y,a);
            var edge=R(y,-x,a)*length*.23f;
            var end=center+dir*(length*(j%2==0?1:.71f));
            Fold(center+depth,center+edge,end,ivory,tint,1);
            Fold(center-edge,center+depth,end,gold,tint,1);
            Fold(center-depth,center+edge,end,tint,ivory,1);
            Fold(center-edge,center-depth,end,gold,ivory,1);
        }
    }

    void Lotus(Vector3 center,Vector3 x,Vector3 z,float radius,float unfurl,Color mid,int layers){
        for(int layer=0;layer<layers;layer++){
            float opening=Clamp01(unfurl*1.46f-layer*.23f);
            float size=radius*(1-layer*.216f);
            int n=layers==1?6:10-layer*2;
            var seed=center+Y*(layer*.085f*radius);
            for(int j=0;j<n;j++){
                float a=2*PI*j/n+.37f*layer+time*.49f;
                var d=R(x,z,a);var tangent=R(z,-x,a);
                float h=Lerp(.83f,.21f,opening)+.23f*layer;
                var tip=d*Lerp(.225f,1,opening)+Y*h;
                var bow=.17f*d-Y*(.12f*opening);
                Leaf(seed,tip*size,tangent*size*.238f,bow*size,
                    Color.Lerp(mid,rose,.36f*layer),ivory,7,.47f);
                if(layers>1){
                    var node=seed+size*(tip*.82f+bow*.6f);
                    Cut(node,node+Y*(.104f*size),.039f*size,gold,ivory);
                }
            }
        }
        Cut(center,center+Y*(radius*.66f),radius*.109f,gold,ivory,.58f,8);
    }
    void Blossom(Vector3 center,Vector3 x,Vector3 y,float size,float spin){
        var z=Vector3.Cross(x,y);
        for(int j=0;j<5;j++){
            var d=R(x,y,spin);var cross=R(y,-x,spin);
            Leaf(center,(d+z*.21f)*size,cross*size*.36f,-z*size*.13f,rose,ivory);
            spin+=PI*.4f;
        }
        Cut(center-z*(size*.14f),center+z*(size*.26f),size*.219f,gold,ivory);
    }
    void Frost(Vector3 mid,Vector3 x,Vector3 y,float size,float spin){
        for(int j=0;j<6;j++){
            float a=spin+PI*j/3;
            var d=R(x,y,a)*size;var edge=R(y,-x,a)*size;
            Cut(mid+d*.13f,mid+d,.09f*size,azure,ivory,.68f);
            for(int s=-1;s<=1;s+=2)
                Cut(mid+d*.48f,mid+d*.77f+edge*(.22f*s),size*.043f,glass,ivory);
        }
        Star(mid,x,y,size*.43f,ivory,spin,6);
    }
    void Crane(Vector3 at,Vector3 side,Vector3 front,float size,float beat){
        Vector3 x=side*size,y=Vector3.Cross(front,side)*size,z=front*size;
        var prow=at+z*.38f;
        var head=prow+y*.42f+z*.27f;
        var breast=at-y*.17f;
        Fold(at-z*.81f+y*.27f,at+y*.19f,breast,ivory,gold,1);
        Fold(prow-y*.08f,at,head,ivory,ivory,1);
        Fold(head+z*.036f+y*.04f,head-z*.092f,head+z*.208f-y*.097f,gold,scarlet,1);
        for(int s=-1;s<=1;s+=2){
            var shoulder=at+s*.119f*x;
            var ridge=shoulder+s*.34f*x+y*(.19f+.17f*beat);
            var end=shoulder+s*.78f*x+y*(.17f+.56f*beat)-z*.36f;
            Fold(prow,breast,shoulder,ivory,gold);
            Fold(at-z*.68f,shoulder,breast,gold,ivory);
            Fold(shoulder+z*.17f,shoulder-z*.32f,ridge,ivory,ivory,1);
            Fold(shoulder+z*.17f,ridge,end,ivory,gold,1);
            Fold(shoulder-z*.32f,end,ridge,gold,ivory,1);
            Fold(ridge,ridge-z*.16f,end,scarlet,ivory);
        }
    }
    void Butterfly(Vector3 center,Vector3 x,Vector3 y,float size,float flap){
        var z=Vector3.Cross(x,y);
        float lift=.5f+.42f*flap;
        Cut(center-y*(size*.39f),center+y*(size*.45f),size*.067f,gold,ivory);
        for(int s=-1;s<=1;s+=2){
            var d=Vector3.Lerp(x*s,z,lift*.82f).normalized;
            var curl=z*(size*.123f);
            Leaf(center,(d*.78f+y*.57f)*size,(d*-.188f+y*.291f)*size,curl,iris,rose,7);
            Leaf(center,(d*.62f-y*.53f)*size,(d*.147f+y*.22f)*size,curl,rose,ivory,6);
            Cut(center+y*(size*.26f),center+(y*.63f+s*x*.287f)*size,size*.017f,ivory,gold);
            Star(center+(y*.38f+d*.556f)*size+curl,x,y,size*.126f,ivory,.25f);
        }
    }
    void Bamboo(Vector3 start,Vector3 x,Vector3 z,float size,float lean){
        var stem=Vector3.Lerp(Y,x*Sign(lean),Abs(lean)).normalized;
        var last=start;
        for(int j=0;j<4;j++){
            var next=last+stem*(.25f*size);
            Cut(last-stem*(size*.012f),next+stem*(size*.017f),size*.023f,jade,glass,.49f,7);
            Cut(next-stem*(size*.023f),next+stem*(size*.023f),size*.037f,gold,ivory,.48f);
            var d=x*(j%2==0?1:-1);
            var end=next+size*(d*.12f+stem*.044f);
            Leaf(next,end-next,(Y+z)*(.022f*size),stem*.033f*size,teal,jade);
            Leaf(end,(d*.127f-Y*.099f)*size,(Y+z)*(.026f*size),Y*.03f*size,jade,gold);
            last=next;
        }
    }
    void Surge(Vector3 center,Vector3 x,Vector3 z,float size,float u){
        // A pair of breaking crests curl back on themselves. The flukes
        // sweep up and disappear into the trough below the hands.
        for(int s=-1;s<=1;s+=2){
            var outwards=x*s;
            for(int j=0;j<7;j++){
                float k=j/6f;
                var at=center+size*(outwards*(.14f+.61f*k)+z*(.41f*k-.3f));
                var tip=outwards*(.19f-.27f*k)+Y*(.19f+.42f*k)+z*.35f;
                Leaf(at,tip*size,(x*.66f+z*.51f)*size*.098f,(outwards*.19f-Y*.11f)*size,blue,glass);
                Cut(at+tip*.92f*size,at+(tip+Y*.15f)*size,.028f*size,glass,ivory);
            }
            var fluke=center+z*size*.47f+size*Y*(.26f+.36f*Sin(PI*u));
            var end=fluke+size*(outwards*.39f+Y*.19f-z*.17f);
            Leaf(fluke,end-fluke,(Y+z)*(.091f*size),Y*.04f*size,blue,azure,6);
        }
    }

    void Cast(SpellForm form,float u,float weight,Vector3 p,Vector3 x,Vector3 z,Vector3 left,Vector3 right){
        if(weight<.004f)return;
        float size=Sqrt(weight);
        float open=SmoothStep(0,1,InverseLerp(.08f,.64f,u));
        float spin=PI*2*u;
        var hands=(left+right)*.5f;
        var pad=hands+.149f*Y+.126f*z;
        var chest=p+Y*1.18f+z*.59f;
        var ground=p+Y*.065f;
        switch(form){
            case SpellForm.Left:case SpellForm.Right:case SpellForm.Pair:
            case SpellForm.Counter:case SpellForm.Heavy:case SpellForm.Windup:{
                bool heavy=form is SpellForm.Heavy or SpellForm.Windup or SpellForm.Counter;
                bool held=form==SpellForm.Windup;
                int n=form==SpellForm.Pair?2:1;
                var tint=heavy?sun:form==SpellForm.Pair?gold:form==SpellForm.Right?teal:azure;
                for(int i=0;i<n;i++){
                    float t=held?time*3:spin;
                    float s=(i==1 || form==SpellForm.Right)?1:-1;
                    var center=heavy?hands+z*.225f:(s<0?left:right)+z*.139f;
                    float r=size*(held?.107f+.142f*u:heavy?.26f:.175f);
                    Star(center,x,Y,r,tint,t*s);
                    var top=(Y+z*(.54f*Sin(t*1.39f))).normalized;
                    Ring(center,x,top,r*1.13f,r*.048f,gold,t*s,5.24f);
                    if(!heavy)continue;
                    Cut(center-z*r,center+z*r*(held?1:2.4f),.33f*r,tint,ivory,.46f,8);
                    for(int j=0;j<6;j++){
                        float a=t+PI*j/3;
                        var d=R(x,Y,a);
                        Leaf(center-z*(r*.61f)+d*r*.42f,(d*1.15f+z)*r,
                            R(Y,-x,a)*r*.215f,z*r*.23f,scarlet,gold);
                    }
                }
                break;
            }
            case SpellForm.Guard:case SpellForm.Parry:case SpellForm.Bamboo:{
                float r=(.63f+.21f*open)*size;
                bool parry=form==SpellForm.Parry;
                if(form==SpellForm.Bamboo){
                    for(int k=-2;k<=2;k++){
                        float spread=k*.49f;
                        Bamboo(ground+z*(.86f-.23f*Abs(spread))+x*spread,x,z,
                            (k==0?.72f:2.59f-.41f*Abs(k))*size,.143f*k);
                    }
                    break;
                }
                if(parry)r*=1+.46f*open;
                for(int k=-1;k<=1;k+=2){
                    var side=x*k;
                    var origin=chest+side*(.091f*r)-Y*r*.66f;
                    for(int j=0;j<6;j++){
                        float a=j*.217f+.48f;
                        var d=R(Y,side,a);
                        var tangent=R(side,-Y,a);
                        var pin=d*r*(1.56f-.092f*j);
                        var curve=(z*.126f+side*.039f)*r;
                        Leaf(origin,pin,tangent*(.117f*r),curve,parry?scarlet:teal,parry?gold:glass,6,.41f);
                        var point=origin+pin;
                        Cut(point-d*r*.176f,point+d*r*.054f,.034f*r,gold,ivory,.76f,4);
                        var vein=origin+pin*.56f+curve;
                        Cut(vein,point,r*.018f,gold,ivory,.29f,4);
                    }
                    Ring(chest+z*.18f,side,Y,r,.015f*size,gold,-1.43f,2.45f,22);
                }
                Star(chest+z*.28f-Y*.081f,x,Y,.198f*size,parry?gold:glass,0,6);
                break;
            }
            case SpellForm.Stars:
                for(int k=-1;k<=1;k+=2){
                    var mid=(k<0?left:right)+z*.18f+Y*(.19f+.115f*k*Cos(spin));
                    float r=.19f*size;
                    var line=(x+.37f*k*z).normalized;
                    Ring(mid,line,Y,r,.013f*size,gold,.29f*spin);
                    Star(mid,line,Y,r*1.34f,ivory,k*.56f*spin);
                    Cut(mid-z*r*.35f,mid+z*r*.35f,r*.38f,sun,ivory);
                }
                break;
            case SpellForm.Return:
                for(int k=0;k<8;k++){
                    float a=spin*1.72f+k*PI/4;
                    var d=R(x,z,a);var b=R(z,-x,a);
                    var at=p+Y*(.44f+.45f*open+.19f*Sin(2*a))+d*(.52f+.42f*open);
                    Leaf(at,(b*.85f+Y*.33f)*size,(Y*.136f-d*.046f)*size,d*.23f*size,teal,ivory);
                    Star(at,x,Y,.076f*size,glass,a);
                }
                break;
            case SpellForm.Frost:
                Frost((left+right)*.5f+Y*.644f,x,Y,.397f*size,spin*.25f);
                for(int k=0;k<8;k++){
                    var d=R(x,z,PI*k/4+.37f);
                    var at=ground+d*(.78f+open*.86f);
                    float h=(k%2==0?.91f:.49f)*size;
                    Cut(at,at+(Y+d*.28f)*h,h*.134f,blue,glass,.64f);
                    Cut(at,at+(Y*.55f-d*.13f)*h,h*.084f,azure,ivory,.75f);
                }
                break;
            case SpellForm.Rain:
                for(int k=0;k<7;k++){
                    float a=spin*.54f+2*PI*k/7;
                    var node=p+R(x,z,a)*(1.02f+.31f*open)+Y*(1.81f+.39f*Cos(k*2.54f)-u*.65f);
                    Blossom(node,x,(Y+z*Sin(a)).normalized,size*(k%2==0?.264f:.168f),a);
                }
                break;
            case SpellForm.Dew:
                Cut(pad-Y*.089f*size,pad+Y*.184f*size,.097f*size,azure,ivory,.35f,10);
                for(int k=0;k<6;k++){
                    float a=2*PI*k/6+spin*.42f;
                    Leaf(pad-.126f*Y*size,(R(x,z,a)*.199f+Y*.149f)*size,
                        R(z,-x,a)*.072f*size,-Y*.034f*size,jade,glass);
                }
                break;
            case SpellForm.Lotus:Lotus(pad-Y*.09f,x,z,.277f*size,open,rose,2);break;
            case SpellForm.Bloom:
                Lotus(ground,x,z,1.32f*size,open,sun,3);
                Ring(ground+Y*.07f,x,z,1.58f*size,.013f*size,gold,spin);
                for(int j=0;j<8;j++)
                    Star(ground+R(x,z,PI*j/4+spin*.54f)*1.62f*size+Y*(open+.38f),x,Y,size*.143f,gold,spin,6);
                break;
            case SpellForm.Thunder:{
                var at=left+Y*.33f;
                Star(at,x,Y,.251f*size,iris,1.17f*spin,6);
                for(int k=0;k<3;k++){
                    var last=at;
                    for(int j=0;j<5;j++){
                        float a=1.71f*j+2*PI*k/3+.28f*Sin(time*17);
                        var hit=at+(R(x,z,a)*(.23f+.028f*j)+Y*.282f*(j+1))*size;
                        Cut(last,hit,size*(.049f-j*.006f),iris,ivory,.37f,4);
                        last=hit;
                    }
                }
                break;
            }
            case SpellForm.Crane:
                for(int s=-1;s<=1;s+=2)
                    Crane((s<0?left:right)+x*s*.19f+Y*.31f+z*(open*.58f),x,z,.39f*size,Sin(spin*2.31f+s));
                break;
            case SpellForm.Tide:Surge(ground+z*(.61f+open*.53f),x,z,1.43f*size,u);break;
            case SpellForm.Dream:
                for(int j=0;j<5;j++){
                    float a=spin*.74f+2*PI*j/5;
                    var at=p+R(x,z,a)*(.76f+.45f*open)+Y*(.61f+.13f*j+open*.84f);
                    Butterfly(at,x,Y,(.19f+.027f*j)*size,Sin(j+time*19));
                }
                break;
            case SpellForm.Ember:{
                var at=right+Y*.147f+x*.173f+z*.14f;
                Cut(at,at+Y*.42f*size,.102f*size,sun,ivory,.34f);
                for(int j=0;j<7;j++){
                    float a=spin+j*2*PI/7;
                    var d=R(x,z,a);
                    Leaf(at,(d*.104f+Y*(.42f+.16f*Sin(time*12+j)))*size,
                        R(z,-x,a)*size*.098f,d*.137f*size,scarlet,gold);
                }
                break;
            }
            case SpellForm.Comet:
                for(int j=0;j<6;j++){
                    float a=spin*.29f+j*PI/3;
                    var d=R(x,z,a);
                    var at=p+d*1.18f+Y*(2.78f-1.82f*u+.31f*Cos(j*3+time));
                    Cut(at,(at+(Y-.33f*z)*.72f*size),.105f*size,azure,ivory,.17f);
                    Star(at,x,Y,.182f*size,ivory,a);
                }
                break;
            case SpellForm.Hurt:
                for(int j=0;j<9;j++){
                    var d=R(x,Y,j*2*PI/9+spin*.13f);
                    var at=chest+d*(.23f+.77f*open);
                    Cut(at,at+d*.207f*size,.067f*size,ink,iris);
                }
                break;
        }
    }

    // Match the live swept collider. Neither the trailing facets nor
    // the returning thorns invent a second start point or flight timer.
    void Dart(Vector3 at,Vector3 velocity,int sign,int beat,bool friendly,bool returned){
        var aim=velocity.normalized;
        if(aim.sqrMagnitude<.8f)return;
        Axes(aim,out var x,out var y);
        float t=time*7+at.y;
        if(!friendly){
            Cut(at-aim*.36f,at+aim*.17f,.081f,ink,scarlet,.65f);
            for(int j=0;j<3;j++){
                float a=t+j*PI*2/3;
                Leaf(at,-aim*.28f+.149f*R(x,y,a),.041f*R(y,-x,a),-aim*.07f,ink,rose,3);
            }
            return;
        }
        var form=(SpellForm)sign;
        if(form==SpellForm.Crane){Crane(at,x,aim,.232f,Sin(time*24));return;}
        if(form==SpellForm.Rain){Blossom(at,x,y,.176f,t);return;}
        Color tone=returned?gold:beat>=3?sun:sign==1?gold:form==SpellForm.Thunder?iris:glass;
        float r=beat==4?.185f:beat==3?.129f:.098f;
        Cut(at-aim*r*2,at+aim*r*1.53f,r*.72f,tone,ivory,.57f);
        if(returned || beat>=3 || sign==1 || form==SpellForm.Comet)Star(at,x,y,r*1.57f,tone,t);
        for(int j=0;j<3;j++){
            float a=t+j*2*PI/3;
            var d=R(x,y,a);
            Leaf(at+d*r*.58f,(d*1.18f-aim*2.39f)*r,R(y,-x,a)*r*.42f,d*r*.216f,tone,ivory,4);
        }
    }


    // Trace the part of the sweep that the palm actually travelled. A
    // fixed history makes the width time-based and bounds the cost even
    // while several volleys are still in flight.
    const int History=20;
    struct Silk {
        public Vector3 left,right;
        public float stamp;
    }
    readonly Silk[] history=new Silk[History];
    int newest,length;
    Transform owner;
    SpellForm last;
    void Sweep(Transform body,InkSigns.Cue cue,Vector3 left,Vector3 right){
        var a=history[newest];
        if(owner!=body || last!=cue.form || time<a.stamp || time-a.stamp>.112f ||
           (left-a.left).sqrMagnitude>.72f || (right-a.right).sqrMagnitude>.72f)length=0;
        owner=body;last=cue.form;
        if(length==0 || time>a.stamp){
            newest=(newest+1)%History;
            length=Min(length+1,History);
        }
        history[newest]=new Silk{left=left,right=right,stamp=time};
        if(length<2)return;
        Color tint=cue.form switch{
            SpellForm.Heavy or SpellForm.Counter or SpellForm.Bloom or SpellForm.Ember or SpellForm.Parry=>sun,
            SpellForm.Lotus or SpellForm.Dream or SpellForm.Rain=>rose,
            SpellForm.Frost or SpellForm.Tide or SpellForm.Comet=>azure,
            SpellForm.Thunder or SpellForm.Hurt=>iris,
            SpellForm.Bamboo or SpellForm.Return or SpellForm.Dew=>teal,
            _=>gold
        };
        for(int s=0;s<2;s++){
            var p=s==0?left:right;
            var wing=Vector3.zero;
            var center=body.position+Y*1.22f;
            bool drawn=false;
            for(int i=1;i<length;i++){
                var h=history[(newest+History-i)%History];
                float life=1-(time-h.stamp)/.142f;
                if(life<=0)break;
                var q=s==0?h.left:h.right;
                var offset=q-p;
                if(offset.sqrMagnitude<.000028f)continue;
                var side=Vector3.Cross(offset,p-center).normalized;
                if(!drawn)wing=side*.018f*cue.weight;
                else if(Vector3.Dot(side,wing)<0)side=-side;
                float speed=Clamp01(offset.magnitude/Max(.001f,(time-h.stamp)/i*1.82f));
                var next=side*(.025f*cue.weight*life*speed);
                Fold(p-wing,p+wing,q-next,ivory,tint);
                Fold(p+wing,q+next,q-next,tint,ivory);
                p=q;wing=next;drawn=true;
            }
        }
    }

    void Cleanse(Vector3 source,float u){
        // Original gold seed parts into petals above the returned animal.
        // Keep the face and body of the host clear throughout the release.
        var x=Vector3.right;
        float open=SmoothStep(0,1,InverseLerp(.019f,.315f,u));
        float size=open*(1-SmoothStep(0,1,InverseLerp(.52f,.98f,u)));
        if(size<=0)return;
        var bud=source+Y*(.69f+u*1.25f);
        Lotus(bud,x,Z,.419f*size,open,gold,1);
        for(int k=0;k<6;k++){
            float a=PI*k/3+4*u;
            float h=k%2==0?1.77f:.62f;
            var away=R(x,Z,a);
            var at=source+Y*(.43f+h*u)+away*(.47f+.89f*open);
            var curl=(away*.39f+Y*.91f)*(.29f*size);
            Leaf(at,curl,R(Z,-x,a)*.052f*size,away*.079f*size,jade,ivory);
            Star(at+curl,R(Z,-x,a),Y,.116f*size,ivory,2.1f*a);
        }
    }

    internal void Draw(Spirit actor,InkDuel fight,float t,Spirit guest=null,InkWash wash=null){
        time=t;
        Count=Dropped=0;
        lower=Vector3.one*float.MaxValue;upper=Vector3.one*float.MinValue;
        if(actor==null){owner=null;length=0;}
        else{
            var hands=actor.Signs;
            var cast=new InkSigns.Cue(hands,fight);
            if(cast.weight>0){
                var body=actor.root;
                var left=actor.Palm(0);var right=actor.Palm(1);
                Cast(cast.form,cast.phase,cast.weight,body.position,body.right,body.forward,left,right);
                Sweep(body,cast,left,right);
            }else length=0;
            if(hands!=null)foreach(var bolt in hands.shots){
                if(bolt.time>.17f)Dart(bolt.at,bolt.aim,bolt.sign,bolt.beat,true,false);
            }
        }
        if(fight?.Active==true)foreach(var bolt in fight.Sparks){
            if(bolt.Life>0)Dart(bolt.At,bolt.Velocity,bolt.Sign,bolt.Heavy?4:bolt.Lotus?3:1,bolt.Friendly,bolt.Returned);
        }
        if(fight?.Active!=true && wash!=null && wash.Fade>0)
            Cleanse(wash.BloomAt,Clamp01(1-wash.Fade/2.46f));
        if(guest?.Signs!=null && guest!=actor && guest.root.gameObject.activeInHierarchy &&
           actor!=null && (guest.root.position-actor.root.position).sqrMagnitude<42*42){
            var cue=new InkSigns.Cue(guest.Signs,null);
            if(cue.weight>0){
                var root=guest.root;
                Cast(cue.form,cue.phase,cue.weight,root.position,root.right,root.forward,guest.Palm(0),guest.Palm(1));
            }
        }
        if(view.enabled!=(Count>0))view.enabled=Count>0;
        if(Count==0)return;
        paint.SetFloat(clock,t);
        Vector4 focus=default;
        if(length!=0){
            var head=actor.CostumeRig.head.bone;
            focus=head.position+Y*.127f;
            focus.w=1;
        }
        paint.SetVector(face,focus);
        mesh.SetVertexBufferData(points,0,0,Count,0,Upload);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,Count),Upload);
        mesh.bounds=new Bounds((upper+lower)*.5f,upper-lower+.135f*Vector3.one);
    }
#if UNITY_EDITOR
    internal void Verify(){
        if(Dropped!=0 || Count%3!=0)throw new InvalidOperationException($"Spell figure index overflow {Dropped}");
        for(int i=0;i<Count;i++)
            if(!float.IsFinite(points[i].position.sqrMagnitude) || !mesh.bounds.Contains(points[i].position))
                throw new InvalidOperationException($"Spell vertex {i} out of range");
    }
#endif
}
