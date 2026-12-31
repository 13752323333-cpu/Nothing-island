using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // Three nested surfaces share a continuous angular parameter. The
    // current shader displaces them in world time, with a still base.
    internal Mesh Upstream(){
        const int segments=32,rows=27;
        for(int shell=0;shell<3;shell++){
            int start=p.Count;
            for(int i=0;i<=rows;i++)for(int j=0;j<=segments;j++){
                float h=i/(float)rows,u=j/(float)segments;
                var normal=Rad(2*PI*u);
                float radius=(shell==0?.24f:shell==1?.77f:1.27f)*(.58f+.27f*Cos(h*8)+h*h*1.41f);
                int k=Point(normal*radius+Vector3.up*h,normal,Color.white,0);
                uv[k]=new Vector2(u,h);grain[k]=new Vector2(shell,radius);
                if(k<start+segments+1 || j==0)continue;
                int lo=k-segments-1;
                Face(lo-1,k-1,k,false);Face(lo-1,k,lo,false);
            }
        }
        var mesh=Bake("七海 · 回旋风雨");
        mesh.bounds=new Bounds(Vector3.up*.5f,new Vector3(15,1.05f,15));
        return mesh;
    }
}

internal static partial class RainFoundry {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward,O=Vector3.zero;
    static readonly Color gold=C(0xffbc48),jade=C(0x117e83),ink=C(0x21172d),aqua=C(0x8effe9),ivory=C(0xffeeb5);
    const float Tau=2*PI;
    static void Link(ForestMesh m,Vector3 at,Vector3 axis,Vector3 side,float radius){
        // Elliptical forged links alternate axes. Solids are purely
        // decorative, so a chain never traps the tiny player underneath it.
        m.SeaRing(at,axis.normalized*1.43f,side.normalized,radius,.29f*radius,ink,2,12,5);
    }
    internal static Mesh SkyBell(){
        var m=new ForestMesh(716,Detail.Distant);
        m.CastBell(jade,gold);
        for(int k=0;k<3;k++)m.SeaRing(Y*(4.7f+k*2.25f),X,Z,4.1f-.31f*k,.114f,gold,1,50,6);
        m.Hoop(Y*11.05f,X,Y,1.46f,.328f,gold,1,36);
        m.Tube(Y*2.8f,-Y*1.18f,.22f,.46f,gold,8,1);
        m.Oval(-Y*1.35f,Vector3.one*.86f,ivory,3,12,8);
        for(int j=0;j<14;j++){
            var outwards=Rad(j*Tau/14);var tangent=Vector3.Cross(outwards,Y);
            Vector3 k=outwards*3.72f+Y*6.51f;
            m.Tube(k-tangent*.51f,k+Y*.92f,.17f,.043f,gold,6,1);
            m.Tube(k+tangent*.51f,k+Y*.92f,.17f,.043f,gold,6,1);
            k=outwards*4.91f+Y*3.05f;
            m.Tube(k,k-Y*1.27f,.065f,.028f,gold,6,1);
            m.Oval(k-Y*1.44f,new Vector3(.19f,.37f,.19f),aqua,3);
        }
        return m.Bake("云上雨钟 · 远铸");
    }
    internal static Mesh Knot(){
        var m=new ForestMesh(746,Detail.Distant);
        for(int k=0;k<52;k++){
            float a=Tau*k/51;
            Vector3 pos=Rad(a)*(5.24f-.71f*Sin(a))+Y*(6.4f+2.35f*Sin(a));
            var tangent=(Rad(a+PI*.5f)*5+Y*2.35f*Cos(a)).normalized;
            Link(m,pos,tangent,k%2==0?Y:Rad(a),.345f);
        }
        for(int k=0;k<16;k++)Link(m,X*(5.24f+k*.63f)+Y*(6.4f+.41f*k-.053f*k*k),new Vector3(1,.67f-.17f*k,0),k%2==0?Y:Z,.37f);
        return m.Bake("墨铁 · 天锁");
    }
    internal static Mesh Cage(){
        var m=new ForestMesh(826);
        for(int j=0;j<6;j++){
            var r=Rad(j*Tau/6);
            var q=r*1.25f-Y*.87f;
            for(int k=1;k<=9;k++){
                float u=k/9f;
                var next=r*(1.26f*Cos(u*PI*.5f)+.28f*Sin(u*PI))+Y*(u*2.42f-.87f);
                m.Tube(q,next,.069f,.055f,ink,6,2);
                if(k%2==0)m.Tube(next,next+r*.18f-Y*.3f,.078f,.007f,ink,6,2);
                q=next;
            }
        }
        m.SeaRing(-Y*.85f,X,Z,1.28f,.108f,ink,2,36,6);
        m.Hoop(Y*1.69f,X,Y,.28f,.054f,gold,1);
        m.Oval(Y*1.52f,Vector3.one*.144f,ivory,3);
        return m.Bake("迷笼 · 墨藤");
    }
    internal static Mesh Chain(){
        var m=new ForestMesh(601,Detail.Distant);
        for(int j=0;j<30;j++){
            float a=j*Tau/30;
            Link(m,Rad(a)*2.1f+Y*Sin(2*a)*.61f,Rad(a+PI*.5f)+Y*Cos(2*a)*.59f,j%2==0?Y:Rad(a),.233f);
        }
        m.Box(new Vector3(0,0,-2.24f),new Vector3(.65f,.72f,.28f),ink,2);
        m.Oval(new Vector3(0,.03f,-2.41f),new Vector3(.13f,.21f,.048f),ivory,3);
        return m.Bake("沉海锁");
    }
    internal static Mesh Beacon(){
        var m=new ForestMesh(71);
        m.Tube(-Y*.28f,Y*.47f,.36f,.23f,jade,12,0);
        m.Oval(Y*.48f,new Vector3(.24f,.19f,.24f),gold,1,12,6);
        m.Hoop(Y*.68f,X,Y,.16f,.031f,gold,1,16);
        m.Hoop(Y*.11f,X,Z,.321f,.027f,gold,1,24);
        m.Hoop(-Y*.28f,X,Z,.37f,.049f,gold,1,24);
        m.Oval(-Y*.39f,new Vector3(.13f,.16f,.13f),ivory,3);
        m.Tube(-Y*.54f,-Y*.79f,.036f,.084f,gold,8,1);
        for(int i=0;i<8;i++){
            Vector3 r=Rad(i*Tau/8);
            m.Oval(r*.337f-Y*.082f,new Vector3(.045f,.088f,.045f),aqua,3,6,4);
            var tip=r*.68f+Y*.71f;
            m.Tube(r*.2f+Y*.32f,tip,.09f,.005f,i%2==0?ivory:gold,6,1);
        }
        return m.Bake("垂铃金叶");
    }
    internal static Mesh Pillar(){
        var m=new ForestMesh(190);
        for(int i=0;i<5;i++){
            float s=i%2==0?.47f:.39f;
            m.Tube(Y*(i*.58f-3.47f),Y*(i*.58f-2.92f),s,s-.04f,C(0x276176),7,0);
            m.SeaRing(Y*(i*.58f-2.91f),X,Z,s,.033f,gold,1,14,5);
        }
        for(int j=0;j<7;j++){
            var r=Rad(j*Tau/7);
            m.Tube(r*.43f-Y*.72f,r*.79f-Y*.06f,.137f,.016f,jade,6);
            m.Oval(r*.747f-Y*.057f,Vector3.one*.075f,aqua,3,7,4);
        }
        m.Oval(O,new Vector3(.277f,.45f,.277f),ivory,3);
        return m.Bake("浮石莲柱");
    }
    internal static Mesh Wheel(){
        var m=new ForestMesh(40,Detail.Distant);
        m.SeaRing(O,X,Y,1,.028f,ivory,3,48,6);
        m.SeaRing(O,X,Y,1.074f,.021f,gold,1,48,6);
        for(int k=0;k<12;k++){
            float a=k*Tau/12;
            Vector3 r=new Vector3(Cos(a),Sin(a),0);
            var t=Vector3.Cross(r,Z);
            m.Tube(r*.989f,r*(k%3==0?1.32f:1.17f),.047f,.005f,k%3==0?gold:jade,5,1);
            if(k%3==0){
                m.Tube(r*1.12f+t*.11f,r*1.34f,.056f,.003f,gold,5,1);
                m.Tube(r*1.12f-t*.11f,r*1.34f,.056f,.003f,gold,5,1);
                m.Oval(r*1.065f,Vector3.one*.059f,aqua,3,6,4);
            }
        }
        return m.Bake("折光环");
    }
    internal static Mesh Crystal(){
        var m=new ForestMesh(79);
        for(int k=0;k<7;k++){
            var r=Rad(k*Tau/7);float h=k%2==0?1.11f:.77f;
            Vector3 a=r*.18f-Y*.75f,b=r*.53f+Y*m.Range(-.32f,.19f);
            m.Tube(a,b,.19f,.28f,ink,5,2);
            m.Tube(b,b+r*.22f+Y*h,.28f,.011f,C(0x694887),5,2);
            m.Tube(b+r*.28f,b+r*.31f+Y*.26f,.033f,.007f,C(0xffb668),5,3);
        }
        m.Oval(Y*.36f,new Vector3(.245f,.396f,.245f),ivory,3);
        return m.Bake("星核墨晶");
    }
    internal static Mesh Shard(){
        var m=new ForestMesh(971);
        for(int j=0;j<5;j++){
            float a=j*Tau/5;
            var r=Rad(a);
            m.Tube(O,r*.29f+Y*.29f,.085f,.011f,ivory,6,3);
        }
        m.Oval(O,new Vector3(.174f,.29f,.174f),aqua,3);
        return m.Bake("海忆碎光");
    }
}
