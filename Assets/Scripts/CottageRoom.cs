using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Everything here is built once in the local coordinates of the room. The
// battens, pictures and joinery share the house mesh and the island palette.
internal sealed partial class HearthMap {
    static readonly Vector3 ShadeAt=V(-2.635f,2.321f,1.565f),CupAt=V(2.54f,1.82f,1.367f);
    static readonly int PaperLamp=Shader.PropertyToID("_PaperLamp"),ReadingLamp=Shader.PropertyToID("_ReadingLamp");
    static Vector4 Source(Transform room,Vector3 at){
        if(!room)return Vector4.zero;
        var p=room.TransformPoint(at);
        return new Vector4(p.x,p.y,p.z,1);
    }
    static void RoomLights(Transform room){
        var block=new MaterialPropertyBlock();
        block.SetVector(PaperLamp,Source(room,ShadeAt));
        block.SetVector(ReadingLamp,Source(room,CupAt));
        room.GetComponent<Renderer>().SetPropertyBlock(block);
    }
    internal static void FaceLights(Material mat,Transform room){
        mat.SetVector(PaperLamp,Source(room,ShadeAt));
        mat.SetVector(ReadingLamp,Source(room,CupAt));
    }

    sealed partial class Cottage {
        readonly ForestMesh m;
        readonly int id;
        readonly Color dye;
        static readonly Color Oak=C(0x844b32),Dark=C(0x402c29),Silk=C(0xf9e1b8),Celadon=C(0x75b4a3),
            Red=C(0xb44532),Blue=C(0x365566),Tea=C(0xcb8a47),Edge=C(0xe7bd79);
        const float Tau=2*PI;
        internal Cottage(ForestMesh mesh,int island,Color colour){
            m=mesh;id=island;dye=colour;
        }
        void Slat(Vector3 p,float w,float h,float d,Color c,int material=8,bool hard=false)=>
            m.Box(p,V(w,h,d),c,material,hard);
        void Link(Vector3 from,Vector3 to,float radius,Color tint,int kind=8,int sides=6)=>
            m.Tube(from,to,radius,radius,tint,sides,kind,false);

        internal void Furnish(){
            // Quiet panels behind the speaker. The picture and the tools go on
            // opposite sides, outside the silhouette even for the ferryman's hat.
            var wood=Color.Lerp(Dark,dye,.29f);
            var lining=Color.Lerp(C(0xe1c09a),dye,.34f);
            Slat(V(0,1.54f,2.253f),5.854f,2.91f,.046f,lining);
            for(int i=-5;i<=5;i++){
                float x=i*.52f;
                Slat(V(x,.421f,2.22f),.512f,.824f,.055f,Color.Lerp(Oak,wood,.34f+.071f*Cos(i*4)),0);
                Slat(V(x,.441f,2.185f),.419f,.56f,.024f,wood);
            }
            Slat(V(0,.118f,2.175f),5.812f,.161f,.142f,Dark);
            Slat(V(0,.853f,2.167f),5.812f,.101f,.151f,wood);
            Slat(V(0,.907f,2.163f),5.79f,.018f,.127f,Tea,7);
            Slat(V(0,1.806f,2.208f),1.417f,1.795f,.042f,Color.Lerp(lining,dye,.48f));
            for(int s=-1;s<=1;s+=2){
                float x=s*.736f;
                Slat(V(x,1.45f,2.167f),.092f,2.9f,.153f,wood,0,true);
                Slat(V(x,1.42f,2.079f),.025f,2.68f,.023f,Tea);
                Slat(V(s*2.788f,1.481f,2.139f),.128f,2.938f,.237f,Oak,0,true);
                Slat(V(s*2.842f,.38f,.091f),.087f,.755f,4.081f,wood,0);
                Slat(V(s*2.809f,.781f,.091f),.121f,.085f,4.098f,Oak);
                Slat(V(s*2.812f,2.607f,.091f),.136f,.125f,4.126f,wood,0);
                for(int j=-1;j<=1;j++){
                    float z=j*1.118f+.12f;
                    Slat(V(s*2.855f,1.625f,z),.114f,1.723f,.067f,Oak,0);
                    Slat(V(s*2.837f,1.725f,z+.521f),.036f,1.557f,.962f,Color.Lerp(lining,Silk,.15f));
                }
                for(int j=0;j<10;j++){
                    float z=j*.392f-1.596f;
                    Slat(V(s*2.769f,2.79f,z),.114f,.306f,.062f,Oak);
                    Slat(V(s*2.766f,.409f,z),.107f,.67f,.063f,Oak);
                }
            }
            for(int j=0;j<4;j++){
                float z=j*1.131f-1.57f;
                Slat(V(0,2.928f,z),5.93f,.114f,.138f,Oak,0);
            }
            Slat(V(0,2.735f,2.16f),5.878f,.204f,.21f,wood,0);
            Slat(V(0,2.638f,2.083f),5.766f,.04f,.106f,Tea);
            for(int i=-8;i<=8;i++){
                float x=i*.31f;
                Slat(V(x,2.764f,2.048f),.088f,.13f,.089f,Color.Lerp(Oak,wood,.32f+.102f*Sin(4*i)));
                Slat(V(x,2.723f,2.001f),.031f,.031f,.013f,Brass,7);
            }
            // Lamp fixed to the indoor rail. Keep its stem outside the bed
            // interaction target and the door track.
            Lantern(ShadeAt+Y*.449f);
            Sconce();
            ViewOfHome();
            WorkShelf();
            ReadingDesk();
            Blanket();
        }

        void Sconce(){
            var a=CupAt;
            Link(a+V(.319f,-.167f,0),a-Y*.167f,.036f,Oak);
            Link(a+V(.304f,-.308f,0),a+V(.065f,-.166f,0),.029f,Oak);
            Slat(a+V(.304f,-.161f,0),.076f,.363f,.162f,Dark);
            m.Tube(a-Y*.187f,a-Y*.097f,.056f,.119f,Brass,11,7,true);
            m.Hoop(a-Y*.098f,X,Z,.123f,.012f,Edge,7,12);
            m.Oval(a-Y*.027f,V(.044f,.071f,.041f),C(0xf5a944),3,9,6);
            m.Tube(a,a+Y*.103f,.041f,.006f,Silk,7,3,false);
            for(int j=0;j<4;j++){
                var f=Rad(j*PI*.5f);
                Link(a+f*.113f-Y*.097f,a+f*.14f+Y*.063f,.011f,Oak);
            }
            m.Hoop(a+Y*.064f,X,Z,.14f,.011f,Brass,7,15);
        }
        void Lantern(Vector3 top){
            Link(top+Y*.186f,top-Y*.245f,.018f,Dark);
            Slat(top+Y*.085f,.211f,.061f,.249f,Beam);
            var c=top-Y*.449f;
            var warm=C(0xebaa60);
            m.Tube(c-Y*.162f,c+Y*.162f,.122f,.124f,warm,10,10,true);
            for(int sign=-1;sign<=1;sign+=2){
                m.Tube(c+Y*(sign*.161f),c+Y*(sign*.233f),.124f,.092f,C(0xd68d43),10,10,true);
                m.Tube(c+Y*(sign*.216f),c+Y*(sign*.25f),.103f,.11f,Dark,10,0,false);
                m.Hoop(c+Y*(sign*.158f),X,Z,.125f,.012f,Oak,8,12);
            }
            for(int j=0;j<8;j++){
                var q=c+Rad(j*Tau/8)*.124f;
                Link(q-Y*.164f,q+Y*.164f,.008f,Oak,8,4);
            }
            Link(c-Y*.242f,c-Y*.389f,.013f,Red);
            m.Oval(c-Y*.347f,V(.028f,.034f,.028f),Brass,7);
            m.Tube(c-Y*.39f,c-Y*.48f,.012f,.034f,Red,7,8,false);
        }
        // A round silk landscape over the bed. Each strip ends at the curve of
        // the brass mount. The distant range and the foreground bank have
        // different silhouettes and pigment, including the night sky on isle 5.
        void ViewOfHome(){
            var c=V(-1.715f,1.813f,2.176f);
            float r=.723f;
            var sky=id==5?C(0x39437a):id==4?C(0xf1ac70):id==3?C(0xefcfc7):id==2?C(0xc2ddcd):Silk;
            var far=Color.Lerp(sky,dye,.521f);
            var near=Color.Lerp(dye,Ink,.42f);
            if(id==5)far=C(0x7c86b3);
            m.Tube(c+Z*.063f,c,r,r,sky,51,8,false);
            m.Hoop(c,X,Y,r+.007f,.052f,Dark,8,46);
            m.Hoop(c-Z*.024f,X,Y,r-.029f,.014f,Edge,7,44);
            m.Hoop(c-Z*.023f,X,Y,r+.048f,.011f,Oak,8,45);
            float sun=(id==0 || id==4?-.243f:.253f);
            var moon=c+V(sun,.345f,-.008f);
            m.Tube(moon+Z*.005f,moon,.127f,.127f,id==5?Silk:C(0xdd7349),21,id==5?10:8,false);
            Vector3 Ridge(float x,int band){
                float h=Sqrt(Max(0,r*r-x*x));
                float a=x+(id+2)*.53f+band*1.312f;
                float v=.111f+Abs(Sin(8*a))*.052f+.059f*Sin(4*a)+.054f*Cos(17*a)-band*.147f;
                if(band==0)v+=.107f*Pow(Abs(Sin(5*a)),3);
                if(band==3)v=-.284f+.021f*Sin(a*17);
                if(band==4)v=-.469f+.06f*Sin(a*4);
                return c+V(x,Clamp(v,-h,h),-.015f-.006f*band);
            }
            for(int band=0;band<5;band++){
                var paint=band switch{
                    0=>far,1=>Color.Lerp(far,near,.391f),2=>Color.Lerp(far,near,.702f),
                    3=>Color.Lerp(sky,dye,.229f),_=>near
                };
                var last=Ridge(-r,band);
                for(int k=1;k<=40;k++){
                    float x=-r*Cos(PI*k/40);
                    var next=Ridge(x,band);
                    Vector3 Foot(Vector3 a){
                        float q=a.x-c.x;
                        a.y=c.y-Sqrt(Max(0,r*r-q*q));
                        return a;
                    }
                    m.Quad(Foot(last),last,next,Foot(next),paint,8);
                    last=next;
                }
            }
            for(int i=0;i<7;i++){
                float x=.292f*Sin(23*i+id);
                var at=c+V(x,-.304f-i*.026f,-.039f);
                Link(at,at+X*(.075f+.037f*Cos(i)),.006f,Silk,8,4);
            }
            for(int i=0;i<4;i++){
                var bird=c+V(-sun+.067f*i,.342f+.073f*Sin(i*2.7f+id),-.022f);
                for(int j=-1;j<=1;j+=2)
                    m.Tube(bird,bird+V(j*.036f,.026f,0),.01f,.002f,id==5?Edge:Ink,4,8,false);
            }
        }
        void Blanket(){
            // The pillow and bed rim keep their original sit target.
            for(int s=-1;s<=1;s+=2){
                Slat(V(-2.265f+s*.531f,.625f,.181f),.062f,.016f,1.612f,Color.Lerp(dye,Silk,.54f));
                for(int j=0;j<4;j++)
                    Slat(V(-2.265f+s*.531f,.637f,-.349f+j*.315f),.086f,.014f,.024f,Silk);
            }
            for(int i=-5;i<=5;i++)Link(V(-2.265f+.1f*i,.61f,-.661f),V(-2.265f+.1f*i,.484f,-.711f),.011f,Edge);
            Slat(V(-2.265f,.671f,2.019f),1.373f,.494f,.08f,Beam,0,true);
        }
    }
}
