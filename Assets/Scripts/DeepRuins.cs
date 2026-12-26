using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    void Sanctuary(ForestMesh m,ForestMesh bed){
        var marble=Color.Lerp(stone,C(0xcfd9b7),.46f);
        // Broken paving stops before the story clearing.
        for(int k=0;k<27;k++){
            float z=-46+k*2.35f;
            if(z> -41 && z< -17)continue;
            var q=Bottom(0,z);
            for(int j=-1;j<=1;j++){
                if(m.Range(0,1)<.19f)continue;
                Paver(m,Bottom(j*2.19f,z),m.Range(-.09f,.09f),marble*m.Range(.65f,.97f));
            }
            if(k%3!=0)continue;
            for(int s=-1;s<=1;s+=2){
                var p=q+X*s*3.84f;
                m.Tube(p-Y*.48f,p+Y*.59f,.29f,.2f,marble,7,2,false);
                ShellLamp(m,p+Y*.59f,.35f);
            }
        }
        Landing(m,altar,false);
        switch(isle){
            case 0: MoonShutters(m,altar);break;
            case 1: Archive(m,altar,marble);break;
            case 2: BrokenSpan(m,altar);break;
            case 3: BlossomShrine(m,altar);break;
            case 4: Lighthouse(m,altar);break;
            case 5: NightChart(m,altar);break;
            case 6: ReedHall(m,altar);break;
        }
        Encrust(m,bed);
        m.Oval(altar+Y*4,Vector3.one*.51f,light,10,16,10);
    }
    // Worn, clipped corners follow the actual grade rather than floating
    // level over the slope. Flagstones are flush with the sand at the rim.
    void Paver(ForestMesh m,Vector3 p,float a,Color tint){
        Vector3 At(float x,float z,float h){
            float u=p.x+x*Cos(a)-z*Sin(a),v=p.z+z*Cos(a)+x*Sin(a);
            return Bottom(u,v)+Y*h;
        }
        Vector3 Edge(int i,float r,float h){
            float phi=(i+.5f)*Tau/8;
            float u=Mathf.Clamp(Cos(phi)*1.76f,-1,1);
            float v=Mathf.Clamp(Sin(phi)*1.76f,-1,1);
            return At(u*r,v*r,h);
        }
        for(int k=0;k<8;k++){
            var a0=Edge(k,.91f,.087f);var a1=Edge(k+1,.91f,.087f);
            m.Facet(p+Y*.12f,a0,a1,tint,2);
            m.Quad(a0,a1,Edge(k+1,1,-.033f),Edge(k,1,-.033f),tint*.78f,2);
        }
        if(Mathf.Abs(a)<.045f){
            var v=At(0,.45f,.16f);
            m.Quad(v,At(.21f,.1f,.16f),At(0,-.58f,.16f),At(-.21f,.1f,.16f),SeaBronze,5);
        }
    }
    // Fear. The sliver of moon is the only opening in the folded stone armour.
    void MoonShutters(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<6;j++){
                var foot=o+X*s*(7.24f+j*1.69f)+Z*(3-j*1.1f)-Y*1.8f;
                float h=16.2f-1.34f*j+1.6f*Sin(j*2+s);
                var lean=X*s*(j*.98f-5.2f)+Y*h+Z*(2-j*.39f);
                Spire(m,foot,lean,2.13f,Color.Lerp(stone,C(0x82abc9),.67f),false,true);
                var hook=foot+lean*.71f-Z*1.42f;
                var bottom=hook-Y*(1.5f+.94f*Cos(j*2+s));
                m.Tube(hook,bottom,.047f,.024f,SeaBronze,5,5,false);
                m.Oval(bottom,new Vector3(.13f,.38f,.13f),light,4,8,5);
            }
        }
        var mid=o+Y*10.32f-Z*.41f;
        Vector3 Arc(float t)=>mid+X*(-2.17f*Sin(t*3.14159f)+t*1.45f)+Y*(6*t-2.87f);
        for(int i=0;i<30;i++){
            float t=i/30f,u=(i+1)/30f;
            var a=Arc(t);var b=Arc(u);
            m.Tube(a,b,.026f+.57f*Sin(3.14f*t),.026f+.57f*Sin(3.14f*u),C(0xd9f9ff),8,4,false);
        }
        RegisterLamp(mid-X,2.52f);
        var end=o+Y*6.89f-Z*.22f;
        Cable(m,Arc(0),end,-X*.11f,.035f,SeaBronze,5);
        m.Oval(end,new Vector3(.094f,.158f,.094f),light,4,8,6);
    }
    // Regret. Two torn stacks, an empty shelf and a running hourglass.
    void Archive(ForestMesh m,Vector3 o,Color marble){
        for(int s=-1;s<=1;s+=2){
            for(int bay=0;bay<2;bay++){
                var b=o+X*s*(7.18f+bay*5.65f)+Z*(bay*4+s);
                int rows=(s==1?6:5)+(bay==1?s:0);
                for(int j=-1;j<=1;j+=2){
                    var col=b+X*j*2.76f;
                    m.Box(col+Y*(rows-.35f),new Vector3(.45f,rows*2+3,2.5f),marble,2);
                    m.Box(col+Y*rows-Z*1.28f,new Vector3(.096f,2*rows+.65f,.11f),SeaBronze,5,false);
                    m.Box(col+Y*(rows*2+1.16f),new Vector3(.94f,.27f,2.98f),SeaBronze,5,false);
                }
                for(int row=0;row<=rows;row++){
                    var q=b+Y*(.67f+row*2);
                    m.Box(q,new Vector3(5.48f,.28f,2.51f),marble*.84f,2);
                    m.Box(q-Z*1.28f,new Vector3(5.36f,.068f,.082f),SeaBronze,5,false);
                    if(row==rows)continue;
                    for(int j=-4;j<=4;j++){
                        if(m.Range(0,1)<.24f)continue;
                        float h=m.Range(1.03f,1.61f);
                        var v=q+X*j*.54f+Y*(.14f+h*.5f)-Z*m.Range(.05f,.36f);
                        var leather=Color.Lerp(C(0x653c38),C(0x998851),m.Range(0,1));
                        m.Box(v,new Vector3(.48f,h,1.61f),leather,5,false);
                        for(int k=-1;k<=1;k+=2)
                            m.Box(v-Z*.81f+Y*(h*.32f*k),new Vector3(.43f,.066f,.041f),bud,j%4==0?4:5,false);
                    }
                }
            }
        }
        var mid=o+Y*10.46f;
        for(int s=-1;s<=1;s+=2){
            var rim=mid+Y*s*3.19f;
            m.Tube(rim,rim+Y*s*.38f,2.94f,3.09f,SeaBronze,12,5,false);
            m.Tube(mid,rim,.12f,2.46f,C(0xffbd60),12,13,false);
            if(s==1)m.Tube(mid+Y*.09f,mid+Y*2.17f,.046f,1.49f,C(0xeeaf54),12,PearlSilk,false);
            else{
                m.Tube(mid+Y*.12f,mid-Y*1.97f,.043f,.021f,light,5,4,false);
                m.Tube(mid-Y*1.94f,rim+Y*.03f,.06f,2.24f,C(0xf2ba64),12,PearlSilk,false);
            }
            for(int k=0;k<8;k++){
                var d=Rad(Tau*k/8)*2.71f;
                m.Tube(mid+d,rim+d,.085f,.14f,SeaBronze,5,5,false);
                m.Oval(rim+d,Vector3.one*.19f,light,4,6,4);
            }
        }
        RegisterLamp(mid,2);
        for(int k=0;k<11;k++)Scroll(m,o+X*(4.3f*Sin(k*.49f))+Y*(5.8f+k*.81f)-Z*(2+.7f*Cos(k)),.46f,.69f*Sin(3*k));
    }
    // Longing. Separated bridge decks joined by interlaced strands.
    void BrokenSpan(ForestMesh m,Vector3 o){
        var rust=C(0xb86045);
        for(int s=-1;s<=1;s+=2){
            var basePoint=o+X*s*8;
            for(int k=-1;k<=1;k+=2){
                var p=basePoint+Z*k*2.22f;
                m.Tube(p-Y*4,p+Y*13.46f,1.17f,.63f,stone*1.29f,8,2);
                for(int n=0;n<5;n++){
                    var band=p+Y*(1.44f+n*2.81f);
                    float r=1.17f-n*.079f;
                    m.Tube(band,band+Y*.28f,r,r,SeaBronze,8,5,false);
                }
                m.Tube(p+Y*13.42f,p+Y*14.7f,.74f,.06f,rust,8,5,false);
            }
            for(int j=-3;j<11;j++){
                var a=basePoint+X*s*j*1.41f+Y*(8.39f-.041f*j*j+s*.45f);
                m.Box(a,new Vector3(1.39f,1.03f,4.27f),stone*1.37f,2);
                if(j%4==3)m.Tube(a-Y*27,a,1.41f,1.21f,stone,8,2);
                for(int k=-1;k<=1;k+=2){
                    var rail=a+Z*k*1.84f;
                    m.Tube(rail,rail+Y*1.99f,.16f,.12f,rust,6,5,false);
                    m.Tube(rail+Y*1.93f,rail+X*s*1.42f+Y*(1.93f-.041f*(2*j+1)),.1f,.1f,SeaBronze,5,5,false);
                }
            }
            var anchor=basePoint+Y*13.5f-Z*2.3f;
            Cable(m,anchor,anchor+X*s*15-Y*7,-Y*2.28f,.13f,rust,5);
            var bracket=basePoint+Y*8.55f-Z*4.56f;
            m.Tube(bracket+Z*2.35f,bracket-Z*.23f,.19f,.14f,rust,8,5);
            m.Tube(bracket+Z*2.11f-Y*1.34f,bracket+Z*.26f,.11f,.09f,SeaBronze,7,5);
            Lantern(m,bracket,2.32f,.83f);
        }
        for(int k=0;k<3;k++){
            Vector3 Rope(float t){
                float a=k*Tau/3+t*19;
                return o+X*(16*t-8)+Y*(13.44f-5.34f*4*t*(1-t)+.34f*Sin(a))-Z*(2.28f+.34f*Cos(a));
            }
            for(int j=0;j<56;j++)
                m.Tube(Rope(j/56f),Rope((j+1)/56f),.094f,.094f,k==0?C(0xff7055):bud,5,k==2?5:4,false);
        }
        for(int s=-1;s<=1;s+=2){
            float t=.5f+s*.143f;
            var tie=o+X*(16*t-8)+Y*(13.44f-5.34f*4*t*(1-t)+.34f*Sin(19*t))-Z*(2.28f+.34f*Cos(19*t));
            Lantern(m,tie,1.94f,.43f);


        }
    }
    // Release. Swept, overlapping eaves and a shower of loosened petals.
    void BlossomShrine(ForestMesh m,Vector3 o){
        var wood=C(0xac5549);
        for(int j=0;j<3;j++){
            var q=o+Z*(j*6-1);float h=11.7f-j*1.64f;
            for(int s=-1;s<=1;s+=2){
                var p=q+X*5.59f*s;
                m.Tube(p-Y*2,p+Y*h,.69f,.46f,wood,12,5);
                for(int k=0;k<3;k++){
                    var a=p+Y*(k==0?1.27f:h-1.72f+k*.62f);
                    m.Tube(a,a+Y*.23f,.78f,.78f,SeaBronze,12,5,false);
                }
                m.StemArc(p+Y*(h-3.7f),p+Y*(h-1.2f)+X*s,p+Y*h+X*3.28f*s,.46f,.17f,wood,7,5);
                if(j==0){
                    var arm=p+Y*8.4f+X*s*4.16f;
                    m.StemArc(p+X*s*6-Y,arm,arm-X*s*5+Y*3,.79f,.14f,stone,8,0);
                    for(int k=0;k<12;k++){
                        var tip=arm+X*s*(3.8f*Cos(k*2.4f)-1)+Y*(2+1.73f*Sin(k*3.9f))+Z*Sin(k*1.7f);
                        m.StemArc(arm,Vector3.Lerp(arm,tip,.48f)+Y,tip,.18f,.034f,stone,5,0);
                        Blossoms(m,tip,.63f);
                    }
                }
                var hook=p-X*s*1.35f+Y*(h-1.42f);
                Lantern(m,hook,2,.63f);

            }
            m.Box(q+Y*(h-1.56f),new Vector3(15,.52f,.82f),wood,5);
            m.Box(q+Y*h,new Vector3(13.8f,.85f,1.58f),wood,5);
            for(int k=-16;k<16;k++){
                Vector3 Tile(int l,float f){
                    float x=l/16f;
                    return q+X*(x*9.64f)+Y*(h+1.58f+1.85f*x*x*x*x-1.31f*Mathf.Abs(f))+Z*(f*2.24f);
                }
                for(int s=-1;s<=1;s+=2){
                    var p=Tile(k,s);var edge=Tile(k+1,s);
                    m.Quad(Tile(k,0),Tile(k+1,0),edge,p,C(0x54647b),2,true);
                    m.Tube(Tile(k,0),p,.11f,.13f,stone,6,2,false);
                    m.Tube(p,edge,.088f,.088f,SeaBronze,5,5,false);
                }
            }
        }
        PetalDrift(m,o+Y*7,54);
    }
    // Expectation. A single beacon above a landing stage, with an open
    // gallery, weather cap and helical stair climbing the battered masonry.
    void Lighthouse(ForestMesh m,Vector3 o){
        var basePoint=o+X*6.54f+Z*2.87f;
        var lime=C(0xe8d6ab);
        for(int j=0;j<6;j++){
            var p=basePoint+Y*(j*2.2f-1);
            float r=3.27f-j*.22f;
            m.Tube(p,p+Y*2.21f,r,r-.22f,j%3==1?C(0x9b5439):lime,16,2);
            m.Tube(p,p+Y*.17f,r+.09f,r+.09f,SeaBronze,16,5,false);
            for(int k=0;k<5;k++){
                float angle=k*Tau/5+j*.49f;
                var d=Rad(angle);
                var v=p+d*(r-.12f)+Y*1.14f;
                m.Tube(v-d*.29f,v+d*.06f,.44f,.39f,SeaBronze,10,5,false);
                m.Tube(v+d*.065f,v+d*.08f,.29f,.29f,light,10,4,false);
            }
        }
        var deck=basePoint+Y*12.16f;
        m.Tube(deck-Y,deck,1.94f,3.34f,stone*1.42f,16,2);
        m.Tube(deck,deck+Y*.27f,3.37f,3.38f,SeaBronze,16,5);
        for(int j=0;j<20;j++){
            var b=deck+Rad(Tau*j/20)*3.1f;
            m.Tube(b,b+Y*1.44f,.059f,.063f,SeaBronze,5,5,false);
            m.Tube(b+Y*1.44f,deck+Rad(Tau*(j+1)/20)*3.1f+Y*1.44f,.064f,.064f,SeaBronze,5,5,false);
        }
        WishLamp(m,deck+Y*(.27f+1.72f*1.28f),1.72f);
        m.Tube(deck+Y*4.13f,deck+Y*6.42f,3.22f,.22f,C(0x59847d),12,5);
        m.Tube(deck+Y*6,deck+Y*7.43f,.14f,.038f,SeaBronze,8,5,false);
        for(int j=0;j<44;j++){
            var p=basePoint+Rad(j*.21f)*(3.73f-j*.027f)+Y*(.35f+j*.26f);
            m.Box(p,new Vector3(1.38f,.23f,1.24f),stone*1.44f,2,false);
        }
        for(int j=0;j<14;j++){
            var p=o-X*(5.79f+.37f*j)+Z*(j*1.07f-7.71f);
            m.Box(p+Y*1.47f,new Vector3(4.73f,.26f,1.02f),C(0x976648),5);
            if(j%4!=0)continue;
            for(int s=-1;s<=1;s+=2){
                var a=p+X*2.06f*s;
                m.Tube(a-Y*3,a+Y*3,.31f,.25f,stone,8,2);
                if(j==0||s==1)WishLamp(m,a+Y*(3+.52f*1.28f),.52f);
            }
        }
        for(int j=0;j<3;j++){
            var q=o-X*(11.14f+1.48f*j)+Z*(j*4.28f-7.71f);
            var foot=Bottom(q.x,q.z);
            TieSkiff(m,foot,foot+Y*(3.65f+1.21f*j)+X*.17f,1.09f-.067f*j,68+13*Sin(j*6.3f+.2f));
        }
    }
    // Solitude. A broken, tilted astrolabe. Only the isolated constellation
    // (a whale rising, its tail to the left) still connects the fragments.
    void NightChart(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++){
                var foot=o+X*s*(7.67f+2.46f*j)+Z*(4-j*1.91f)-Y;
                Spire(m,foot,Y*(s==1?19-j*4:7+j*1.51f)+X*(s==1?-3.6f:-1.5f),1.71f,C(0x6281a6),true,true);
            }
        }
        Vector3 Star(float x,float y)=>o+X*x+Y*y-Z*(1.7f+.71f*Cos(.61f*x));
        var stars=new[]{Star(-8,12),Star(-5,11),Star(-4,9.7f),Star(-1,11.8f),Star(2.5f,13),Star(5.6f,12),Star(6.35f,10),
            Star(4,8.8f),Star(1,8.1f),Star(-1,8.64f),Star(-4,9.7f),Star(-5.8f,8.26f),Star(-8.3f,8.2f),Star(-6.5f,10.2f),Star(-8,12)};
        for(int j=1;j<stars.Length;j++){
            m.Tube(stars[j-1],stars[j],.044f,.038f,light,5,4,false);
            m.Oval(stars[j],Vector3.one*(j%3==0?.23f:.124f),light,4,8,5);
        }
        var fin=Star(-.23f,6.74f);
        m.Facet(stars[8],fin,Star(2,9.71f),C(0x8bbfff),GlassShard);
        m.Tube(fin,Star(2,9.71f),.056f,.049f,light,4,4,false);
        m.Oval(Star(4.76f,10.41f),Vector3.one*.21f,light,4);
        RegisterLamp(stars[6],1.52f);
    }
    // Secrets. A staggered screen of tied reed bundles. Slits line up only
    // when looking down the channel.
    void ReedHall(ForestMesh m,Vector3 o){
        for(int j=0;j<5;j++){
            var entry=o+Z*(j*4.1f-3);
            for(int s=-1;s<=1;s+=2){
                var a=entry+X*s*(4.24f+1.71f*Cos(1.91f*j+s));
                if(Mathf.Abs(a.x)<4)a.x=s*4;
                ReedScreen(m,a,s,13.6f-1.18f*j,10);
                // The last crossbar used to meet the camera as it turned
                // towards the leaf cave. Let the lintels level off at 9 m.
                var b=a+Y*Mathf.Max(9,11.37f-1.29f*j);
                var tip=b-X*s*(j%2==0?5.49f:2.8f)+Y*.8f;
                m.Tube(b+X*6*s,tip,.32f,.24f,C(0x988358),7,5,true);
                for(int k=0;k<6;k++){
                    float reach=j%2==0?5.49f:2.8f;
                    var hook=Vector3.Lerp(b+X*6*s,tip,(6+reach*k*.16f)/(6+reach));
                    var tail=hook-Y*(.55f+2.15f*S(-1,1,Sin(k*7+s+j)));
                    if(Mathf.Abs(hook.x)<2.6f)tail.y=Mathf.Max(tail.y,o.y+8.32f);
                    if(k==2){
                        Lantern(m,hook,hook.y-tail.y,.4f);
                        continue;
                    }
                    m.Tube(hook,tail,.049f,.024f,green,4,3,false);

                    m.Oval(tail,new Vector3(.076f,.36f,.076f),bud,4,5,4);
                }
            }
        }
    }
}
