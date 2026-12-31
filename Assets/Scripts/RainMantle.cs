using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// The added shapes inherit all recoil, anticipation, billowing and emergence
// from the actual body. The wild masks keep their original mesh and rig.
internal sealed partial class InkMasks {
    readonly GameObject[] adornment=new GameObject[6];
    readonly Mesh[] ornaments=new Mesh[5];
    readonly MeshRenderer[] oldWings=new MeshRenderer[6];
    Material lacquer;

    static Mesh Hare(){
        var m=new ForestMesh(911);
        var violet=C(0x3b1b46);
        var blush=C(0xf58483);
        var rim=C(0xefab55);
        // Two curved, hollow petals with a fine, lit rim.
        Vector3 Span(float u,float v){
            float w=.16f*Pow(Max(0,Sin(u*PI)),.62f)+.029f*(1-u)+.002f;
            return new Vector3(.17f*Sin(PI*u*.77f)+w*v,u*1.28f,.096f*Cos(u*3)+.15f*w*v*v-.1f*u*u);
        }
        for(int n=0;n<16;n++){
            float t=n/16f,next=(n+1)/16f;
            for(int k=-4;k<4;k++){
                float v=k*.25f;
                var tone=k>=-2 && k<2 && n>1 && n<15?Color.Lerp(blush,C(0x802e69),t):violet;
                m.Quad(Span(t,v),Span(t,v+.25f),Span(next,v+.25f),Span(next,v),tone,1);
            }
            foreach(int side in new[]{-1,1})
                m.Tube(Span(t,side),Span(next,side),.022f,.019f,n<9?rim:violet,6,1);
        }
        var q=Span(.29f,.87f);
        m.Hoop(q,X,Y,.085f,.017f,rim,2,14);
        m.Oval(q-.14f*Y,new Vector3(.047f,.087f,.046f),blush,3,7,4);
        return m.Bake("雾耳 · 金铃长耳");
    }
    static Mesh PaperKite(){
        var m=new ForestMesh(733);
        var spar=C(0xffce78);
        var paper=C(0xffdfb3);var blue=C(0x37728c);var black=C(0x301b46);
        // Folded paper planes meet on a raised spar. Each panel catches
        // the light separately as the two messengers pass one another.
        Vector3 root=new Vector3(.02f,.16f,.07f),elbow=new Vector3(.87f,.86f,.19f);
        Vector3 tip=new Vector3(1.78f,1.13f,-.41f),tail=new Vector3(.81f,-.41f,-.43f);
        var edge=new[]{root,elbow,tip,new Vector3(1.46f,.27f,-.28f),tail,new Vector3(.18f,-.61f,.16f),root};
        var centre=new Vector3(.76f,.23f,.44f);
        var ink=new[]{paper,blue,black,blue,paper,black};
        for(int j=0;j<edge.Length-1;j++){
            Vector3 p=edge[j],q=edge[j+1];
            Vector3 left=Vector3.Lerp(p,centre,.13f),right=Vector3.Lerp(q,centre,.13f);
            m.Quad(p,q,right,left,j%2==0?black:spar,1);
            m.Quad(left,right,Vector3.Lerp(centre,q,.026f),Vector3.Lerp(centre,p,.026f),ink[j],1);
            m.Tube(p,q,.013f,.019f,spar,5,1);
            m.Tube(p,centre,.009f,.012f,black,5,2);
        }
        m.Oval(centre,new Vector3(.077f,.081f,.07f),C(0xfa5332),3);
        Vector3 last=tail;
        for(int k=1;k<=15;k++){
            float u=k/15f;
            var end=tail+new Vector3(.21f*Sin(u*5),-1.53f*u,-1.27f*u);
            float w=.049f*(1-u*.68f);
            m.Quad(last-w*X,last+w*X,end+w*X,end-w*X,k<12?C(0xb1384d):spar,1);
            if(k%5==0){
                m.Tube(end-X*.14f,end,.065f,.013f,paper,4,1);
                m.Tube(end+X*.14f,end,.065f,.013f,paper,4,1);
            }
            last=end;
        }
        return m.Bake("蚀字 · 折信纸鸢");
    }
    static Mesh Iris(){
        var m=new ForestMesh(728);
        var edge=C(0x31183e);var bronze=C(0xffb680);
        for(int lobe=0;lobe<2;lobe++){
            var root=new Vector3(.03f,lobe==0?.03f:-.18f,.02f);
            var axis=new Vector3(1,lobe==0?.69f:-.86f,-.09f).normalized;
            var cross=new Vector3(-axis.y,axis.x,0);
            float length=lobe==0?2.07f:1.51f;
            float centre=length*.56f;
            var baseHue=lobe==0?C(0xe9869e):C(0x7b65be);
            Vector3 P(float a,float r){
                float u=(1+Cos(a)*r)*.5f;
                var x=axis*(length*u);
                var y=cross*(Sin(a)*r*(.31f+.37f*u)*(1+.095f*Sin(a*9)));
                float lift=.24f*(1-r*r)+.1f*Cos(5*a)*r*r;
                return root+x+y+Z*lift;
            }
            const int sides=44;
            for(int k=0;k<sides;k++){
                float a=k*2*PI/sides,b=(k+1)*2*PI/sides;
                float r=.025f;
                for(int n=1;n<=6;n++){
                    float next=n/6f;
                    var colour=n==6?edge:Color.Lerp(baseHue,edge,n*.12f+.19f*Sin(a*6));
                    m.Quad(P(a,r),P(b,r),P(b,next),P(a,next),colour,n==2?2:1);
                    if(k%4==0)m.Tube(P(a,r)+Z*.004f,P(a,next)+Z*.004f,.008f,.005f,bronze,4,1);
                    r=next;
                }
                if(k%4==2)m.Oval(P(a,.89f)+Z*.036f,Vector3.one*.042f,bronze,3,6,4);
                m.Tube(P(a,1),P(b,1),.026f,.025f,bronze,5,1);
            }
            var eye=root+axis*centre+Z*.26f;
            m.Oval(eye,new Vector3(.23f,.22f,.067f),edge,2);
            m.Hoop(eye+Z*.055f,X,Y,.164f,.018f,bronze,1,20);
            m.Oval(eye+Z*.065f,new Vector3(.072f,.088f,.037f),C(0x82e3ef),3);
        }
        return m.Bake("落英 · 镜蝶凤眼");
    }
    static Mesh DoorFan(){
        var m=new ForestMesh(331);
        var gold=C(0xde9f52);var wood=C(0x5e2436);var dark=C(0x23172e);
        m.Box(X*.54f,new Vector3(1.02f,2.05f,.15f),wood,1,false);
        for(int j=0;j<6;j++){
            var q=X*(.157f+j*.152f);
            m.Box(q+Z*.087f,new Vector3(.133f,1.94f,.06f),j%2==0?C(0x8a3440):wood,1,false);
            for(int k=-1;k<=1;k++)
                m.Oval(q+Y*(k*.69f)+Z*.159f,Vector3.one*.037f,gold,2,7,4);
        }
        foreach(int s in new[]{-1,1}){
            var q=Y*(s*.96f)+X*.54f;
            m.Box(q,new Vector3(1.24f,.123f,.25f),dark,2,false);
            m.Tube(q-X*.62f+Z*.13f,q+X*.62f+Z*.13f,.022f,.024f,gold,6,1);
            m.Box(X*(.54f+s*.49f),new Vector3(.08f,2.1f,.214f),dark,2,false);
            m.Tube(X*(.54f+s*.49f)+Y*.97f+Z*.14f,X*(.54f+s*.49f)-Y*.97f+Z*.14f,.019f,.019f,gold,5,1);
            m.Tube(q+X*.38f,q+Y*(s*.27f)+X*.76f,.117f,.013f,gold,6,1);
        }
        var lockAt=new Vector3(.57f,.09f,.18f);
        m.Oval(lockAt,new Vector3(.266f,.3f,.125f),dark,2);
        m.Hoop(lockAt+Z*.105f,X,Y,.211f,.031f,gold,1,19);
        m.Oval(lockAt+Z*.146f,new Vector3(.081f,.12f,.067f),C(0xd8e5c9),3);
        m.Hoop(lockAt+Z*.188f-Y*.24f,X,Y,.146f,.028f,gold,1,18);
        return m.Bake("守扉 · 两扇朱门");
    }
    static Mesh Clapper(){
        var m=new ForestMesh(821);
        var dark=C(0x23152e);var warm=C(0xe37a49);var gold=C(0xffc75b);
        for(int i=0;i<4;i++){
            var q=Y*(.53f+.077f*i);
            var v=q+new Vector3(.48f+.24f*i,1.21f-.127f*i,-.47f);
            m.Tube(q,v,.163f,.025f,dark,6,2);
            m.Tube(q+Z*.164f,v+Z*.025f,.035f,.009f,gold,5,1);
            m.Oval(v,Vector3.one*.067f,warm,3);
        }
        for(int j=0;j<17;j++){
            float u=j/16f;
            var q=new Vector3(u*2.5f,-.26f-Sin(u*PI)*.76f,-.29f);
            var axis=new Vector3(1,-.916f*Cos(u*PI),0).normalized;
            m.SeaRing(q,axis*1.57f,j%2==0?Z:Vector3.Cross(axis,Z),.087f,.028f,j%4==0?gold:dark,1,11,5);
        }
        return m.Bake("缚钟 · 赤金锁冠");
    }
    Mesh Shape(int id){
        if(ornaments[id])return ornaments[id];
        return ornaments[id]=id switch{
            0=>Hare(),1=>PaperKite(),2=>Iris(),3=>DoorFan(),_=>Clapper()
        };
    }
    void DressShade(InkDuel fight,int i,bool active,float tension,float recoil){
        int id=active && fight.Guardian?fight.Chapter switch{
            0=>0,1=>1,3=>2,6=>3,InkDuel.Bell=>4,_=>-1
        }:-1;
        for(int k=0;k<2;k++){
            int index=i*2+k;
            oldWings[index].enabled=id!=2 && id!=3;
            var item=adornment[index];
            if(id<0){
                if(item && item.activeSelf)item.SetActive(false);
                continue;
            }
            var pivot=id<2?drops[i]:face[i];
            if(!item){
                var shape=Shape(id);
                item=adornment[index]=new GameObject(shape.name);
                item.AddComponent<MeshFilter>().sharedMesh=shape;
                var r=item.AddComponent<MeshRenderer>();
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.sharedMaterial=lacquer;
            }
            if(!item.activeSelf)item.SetActive(true);
            var transform=item.transform;
            if(transform.parent!=pivot)transform.SetParent(pivot,false);
            var filter=item.GetComponent<MeshFilter>();
            if(filter.sharedMesh!=Shape(id))filter.sharedMesh=Shape(id);
            float t=fight.Age,s=k==0?1:-1;
            float wing=Sin(t*(id==2?6.62f:4.5f)+i);
            float size=id==4 && i!=0?.61f:1;
            float turn=id==3?17+8*wing+32*tension-25*recoil:id==0?0:9+16*wing+21*tension-42*recoil;
            float arch=id switch{0=>-19-6*wing-12*tension,1=>6*wing-17*tension,2=>8*wing-12*tension,3=>3*wing,_=>-3*wing};
            transform.localPosition=id switch{
                0=>new Vector3(s*.18f,.214f,.127f),
                3=>new Vector3(s*.39f,0,-.25f),
                _=>new Vector3(.26f*s,0,-.15f)
            };
            transform.localRotation=Quaternion.Euler(id==0?5*wing+17*tension:5*Cos(t*4),turn*s,arch*s);
            transform.localScale=new Vector3(s*size,size,size);
        }
    }
    void SetLacquer(InkDuel fight){
        lacquer.SetVector("_Bond",new Vector4(fight.Age,0,.22f+.15f*Sin(fight.Age*3),1));
        lacquer.SetColor("_Lustre",C(fight.Chapter==1?0x80e0ce:fight.Chapter==3?0xff9e94:0xffbf56));
    }
    void FreeGarb(){
        foreach(var part in ornaments)if(part)IslandResources.Free(part);
        IslandResources.Free(lacquer);
    }
}
