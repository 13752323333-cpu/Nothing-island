using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Small physical sets, made once on opening. Positive relief comes towards
// the viewer. Nothing on the travelling stage participates in collisions.
internal sealed partial class BreezeStage {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Gold=IslandPigments.Gilt,Milk=IslandPigments.Paper,Bark=IslandPigments.Heartwood,
        Dark=IslandPigments.Ink,Jade=IslandPigments.Enamel,Blue=IslandPigments.Sea,Red=IslandPigments.Cinnabar,
        Ice=IslandPigments.Mist,Pink=IslandPigments.Blush,Sky=C(0x95cad6);
    const float Tau=2*PI;
    static Vector3 P(float x,float y,float relief=0)=>new Vector3(x,y,-relief);
    static Vector3 Ray(float a)=>X*Cos(a)+Y*Sin(a);
    static void Rod(ForestMesh m,Vector3 a,Vector3 b,float r,Color c,int kind=1)=>
        m.Tube(a,b,r,r,c,8,kind,false);
    static void Bar(ForestMesh m,float x,float y,float z,float w,float h,Color c,int type=2)=>
        m.Box(P(x,y,z),new Vector3(w,h,.052f),c,type,false);
    static void Dot(ForestMesh m,Vector3 q,float r,Color c,int kind=3)=>
        m.Oval(q,new Vector3(r,r,r*.41f),c,kind,14,8);
    static void Band(ForestMesh m,Vector3 pos,float radius,float tube,Color c,int k=1,int n=42)=>
        m.SeaRing(pos,X,Y,radius,tube,c,k,n,8);

    static void Casing(ForestMesh m,int island){
        m.Quad(P(-4,-1.91f),P(4,-1.91f),P(4,1.91f),P(-4,1.91f),island==1?IslandPigments.Pine:IslandPigments.Sea,5);
        if(island==1){Album(m);return;}
        for(int s=-1;s<=1;s+=2){
            Bar(m,0,s*1.951f,.013f,8.26f,.137f,Bark,0);
            Bar(m,4.052f*s,0,.013f,.132f,3.93f,Bark,0);
            for(int r=0;r<2;r++){
                float h=1.88f+r*.125f,w=3.98f+r*.133f;
                Rod(m,P(-w,s*h,.035f),P(w,s*h,.035f),.018f,Gold);
                Rod(m,P(s*w,-h,.035f),P(s*w,h,.035f),.018f,Gold);
            }
            for(int i=0;i<20;i++){
                var at=P(s*4.054f,(i-9.5f)*.178f,.055f);
                m.Vane(at-Y*.061f,Y*.124f,X*.049f,Z*.018f,Gold,Bark,1);
            }
            for(int j=-1;j<=1;j+=2){
                var at=P(s*3.969f,j*1.88f,.048f);
                for(int i=0;i<3;i++){
                    var a=at-X*(s*i*.073f);
                    var b=at-Y*(j*i*.073f);
                    m.StemArc(a-Y*(.42f*j),at-P(s*.14f,j*.14f),b-X*(.42f*s),.012f,.012f,Gold,6,1);
                }
                Dot(m,at,.115f,Jade,4);Band(m,at,.117f,.017f,Gold);
                Dot(m,at-Z*.045f,.058f,C(RainBell.Pigment(island)));
            }
            for(int i=-3;i<=3;i++){
                var at=P(i*.23f,s*1.956f,.071f);
                Band(m,at,.061f,.012f,Gold,1,17);
                Dot(m,at,.054f,i+3==island?Milk:Jade,i+3==island?3:4);
            }
        }
    }
    static void Wreath(ForestMesh m){
        Band(m,Vector3.zero,2.11f,.079f,Jade,1,86);
        Band(m,-Z*.034f,2.035f,.028f,Milk,3,86);
        Band(m,Z*.021f,2.213f,.024f,Gold,3,86);
        for(int i=0;i<42;i++){
            var dir=Ray(i*Tau/42);
            var side=Vector3.Cross(dir,Z);
            var bud=dir*2.12f;
            if(i%6==0){
                Band(m,bud,.163f,.027f,Gold,1,22);
                Dot(m,bud,.118f,Milk);
                for(int k=-2;k<=2;k++)
                    m.Vane(bud,dir*(.57f-.11f*Abs(k))+side*(k*.156f),side*.124f,Z*.062f,
                        k==0?Milk:Gold,Ice,k==0?3:4);
            }else{
                Dot(m,bud,.061f,Milk);
                m.Vane(bud,dir*.27f+side*.23f,side*.078f,Z*.048f,Gold,Ice,4);
            }
            var bit=dir*(1.89f+.081f*Sin(i*5));
            Dot(m,bit+Z*.252f*Sin(i),.025f,Ice);
        }
    }
    static void Halo(ForestMesh m){
        Band(m,Vector3.zero,.46f,.014f,Milk,3);
        for(int s=0;s<4;s++){
            var d=Ray(PI*.5f*s);
            m.Vane(d*.49f,d*.105f,Vector3.Cross(d,Z)*.072f,Z*.011f,Milk,Gold,3);
        }
    }
    static void Disc(ForestMesh m,bool linked){
        Color metal=linked?Gold:C(0x479c9b);
        Dot(m,Z*.011f,.357f,Dark,2);
        Band(m,-Z*.028f,.376f,linked?.056f:.043f,metal,linked?1:4);
        Band(m,-Z*.068f,.285f,.013f,metal,4);
        for(int i=0;i<12;i++){
            var d=Ray(i*Tau/12);
            var side=Vector3.Cross(d,Z);
            Dot(m,.323f*d-Z*.084f,.018f,metal,1);
            if(linked){
                var q=d*.414f-Z*.035f;
                m.Quad(q-side*.066f,q+side*.066f,q+side*.043f+d*.069f,q-side*.043f+d*.069f,Gold,1);
                Rod(m,q+d*.061f-side*.044f,q+d*.061f+side*.044f,.011f,Milk);
            }else m.Vane(d*.303f-Z*.071f,d*.114f+side*.047f,side*.037f,-Z*.013f,Jade,Ice,3);
        }
        Bar(m,0,0,.164f,.783f,.095f,metal,1);
        Bar(m,0,0,.196f,.671f,.062f,linked?Milk:Ice,3);
        for(int s=-1;s<=1;s+=2)Dot(m,P(.369f*s,0,.176f),.05f,Milk);
    }
    static void Envelope(ForestMesh m){
        Bar(m,0,0,0,.88f,.566f,Milk);
        for(int s=-1;s<=1;s+=2){
            Rod(m,P(.432f*s,.26f,.037f),P(0,-.065f,.037f),.016f,Bark,0);
            Rod(m,P(.431f*s,-.273f,.032f),P(.11f*s,0,.032f),.014f,Gold);
        }
        Dot(m,P(0,-.065f,.044f),.096f,Red,2);
        Band(m,P(0,-.065f,.084f),.06f,.008f,Gold,1,18);
    }
    static void StarCarving(ForestMesh m,Color c){
        Band(m,Vector3.zero,.177f,.019f,Gold,1,32);
        Band(m,-Z*.029f,.139f,.013f,Jade,4,24);
        Dot(m,-Z*.021f,.121f,c,4);
        Dot(m,-Z*.073f,.056f,Milk,3);
        for(int j=0;j<4;j++){
            var dir=Ray(j*PI*.5f);
            m.Vane(dir*.078f-Z*.064f,.17f*dir,Vector3.Cross(dir,Z)*.054f,Z*.026f,c,Gold,1);
        }
    }
    static void Glow(ForestMesh m,Color c){
        Dot(m,Vector3.zero,.123f,c);
        Dot(m,-Z*.043f,.076f,Milk);
    }
    static void Beam(ForestMesh m,Color c,int kind){
        m.Quad(P(0,-1),P(1,-1),P(1,1),P(0,1),c,kind);
    }
}
