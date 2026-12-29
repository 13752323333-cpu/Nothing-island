using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

public sealed partial class SkyIslands {
    const float Porcelain=11,Glow=12,Fold=13,Layer=14,Silk=15,GrainDust=16,Sand=17;
    static Vector3 Right=>Vector3.right;
    static Vector3 Ahead=>Vector3.forward;
    readonly Vector4[] shadows=new Vector4[6];

    // These are pigments in the project's working colour space. Keep
    // the upper lanterns in step with the rings on the cloud chart.
    readonly struct Dyes {
        public readonly Color soil,cliff,ink,light;
        public Dyes(int ground,int ledge,int dark,int lamp){
            soil=C(ground);cliff=C(ledge);ink=C(dark);light=C(lamp);
        }
    }
    static Dyes Pigment(int i)=>i switch{
        0=>new Dyes(0x87aa63,0x65777e,0x244854,0x77eed2),
        1=>new Dyes(0xabb565,0x8a725d,0xab4231,0xffcc74),
        2=>new Dyes(0x57a48a,0x34687b,0x285986,0x91ffeb),
        3=>new Dyes(0xc39d68,0x9d6868,0xb74a3f,0xffce81),
        4=>new Dyes(0x719d67,0x706491,0x3a4866,0xd2b3ff),
        5=>new Dyes(0xc3b761,0x777053,0x375368,0xffe3aa),
        6=>new Dyes(0x739e8a,0x446678,0x195654,0xff9642),
        7=>new Dyes(0x78ba86,0x47878c,0x20736c,colorsOfDay[0]),
        8=>new Dyes(0xe3b955,0x98704c,0x88502c,colorsOfDay[1]),
        9=>new Dyes(0x4cb4a5,0x456690,0x214b87,colorsOfDay[2]),
        10=>new Dyes(0xd48a66,0x925462,0xa63b40,colorsOfDay[3]),
        11=>new Dyes(0x6c79a1,0x454976,0x302e54,colorsOfDay[4]),
        12=>new Dyes(0x8e9ab7,0x735682,0x5f426c,colorsOfDay[5]),
        _=>new Dyes(0xadccba,0x638596,0x28516a,colorsOfDay[6])
    };
    static float Contour(int i,float a){
        int lobes=i switch{0 or 7 or 13=>3,1 or 8 or 12=>4,2 or 5 or 9=>5,_=>6};
        float phase=i*2.14f;
        float shore=.982f+.091f*Cos(lobes*a+phase)+.043f*Sin(9*a-phase)+.028f*Cos(15*a+phase);
        // The mouth of the spring breaks over the south edge at the same
        // height for all fourteen banks. Never close the gap with a rock.
        return Lerp(shore,.951f+.018f*Sin(7*a+phase),SmoothStep(0,1,InverseLerp(.69f,.898f,-Sin(a))));
    }

    void Buttress(int i,int j,Vector3 center,Vector3 a,Vector3 b,Dyes dyes){
        float r=Radii[i];
        int count=52;
        float phase=i*2.14f;
        Vector3 Edge(Vector3 p,int k,int step){
            float t=(k%count)*Tau/count;
            float rib=Cos((i%4+3)*t+phase);
            float flake=Sin(t*13+phase);
            if(step==0)return Vector3.Lerp(center,p,.997f)+Up*(r*(-.069f+.023f*flake));
            if(step==1)return Vector3.Lerp(center,p,.939f+.029f*rib)+Up*(r*(-.179f+.053f*flake));
            float ridge=.84f+.1f*Cos(phase);
            if(step==2)return Vector3.Lerp(center,p,ridge+.044f*flake)+Up*(r*(-.39f+.084f*rib+.041f*flake));
            if(step==3)return Vector3.Lerp(center,p,.61f+.087f*rib)+Up*(r*(-.52f+.067f*rib+.053f*flake));
            var bias=Circle(phase)*(.14f*r);
            return Vector3.Lerp(center,p,.331f+.102f*flake)+bias-Up*r*(.71f+.18f*rib+.046f*flake);
        }
        var u=a;var v=b;
        for(int row=0;row<5;row++){
            var w=Edge(a,j,row);var t=Edge(b,j+1,row);
            float pigment=.84f+.23f*Variation(phase+j+row);
            var tint=row==0?dyes.soil*.79f:row==1?Color.Lerp(dyes.cliff,stone,.31f):
                row==3?Color.Lerp(dyes.cliff,dyes.ink,.33f):dyes.cliff;
            Band(u,v,t,w,tint*pigment,row==0?Moss:Layer);
            u=w;v=t;
        }
        var core=center+Circle(phase)*(.139f*r)-Up*r*(1.1f+.106f*Sin(i*2.71f));
        Tri(u,v,core,dyes.cliff*.79f,Layer);
        if(j%5==0){
            var tooth=Edge(a,j,2);
            float drop=r*(.14f+.32f*Variation(j-phase));
            Spire(tooth-Up*drop,tooth+Up*r*.13f,.011f*r,.092f*r,dyes.cliff*.82f,5,Layer);
        }
        if(j%4==0 && (a-center).normalized.z>-.83f){
            var toe=Vector3.Lerp(center,a,.947f)-Up*r*.09f;
            Spire(toe,toe+Up*r*(.095f+.064f*Variation(j+phase)),r*.081f,r*.047f,dyes.cliff,6,Basalt);
        }
    }
    void Hem(int i,int j,Vector3 center,Vector3 p,Dyes dyes){
        float r=Radii[i];
        var dir=(p-center).normalized;
        var side=Vector3.Cross(dir,Up);
        float fall=r*(.216f+.45f*Variation(i+j*5));
        var link=p-Up*.21f+dir*.083f;
        var tip=link-Up*fall;
        if(i>=HighGardens){
            // Streamers are anchored at their bronze head. Only the free
            // end rides the wind. Both render passes use the same weights.
            var end=link-Up*fall*.86f;
            int first=points.Count;
            for(int k=0;k<7;k++){
                Vector3 Spot(int row,int s){
                    float u=row/7f;
                    return Vector3.Lerp(link,end,u)+dir*(r*.035f*Sin(3*u))+
                        side*r*(s*.021f*(1-.38f*u)+.061f*u*Sin(j+6*u));
                }
                Band(Spot(k,-1),Spot(k,1),Spot(k+1,1),Spot(k+1,-1),
                    k==5?gold:Color.Lerp(dyes.ink,dyes.light,.14f+.64f*k/7f),Silk);
            }
            for(int k=first;k<uv.Count;k++){
                float flex=InverseLerp(link.y,end.y,points[k].y);
                uv[k]=new Vector2(Silk,flex*flex);
            }
        }else{
            Spire(link,tip,.046f,.024f,bronze,4,Brass);
            Spire(tip-Up*.099f*r,tip,.024f,.041f*r,dyes.light,5,Glow);
            Spire(tip,tip+Up*.043f*r,.041f*r,.014f,gold,5,Brass);
        }
        Spire(p-Up*.38f,p+Up*.22f,.029f*r,.021f*r,gold,6,Brass);
    }
    void Border(Vector3 center,int i,Dyes dyes){
        float r=Radii[i];
        // A raised mosaic catches the light even from the spring. Keep it
        // below the feet and let the ring carry the same wave as the flowers.
        var floor=center+Up*.016f;
        const int facets=30;
        for(int j=0;j<facets;j++){
            var a=Circle(j*Tau/facets);
            var b=Circle((j+1)*Tau/facets);
            Tri(floor,floor+b*(.234f*r),floor+a*(.234f*r),
                Color.Lerp(dyes.ink,stone,.43f+.027f*Cos(j*2.37f)),Porcelain);
            Band(floor+a*(.234f*r),floor+b*(.234f*r),floor+b*(.261f*r),floor+a*(.261f*r),
                j%3==0?gold:dyes.ink,j%3==0?Brass:Porcelain);
            if(j%3!=0)continue;
            var d=(a+b).normalized;
            var w=Vector3.Cross(d,Up)*(.012f*r);
            var mid=floor+d*(.247f*r)+Up*.006f;
            Tri(mid-w,mid+w,floor+d*r*.293f,dyes.light,Glow);
        }
        // A short fan of blue-grey stepping stones leads out of the water.
        for(int j=0;j<6;j++){
            float a=.291f+.044f*j;
            var c=center+Back*a*r+Up*.016f;
            for(int k=0;k<9;k++){
                Vector3 Step(int n){
                    var d=Circle(Tau*(n%9)/9+j*2.4f);
                    d.x*=.09f+.012f*Cos(j);d.z*=.022f;
                    return c+d*r;
                }
                var p=Step(k);var q=Step(k+1);
                Tri(c+Up*.008f,q,p,Color.Lerp(dyes.cliff,stone,.49f+.07f*Sin(k)),Marble);
            }
        }
        var ivoryLeaf=C(0xffefa5);
        // Patches, with space between them for the route and the player.
        for(int j=0;j<333;j++){
            float phase=2.39996f*j+i;
            var d=Circle(phase);
            float reach=.314f+.573f*Variation(j*1.577f+i);
            if(reach>.69f && reach<.811f)continue;
            var xy=d*reach;
            if(xy.z<-.41f && Abs(xy.x)<.438f || xy.z>.13f && Abs(xy.x)<.45f)continue;
            if(Abs(xy.x)<.165f)continue;
            float u=.5f+.37f*Cos(xy.x*14+i+Sin(xy.z*24))+.2f*Sin(j*4.1f);
            var field=center+xy*r;
            for(int k=0;k<4;k++){
                float f=phase+k*1.638f;
                var ray=Circle(f);
                var root=field+ray*(.037f+.35f*Variation(j+k))-.013f*Up;
                var tip=root+Up*(.25f+.63f*u)*(.67f+.43f*Variation(-f))+ray*(.16f+.34f*u);
                var wing=Vector3.Cross(ray,Up)*(.044f+.059f*u);
                var shoulder=Vector3.Lerp(root,tip,.45f)+Up*.072f;
                int first=points.Count;
                var tint=Color.Lerp(dyes.soil,ivoryLeaf,.05f+.21f*Variation(f*3));
                Tri(root,shoulder-wing,tip,tint*.77f,Leaf);
                Tri(root,tip,shoulder+wing,tint,Leaf);
                BindFoliage(first,root.y,Max(.14f,tip.y-root.y));
            }
            if(j%4==0 && u>.17f){
                var tint=Color.Lerp(dyes.light,Color.white,.29f*Variation(j*2.78f));
                Blossom(field,tint,phase,4+i%4);
            }
        }
    }
    void Inlay(Vector3 center,int i,Dyes dyes){
        Border(center,i,dyes);
        int count=5+(i%4);
        float r=Radii[i];
        var p=center+Up*.034f;
        for(int k=0;k<count;k++){
            var d=Circle(k*Tau/count);
            var across=Vector3.Cross(d,Up);
            var shoulder=p+d*(.112f*r);
            var side=across*(.042f*r);
            var tip=p+d*(.218f*r);
            var heart=p+d*(.053f*r);
            Tri(heart,shoulder-side,tip,dyes.ink,Porcelain);
            Tri(heart,tip,shoulder+side,Color.Lerp(dyes.ink,dyes.light,.5f),Porcelain);
            Band(shoulder-side*.92f,shoulder-side*1.02f,tip+d*.029f,tip-d*.16f,gold,Brass);
            var point=shoulder+d*(.031f*r);
            Band(point-d*.29f,point+across*.127f,point+d*.29f,point-across*.127f,dyes.light,Glow);
        }
        Halo(p,Right,Ahead,.225f*r,.026f,gold,Brass,20);
        Halo(p,Right,Ahead,.046f*r,.039f,dyes.light,Glow,12);
    }
}
