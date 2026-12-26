using UnityEngine;
using static ForestMesh;

// Two resting places on opposite sides of each approach. Coordinates are
// sea-local until requested by the map, the narrator or the keepsake system.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public sealed partial class DeepSea {
    static readonly (string house,string stop,Vector2 a,Vector2 b)[] Quays={
        ("听雨屋","试胆台",new Vector2(-37,-9),new Vector2(38,-17)),
        ("退信邮局","候信亭",new Vector2(41,-16),new Vector2(-37,-18)),
        ("牵线织坊","放线架",new Vector2(-36,-11),new Vector2(36,-11)),
        ("落帆渡口","送行台",new Vector2(44,-6),new Vector2(-41,-13)),
        ("暖芽温室","晒种棚",new Vector2(-35,-18),new Vector2(39,-22)),
        ("独听剧场","留声台",new Vector2(36,-8),new Vector2(-36,-14)),
        ("雨字茶楼","封笺亭",new Vector2(-39,-13),new Vector2(39,-16))
    };
    internal string DockName(int end)=>end==0?Quays[isle].house:Quays[isle].stop;
    readonly Vector3[] decks=new Vector3[2];
    public Vector3 Dock(int end)=>Origin+decks[end];
    // Leave a clear apron between the water, the display and the doorway.
    static int DeckWidth(int end)=>end==0?9:5;
    static int DeckDepth(int end)=>end==0?6:4;
    internal Vector3 Relic(int end)=>Dock(end)-Z*(end==0?3.82f:2.1f);
    internal int DockAt(Vector3 player){
        if(!Active)return -1;
        for(int j=0;j<2;j++)
            if((player-Dock(j)-Y*2).sqrMagnitude<(j==0?169:100))return j;
        return -1;
    }
    bool OverDeck(Vector3 q){
        for(int i=0;i<2;i++)
            if(Mathf.Abs(q.x-decks[i].x)<DeckWidth(i)+1.3f && Mathf.Abs(q.z-decks[i].z)<DeckDepth(i)+1.5f)return true;
        return false;
    }
    static readonly Color pine=C(0x925736),rim=C(0xffbf6c),bone=C(0xffe9bd),tile=C(0x24516a);
    Color Dye=>Color.Lerp(bud,green,.24f);
    // Matching channels in Undersea.shader.
    const int Textile=20,Plank=21,Cornea=22,Nacre=23;
    void Harbors(ForestMesh m,ForestMesh bed){
        var sites=Quays[isle];
        for(int j=0;j<2;j++){
            var map=j==0?sites.a:sites.b;
            int w=DeckWidth(j),d=DeckDepth(j);
            // Follow even the two deep cuts without filling the trench.
            float top=-100;
            for(int x=-w;x<=w;x++)for(int z=-d;z<=d;z++)
                top=Mathf.Max(top,Ground(map.x+x,map.y+z));
            var o=decks[j]=new Vector3(map.x,top+1.4f,map.y);
            Color wood=Color.Lerp(pine,stone,.32f);
            m.Box(o-Y*.32f,new Vector3(2*w,.56f,2*d),wood,2);
            for(int k=-2*d;k<2*d;k++){
                var plank=o+Z*(k*.5f+.25f)-Y*.06f;
                m.Box(plank,new Vector3(2*w+.13f*Cos(k*3),.12f,.47f),
                    Color.Lerp(wood,Dye,.13f+.07f*Sin(4*k)),Plank,false);
            }
            foreach(int s in new[]{-1,1}){
                for(int i=-1;i<=1;i++){
                    var post=o+X*i*(w-.52f)+Z*s*(d-.43f);
                    var bottom=Bottom(post.x,post.z);
                    m.Tube(bottom-Y,post,.44f,.29f,wood,9,2);
                    m.Tube(post-Y*.9f,post-Y*.7f,.38f,.38f,rim,9,5,false);
                    bed.FootShade(bottom,1.1f);
                    if(i!=0){
                        float height=s<0?1.18f:1.65f;
                        m.Tube(post,post+Y*height,.18f,.14f,wood,8,2);
                        if(s>0 || j==0)ShellLamp(m,post+Y*height,j==0?.54f:.38f);
                        else{
                            m.Tube(post+Y*1.11f,post+Y*1.32f,.23f,.21f,rim,9,5,false);
                            m.SeaRing(post+Y*.86f,X,Z,.18f,.043f,light,4,10,4);
                        }
                    }
                }
                m.Box(o+Z*s*d-Y*.23f,new Vector3(w*2+.04f,.12f,.12f),rim,5,false);
                var p=o+X*s*(w-.52f);
                Cable(m,p-Z*(d-.43f)+Y,p+Z*(d-.43f)+Y*1.44f,-Y*.72f,.047f,rim,5);
            }
            // A coloured inlay leads the eye to the keepsake, even from above.
            var stand=Relic(j)-Origin+Y*.018f;
            InlaidCompass(m,stand);
            if(j==1){Outpost(m,o);continue;}
            switch(isle){
                case 0: RainShell(m,o);break;
                case 1: PostOffice(m,o);break;
                case 2: Loom(m,o);break;
                case 3: Ferry(m,o);break;
                case 4: GlassHouse(m,o);break;
                case 5: Playhouse(m,o);break;
                default: TeaHouse(m,o);break;
            }
        }
    }
    // Low settings. Both ends of each crossing share a distinct petal cut.
    void InlaidCompass(ForestMesh m,Vector3 stand){
        m.Tube(stand,stand+Y*.027f,.91f,.91f,tile,48,16,false);
        var c=stand+Y*.038f;
        m.SeaRing(c,X,Z,.89f,.023f,rim,5,48);
        m.SeaRing(c,X,Z,.75f,.016f,light,4,48);
        m.SeaRing(c,X,Z,.39f,.012f,rim,5,32,5);
        int lobes=6+isle;
        for(int k=0;k<lobes;k++){
            float a=k*Tau/lobes;
            var d=Rad(a);var side=Vector3.Cross(d,Y);
            var start=c+d*.445f;
            float longTip=k%2==0?.39f:.235f;
            m.Vane(start,d*.284f,side*.109f,Y*.021f,Dye,bone,16);
            m.Vane(c+d*.91f,d*longTip,side*.125f,Y*.029f,rim,Dye,5);
            m.Tube(start,start+d*.26f+Y*.041f,.012f,.004f,bone,5,5,false);
            m.Oval(c+Rad(a+Mathf.PI/lobes)*.823f,new Vector3(.042f,.024f,.042f),bud,4,8,5);
        }
    }
    void Lantern(ForestMesh m,Vector3 hook,float drop,float size){
        // A zero drop is a lamp on a post. A hanging one is crimped
        // at its crown. Keep the cord and tassels out of the glass.
        bool hung=drop>0;
        var q=hung?hook-Y*Mathf.Max(drop,size*1.48f+.086f):hook+Y*(1.28f*size);
        if(hung){
            var pin=q+Y*(size*1.415f);
            m.Tube(hook,pin,.035f,.031f,SeaBronze,6,5,false);
            m.Tube(pin-Y*(.08f*size),pin+Y*(.11f*size),size*.168f,size*.11f,rim,7,5,false);
        }
        WishLamp(m,q,size,hung);
        guideLights.Add(q);
    }
    void Pillar(ForestMesh m,Vector3 a,float height,float r=.24f){
        m.Tube(a,a+Y*height,r,r*.78f,pine,10,2);
        for(int j=0;j<3;j++){
            float h=j==0?.19f:height-(j==1?.32f:.61f);
            m.Tube(a+Y*h,a+Y*(h+.105f),r*1.14f,r*1.14f,rim,16,5,false);
            m.SeaRing(a+Y*h,X,Z,r*1.15f,r*.095f,bone,5,16,5);
        }
        for(int k=0;k<6;k++){
            var d=Rad(k*Tau/6);
            var start=a+Y*(height-.51f)+d*r*.91f;
            m.Vane(start,-Y*(2.3f*r)-d*r*.075f,Vector3.Cross(d,Y)*r*.32f,d*r*.13f,rim,Dye,5);
        }
    }
    // Layered, scalloped nacre fans fold down around the back of the refuge.
    void RainShell(ForestMesh m,Vector3 o){
        Vector3 Shell(float a,float t){
            float rib=.22f*Cos(a*24);
            return o+X*(Sin(a)*(5.9f+rib)*t)+Z*(3.3f-6.9f*t*Cos(a))+
                Y*(.15f+(7.2f+rib)*Sin(t*1.71f)*(.37f+.63f*Cos(a))+.38f*t*Cos(24*a));
        }
        m.Oval(o+Z*3.29f,new Vector3(1.74f,.64f,.82f),tile,16,15,7);
        // Inset pearl chains follow the scallops on the inner face.
        for(int k=-5;k<=5;k++){
            float angle=k*Mathf.PI/12;
            for(int n=0;n<9;n++){
                float u=n/8f;
                var bead=Shell(angle,.61f+.365f*u)-Y*.061f;
                float size=.044f+.079f*u*u;
                m.Oval(bead,Vector3.one*size,n==8?light:bone,n==8?4:16,8,5);
            }
        }
        for(int k=0;k<72;k++){
            float a=(k-36)*Mathf.PI/72,b=(k-35)*Mathf.PI/72;
            for(int n=0;n<10;n++){
                float t=n*.1f,u=t+.1f;
                var p=Shell(a,t);var q=Shell(a,u);
                var c=Color.Lerp(tile,C(0xafe9fa),.27f+.58f*t+.12f*Cos(24*a));
                if(n==0)m.Facet(p,q,Shell(b,u),c,Nacre,true);
                else m.Quad(p,q,Shell(b,u),Shell(b,t),c,Nacre,true);
                if(k%6==0)m.Tube(p,q,.083f,.077f,bone,5,5,false);
            }
            m.Tube(Shell(a,1),Shell(b,1),.085f,.09f,light,6,4,false);
            var lip=Shell(a,.89f)-Y*.092f;
            m.Tube(lip,Shell(b,.89f)-Y*.092f,.042f,.042f,rim,5,5,false);
            if(k%6==3){
                var d=Shell(a,1);
                m.Vane(d,-Y*.64f-Z*.08f,X*.127f,-Z*.17f,rim,light,16);
                m.Oval(d-Y*.64f-Z*.08f,Vector3.one*.081f,bone,4);
            }
            if(k%6==0 && k>6 && k<66)Lantern(m,Shell(a,1),.84f+.26f*Cos(k),.19f);
        }
        for(int s=-1;s<=1;s+=2){
            var p=o+X*s*4.2f+Z*.7f;
            var roof=Shell(s*.92f,.9f);
            m.StemArc(p+Z*1.28f,p+Z*1.4f+Y*4.28f,roof,.21f,.09f,bone,10,5);
            m.StemArc(p-Z*1.28f,p-Z*1.46f+Y*3.4f,roof,.22f,.09f,bone,10,5);
            m.Box(p+Y*.49f,new Vector3(1.1f,.97f,3),tile,2);
            m.Oval(p+Y*.95f,new Vector3(.67f,.25f,1.53f),Dye,16,14,6);
        }
    }
    void PostOffice(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            for(int z=-1;z<=1;z+=2)Pillar(m,o+X*s*5.53f+Z*(z*2.3f+.7f),5.23f);
            var a=o+X*s*6.42f+Y*4.91f;var b=o+Y*8.36f;
            m.Quad(a-Z*2.61f,b-Z*2.61f,b+Z*4.2f,a+Z*4.2f,tile,2,true);
            for(int i=0;i<12;i++){
                var l=Vector3.Lerp(a,b,i/12f);
                m.Tube(l-Z*2.7f,l+Z*4.27f,.16f,.16f,i%3==0?pine:tile,7,2,false);
            }
            m.Tube(a-Z*2.8f,b-Z*2.8f,.17f,.17f,rim,7,5,false);
            Lantern(m,o+X*s*4.36f+Y*5.73f-Z*2.25f,1.77f,.44f);
            var box=o+X*s*4.43f+Z*.66f;
            m.Box(box+Y*1.4f,new Vector3(1.16f,2.8f,1.12f),C(0xb6412e),2);
            m.Box(box+Y*2.19f-Z*.57f,new Vector3(.84f,.21f,.061f),tile,2,false);
            m.Oval(box+Y*2.84f,new Vector3(.73f,.39f,.72f),rim,5);
        }
        m.Box(o+Z*3.3f+Y*2.39f,new Vector3(10.9f,4.78f,.68f),pine,2);
        for(int i=-5;i<=5;i++)for(int j=0;j<4;j++){
            var p=o+Z*2.91f+X*(i*.91f)+Y*(1+j*.94f);
            m.Box(p,new Vector3(.79f,.82f,.21f),j%2==0?tile:stone,2,false);
            m.Box(p-Z*.12f,new Vector3(.32f,.09f,.11f),rim,5,false);
            if((i+2*j)%3==0)Scroll(m,p-Z*.29f,.26f,.23f*Sin(i*9+j));
        }
        var dial=o+Y*6.35f-Z*2.9f;
        m.Tube(dial,dial+Z*.59f,1.49f,1.49f,tile,40,2,true);
        m.SeaRing(dial,X,Y,1.47f,.11f,rim,5,56,9);
        m.SeaRing(dial-Z*.055f,X,Y,1.36f,.024f,bone,5,56);
        m.SeaRing(dial-Z*.04f,X,Y,1.03f,.019f,rim,5,48);
        m.SeaRing(dial-Z*.03f,X,Y,.48f,.013f,rim,5,36);
        for(int j=0;j<60;j++){
            var d=Y*Cos(j*Tau/60)+X*Sin(j*Tau/60);
            if(j%5!=0)m.Tube(dial+d*1.24f-Z*.05f,dial+d*1.32f-Z*.05f,.016f,.012f,rim,5,5,false);
            else m.Vane(dial+d*.19f-Z*.04f,d*.78f,Vector3.Cross(d,Z)*.102f,-Z*.032f,
                j%15==0?rim:Dye,bone,5);
        }
        m.Oval(dial-Z*.175f,new Vector3(.143f,.143f,.083f),rim,5,16,8);
        m.Oval(dial-Z*.25f,Vector3.one*.062f,light,4);
        for(int j=0;j<12;j++){
            var d=Y*Cos(j*Tau/12)+X*Sin(j*Tau/12);
            m.Tube(dial+d*1.12f-Z*.1f,dial+d*1.34f-Z*.1f,.047f,.047f,light,5,4,false);
        }
        m.Tube(dial-Z*.16f,dial-Z*.16f-Y*.48f-X*.55f,.065f,.09f,bone,6,4,false);
        m.Tube(dial-Z*.16f,dial-Z*.16f+Y*1.06f,.04f,.058f,bone,6,4,false);
    }
    void Loom(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            var a=o+X*s*5.36f+Z*1.5f;
            Pillar(m,a,9,.41f);Pillar(m,a-Z*3,4);
            m.Tube(a+Y*7.6f,a+Y*7.6f-Z*4,.18f,.13f,pine,8,2);
            Lantern(m,a+Y*7.6f-Z*3.76f,1.44f,.45f);
            m.Tube(a+Y*.64f,a+Y*3.78f,.92f,.92f,Dye,14,16,true);
            for(int j=0;j<12;j++)
                m.SeaRing(a+Y*(.65f+j*.28f),X,Z,.96f,.097f,j%4==0?rim:bud,5,14,4);
        }
        var top=o+Z*1.51f+Y*8.49f;
        m.Box(top,new Vector3(13,.4f,.43f),pine,2);
        for(int i=-20;i<=20;i++){
            float x=i*.256f;
            var a=top+X*x;
            var b=top-X*x-Y*(4.5f+1.25f*Cos(x*.98f));
            Cable(m,a,b,Z*(i%2==0?.63f:-.39f),.041f,i%4==0?bone:bud,i%5==0?4:16);
            if(i%3==0)m.Oval(b,new Vector3(.088f,.23f,.089f),rim,5,6,4);
        }
        // A half-woven runner behind the warp, with a selvedge and loose fringe.
        for(int k=-10;k<=10;k++){
            var start=top+Z*.81f+X*(k*.36f);
            var at=start-Y*(6.7f+.46f*Cos(k*.62f));
            m.Tube(start-Z*.82f,start,.075f,.08f,rim,5,5,false);
            m.Box((start+at)*.5f,new Vector3(.351f,start.y-at.y,.06f),k%3==0?pine:tile,Textile,false);
            for(int row=0;row<3;row++){
                var mark=at+Y*(.36f+row*.33f)-Z*.055f;
                if(row==1 && k%2==0)continue;
                m.Box(mark,new Vector3(.35f,row==1?.28f:.07f,.042f),row==1?bud:rim,5,false);
            }
            // Diamond brocade and tassels follow the warp.
            int phase=(k+12)%6;
            for(int row=0;row<3;row++){
                var center=at+Y*(1.42f+row*1.45f+.26f*Mathf.Abs(phase-3))-Z*.044f;
                m.Vane(center,Y*.61f,X*.166f,-Z*.026f,row==1?bone:bud,rim,16);
                m.Box(center-Y*.076f,new Vector3(.32f,.036f,.038f),rim,5,false);
            }
            var end=at-Y*(.4f+.17f*Sin(k));
            m.Tube(at,end,.056f,.022f,bud,5,16,false);
            m.Oval(end,Vector3.one*.083f,rim,5,8,5);
            for(int h=-1;h<=1;h++)m.Tube(end,end-Y*.23f+X*h*.07f,.019f,.009f,bone,5,16,false);
        }
        for(int i=0;i<3;i++){
            var p=top-Z*(.64f+i*.18f);
            Cable(m,p-X*5.4f,p+X*5.4f,-Y*(.9f+i*.91f),.047f,light,4,24);
        }
    }
    void Ferry(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            var p=o+Z*1.63f+X*s*1.01f;
            float height=s==1?9.6f:7.13f;
            Pillar(m,p,height);
            m.Tube(p+Y*1.4f,p+Y*1.4f+X*s*5.1f,.17f,.1f,pine,8,2);
            Vector3 Sail(float t,float u){
                float w=(1-u)*(.3f+4.7f*t)+u*(.3f+.9f*t);
                return p+Y*(1.65f+u*(height-2.04f)+.53f*t*t)+X*s*w
                    -Z*(1.38f*Sin(t*Mathf.PI)*(.68f+.32f*Cos(u*3))+.28f*t);
            }
            for(int j=0;j<12;j++)for(int k=0;k<8;k++){
                float t=j/12f,u=k/8f;
                m.Quad(Sail(t,u),Sail(t+1/12f,u),Sail(t+1/12f,u+.125f),Sail(t,u+.125f),
                    Color.Lerp(C(0xb93764),bone,.12f+.8f*u),Textile,true);
                if(k%2==0)m.Tube(Sail(t,u),Sail(t+1/12f,u),.054f,.054f,rim,5,5,false);
            }
            // Sew a blossom in sail coordinates to follow the cloth.
            Vector3 Stitch(float a,float radius)=>Sail(.48f+radius*Cos(a),.42f+.65f*radius*Sin(a))-Z*.064f;
            Vector3 Petal(float v)=>Stitch(v,.206f-.099f*Cos(5*v));
            for(int j=0;j<80;j++){
                float a=j*Tau/80,b=(j+1)*Tau/80;
                m.Tube(Petal(a),Petal(b),.028f,.028f,bone,5,5,false);
                if(j%16==8)m.Tube(Stitch(a,.043f),Stitch(a,.196f),.028f,.009f,rim,5,5,false);
            }
            m.Oval(Stitch(0,0),Vector3.one*.094f,rim,5);
            for(int k=0;k<=4;k++){
                var eye=Sail(0,k*.25f);
                m.SeaRing(eye-Z*.033f,X,Y,.108f,.031f,rim,5,14,5);
                m.Tube(eye-X*s*.42f,eye,.053f,.041f,rim,6,5,false);
            }
            var perch=o+X*s*5.34f-Z*1.94f;
            Pillar(m,perch,3);
            Lantern(m,perch+Y*3,0,.36f);
            for(int j=0;j<3;j++)Blossoms(m,p+Y*(height-.26f)+X*s*j*.52f,.56f);
            Cable(m,perch+Y*2.49f,p+Y*(height-.54f),-Y*1.7f,.04f,bone,5);
        }
        for(int j=0;j<3;j++){
            var at=o-Z*(DeckDepth(0)+.3f+j*.72f)-Y*(.28f+j*.28f);
            m.Box(at,new Vector3(6-j*.45f,.29f,.77f),pine,2);
            m.Box(at-Z*.39f,new Vector3(6-j*.45f,.059f,.07f),bud,4,false);
        }
    }
    void Tender(ForestMesh m,Vector3 o){
        // Hull made of curved strakes, with two thwarts and a painter.
        var c=o+X*(DeckWidth(1)+1.78f)+Z*.16f;
        Vector3 Hull(float t,float h,float side){
            float w=1-t*t;
            return c+Z*t*3.38f+X*side*w*(.28f+.74f*h)+Y*(.43f*t*t+.78f*h);
        }
        for(int j=-10;j<10;j++){
            float t=j*.1f;
            for(int s=-1;s<=1;s+=2){
                for(int k=0;k<4;k++){
                    float h=k*.25f;
                    m.Quad(Hull(t,h,s),Hull(t+.1f,h,s),Hull(t+.1f,h+.25f,s),Hull(t,h+.25f,s),
                        Color.Lerp(pine,bud,k*.23f),16,true);
                }
                m.Tube(Hull(t,1,s),Hull(t+.1f,1,s),.057f,.057f,bone,6,5,false);
            }
            if(j==-10)m.Facet(Hull(t,0,1),Hull(t+.1f,0,1),Hull(t+.1f,0,-1),tile,2,true);
            else if(j==9)m.Facet(Hull(t,0,1),Hull(t+.1f,0,1),Hull(t,0,-1),tile,2,true);
            else m.Quad(Hull(t,0,1),Hull(t+.1f,0,1),Hull(t+.1f,0,-1),Hull(t,0,-1),tile,2,true);
        }
        for(int s=-1;s<=1;s+=2){
            m.Box(c+Z*s*1.06f+Y*.64f,new Vector3(1.65f,.13f,.57f),pine,2);
            Cable(m,Hull(s,1,1),o+X*(DeckWidth(1)-.52f)+Z*s*(DeckDepth(1)-.43f)+Y,-Y*.54f,.059f,rim,5);
        }
    }
    void GlassHouse(ForestMesh m,Vector3 o){
        var c=o+Y*3.8f;
        Vector3 Dome(float a,float u)=>c+Vector3.Scale(Rad(a),new Vector3(6,1,3.72f))*Cos(u*1.57f)+Y*4.48f*Sin(u*1.57f);
        for(int j=0;j<16;j++){
            float a=j*Tau/16,b=(j+1)*Tau/16;
            var foot=Dome(a,0)-Y*3.8f;
            if(Sin(a)>-.81f){
                Pillar(m,foot,3.8f,.14f);
                for(int k=0;k<4;k++){
                    var v=foot+Rad(a+1.57f)*((k-1.5f)*.35f);
                    var p=v+Y*(1.05f+.73f*Sin(j*2.1f+k*3)+k*.34f);
                    m.StemArc(v,p-X*.83f,p,.074f,.044f,green,6,3);
                    m.Oval(p,new Vector3(.22f,.28f,.22f),k==1?light:bud,17,8,5);
                    for(int s=-1;s<=1;s+=2)
                        m.Blade(v,X*s,p.y-v.y,.16f,green,.35f);
                }
            }
            for(int k=0;k<8;k++){
                float u=k*.125f;
                var p=Dome(a,u);var q=Dome(a,u+.125f);
                m.Tube(p,q,.092f,.076f,rim,6,5,false);
                if(k%2==0)m.Tube(p,Dome(b,u),.056f,.056f,bone,5,5,false);
                m.Quad(p,q,Dome(b,u+.125f),Dome(b,u),j%2==0?green:light,13,true);
            }
            var branch=Dome(a,0);
            for(int k=1;k<=8;k++){
                float t=k*.125f;
                float sweep=Mathf.Sin(Mathf.PI*t);
                var next=Dome(Mathf.Lerp(a,b,.5f*sweep),t*.51f)-Y*.076f;
                m.Tube(branch,next,.036f,.032f,green,5,3,false);
                if(k%2==1){
                    var across=Rad(a+1.57f)*(k%4==1?1:-1);
                    m.Vane(next,across*.67f+Y*.27f,Rad(a)*.21f,-Y*.21f,green,bud,3);
                    m.Oval(next-Y*.07f,Vector3.one*.081f,bone,4,7,5);
                }
                branch=next;
            }
            if(j%4==0)Lantern(m,Dome(a,.57f),1.32f,.34f);
        }
        var sun=Dome(0,1);
        m.Oval(sun,Vector3.one*.83f,light,17,16,9);
        for(int k=0;k<10;k++)Fold(m,sun,Rad(k*Tau/10)*1.55f+Y*1.59f,Y*.54f,.47f,bud,bone);
    }
    void Playhouse(ForestMesh m,Vector3 o){
        for(int j=-12;j<=12;j++){
            float a=j*.128f;
            var d=new Vector3(Sin(a)*6.2f,0,Cos(a)*3.7f);
            var p=o+d;
            float h=4.6f+3.58f*Cos(a*4)+1.31f*(j%2==0?1:0);
            var top=p+Y*h;
            m.Tube(p,top,.339f,.307f,Color.Lerp(tile,bud,.27f+.26f*Cos(a*4)),10,5,true);
            m.Tube(top,top+Y*.56f,.323f,.48f,bud,10,19,false);
            m.SeaRing(top+Y*.56f,X,Z,.46f,.049f,light,4,24,6);
            m.Tube(top+Y*.55f,top+Y*.56f,.395f,.395f,Color.Lerp(tile,Color.black,.69f),16,2,false);
            m.SeaRing(top,X,Z,.336f,.037f,rim,5,20,5);
            m.SeaRing(p+Y*.34f,X,Z,.36f,.049f,rim,5,20,5);
            m.Vane(top-Z*.322f,-Y*Mathf.Min(h*.35f,1.18f),X*.132f,-Z*.06f,rim,bud,5);
            m.Box(p+Y*h*.64f-Z*.31f,new Vector3(.19f,h*.38f,.049f),j%3==0?light:bud,4,false);
            if(j%4==0){
                var k=top-Z*.54f;
                m.Tube(top,k,.068f,.068f,rim,6,5,false);
                Lantern(m,k,.87f,.24f);
            }
        }
        for(int j=0;j<3;j++){
            float r=2.61f-j*.21f;
            var p=o+Z*1.22f+Y*(j*.18f);
            m.Tube(p,p+Y*.18f,r,r,tile,36,2);
            m.SeaRing(p+Y*.15f,X,Z,r,.035f,j==2?light:rim,4);
        }
        // A mobile of suspended stars in the negative space of the crescent.
        for(int j=-1;j<=1;j++){
            float offset=.38f+.49f*j;
            var top=o+Z*1.44f+Y*(4.63f+Mathf.Sqrt(1.99f*1.99f-offset*offset))+X*offset;
            var star=top-Y*(1.67f-.84f*j*j+.31f*j);
            m.Tube(top,star,.014f,.014f,rim,5,5,false);
            for(int k=0;k<4;k++){
                var ray=X*Cos(k*Tau/4)+Y*Sin(k*Tau/4);
                m.Vane(star,ray*(k%2==0?.237f:.42f),Vector3.Cross(ray,Z)*.084f,-Z*.056f,bone,light,4);
            }
            m.Oval(star,Vector3.one*.11f,rim,5);
        }
        // The missing arc makes a crescent above the empty stage.
        for(int i=0;i<23;i++){
            float a=i*.19f+1.06f;
            Vector3 Moon(float t)=>o+Z*1.44f+Y*4.63f+1.99f*(X*Cos(t)+Y*Sin(t));
            m.Tube(Moon(a),Moon(a+.19f),.05f+.38f*Sin(i*.135f),.05f+.38f*Sin((i+1)*.135f),light,8,4,false);
        }
    }
    void TeaHouse(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            for(int z=-1;z<=1;z+=2)Pillar(m,o+X*s*5.29f+Z*z*2.55f,5,.27f);
            ReedScreen(m,o+Z*2.54f+X*s*1.5f,s,4.63f,8);
            Lantern(m,o+X*s*4.91f+Y*5.19f-Z*2.78f,1.49f,.52f);
            for(int j=0;j<8;j++){
                var a=o+X*s*(2.72f+.27f*j)-Z*2.57f+Y*4.95f;
                m.Box(a-Y*.86f,new Vector3(.23f,1.59f+.41f*Cos(j*1.3f),.045f),j%3==1?bone:green,Textile,false);
            }
        }
        for(int level=0;level<2;level++)for(int s=-1;s<=1;s+=2){
            Vector3 Eave(float t,float u){
                float x=2*t-1;
                return o+new Vector3(x*(7-level*2)*(1-u*.21f),
                    4.67f+level*1.86f+1.89f*u*u+1.21f*x*x*x*x*(1-u*.7f),
                    s*(3.81f-level*1.35f)*(1-u));
            }
            for(int j=0;j<32;j++)for(int k=0;k<5;k++){
                float t=j/32f,u=k*.2f;
                var p=Eave(t,u);var q=Eave(t,u+.2f);
                m.Quad(p,Eave(t+.03125f,u),Eave(t+.03125f,u+.2f),q,tile,2,true);
                m.Tube(p,q,.069f,.069f,j%4==0?green:tile,5,5,false);
                if(k==0)m.Tube(p,Eave(t+.03125f,0),.12f,.12f,rim,6,5,false);
            }
        }
        // Latticed clerestory beneath the upturned second roof.
        for(int s=-1;s<=1;s+=2){
            for(int j=-6;j<=6;j++){
                var q=o+X*(j*.57f)+Y*6.07f+Z*s*1.783f;
                m.Box(q,new Vector3(.49f,1.23f,.051f),Dye,16,false);
                for(int k=-1;k<=1;k+=2){
                    m.Tube(q-Y*.53f,q+X*k*.236f,.038f,.031f,rim,5,5,false);
                    m.Tube(q+X*k*.236f,q+Y*.53f,.031f,.038f,rim,5,5,false);
                }
                if(j%2==0)m.Oval(q+Z*s*.048f,new Vector3(.072f,.16f,.072f),bone,4,7,5);
            }
        }
        TeaService(m,o);
        m.Box(o+Y*6.15f,new Vector3(8.1f,1.71f,3.45f),pine,2);
    }
    void TeaService(ForestMesh m,Vector3 o){
        var c=o+Z*1.45f;
        for(int s=-1;s<=1;s+=2){
            m.Box(c+X*s*1.41f+Y*.42f,new Vector3(.23f,.84f,1.12f),tile,2);
            var p=c+X*s*.84f+Y*.96f;
            m.Tube(p,p+Y*.32f,.17f,.28f,bone,10,16,false);
            m.SeaRing(p+Y*.31f,X,Z,.268f,.031f,rim,5,12,4);
            m.Tube(p+Y*.32f,p+Y*.327f,.22f,.22f,pine,12,16,false);
            m.Oval(c+X*s*2.39f+Y*.21f,new Vector3(.63f,.28f,.65f),Dye,16,10,6);
        }
        m.Box(c+Y*.86f,new Vector3(3.85f,.2f,1.33f),pine,2);
        m.Box(c+Y*.97f,new Vector3(.73f,.02f,1.34f),green,16,false);
        m.SeaRing(c+Y*.993f,X,Z,.22f,.024f,rim,5,16,4);
    }
    void Outpost(ForestMesh m,Vector3 o){
        // The second stop borrows a working part of the larger building.
        var high=o+Y*4.38f+Z*1.28f;
        for(int s=-1;s<=1;s+=2){
            var p=o+X*s*2.33f+Z*1.28f;
            Pillar(m,p,4.42f,.17f);
            Lantern(m,p+Y*4.38f-Z*.21f,.9f,.31f);
        }
        m.Box(high,new Vector3(5.94f,.24f,.47f),pine,2);
        switch(isle){
            case 0:
                for(int k=-8;k<8;k++){
                    Vector3 Brow(int n)=>high+X*(n*.37f)+Y*(1.47f-.022f*n*n);
                    var p=Brow(k);var q=Brow(k+1);
                    m.Quad(p-Z*1.87f,q-Z*1.87f,q+Z,p+Z,Dye,16,true);
                    m.Tube(p-Z*1.87f,q-Z*1.87f,.086f,.086f,bone,6,5,false);
                }
                for(int i=-3;i<=3;i++){
                    var p=high+X*i*.57f;
                    m.Tube(p,p-Y*.65f,.024f,.024f,bone,4,5,false);
                    m.Tube(p-Y*.65f,p-Y*(1.7f+.24f*i),.11f,.11f,light,9,5,false);
                }
                break;
            case 1:
                m.Box(o+Z*1.74f+Y*.74f,new Vector3(4.17f,.23f,1.01f),pine,2);
                for(int s=-1;s<=1;s+=2)Pillar(m,o+Z*1.74f+X*s*1.67f,.71f);
                var rail=high-Y*.27f;
                Cable(m,rail-X*2.33f,rail+X*2.33f,-Y*.59f,.042f,rim,5);
                for(int k=-2;k<=2;k++){
                    float x=k*.76f;
                    var pin=rail+X*x-Y*(.59f*(1-x*x/5.43f));
                    Scroll(m,pin-Y*.47f+X*.074f*k-Z*.066f,.54f,.14f*k);
                    m.Box(pin-Z*.052f,new Vector3(.12f,.34f,.13f),pine,5,false);
                }
                for(int s=-1;s<=1;s+=2){
                    var e=high+X*s*3.18f;
                    var brace=high+X*s*2.33f;
                    m.Tube(brace,brace+Y*.475f,.143f,.123f,pine,7,2);
                    m.Tube(brace+Y*.475f-Z*2,brace+Y*.475f+Z*1.52f,.11f,.11f,pine,7,2);
                    m.Quad(e-Z*2,high+Y*1.65f-Z*2,high+Y*1.65f+Z*1.52f,e+Z*1.52f,tile,2,true);
                    m.Tube(e-Z*2,high+Y*1.65f-Z*2,.13f,.13f,rim,7,5,false);
                }
                break;
            case 2:
                var hub=high-Y*1.97f;
                m.Tube(hub-X*2.41f,hub+X*2.41f,.23f,.23f,pine,10,2);
                m.SeaRing(hub,X,Y,1.62f,.13f,bone,5);
                for(int j=0;j<12;j++){
                    var b=hub+1.6f*(X*Sin(j*Tau/12)+Y*Cos(j*Tau/12));
                    m.Tube(hub,b,.055f,.055f,bud,6,4,false);
                }
                break;
            case 3:
                Tender(m,o);
                for(int s=-1;s<=1;s+=2){
                    var a=o-X*s*1.76f+Z*1.31f;
                    var b=high+Y*.88f+X*s*1.94f;
                    m.Tube(a,b,.088f,.076f,pine,6,2);
                    Fold(m,a,(b-a)*.32f,Z*.22f,.47f,bud,bone);
                }
                break;
            case 4:
                for(int i=-6;i<=6;i++){
                    var hook=high+X*(i*.44f);
                    Fold(m,hook,Z*(-1.86f-.28f*Cos(i))+Y*.27f,Y*1.14f,.46f,green,bud);
                    Fold(m,hook,Z*1.21f+Y*.34f,Y*.78f,.38f,green,light);
                }
                for(int i=-2;i<=2;i++){
                    var p=high+X*.78f*i;
                    m.Tube(p,p-Y*1.88f,.026f,.023f,green,5,3,false);
                    for(int k=0;k<5;k++)
                        m.Oval(p-Y*(.41f+k*.35f)+X*.16f*Cos(k*3),new Vector3(.18f,.24f,.18f),k==2?light:bud,17,7,4);
                }
                break;
            case 5:
                var mouth=high-Y*1.38f;
                Vector3 Horn(int j,float t)=>mouth+Z*(1.15f-t*1.98f)+
                    (X*Cos(j*Tau/24)+Y*Sin(j*Tau/24))*(.15f+1.04f*t*t*t);
                for(int i=0;i<24;i++)for(int k=0;k<8;k++){
                    float t=k*.125f;
                    m.Quad(Horn(i,t),Horn(i+1,t),Horn(i+1,t+.125f),Horn(i,t+.125f),
                        Color.Lerp(tile,i%3==0?bone:rim,t*t),5,true);
                    if(i%3==0)m.Tube(Horn(i,t),Horn(i,t+.125f),.025f,.044f,rim,4,5,false);
                }
                m.SeaRing(mouth-Z*.83f,X,Y,1.19f,.066f,light,4);
                m.Tube(mouth+Z,o+Z*2.28f,.16f,.21f,SeaBronze,10,5);
                break;
            default:
                for(int i=-7;i<=7;i++){
                    var p=high+X*(i*.43f)+Y*(.16f+.013f*i*i);
                    m.Tube(p+Z*1.36f+Y*.78f,p-Z*1.94f,.28f,.26f,i%3==0?green:tile,7,5,false);
                    m.Tube(p-Z*1.94f,p-Z*2,.25f,.25f,rim,7,5,false);
                }
                for(int s=-1;s<=1;s+=2){
                    var post=high+X*s*2.33f;
                    m.Tube(post,post+Y*1.03f,.15f,.13f,pine,7,2);
                    m.Tube(post+Y*.21f-Z*1.94f,post+Y*1.01f+Z*1.36f,.145f,.145f,pine,7,2);
                }
                m.Box(high+Y*.25f,new Vector3(4.73f,.51f,.29f),pine,2);
                for(int i=-4;i<=4;i++){
                    var p=high+X*i*.46f;
                    m.Tube(p,p-Y*3.67f,.115f,.083f,green,6,5,false);
                    if(i%2==0)Scroll(m,p-Y*(1.85f+Cos(i*2))-Z*.19f,.46f,.1f*i);
                }
                break;
        }
    }
}
