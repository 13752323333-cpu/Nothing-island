using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ForestMesh {
    // A shallow folded cup. Both sides use the same smooth surface, with
    // the vein and the split tip built into its silhouette.
    internal void CherryPetal(Vector3 d,int index){
        const int rows=10,cols=10;
        var y=Vector3.up;
        var across=Vector3.Cross(y,d);
        float length=.58f+.045f*Cos(index*1.76f);
        Color baseTone=C(0xb42154),middle=C(0xfb7695),edge=C(0xffe4c8);
        Vector3 At(float u,float v){
            float span=.055f+.251f*Sin(u*2.76f);
            float notch=.067f*Exp(-v*v*21)-.039f+.124f*v*v;
            float outwards=length*u-notch*u*u*u;
            float curl=.211f*u*u-.056f+.112f*v*v*Sin(u*2.4f)-.02f*Exp(-v*v*25);
            return d*(.94f+outwards)+y*curl+across*(span*v+Sin(index*1.82f)*.05f*u*u);
        }
        for(int row=0;row<=rows;row++)for(int col=0;col<=cols;col++){
            float u=row/(float)rows,v=2f*col/cols-1;
            const float step=.02f;
            var n=Vector3.Cross(At(u+step,v)-At(u-step,v),At(u,v+step)-At(u,v-step));
            var tint=Color.Lerp(Color.Lerp(baseTone,middle,u*2),edge,u*u*.78f+.38f*v*v);
            var j=Point(At(u,v),n.normalized,tint,0);
            if(row==0 || col==0)continue;
            int prev=j-cols-1;
            Face(prev-1,prev,j,false);Face(prev-1,j,j-1,false);
        }
    }
}

// Every device has its own silhouette. +Z on the mirror and door is the
// outgoing ray. The flower is open in XZ so nothing blocks its centre.
internal static partial class RainFoundry {
    internal static Mesh[] ShoreDevices()=>new Mesh[]{
        null,SunGlass(),FerryLamp(),FlowerCrown(),BronzeGong(),WanderingStar(),Threshold()
    };
    static Vector3 Dial(float turn)=>X*Cos(turn)+Y*Sin(turn);
    static Mesh SunGlass(){
        var m=new ForestMesh(181);
        var glass=C(0x4eafc9);
        m.Oval(O,new Vector3(.85f,.85f,.108f),glass,0,32,12);
        m.SeaRing(O,X,Y,.86f,.074f,gold,1,48,7);
        m.SeaRing(O,X,Y,1.07f,.026f,ivory,1,48,6);
        for(int k=0;k<16;k++){
            var n=Dial(k*Tau/16);var b=Vector3.Cross(n,Z);
            var tip=n*(k%4==0?1.44f:1.14f);
            m.Tube(n*.91f,tip,.117f,.012f,k%2==0?gold:jade,6,1);
            if(k%4!=0)continue;
            m.Tube(n*.91f+b*.138f,tip,.044f,.012f,ivory,5,1);
            m.Tube(n*.91f-b*.138f,tip,.044f,.012f,ivory,5,1);
            m.Oval(n*1.07f+Z*.09f,Vector3.one*.092f,aqua,3,8,5);
        }
        // Sun and crescent on the silvered side, polished back on the other.
        m.SeaRing(Z*.12f,X,Y,.34f,.025f,gold,1,30,6);
        m.Oval(Z*.14f,new Vector3(.18f,.18f,.05f),ivory,3,14,6);
        for(int k=0;k<12;k++){
            var n=Dial(k*Tau/12);
            m.Tube(n*.47f+Z*.105f,n*(k%2==0?.79f:.63f)+Z*.082f,.037f,.005f,ivory,6,1);
        }
        return m.Bake("白桦 · 日轮明镜");
    }
    static Mesh FerryLamp(){
        var m=new ForestMesh(182);
        m.Oval(O,new Vector3(.48f,.56f,.48f),aqua,3,12,8);
        m.Tube(Y*.51f,Y*.82f,.69f,.115f,jade,8);
        m.Tube(-Y*.64f,-Y*.47f,.3f,.54f,gold,8,1);
        m.Hoop(Y*.93f,X,Y,.153f,.032f,gold,1,18);
        for(int k=0;k<8;k++){
            var d=Rad(k*Tau/8);
            m.Tube(d*.43f-Y*.51f,d*.56f,.047f,.06f,gold,6,1);
            m.Tube(d*.56f,d*.41f+Y*.51f,.06f,.051f,gold,6,1);
            m.Tube(d*.42f+Y*.6f,d*.81f+Y*.65f,.091f,.007f,ivory,6,1);
            m.Oval(d*.55f-Y*.52f,Vector3.one*.079f,ivory,3,7,4);
            if((k&1)==0)continue;
            var foot=d*.24f-Y*(.96f+.12f*(k%3));
            m.Tube(d*.16f-Y*.54f,foot,.036f,.014f,C(0xde6146),5);
            m.Tube(foot,foot-Y*.18f,.027f,.069f,C(0xff9054),6);
        }
        return m.Bake("榕树 · 八角引渡灯");
    }
    static Mesh FlowerCrown(){
        var m=new ForestMesh(183);
        for(int k=0;k<10;k++){
            var d=Rad(k*Tau/10);
            var root=d*.94f-Y*.05f;
            m.CherryPetal(d,k);
            var stamen=d*1.27f+Y*.15f;
            m.Tube(root,stamen,.014f,.011f,gold,5,1);
            m.Oval(stamen,Vector3.one*.046f,ivory,3,6,4);
        }
        m.SeaRing(O,X,Z,.948f,.038f,gold,1,40,6);
        return m.Bake("樱雨 · 逆风十瓣花");
    }
    static Mesh BronzeGong(){
        var m=new ForestMesh(184);
        var bronze=C(0xad5736);
        m.Oval(O,new Vector3(.762f,.762f,.139f),bronze,1,28,10);
        m.SeaRing(O,X,Y,.757f,.053f,gold,1,40,6);
        m.SeaRing(Z*.136f,X,Y,.36f,.037f,gold,1,28,6);
        m.Oval(Z*.14f,new Vector3(.255f,.255f,.11f),ivory,3,16,8);
        for(int k=0;k<12;k++)
            m.Oval(Dial(k*Tau/12)*.612f+Z*.094f,Vector3.one*.045f,gold,1,6,4);
        for(int side=-1;side<=1;side+=2){
            var a=X*side;
            m.Tube(a*.45f+Y*.6f,a*.55f+Y*1.04f,.032f,.032f,ink,6,2);
            m.Tube(a*1.09f-Y*.98f,a*.99f+Y*1.05f,.096f,.069f,bronze,8);
            m.Tube(a*1.09f-Y*1.04f,a*1.09f-Y*.89f,.224f,.129f,gold,8,1);
            m.Tube(Y*1.03f,a*1.21f+Y*1.1f,.115f,.081f,bronze,8);
            m.Tube(a*1.21f+Y*1.1f,a*1.47f+Y*1.33f,.108f,.013f,gold,6,1);
        }
        return m.Bake("红杉 · 流火铜锣");
    }
    static Mesh WanderingStar(){
        var m=new ForestMesh(185);
        m.Oval(O,Vector3.one*.28f,ivory,3,14,8);
        for(int k=0;k<3;k++){
            var dir=Rad(k*Tau/3);
            var tilt=(Y+Vector3.Cross(Y,dir)*.56f).normalized;
            m.SeaRing(O,dir,tilt,.69f+.065f*k,.027f,k==1?ivory:gold,1,32,5);
            m.Oval(dir*(.69f+.065f*k),Vector3.one*.1f,k==0?jade:aqua,3,8,4);
            m.Tube(dir*.18f,dir*.59f,.108f,.007f,gold,5,1);
            m.Tube(-dir*.18f,-dir*.59f,.108f,.007f,gold,5,1);
        }
        m.Tube(Y*.22f,Y*1.16f,.15f,.004f,ivory,6,1);
        m.Tube(-Y*.22f,-Y*1.16f,.15f,.004f,ivory,6,1);
        return m.Bake("枯海 · 逐星仪");
    }
    static Mesh Threshold(){
        var m=new ForestMesh(186);
        var painted=C(0x246372);var wood=C(0x692a31);
        for(int side=-1;side<=1;side+=2){
            var axis=X*side;
            var p=axis*.87f;
            m.Tube(p-Y*1.15f,p+Y*1.11f,.106f,.095f,wood,8);
            m.Tube(p-Y*1.25f,p-Y*1.07f,.174f,.133f,gold,8,1);
            var lip=axis*1.13f+Y*1.18f;
            m.Tube(Y*1.04f,lip,.114f,.082f,painted,8);
            m.Tube(lip,lip+axis*.24f+Y*.22f,.107f,.007f,gold,7,1);
            // Two open leaves. The opening stays legible from either side.
            var end=axis*.49f+Z*.53f;
            m.Quad(p-Y,p+Y*.82f,end+Y*.82f,end-Y,painted,0);
            m.Tube(end-Y,end+Y*.82f,.039f,.039f,gold,6,1);
            for(int j=0;j<4;j++){
                var h=Y*(j==0?-1:j==1?-.4f:j==2?.21f:.82f);
                m.Tube(p+h,end+h,.038f,.038f,gold,5,1);
            }
            m.Hoop(end+Z*.07f-Y*.079f,X,Y,.109f,.027f,ivory,3,14);
        }
        m.Oval(Y*1.12f,new Vector3(.16f,.245f,.126f),aqua,3);
        return m.Bake("藏潮 · 海门双扉");
    }
}
