using UnityEngine;
using static ForestMesh;
using static IslandPigments;
using static UnityEngine.Mathf;

// A carved seal repeats on the landing circle and on the lintel. Construct
// it in the local plane so even a grazing camera sees the gilt edges.
internal sealed partial class SailBarge {
    const int Lacquer=13,Filament=14,Veil=15;
    readonly Color deep,bright,linen;
    static (Color lacquer,Color accent,Color paper) Colours(int style)=>style switch{
        0=>(C(0x1d5750),C(0x73bd82),C(0xffdd86)),
        1=>(C(0x6a202b),C(0xe25431),C(0xffbd67)),
        2=>(C(0x183e63),C(0x3b98b3),C(0xffedc5)),
        3=>(C(0x1e3947),C(0xd5502d),C(0xffdbb1)),
        4=>(C(0x482d53),C(0xd96488),C(0xffcfc2)),
        _=>(C(0x392d66),C(0x6aaad8),C(0xffc373))
    };
    internal static Vector4 LampColour(int port){
        var dyes=Colours(port%Styles);
        var c=Color.Lerp(dyes.paper,dyes.accent,.32f);
        return new Vector4(c.r,c.g,c.b,port/Styles);
    }

    void Glyph(Vector3 center,Vector3 a,Vector3 b,float radius){
        var normal=Vector3.Cross(a,b);
        Vector3 Point(float x,float y,float level=0)=>
            center+(a*x+b*y+normal*(.004f*level))*radius;
        void Stroke(float x,float y,float u,float v,float width,float z,Color tint){
            var first=Point(x,y,z);var last=Point(u,v,z);
            var edge=Vector3.Cross(normal,last-first).normalized*width*radius;
            m.Quad(first-edge,first+edge,last+edge,last-edge,tint,Print);
        }
        void Disk(float x,float y,float width,float height,int z,Color tint){
            var origin=Point(x,y,z);
            Vector3 End(int j)=>Point(x+Cos(j*Tau/24)*width,y+Sin(j*Tau/24)*height,z);
            for(int j=0;j<24;j++)m.Facet(origin,End(j),End(j+1),tint,Print);
        }
        void Leaf(float x,float y,float u,float v,float span,int z,Color tint){
            var root=Point(x,y,z);var tip=Point(u,v,z);
            var mid=Vector3.Lerp(root,tip,.483f);
            var wing=Vector3.Cross(normal,tip-root).normalized*(span*radius);
            m.Facet(root,mid-wing,tip,tint*.83f,Print);
            m.Facet(root,tip,mid+wing,tint,Print);
        }
        switch(kind){
            case 0:
                Disk(-.07f,-.276f,.417f,.433f,0,Gilt);
                Disk(.021f,.306f,.313f,.313f,1,Gilt);
                Disk(-.07f,-.276f,.36f,.376f,2,bright);
                Disk(.021f,.306f,.261f,.26f,3,bright);
                Stroke(.051f,.542f,.151f,.793f,.047f,1,Gilt);
                Stroke(-.211f,.071f,.167f,.017f,.041f,4,Gilt);
                Leaf(.129f,.704f,.686f,.428f,.14f,2,linen);
                Leaf(-.28f,.279f,-.632f,.498f,.096f,2,linen);
                Leaf(-.17f,-.121f,-.11f,-.571f,.084f,3,linen);
                Leaf(.101f,.006f,.588f,-.246f,.068f,3,Braid);
                Leaf(.187f,.016f,.681f,-.037f,.052f,3,Gilt);
                break;
            case 1:
                for(int s=-1;s<=1;s+=2){
                    float x=s*.343f,y=s*.117f;
                    Disk(x,y,.287f,.396f,0,Gilt);Disk(x,y,.24f,.351f,1,bright);
                    Disk(x,y,.111f,.337f,2,linen);
                    Stroke(x-.17f,y+.373f,x+.17f,y+.373f,.049f,3,Gilt);
                    Stroke(x-.156f,y-.374f,x+.156f,y-.374f,.043f,3,Gilt);
                    Stroke(x,y+.401f,x,y+.597f,.021f,3,Gilt);
                    Leaf(x,y-.373f,x,y-.639f,.065f,3,Braid);
                }
                break;
            case 2:
                var hinge=Point(0,-.49f);
                for(int j=0;j<11;j++){
                    Vector3 Tip(int n){
                        float u=(n/11f-.5f)*1.79f;
                        return Point(Sin(u)*1.091f,-.49f+Cos(u)*1.091f);
                    }
                    m.Facet(hinge,Tip(j),Tip(j+1),j%2==0?linen:bright,Print);
                    var e=Tip(j+1);
                    float edge=((j+1)/11f-.5f)*1.79f;
                    Stroke(0,-.49f,Sin(edge)*1.091f,-.49f+Cos(edge)*1.091f,.015f,1,Gilt);
                    var off=normal*radius*.007f;
                    m.Quad(Tip(j)+off,e+off,Vector3.Lerp(e,hinge,.07f)+off,
                        Vector3.Lerp(Tip(j),hinge,.07f)+off,Gilt,Print);
                }
                Disk(0,-.491f,.174f,.174f,2,Brass);Disk(0,-.491f,.079f,.079f,3,linen);
                break;
            case 3:
                for(int s=-1;s<=1;s+=2){
                    float x=s*.32f;
                    Disk(x,.164f*s,.256f,.423f,0,s<0?bright:linen);
                    Leaf(x,.01f*s,.103f*s,-.416f*s,.151f,1,s<0?bright:linen);
                    Leaf(.163f*s,-.31f*s,.397f*s,-.591f*s,.093f,2,Gilt);
                    Leaf(.163f*s,-.31f*s,-.056f*s,-.711f*s,.101f,3,Gilt);
                    Disk(x,.377f*s,.071f,.071f,2,deep);
                    Disk(x,.386f*s,.024f,.024f,3,Gilt);
                    Leaf(x,.199f*s,x*2.23f,-.071f*s,.078f,2,Gilt);
                    Leaf(x,.024f*s,x*.84f,-.203f*s,.063f,3,Gilt);
                }
                break;
            case 4:
                for(int j=0;j<9;j++){
                    float t=j*Tau/9;
                    Leaf(0,0,Sin(t)*.838f,Cos(t)*.838f,.169f,0,bright);
                    t+=PI/9;
                    Leaf(0,0,Sin(t)*.547f,Cos(t)*.547f,.109f,1,linen);
                }
                Disk(0,0,.143f,.143f,2,Gilt);
                break;
            default:
                for(int s=-1;s<=1;s+=2){
                    var tip=Point(s*.662f,.171f);
                    m.Facet(Point(0,.812f),Point(0,.164f),tip,s==1?bright:linen,Print);
                    m.Facet(Point(0,.164f),Point(0,-.507f),tip,s==1?linen:bright,Print);
                    Stroke(0,.814f,s*.66f,.174f,.019f,1,Gilt);
                    Stroke(s*.66f,.174f,0,-.51f,.019f,1,Gilt);
                    Leaf(s*.59f,.21f,s*.652f,-.22f,.061f,2,Braid);
                    Leaf(0,-.434f,s*.26f,-.763f,.068f,2,linen);
                }
                Disk(0,.171f,.095f,.095f,2,deep);
                Disk(0,.171f,.063f,.063f,3,Gilt);
                break;
        }
    }
    void Threshold(){
        var heart=V(0,4.158f,Aft+3.31f);
        // A two-sided tablet between the inclined braces. Its lowest
        // edge is well above the flight capsule and the lengthwise aisle.
        Rod(heart-Z*.14f,heart+Z*.095f,.806f,deep,Lacquer);
        m.Hoop(heart+Z*.086f,X,Y,.789f,.063f,Gilt,Metal,rich?28:12);
        if(!rich)return;
        m.Hoop(heart+Z*.097f,X,Y,.697f,.022f,linen,Filament,28);
        Glyph(heart+Z*.107f,X,Y,.764f);
        var foot=V(0,.013f,Mooring);
        var approach=V(0,.012f,1.69f);
        for(int s=-1;s<=1;s+=2){
            // A scroll cut through each knee brace, above a split curtain.
            var p=heart+X*s*.746f-Z*.115f;
            var tip=heart+X*s*2.61f-Y*.56f-Z*.115f;
            m.StemArc(p,heart+X*s*2.11f-Y*.012f-Z*.115f,tip,.168f,.089f,deep,7,Lacquer,false);
            Chain(t=>p+V(s*1.864f*t,-.55f*t*t,.154f),12,.041f,Gilt);
            var curled=tip+V(.16f*s,.034f,.086f);
            m.Hoop(curled,X,Y,.229f,.048f,bright,Lacquer,16);
            Rod(curled,curled+Z*.123f,.092f,linen,Filament);
            int panels=kind==5?2:3;
            for(int j=0;j<panels;j++){
                float width=1.132f/panels;
                float drop=.697f+.51f*(j+1)/panels;
                var corner=V(s*(1.527f+width*j),3.61f,Aft+2.984f);
                m.Web(Veil,5,7,(u,t)=>corner+V(s*width*(u*.958f+.021f),
                    -t*(drop+.14f*Sin(PI*u)),.067f*Sin(Tau*u)),
                    (u,t)=>u<.091f || u>.909f || t>.95f?Gilt:t>.79f?linen:j==1?bright:deep);
            }
            // Recessed runners lead from the raised foredeck seal to the tea room.
            var start=approach+X*(s*1.13f);
            for(int j=0;j<12;j++){
                var q=start-Z*(j*.697f);
                m.Quad(q-X*.101f,q+X*.101f,q+X*.101f-Z*.674f,q-X*.101f-Z*.674f,deep,Lacquer);
                m.Quill(q-Z*.091f+Y*.004f,q-Z*.588f+Y*.004f,X*.077f,Y*.004f,
                    j%3==0?linen:Gilt,j%3==0?Filament:Print);
            }
            Chain(t=>Vector3.Lerp(start,foot+X*1.79f*s,t)+X*s*.35f*Sin(t*PI),12,.021f,Brass);
            var q0=V(s*1.81f,0,Aft+2.29f);
            // The fittings stay outside the 2.9 m central route.
            m.Tube(q0,q0+Y*.32f,.264f,.217f,deep,8,Lacquer,true);
            m.Tube(q0+Y*.32f,q0+Y*.41f,.24f,.246f,Gilt,8,Metal,false);
            for(int k=0;k<9;k++){
                var d=Rad(k*2.4f);
                var stalk=q0+Y*.38f;
                var bud=stalk+Y*(.403f+.297f*Sin(k*2.3f))+d*.277f;
                m.Quill(stalk,bud,Vector3.Cross(d,Y)*.108f,d*.136f,k%2==0?bright:Jade,Lacquer);
                if(k%3==0)m.Oval(bud,V(.058f,.127f,.058f),linen,Filament,6,4);
            }
        }
    }
    void Window(Vector3 eye,int s){
        var normal=-X*s;
        var x=Z*s;
        m.Hoop(eye+normal*.03f,Z,Y,1.092f,.028f,linen,Filament,32);
        for(int n=-1;n<=1;n+=2){
            var b=eye+x*n*1.74f;
            var dye=n>0?bright:deep;
            // Translucent-looking paper is painted on the opaque skin.
            // Keep a clear view straight through the circular window.
            var lo=b+normal*.026f-Y*1.294f;
            var hi=b+normal*.026f+Y*1.352f;
            m.Quad(lo-Z*.384f,lo+Z*.384f,hi+Z*.384f,hi-Z*.384f,
                Color.Lerp(dye,linen,.491f),Filament);
            for(int j=-1;j<=1;j++){
                var knot=b+Y*j*.78f+normal*.081f;
                var a=knot-Z*.35f;var c=knot+Z*.35f;
                var tip=knot+Y*.38f;var foot=knot-Y*.38f;
                Rod(a,tip,.025f,Gilt);Rod(c,tip,.025f,Gilt);
                Rod(a,foot,.025f,Gilt);Rod(c,foot,.025f,Gilt);
                if(j!=0)continue;
                Rod(knot-normal*.043f,knot+normal*.043f,.283f,deep,Lacquer);
                Glyph(knot+normal*.053f,x,Y,.273f);
            }
        }
        var top=eye+Y*1.089f;
        Rod(top,top-Y*.213f,.019f,Gilt);
        m.Hoop(top-Y*.382f,Z,Y,.172f,.022f,bright,Lacquer,18);
        m.Quill(top-Y*.226f,top-Y*.572f,x*.091f,normal*.081f,linen,Filament);
    }

    void Eaves(int s){
        Chain(t=>Roof(s,t*2-1)+X*(s*.14f),32,.038f,Gilt,Metal);
        // Thin gilded lines echo the envelope without changing the floor.
        for(int j=-3;j<=3;j++){
            float z=j/4f;
            var tip=Roof(s,z);
            switch(kind){
                case 0:
                    if(j%2!=0)continue;
                    m.Hoop(tip-Y*.18f,Y,Z,.266f,.043f,Gilt,Metal,13);
                    m.Oval(tip-Y*.42f,V(.147f,.219f,.146f),bright,Lacquer,7,6);
                    m.Quill(tip-Y*.271f,tip-Y*.428f+Z*.516f,Y*.119f,X*s*.127f,Jade,Lacquer);
                    break;
                case 1:
                    if(Abs(j)==3)continue;
                    Rod(tip,tip-Y*.426f,.023f,Gilt);
                    Lamp(tip-Y*.582f,.242f);
                    break;
                case 2:
                    Chain(t=>Roof(t*s,z)+Y*.111f,12,.037f,Gilt,Metal);
                    m.Quill(tip-Y*.029f,tip+X*s*.272f-Y*.468f,Z*.393f,X*s*.086f,
                        j%2==0?linen:bright,Lacquer);
                    break;
                case 3:
                    m.Hoop(tip-Y*.07f,Z,Y,.476f,.047f,Gilt,Metal,16);
                    m.Quill(tip+Z*.46f,tip-Z*.46f,Y*.319f,X*.186f*s,
                        j%2==0?bright:linen,Lacquer);
                    break;
                case 4:
                    for(int n=-1;n<=1;n++){
                        var petal=tip+V(.51f*s,.44f-.179f*Abs(n),n*.449f);
                        m.Quill(tip-Y*.131f,petal,Z*.233f,X*s*.142f,n==0?linen:bright,Lacquer);
                    }
                    break;
                default:
                    if(Abs(j)>2)continue;
                    m.Quill(tip,tip+V(.372f*s,-.871f+.082f*Abs(j),.051f),Z*.389f,
                        X*s*.098f,j%2==0?linen:bright,Lacquer);
                    break;
            }
        }
    }
}
