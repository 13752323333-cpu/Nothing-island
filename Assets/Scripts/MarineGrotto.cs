using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    // Match both ends of a through cave. The relief begins outside the
    // channel and breaks the rock profile without sealing either entrance.
    void Portal(ForestMesh m,int end){
        var o=Route(end);
        var front=Z*(2*end-1);
        for(int s=-1;s<=1;s+=2){
            var jamb=o+X*s*(CaveRadius+1.05f)+front*2;
            switch(isle){
                case 0:
                    for(int j=0;j<5;j++)
                        Spire(m,jamb+X*s*j*1.69f-Y,X*s*(j-3)+Y*(8+j*1.34f),1.46f,C(0x859ab7),false,false);
                    break;
                case 1:
                    for(int j=0;j<6;j++){
                        var p=jamb+X*s*(j*1.51f-1)+Y*(j*1.8f);
                        m.Box(p,new Vector3(3.46f,2.11f,5.86f),stone*1.41f,2,false);
                        m.Box(p+Y+front*2.95f,new Vector3(3.45f,.11f,.21f),bud,4,false);
                    }
                    break;
                case 2:
                    for(int j=0;j<3;j++)
                        Cable(m,jamb-Y+X*s*j,jamb-X*s*(6+j)+Y*(14+j*.53f),front*3-X*s*1.46f,.12f,bud,j==1?4:5);
                    break;
                case 3:
                    var arm=jamb-X*s*4+Y*11;
                    m.StemArc(jamb-Y,jamb+Y*8+front*2,arm,.79f,.23f,stone,7,0);
                    for(int j=0;j<7;j++)Blossoms(m,arm+X*s*(j-3)*.81f-Y*(j*.27f)+front,.77f);
                    break;
                case 4:
                    for(int j=0;j<3;j++){
                        var p=jamb+X*s*(j*1.9f-1)+front*j*1.7f;
                        var top=p+Y*(4.2f+j*3);
                        m.Tube(p-Y,top,.64f,.49f,stone,7,2,false);
                        WishLamp(m,top+Y*(1.28f*.76f),.76f);
                    }
                    break;
                case 5:
                    for(int j=0;j<5;j++)
                        Spire(m,jamb+X*s*j*1.73f-Y,Y*(8+5*Sin(j*4+s))+X*s*(j-2),1.34f,bud,true,false);
                    break;
                case 6:
                    ReedScreen(m,jamb-X*s,s,12,12);
                    for(int j=0;j<6;j++)
                        Fold(m,jamb+Y*7+front,X*s*(j*1.7f-5)+Y*(5+.91f*Sin(j)),front*1.71f,1.02f,green,bud,true);
                    break;
            }
            // A sparse paired glint marks the direction from outside.
            for(int j=0;j<5;j++){
                var k=o+front*j*2.36f+Y+X*s*3.8f;
                m.Oval(k,new Vector3(.08f,.09f,.26f),bud,4,6,4);
            }
        }
    }
    // Work from the bend at each object's own station. The sides of the
    // cavern open into galleries, while the middle stays a through route.
    Vector3 Gallery(float z,int side,float distance){
        float t=(z-18)/54;
        // Channel takes route progress. Bed takes a world-space z. Mixing
        // the two put the entire gallery up to 18 m above the floor.
        return new Vector3(Channel(t)+side*distance,Bed(z),z);
    }
    void Grotto(ForestMesh m,Vector3 o){
        Landing(m,o,true);
        switch(isle){
            case 0: ClamMantle(m,o);break;
            case 1: LostPages(m,o);break;
            case 2: Threads(m,o);break;
            case 3: Lotus(m,o);break;
            case 4: Flotilla(m,o);break;
            case 5: PrismChoir(m,o);break;
            case 6: LeafDoor(m,o);break;
        }
        m.Oval(o+Y*4,Vector3.one*(isle==0?.91f:.53f),light,10,20,14);
    }
    // A pair of scalloped valves. The radial folds deepen towards the rim.
    void ClamMantle(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            Vector3 Point(float t,float f){
                float angle=.18f+1.3f*t;
                float ridge=Cos(t*Tau*9);
                float r=(8.9f+.23f*ridge+.52f*Sin(t*6))*f;
                float z=1.35f+3.6f*f*(1-f)+f*(.37f*ridge+1.72f*Sin(angle));
                // Centre the split on the bend, including the reverse approach.
                float offset=Channel(.54f+z/54)-o.x;
                float height=.68f+r*Sin(angle);
                float gap=9.22f-7.99f*S(5.35f,9.18f,height);
                return o+X*(offset+s*(gap+.46f*r*Cos(angle)))+Y*height+Z*z;
            }
            for(int j=0;j<72;j++){
                float a=j/72f,b=(j+1)/72f;
                for(int n=0;n<7;n++){
                    float t=n/7f,u=(n+1)/7f;
                    var col=Color.Lerp(C(0x5d658f),C(0xd8eaf4),t)*(.77f+.22f*Cos((j+.5f)*Tau/8));
                    if(n==0)m.Facet(Point(a,t),Point(a,u),Point(b,u),col,PearlSilk);
                    else m.Quad(Point(a,t),Point(a,u),Point(b,u),Point(b,t),col,PearlSilk);
                }
                m.Tube(Point(a,1),Point(b,1),.079f,.076f,bud,5,4,false);
                if(j%8==0)m.Oval(Point(a,1),Vector3.one*.184f,light,4,7,5);
            }
            for(int j=0;j<7;j++){
                var p=o+X*s*.27f+Y*.7f;
                Fold(m,p,new Vector3(s*(j+.91f),.86f+.53f*Sin(j*.51f),-3.1f+j*.69f),
                     -Y*.49f,.67f,C(0x726b96),C(0xbbeaff));
            }
            var shellFoot=Gallery(o.z+1.61f,s,9.25f);
            m.Outcrop(shellFoot-Y*.56f,2.28f,1.77f,stone,isle,true);
            RegisterLamp(shellFoot+Y*3,1.08f);
        }
    }
    // The floor becomes an open, gilded book. Detached pages retrace the
    // missing steps in reverse up the cliff.
    void LostPages(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            Vector3 Page(float t,float z,float layer)=>o+X*s*(.11f+t*(6.32f-.31f*layer))+
                Y*(.676f+.94f*t+.49f*Sin(t*4.19f)+layer*(.22f+.87f*t*t)+z*.1f*t)+Z*z;
            for(int k=0;k<=6;k++){
                float f=k/6f;
                for(int j=0;j<16;j++){
                    float a=j/16f,b=(j+1)/16f;
                    var tint=k==0?C(0x8f4736):Color.Lerp(C(0xaf8057),C(0xffda95),f);
                    m.Quad(Page(a,-2,f),Page(a,2,f),Page(b,2,f),Page(b,-2,f),tint,k==0?5:PearlSilk);
                    m.Tube(Page(a,-2,f),Page(b,-2,f),.039f,.039f,k==6?light:SeaBronze,4,k==6?4:5,false);
                }
            }
            for(int j=0;j<10;j++){
                float t=.14f+j*.079f;
                m.Tube(Page(t,-1.31f,1)+Y*.039f,Page(t,1.31f-.31f*Cos(j*7),1)+Y*.039f,.042f,.041f,SeaBronze,4,5,false);
            }
            for(int j=0;j<10;j++){
                var a=Gallery(o.z+j*1.47f-5,s,11.83f+.87f*Cos(j*.54f))+Y*(1.3f+j*.83f);
                // Each stair is corbelled out of the cliff.
                m.Box(a+X*s*2.34f-Y*.31f,new Vector3(5.78f,.87f,1.21f),stone*.82f,2);
                m.Box(a,new Vector3(3.18f,.62f,1.41f),stone*1.46f,2,false);
                m.Box(a+Y*.34f-Z*.62f,new Vector3(3.21f,.08f,.17f),bud,4,false);
            }
        }
        for(int j=0;j<17;j++){
            float t=j*.43f;
            var pos=o+X*(5.76f*Sin(t-1.33f))+Y*(7.47f+j*.31f)+Z*(1.1f+2.6f*Cos(t));
            Scroll(m,pos,.62f+.33f*Cos(7*j),-.83f*Cos(t));
            if(j%5==0)RegisterLamp(pos,1.54f);
        }
    }
    void Threads(ForestMesh m,Vector3 o){
        var silk=C(0xff6455);
        var tips=new Vector3[2,8];
        for(int s=-1;s<=1;s+=2){
            var hold=Gallery(o.z+1.3f,s,10.95f);
            m.Outcrop(hold-Y,1.91f,1.8f,stone,isle,true);
            var wrist=hold-X*s*2.44f+Y*6.91f;
            var nodes=new Vector3[15];var widths=new float[15];
            for(int k=0;k<15;k++){
                float t=k/14f;
                nodes[k]=Vector3.Lerp(hold-Y,wrist,t)+(X*s*1.79f+Z*.37f)*Sin(t*3.14f);
                widths[k]=Mathf.Lerp(.94f,.32f,t)+.14f*Sin(t*9);
            }
            m.Sweep(nodes,widths,C(0xa74439),11,16);
            for(int j=0;j<8;j++){
                float t=j/7f;
                var tip=wrist+X*s*(5*t-4.37f)+Y*(2.36f+2.02f*Sin(t*3.2f)+s*.63f)+Z*Sin(j*2);
                tips[(s+1)/2,j]=tip;
                var basePoint=nodes[14-Mathf.RoundToInt(4*t)];
                m.StemArc(basePoint,tip-Y*1.32f-X*s*.91f,tip,.33f,.064f,bud,6,16);
                for(int k=0;k<4;k++){
                    var budTip=tip+X*s*(k-1.51f)*.42f+Y*(.61f+.49f*Sin(k*4+j))+Z*Cos(k*3+j)*.57f;
                    m.Tube(tip,budTip,.095f,.036f,bud,5,16,false);
                    m.Oval(budTip,Vector3.one*.126f,light,4,6,4);
                }
            }
            for(int j=0;j<4;j++){
                var a=hold+X*s*(j*.7f-2)+Z*j*.43f;
                Coral(m,a,Y*(.71f+j*.29f)+X*s*.28f,.24f,3);
            }
            var knot=wrist-X*s*1.38f-Y*1.7f;
            Cable(m,wrist,knot,-X*s*1.4f,.082f,silk,4);
            m.Oval(knot,new Vector3(.42f,.72f,.42f),light,17,12,8);
            RegisterLamp(knot,2.56f);
        }
        for(int j=0;j<6;j++){
            // Each cord starts at the fork that actually carries it.
            var a=tips[0,7-j];var b=tips[1,j+2];
            Cable(m,a,b,-Y*(2.61f+.96f*Sin(j*5))+Z*Cos(j),.036f,j%3==0?light:silk,4,18);
        }
    }
    void Blossoms(ForestMesh m,Vector3 p,float r){
        for(int n=0;n<7;n++){
            var off=Rad(n*2.4f)*r*.79f+Y*(r*.51f*Sin(n*3.7f));
            var q=p+off;
            for(int j=0;j<5;j++){
                var dir=Rad(j*Tau/5+n);
                var d=Vector3.Cross(dir,Y);
                var mid=q+(dir*.42f+Y*.14f)*r;
                m.Quad(q,mid+d*r*.24f,q+(dir*.65f+Y*.32f)*r,mid-d*r*.24f,n%3==0?light:bud,PearlSilk);
            }
        }
    }
    void PetalDrift(ForestMesh m,Vector3 o,int count){
        for(int j=0;j<count;j++){
            float phase=j*2.4f;
            var p=o+X*(8*Sin(phase))+Z*(3.56f*Cos(phase))+Y*(4.61f*Cos(j*6.74f));
            var w=Rad(j*2.89f)*(.14f+.058f*Sin(phase));
            var d=Y*(.23f*Sin(j*1.56f))+Vector3.Cross(w,Y)*1.36f;
            m.Quad(p-w,p+d,p+w,p-d,bud,7);
        }
    }
    void Lotus(ForestMesh m,Vector3 o){
        for(int j=0;j<19;j++){
            float a=j*2.4f;
            var d=Rad(a);
            float r=j<10?6.49f:4.12f;
            // The low petals open along the tangent of the swim lane.
            float gap=S(.36f,.61f,Mathf.Abs(d.x+.20f*d.z));
            float h=1.1f+gap*S(-.75f,.74f,d.z)*(j<10?.71f:1.03f);
            var p=o+d*.46f+Y*.85f;
            Fold(m,p,d*r+Y*h,d*1.15f-Y*(.38f+.076f*h),j<10?1.76f:1.41f,C(0xad5982),C(0xffc2c9));
        }
        for(int j=0;j<13;j++){
            float a=Tau*j/13;
            var d=Rad(a);
            var b=o+d*1.34f+Y*(2.47f+.47f*Cos(j*1.84f));
            m.Tube(o+Y*.91f,b,.043f,.027f,SeaBronze,4,5,false);
            m.Oval(b,new Vector3(.11f,.223f,.11f),light,4,6,4);
        }
        float MinDrop(int i)=>Mathf.Min(7.34f,4.58f+.68f*Mathf.Abs(i)+1.67f*Sin(i*8));
        for(int k=-6;k<=6;k++){
            var hook=o+X*(k*1.53f+.41f*Sin(k*3))+Y*15+Z*(1.81f*Cos(k*8));
            var tip=hook-Y*MinDrop(k);
            Cable(m,hook,tip,X*.74f,.063f,green,3,8);
            for(int j=0;j<4;j++)Blossoms(m,tip+Y*j*.79f+X*(.25f*Sin(k*4+j))+.23f*Rad(j*1.81f),.57f-.061f*j);
            if(k%3==0)RegisterLamp(tip,1.63f);
        }
        PetalDrift(m,o+Y*6.39f,88);
    }
    // The folded sides return to a central thwart that carries the lamp.
    void Skiff(ForestMesh m,Vector3 center,float r){
        var ivory=C(0xffdd9c);
        var keel=-Y*r*.42f;
        for(int s=-1;s<=1;s+=2){
            var tip=X*s*1.83f*r+Y*.76f*r;
            var foot=keel+X*s*.83f*r;
            for(int n=-1;n<=1;n+=2){
                var rim=Z*n*.68f*r+Y*.23f*r;
                m.Quad(keel,foot,tip,rim,n==s?ivory:bud,PearlSilk);
                m.Tube(tip,rim,.042f*r,.033f*r,light,4,4,false);
                m.Facet(foot,tip,X*s*.98f*r+Z*n*.44f*r+Y*.53f*r,SeaBronze,5);
            }
        }
        float seat=(.86f-.49f*1.28f)*r;
        m.Tube(keel,Y*seat,.094f*r,.19f*r,SeaBronze,8,5);
        m.Box(Y*(seat-.046f*r),new Vector3(1.03f,.092f,1.31f)*r,C(0x794331),Plank);
        WishLamp(m,Y*r*.86f,.49f*r,false,center);
    }
    void Flotilla(ForestMesh m,Vector3 o){
        // Two loose rows on the wide shoulders, clear of the central lane.
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<5;j++){
                float z=o.z-8.78f+3.92f*j+s*.59f;
                float d=10.87f+.48f*Sin(j*1.92f+s);
                // The last starboard bend narrows under a spur in the vault.
                if(s>0 && j==4){z-=1.39f;d=9.79f;}
                var q=Gallery(z,s,d);
                float h=3.36f+2.53f*(.5f+.5f*Cos(j*2.39f+s));
                TieSkiff(m,q,q+Y*h-X*s*.179f+Z*.21f,.825f+.132f*Cos(j*4+s),85+s*17*Sin(j*2.2f));
            }
            for(int j=0;j<8;j++){
                var q=Gallery(o.z+j*2.4f-6,s,6.43f+1.56f*Cos(j*7.4f));
                var top=q+Y*(1.4f+.67f*Sin(4*j));
                m.Tube(q-Y,top,.37f,.26f,stone,7,2,false);
                WishLamp(m,top+Y*(1.28f*.38f),.38f);
            }
        }
        var small=Gallery(o.z-3.47f,1,3.13f);
        TieSkiff(m,small,small+Y*1.79f,.83f,-31);
    }
    void PrismChoir(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<14;j++){
                float a=j*4.77f+s;
                var b=Gallery(o.z+j*1.22f-7,s,12.41f+1.56f*Cos(a));
                float h=5.86f+4.41f*Sin(j*3.81f+s)+j*.22f;
                var tint=Color.Lerp(C(0x4777ae),C(0xbf9ee7),.49f+.47f*Sin(a));
                Spire(m,b-Y,Y*h+X*s*Cos(a)*.66f,1.06f+.47f*Sin(a),tint,true,false);
                if(j%2==0)Spire(m,b+Y*16,-Y*(4.76f+2.32f*Cos(j+s))-X*s*2.68f,.89f,tint,true,false);
            }
        }
        for(int k=0;k<7;k++){
            var p=o+Y*(9.27f+.64f*k)+X*(2.91f*Sin(k*1.43f))+Z*Cos(k*1.74f);
            Spire(m,p,-Y*(1.6f+.68f*Cos(k))+X*.44f,.44f,bud,true,false);
        }
        for(int k=-7;k<=7;k++){
            var b=o+Y*.87f+X*(k*.45f)-Z*.92f;
            float h=1.76f-.14f*Mathf.Abs(k)+.44f*Sin(4*k);
            m.Tube(b-Y*.71f,b+Y*h,.058f,.041f,light,5,4,false);
        }
        RegisterLamp(o+Y*7,1.86f);
    }
    void ReedScreen(ForestMesh m,Vector3 a,int s,float h,int count){
        for(int j=0;j<count;j++){
            var basePoint=a+X*s*j*.54f+Z*(.69f*Sin(j*2.81f));
            var tip=basePoint+Y*(h+1.91f*Sin(j*3.74f+a.x))+X*s*(.76f*Sin(7*j));
            m.Tube(basePoint-Y*3,tip,.32f,.18f,Color.Lerp(green,C(0x996942),.5f+.44f*Sin(j)),7,5);
            for(int k=1;k<5;k++){
                var joint=Vector3.Lerp(basePoint,tip,k*.19f);
                float r=.34f-k*.024f;
                m.Tube(joint,joint+Y*.11f,r,r,k==3?bud:SeaBronze,6,5,false);
            }
            if(j%3==1)m.Tube(basePoint-Z*.28f,tip-Z*.19f,.028f,.017f,light,4,4,false);
        }
        for(int k=0;k<2;k++){
            var p=a+Y*h*(.26f+k*.51f)-Z*.88f;
            m.Tube(p-X*s*.5f,p+X*s*count*.56f,.12f,.12f,SeaBronze,6,5,false);
        }
    }
    void LeafDoor(ForestMesh m,Vector3 o){
        for(int s=-1;s<=1;s+=2){
            var hinge=Gallery(o.z+1.24f,s,13.96f);
            var across=(-X*s+Z*(s==1?-.94f:.21f)).normalized;
            var front=new Vector3(-across.z*s,0,across.x*s);
            for(int j=0;j<12;j++){
                var p=hinge+across*(j*.371f);
                var top=p+Y*(8.8f+.36f*Sin(j*.32f));
                m.Tube(p,top,.17f,.18f,Color.Lerp(green,stone,.47f+.32f*Cos(j)),6,5,false);
                if(j==11)m.Tube(p+front*.18f,top+front*.18f,.069f,.071f,light,5,4,false);
            }
            for(int j=0;j<4;j++){
                var b=hinge+Y*(.95f+j*2.36f)+front*.21f;
                m.Tube(b,b+across*4.38f,.13f,.13f,SeaBronze,6,5,false);
            }
            var lockAt=hinge+across*3.39f+Y*4.56f+front*.41f;
            m.Oval(lockAt,Vector3.one*.29f,light,17);
            for(int j=0;j<3;j++){
                var mark=hinge+across*2.15f+Y*(2.12f+j*2.36f)+front*.32f;
                for(int i=-1;i<=1;i+=2){
                    var tip=mark+Y*i*.82f;
                    m.Tube(tip,mark+across*1.37f,.069f,.056f,bud,5,5,false);
                    m.Tube(tip,mark-across*1.37f,.069f,.056f,bud,5,5,false);
                }
                m.Oval(mark,Vector3.one*.115f,light,4);
            }
            RegisterLamp(lockAt,1.68f);
            for(int j=0;j<11;j++){
                var stem=Gallery(o.z+j-4,s,12.69f+.88f*Cos(j*4))-Y*.27f;
                var tip=X*s*(.64f+1.9f*Sin(2.47f*j))+Y*(7.2f+4.56f*Sin(j*4+s));
                Fold(m,stem,tip,-Z*1.22f-X*s*.33f,1.09f,green*.57f,bud*.86f,true);
            }
            for(int k=0;k<6;k++){
                var start=hinge+Y*9+X*s*.71f*k;
                Cable(m,start,start-X*s*(6+.38f*k)+Y*6,-Y*(1+k*.42f),.16f,green,3);
            }
        }
    }
}
