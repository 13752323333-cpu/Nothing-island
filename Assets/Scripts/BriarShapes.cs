using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Kind=WildAtlas.Cover;

// Ten families share their meshes across all islands. A middle spray still
// branches at the exact same nodes as the closest mesh. Its little leaves
// are grouped into a folded, cut-out bough from the forest atlas.
internal sealed class BriarShapes {
    readonly ForestMesh m;
    readonly int tier;
    readonly System.Random random;
    const float Tau=PI*2;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Side(Vector3 v)=>new Vector3(-v.z,0,v.x);
    static Color Tone(float v)=>new Color(v,v,v);
    float Next()=> (float)random.NextDouble();
    float Roll(float a,float b)=>Lerp(a,b,Next());
    bool Close=>tier==0;
    bool Far=>tier==2;
    // 0 stem, 1 atlas, 2 lamina, 3 blossom, 4 cliff, 5 fruit, 6 dry blade,
    // 7 deadwood, 8 pollen, 9 mushroom cap, 10 undercap, 11 pinna.
    internal BriarShapes(Kind kind,int level,out Mesh mesh,out Mesh shell){
        int seed=7031+37*(int)kind;
        m=new ForestMesh(seed,ForestMesh.Detail.Distant);
        random=new System.Random(seed);tier=level;
        switch(kind){
            case Kind.Hazel:Bush(false,false);break;
            case Kind.Berries:Bush(false,true);break;
            case Kind.Sapling:Bush(true,false);break;
            case Kind.Fern:Bower();break;
            case Kind.Grass:Hay(false);break;
            case Kind.Reeds:Hay(true);break;
            case Kind.Blossom:FlowerBed();break;
            case Kind.Stones:Outcrop();break;
            case Kind.Deadwood:Snag();break;
            case Kind.Mushroom:Caps();break;
        }
        // Only the near model supplies the solid. A distant billboard
        // must never replace a trunk when the view crosses an LOD ring.
        shell=Close && (kind==Kind.Stones || kind==Kind.Sapling || kind==Kind.Deadwood)
            ?m.Bake("林间 · "+kind,true):null;
        mesh=m.Bake("Understory · "+kind+" "+level);
        var b=mesh.bounds;b.Expand(new Vector3(1.4f,1,1.4f));mesh.bounds=b;
        mesh.UploadMeshData(true);
    }
    void Stem(Vector3 a,Vector3 b,float r,float end,int surface,float brightness=.8f){
        if(Close)m.Tube(a,b,r,end,Tone(brightness),5,surface,surface==7 && r>=.064f);
        else{
            var w=Vector3.Cross(b-a,Z).normalized;
            m.Quad(a-r*w,a+r*w,b+end*w,b-end*w,Tone(brightness),surface);
            if(!Far){
                w=Vector3.Cross(b-a,w).normalized;
                m.Quad(a-r*w,a+r*w,b+end*w,b-end*w,Tone(brightness),surface);
            }
        }
    }
    void Leaf(Vector3 a,Vector3 d,Vector3 w,float tone,int skin=2){
        if(Close)m.BankLeaf(a,d,w,Tone(tone),skin);
        else m.Quad(a,a+.39f*d-w,a+d,a+.52f*d+w,Tone(tone),skin);
    }
    void Bush(bool tree,bool berries){
        float spread=tree?1.64f:berries?.87f:1.19f;
        float trunk=tree?2.2f:0;
        var root=V(.156f,trunk,-.183f);
        if(tree){
            var bend=V(-.073f,.876f,-.095f);
            Stem(-Y*.43f,bend,.139f,.106f,7);Stem(bend,root,.108f,.065f,7);
            Stem(root,root+Y*1.145f+Z*.161f,.067f,.007f,7);
        }
        for(int i=0;i<12;i++){
            var dir=Rad(2.39996f*i);
            var wing=Side(dir);
            float f=(i+.5f)/12;
            float reach=spread*(1.092f-.504f*f)*Roll(.81f,1.17f);
            float lift=spread*(.31f+.801f*f)*Roll(.88f,1.19f);
            var start=tree?root+Y*(1.21f*f-.54f):-Y*.177f+dir*.098f;
            var fork=start+dir*(reach*.471f)+Y*(lift*.748f);
            var end=start+dir*reach+Y*lift;
            float gray=Roll(.677f,1.121f);
            if(Far && (i%2==0 || i==9))continue;
            if(!Far || tree)Stem(start,fork,tree?.043f:.023f,.012f,7);
            if(Close)Stem(fork,end,.019f,.006f,7);
            // Face up, sideways, and obliquely downwards so a fly-over
            // never exposes a ring of empty edges.
            var width=wing*(reach*.65f)+Y*(.149f*Sin(5.46f*i));
            m.Spray(start+(fork-start)*.542f,(end-fork)*1.96f+Y*.22f,width,Tone(gray),i%4);
            if(!Far){
                m.Spray(start+(fork-start)*.51f,dir*reach*.81f-Y*(lift*.19f),width*.789f,Tone(gray*.77f),(i+1)%4);
                m.Spray(fork-1.14f*width,.421f*dir+width*2.39f+Y*.227f,
                    dir*.34f+Y*.231f,Tone(gray*.92f),(i+2)%4);
            }
            if(Close){
                for(int j=0;j<4;j++){
                    float a=j*.254f+.119f;
                    var q=Vector3.Lerp(fork,end,a);
                    var side=wing*(j%2==1?1:-1);
                    Leaf(q,(side*.83f+dir+Y*(.44f+.51f*Sin(i+j)))*(.206f*spread),
                        (side-dir)*.052f*spread,gray*(.753f+.36f*a));
                }
            }
            if(berries && i%3!=0){
                for(int j=0;j<(Close?6:Far?1:2);j++){
                    var q=end+Rad(j*2.4f)*.079f-Y*(.021f*j);
                    float r=Close?.052f:.087f;
                    if(Close){
                        m.Oval(q,new Vector3(r,r*1.14f,r),Tone(.71f+j*.071f),5,7,4);
                        m.Oval(q+Y*r,Vector3.one*.019f,Tone(.64f),7,5,3);
                    }else m.Oval(q,new Vector3(r,r*1.04f,r),Tone(.896f+.092f*j),5,5,3);
                }
            }
        }
    }
    void Bower(){
        for(int i=0;i<11;i++){
            float f=1-i/14f;
            var dir=Rad(i*2.4f);var side=Side(dir);
            float length=Roll(1.12f,1.63f)*f;
            float light=Roll(.61f,1.12f);
            Vector3 At(float t)=>dir*(t*length)+Y*(-.071f+(1.49f+.401f*(1-f))*t-.961f*t*t);
            if(Far){
                if(i%2==0)m.Spray(At(.12f),At(1)-At(.12f),side*(.284f*f),Tone(light),i%4);
                continue;
            }
            if(Close){
                for(int h=0;h<4;h++){
                    float v=h*.25f;
                    Stem(At(v),At(v+.25f),.011f*(1.1f-v),.009f*(1-v),0);
                }
            }else Stem(At(0),At(.94f),.014f,.006f,0);
            int n=Close?10:5;
            for(int j=1;j<=n;j++)for(int pair=-1;pair<=1;pair+=2){
                float t=.071f+.849f*j/n+.018f*pair;
                float span=.287f*(1-.81f*t*t)*(.61f+.39f*f);
                var lengthwise=(side*pair+dir*.45f+Y*(.52f-.68f*t))*span;
                var w=(dir-side*pair*.391f)*(.055f+.051f*(Close?0:1))*(1-.58f*t);
                if(Close)m.Frill(At(t),lengthwise,w,light*(.73f+.42f*t),11);
                else Leaf(At(t),lengthwise,w,light,11);
            }
            Leaf(At(.88f),At(1)-At(.88f),side*.045f,light,11);
        }
    }
    void Hay(bool reed){
        int stems=reed?9:14;
        for(int i=0;i<stems;i++){
            var dir=Rad(2.4f*i);
            float span=Roll(.39f,1.16f);
            float light=Roll(.68f,1.115f);
            var q=dir*span-Y*.132f;
            float h=Roll(.641f,1.197f)*(reed?1.46f:.738f);
            int blades=Close?8:Far?2:5;
            for(int j=0;j<blades;j++){
                var d=Rad(i+j*2.4f);
                var length=d*(.31f+.168f*Sin(i+3*j))+Y*h*(.75f+.256f*Cos(j));
                var half=Side(d)*(reed?.069f:.045f)*(Close?1:Far?2.39f:1.43f);
                if(Close)m.BankLeaf(q,length,half,Tone(light),reed?6:2,true);
                else m.Frill(q,length,half,light,reed?6:2);
            }
            if(i%3==1 || Far && i%3!=0)continue;
            var top=q+Y*(h*1.19f)+dir*.141f;
            Stem(q,top,.015f,.008f,0);
            if(reed){
                if(Close){
                    m.Oval(top,V(.043f,.173f,.043f),Tone(light),7,7,6);
                    m.Oval(top+Y*.099f,V(.047f,.082f,.047f),Tone(1),8,7,4);
                }else Leaf(top-Y*.19f,Y*.334f,Side(dir)*.062f,.85f,8);
            }else{
                for(int k=0;k<(Close?11:3);k++){
                    float u=k/(Close?11f:3f);
                    var grain=top-Y*(.214f*u);
                    m.Frill(grain,Rad(k*2.41f)*.068f+Y*.101f,Side(dir)*.019f,light*(1-u*.27f),8);
                }
            }
        }
    }
    void FlowerBed(){
        for(int i=0;i<18;i++){
            var dir=Rad(i*2.4f);
            float reach=Roll(.065f,1.19f);
            float h=Roll(.482f,1.035f);
            float color=Roll(.679f,1.15f);
            if(Far && i%3!=0)continue;
            var root=dir*reach-Y*.167f;
            var top=root+Y*h+dir*.135f;
            var side=Side(dir);
            Stem(root,top,.014f,.009f,0);
            if(!Far){
                for(int j=0;j<3;j++){
                    var axis=Rad(i+j*2.399f);
                    m.Frill(Vector3.Lerp(root,top,.32f+.114f*j),axis*.252f+Y*.135f,Side(axis)*.067f,.58f+.29f*color,2);
                }
            }
            if(Close){
                for(int j=0;j<6;j++){
                    var d=Rad(1.0472f*j+i);
                    var v=d*.119f+Y*(.069f+.045f*Vector3.Dot(d,dir));
                    m.Frill(top,v,Side(d)*.049f,color,3);
                }
                m.Oval(top+Y*.036f,V(.046f,.037f,.046f),Tone(.987f),8,8,4);
            }else{
                float r=Far?.151f:.121f;
                m.BudCluster(top+Y*.043f,side*r,dir*r+Y*(r*.39f),color);
                m.BudCluster(top+Y*.034f,dir*r,Y*(r*.67f),color);
            }
        }
    }
    void Outcrop(){
        int rocks=Close?9:Far?3:6;
        for(int i=0;i<rocks;i++){
            var dir=Rad(i*2.39996f);
            float r=Roll(.38f,.86f)/(1+i*.264f);
            float h=r*Roll(.65f,1.82f);
            var center=dir*(.364f+.086f*i)+Y*(h*.017f);
            int start=m.SkinStart;
            m.Shale(center,V(r,h,r*.78f),4,Close?10:6,Close?7:3,i*.73f);
            if(Close)m.SolidSkin(start,ForestMesh.Skin.Structure,.047f);
            if(!Close)continue;
            for(int j=0;j<4;j++){
                var a=dir*(.567f+.172f*i)+Rad(j*.963f)*.51f;
                float w=Roll(.063f,.118f);
                m.Shale(a,V(w,w*.57f,w*.869f),4,6,3,j);
            }
        }
    }
    void Snag(){
        var start=V(-.28f,-.46f,.021f);
        var mid=V(.15f,.59f,.061f);
        var end=V(.032f,1.297f,.194f);
        if(Far){
            Stem(start,end,.28f,.134f,7);Stem(mid,V(-1.06f,1.36f,.07f),.123f,.023f,7);
            return;
        }
        m.Tube(start,mid,.336f,.212f,Tone(.72f),8,7);
        m.Tube(mid,end,.22f,.17f,Tone(.9f),8,7);
        for(int k=0;k<6;k++){
            var d=Rad(k*2.4f);
            var basePoint=k%2==0?mid:end;
            var point=basePoint+d*Roll(.53f,1.03f)+Y*.36f;
            Stem(basePoint,point,.111f,.041f,7);
            Stem(point,point+d*.17f+Y*Roll(.22f,.714f),.038f,.012f,7);
            if(k%2==0)Stem(point-d*.178f,point+Side(d)*.302f,.031f,.008f,7);
            Stem(mid-Y*.32f,d*.781f-Y*.19f,.149f,.057f,7);
            if(!Close)continue;
            for(int j=0;j<3;j++){
                var q=Vector3.Lerp(mid,end,Roll(.14f,.93f))+d*.177f;
                m.Oval(q,new Vector3(.093f,.039f,.115f),Tone(.911f),9,9,5);
            }
        }
    }
    void Caps(){
        for(int i=0;i<8;i++){
            var root=Rad(i*2.4f)*(.103f+i*.088f)-Y*.171f;
            float r=Roll(.19f,.283f)/(1+i*.269f);
            var tip=root+Y*(r*1.894f+.13f);
            if(Far && i>3)return;
            Stem(root,tip,r*.39f,r*.274f,10,.893f);
            if(Close){
                m.Oval(tip,V(r,.322f*r,r),Tone(.784f),10,9,6);
                m.Coat(9,7,12,(v,a)=>{
                    float u=Sqrt(1-v*v);
                    if(v==0)return tip;
                    return tip+V(u*Cos(a),.084f+.738f*v,-u*Sin(a))*r;
                },(v,a)=>Tone(.71f+.39f*v));
                for(int j=0;j<6;j++){
                    var q=tip+Rad(j*2.4f)*(.53f*r)+Y*(.669f*r);
                    m.Oval(q,V(.101f,.052f,.109f)*r,Tone(1),8,5,3);
                }
            }else m.Oval(tip+Y*(.26f*r),V(r,.529f*r,r),Tone(1),9,6,3);
        }
    }
}

internal sealed partial class ForestMesh {
    internal void BudCluster(Vector3 q,Vector3 x,Vector3 y,float value){
        var tone=Color.white*value;
        int i=p.Count;
        Quad(q-x-y,q+x-y,q+x+y,q-x+y,tone,12);
        grain[i]=new Vector2(-1,-1);grain[i+1]=new Vector2(1,-1);
        grain[i+2]=new Vector2(1,1);grain[i+3]=new Vector2(-1,1);
    }
    internal void Frill(Vector3 start,Vector3 length,Vector3 width,float value,int kind){
        var n=FacetNormal(length,width);
        if(n.y<0)n=-n;
        var w=width.normalized;
        var mid=start+.523f*length;
        var c=new Color(value,value,value);
        int i=Point(start,n,c*.59f,kind);
        Point(mid-width,(n-w*.44f).normalized,c*.89f,kind);
        Point(mid+n*(width.magnitude*.413f),(n+Vector3.up*.243f).normalized,c*1.081f,kind);
        Point(mid+width,(n+w*.44f).normalized,c*.83f,kind);
        Point(start+length,n,c*1.16f,kind);
        grain[i]=new Vector2(.5f,0);grain[i+1]=new Vector2(0,.5f);
        grain[i+2]=new Vector2(.5f,.5f);grain[i+3]=new Vector2(1,.5f);grain[i+4]=new Vector2(.5f,1);
        Face(i,i+1,i+2,false);Face(i,i+2,i+3,false);
        Face(i+2,i+1,i+4,false);Face(i+2,i+4,i+3,false);
    }
    internal void Shale(Vector3 center,Vector3 size,int kind,int sides,int rows,float seed){
        Coat(kind,rows,sides,(t,a)=>{
            float h=2*t-1;
            float r=Mathf.Pow(Mathf.Max(0,1-h*h),.29f);
            float ridge=1+.148f*Mathf.Sin(a*3+seed+h*.3f)+.072f*Mathf.Sin(7*a+5*seed);
            return center+Vector3.Scale(size,new Vector3(r*ridge*Mathf.Cos(a)+.162f*h,h,
                -r*ridge*Mathf.Sin(a)+.109f*h));
        },(t,a)=>Color.white*(.561f+.521f*t+.048f*Mathf.Cos(a*4+seed)));
    }
}
