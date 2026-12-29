using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static IslandPigments;

// A carved wooden junk hung beneath a silk envelope. Local Y=0 is the
// tread plane; the whole foredeck has an unobstructed column of air above.
internal sealed partial class SailBarge {
    internal const int Styles=6;
    internal const float Mooring=5.72f;
    const int Plank=1,Hull=2,Metal=3,Tile=4,Lantern=5,Silk=6,Flag=7,Seal=8,Cord=9,Print=10,ScaleSilk=11,Lotus=12;
    const float Tau=2*PI;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    readonly int kind;
    readonly bool rich;
    readonly ForestMesh m;
    internal SailBarge(int style,bool close){
        kind=style;rich=close;
        (deep,bright,linen)=Colours(style);
        m=new ForestMesh(style+519,Detail.Distant);
        Keel();
        Cabin();
        Threshold();
        Prow();
        Rig();
    }
    internal Mesh Bake(bool solid=false){
        var mesh=m.Bake("候风舟 "+kind+(solid?" · 实体":rich?" · 金漆":" · 远帆"),solid);
        if(!solid){
            var b=mesh.bounds;b.Expand(1.8f);mesh.bounds=b;
            mesh.UploadMeshData(true);
        }
        return mesh;
    }
    void Rod(Vector3 a,Vector3 b,float r,Color c,int id=Metal,bool hard=false)=>
        m.Tube(a,b,r,r,c,!rich?5:id==Metal?9:7,id,hard);
    void Chain(System.Func<float,Vector3> point,int n,float radius,Color c,int id=Cord){
        var path=new Vector3[n+1];var widths=new float[n+1];
        for(int j=0;j<=n;j++){
            path[j]=point(j/(float)n);widths[j]=radius;
        }
        m.Sweep(path,widths,c,rich?6:4,id,false,0);
    }
    static float Raise(float z){
        float end=Max(0,Abs(z)-7.6f);
        return .108f*end*end;
    }
    internal static float Beam(float z)=>4.19f*Pow(Max(.006f,1-z*z/125.44f),.712f);
    static Vector3 Side(int s,float z,float depth=0){
        float beam=Beam(z);
        return V(s*beam*(1-.416f*depth*depth),Raise(z)-(.84f+.372f*beam)*depth,z);
    }
    void Keel(){
        int n=rich?44:16;
        const float end=11;
        int layers=rich?6:3;
        for(int j=0;j<n;j++){
            float z=-end+j*(2*end/n),next=-end+(j+1)*(2*end/n);
            m.Quad(Side(-1,z),Side(-1,next),Side(1,next),Side(1,z),C(0xb7794c),Plank,true);
            m.Quad(Side(-1,z,1),Side(1,z,1),Side(1,next,1),Side(-1,next,1),Bark,Hull,true);
            for(int s=-1;s<=1;s+=2){
                for(int k=0;k<layers;k++){
                    float a=k/(float)layers,b=(k+1)/(float)layers;
                    Color paint=k==0?bright:k==1?deep:k%2==0?Heartwood:C(0x673526);
                    var v=Side(s,z,a);var w=Side(s,next,a);
                    if(s==1)m.Quad(v,w,Side(s,next,b),Side(s,z,b),paint,Hull,true);
                    else m.Quad(w,v,Side(s,z,b),Side(s,next,b),paint,Hull,true);
                }
            }
        }
        for(int s=-1;s<=1;s+=2){
            var z=end*s;
            m.Quad(Side(s,z),Side(-s,z),Side(-s,z,1),Side(s,z,1),Bark,Hull,true);
            Rod(V(0,Raise(z)-1.14f,z),V(0,Raise(z)+1.07f,z+s*.58f),.301f,Heartwood,Hull,true);
            m.Oval(V(0,Raise(z)+1.137f,z+s*.58f),V(.335f,.281f,.38f),Gilt,Metal,rich?10:6,rich?7:4);
            Chain(t=>Side(s,Lerp(-end,end,t)),n,.099f,Gilt,Metal);
            Chain(t=>Side(s,Lerp(-end,end,t),.334f),n,.071f,Brass,Metal);
            if(rich){
                Chain(t=>Side(s,Lerp(-end,end,t),1),n,.116f,Bark,Hull);
                Chain(t=>Side(s,Lerp(-end,end,t),.163f),n,.026f,Gilt,Metal);
                for(int j=-3;j<=3;j++){
                    float z0=j*2.371f;
                    var edge=Side(s,z0,1);
                    var spine=V(0,edge.y-.041f,z0);
                    var bud=Vector3.Lerp(spine,edge,.706f)-Y*.087f;
                    m.Quill(spine,edge+Z*.364f-Y*.074f,Z*.514f,-Y*.158f,bright,Lacquer);
                    m.Quill(spine-Y*.049f,bud+Y*.044f,Z*.146f,-Y*.149f,Gilt,Metal);
                    m.Oval(bud,V(.106f,.104f,.134f),linen,Filament,6,4);
                }
                for(int j=-2;j<=2;j++){
                    // Sit flush against both the taper and the cant of the hull.
                    float z0=j*3.27f;
                    var along=(Side(s,z0+.13f,.557f)-Side(s,z0-.13f,.557f)).normalized;
                    var down=Side(s,z0,.59f)-Side(s,z0,.52f);
                    var face=Vector3.Cross(along,down).normalized*s;
                    var across=Vector3.Cross(along,face).normalized*s;
                    var q=Side(s,z0,.557f)+face*.046f;
                    m.Hoop(q,across,along,.263f,.046f,Gilt,Metal,18);
                    Rod(q-face*.083f,q+face*.013f,.269f,deep,Lacquer);
                    Rod(q+face*.011f,q+face*.026f,.209f,Color.Lerp(linen,bright,.371f),Filament);
                    Rod(q+face*.036f-across*.248f,q+face*.036f+across*.248f,.022f,Brass);
                    Rod(q+face*.036f-along*.241f,q+face*.036f+along*.241f,.022f,Brass);
                }
            }
            // Lower rail aft. The gap either side of the painted roundel
            // gives a second, horizontal approach for low-flying visitors.
            for(int j=0;j<16;j++){
                if(j>=10 && j<14)continue;
                float a=Lerp(-end,end,j/16f),b=Lerp(-end,end,(j+1)/16f);
                var q=Side(s,a);var w=Side(s,b);
                Rod(q+Y*.94f,w+Y*.94f,.084f,Heartwood,Hull,true);
                if(rich){
                    Rod(q+Y*.31f,w+Y*.31f,.054f,Patina,Hull);
                    var p=Vector3.Lerp(q,w,.5f);
                    Rod(p+Y*.31f,p+Y*.94f,.041f,Brass);
                    Rod(q,q+Y*1.11f,.093f,Heartwood,Hull,true);
                    Rod(q+Y*1.05f,q+Y*1.17f,.11f,Brass);
                }else if(j%2==0)Rod(q,q+Y*1.06f,.11f,Heartwood,Hull);
            }
            if(rich){
                var a=Side(s,2.75f);
                Rod(a,a+Y*1.39f,.119f,Heartwood,Hull,true);
                Lamp(a+Y*1.66f,.315f);
            }
        }
        var center=Z*Mooring;
        m.Tube(center-Y*.083f,center+Y*.009f,1.74f,1.74f,deep,rich?64:20,Seal,false);
        if(!rich)return;
        foreach(float r in new[]{1.534f,1.709f})
            m.Hoop(center+Y*.013f,X,Z,r,.026f,Gilt,Metal,48);
        Glyph(center+Y*.022f,X,-Z,1.48f);
        for(int k=0;k<12;k++){
            var dir=Rad(Tau*k/12);
            var p=center+Y*.019f+dir*1.618f;
            m.Quill(p-dir*.073f,p+dir*.073f,Vector3.Cross(dir,Y)*.103f,Y*.023f,
                k%3==0?linen:bright,k%3==0?Filament:Lacquer);
        }
    }
}
