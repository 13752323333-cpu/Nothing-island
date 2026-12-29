using UnityEngine;
using static EchoPassage;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class EchoGrotto {
    // Light wells hang above the flight envelope. Stone basins are on the
    // far bank, never between the three clues and the next passage.
    void CarveHalls(ForestMesh m){
        for(int i=0;i<=Chambers;i++){
            float depth=Depth(i);
            var door=plan.Ground(0,depth-17);
            DressGate(m,door,i);
            switch(i){
                case 0:SpringSteps(m,depth);break;
                case 1:LanternGrove(m,depth);break;
                case 2:TideGate(m,depth);break;
                default:PetalDawn(m,depth);break;
            }
        }
    }

    void DressGate(ForestMesh m,Vector3 door,int hall){
        bool gem=plan.Amethyst;
        Color rim=Color.Lerp(shale,Rim,.61f);
        Vector3 Arch(float a,float width)=>door+X*((5.13f+width)*Cos(a))+Y*(1.52f+(5.63f+width)*Sin(a))-Z*.784f;
        // Bevelled voussoirs on the existing collidable rib.
        for(int n=0;n<18;n++){
            float a=(n+.027f)*PI/18,b=(n+.973f)*PI/18;
            var p=Arch(a,-.29f);var q=Arch(b,-.29f);
            var r=Arch(b,.61f);var s=Arch(a,.61f);
            var tint=Color.Lerp(shale,rim,.25f+.14f*Sin(3*n));
            m.Quad(p,q,r,s,tint,0);
            m.Quad(p,q,q+Z*.64f,p+Z*.64f,rock,0);
            m.Quad(s,r,r+Z*.66f,s+Z*.66f,shale,0);
            m.Tube(p,q,.042f,.042f,n%3==1?light:Rim,5,n%3==1?8:6,false);
            var a0=Arch((a+b)*.5f,.06f);
            var a1=Arch((a+b)*.5f,.81f+(n%3==1?.47f:0));
            m.Quill(a0,a1,(p-q)*.26f,-Z*.21f,n%3==1?light:rim,n%3==1?4:6);
        }
        var key=door+Y*6.72f-Z*.99f;
        m.Tube(key+Z*.53f,key,1.13f,1.08f,rock,gem?6:12,0,false);
        Ring(m,key,X*1.128f,Y*1.128f,.057f,Rim,6,gem?6:24);
        _=new EchoRelief(m,plan.id,key-Z*.057f,X*.91f,Y*.9f,-Z);
        haze.EchoHalo(key-Z*.19f,light,1.6f);
        for(int s=-1;s<=1;s+=2){
            var foot=door+X*s*4.94f-Z*.72f;
            var footTop=foot+Y*2.49f;
            m.Tube(foot-Y*.88f,footTop,.59f,.354f,shale,7,0,false);
            m.Tube(footTop-Y*.3f,footTop,.38f,.53f,Rim,8,6,false);
            if(gem)m.EchoShard(footTop,footTop+Y*1.25f,.354f,light,4,false);
            else m.BellCap(footTop+Y*.08f,.57f,light,4,true);
            haze.EchoHalo(footTop-Y*.16f-Z*.37f,light,1.96f);
            var rail=door+Y*4.16f+X*s*4.02f-Z*.86f;
            for(int n=0;n<4;n++){
                var begin=rail+Y*(n*.51f)-X*s*(.33f*n);
                var end=begin-Y*(.99f+.35f*Sin(n*2.46f+hall));
                m.Tube(begin,end,.036f,.019f,Rim,4,6,false);
                m.Quill(end+Y*.35f,end-Y*.19f,X*.12f,-Z*.13f,spark,8);
            }
        }
    }

    void SpringSteps(ForestMesh m,float depth){
        for(int side=-1;side<=1;side+=2){
            var p=BankPoint(depth+1.6f,side*.643f);
            // Three lip pools return the spring to the stream.
            for(int tier=0;tier<3;tier++){
                float r=2.84f-.41f*tier;
                var q=p+X*side*(tier*.88f-1)+Y*(1.16f+tier*1.47f)+Z*(tier*.52f);
                m.Tube(q-Y*2.6f,q,r*.61f,r,shale,10,0,false);
                m.Tube(q-Y*.15f,q,r*1.018f,r*1.024f,leaf,10,3,false);
                m.Tube(q,q+Y*.042f,r*.92f,r*.94f,water,10,2,false);
                var lip=q-Z*r*.91f-X*side*.36f;
                haze.EchoVeil(lip-X*1.38f-Y*2.7f,lip+X*1.38f-Y*2.7f,Y*2.84f,light,3);
                haze.EchoHalo(lip-Y*1.9f,light,2.65f);
                for(int i=-3;i<=3;i++){
                    var dir=Rad(i*.41f+side*1.67f);
                    var foot=q+dir*(r*.82f);
                    m.Quill(foot,foot+dir*.59f+Y*(.56f+.37f*Cos(i*4)),Vector3.Cross(Y,dir)*.33f,dir*.13f,leaf,3);
                }
            }
            var baseAt=p+X*side*.76f+Y*3.38f+Z*2;
            var center=baseAt+Y*3.34f;
            var axis=X*side*.88f-Z*.47f;
            var face=-Z*.88f-X*side*.47f;
            m.Tube(baseAt-Y,center,.54f,.21f,Rim,7,6,false);
            _=new EchoRelief(m,plan.id,center,axis*3.9f,Y*3.5f,face);
            haze.EchoHalo(center+face*.73f,light,5.36f);
        }
    }

    void LanternGrove(ForestMesh m,float depth){
        var root=plan.Ground(0,depth+2.6f);
        // A canopy between the two banks. The hanging lanterns nest into
        // the high arch instead of floating above a player's head.
        for(int s=-1;s<=1;s+=2){
            var toe=BankPoint(depth+2.6f,s*.66f);
            var p=toe-Y;
            for(int i=1;i<=17;i++){
                float f=i/17f;
                var b=Vector3.Lerp(toe,root,f)+Y*(9.55f*Sin(f*PI*.54f))+Z*Sin(PI*f);
                m.Tube(p,b,.65f-.022f*i,.63f-.022f*i,Color.Lerp(shale,leaf,.48f),7,3,false);
                if(i>2){
                    var up=Vector3.Lerp(Y,X*s,f);
                    var tip=b+up*(.88f+.7f*Sin(i*2.76f));
                    m.Quill(b,tip+Z*.58f,Z*.58f,Y*.18f,Color.Lerp(leaf,spark,.29f),3);
                    m.Quill(b,tip-Z*1.53f,(X*s-Y)*.7f,Y*.31f,Color.Lerp(leaf,spark,.37f),3);
                }
                if(i>=6 && (i&1)==0){
                    var tint=Color.Lerp(spark,Gilt,m.Range(.16f,.63f));
                    var anchor=b-Z*.34f;
                    var knot=anchor-Y*(1.47f+.9f*Sin(i*1.82f+s));
                    float size=m.Range(.26f,.56f);
                    knot.y=Max(knot.y,root.y+(i>7?6.66f:3.89f));
                    m.Tube(b,anchor,.045f,.036f,Rim,5,6,false);
                    m.Tube(anchor,knot,.032f,.02f,Rim,4,6,false);
                    m.Oval(knot,new Vector3(size,1.26f*size,size),tint,8,7,4);
                    m.Tube(knot+Y*1.39f*size,knot+Y*size,.39f*size,.72f*size,Rim,7,6,false);
                    m.Tube(knot-Y*size,knot-Y*(size+.16f),.62f*size,.33f*size,Rim,7,6,false);
                    var drop=knot-Y*(size+1.15f);
                    haze.EchoVeil(drop-X*.107f,drop+X*.107f,Y,tint,4);
                    haze.EchoHalo(knot-Z*.33f,tint,size*5.9f);
                }
                p=b;
            }
        }
        for(int i=0;i<128;i++){
            float f=i/127f;
            var h=root+Rad(f*14.7f)*Lerp(9.42f,2.43f,f)+Y*(2.9f+5.3f*f);
            h+=Rad(i*2.042f)*m.Range(.01f,1.07f)+Y*Sin(2.48f*i)*.65f;
            haze.EchoHalo(h,Gilt,m.Range(.039f,.135f),1);
        }
    }

    void TideGate(ForestMesh m,float depth){
        // Curled breakwaters on each side. The crest and its foam run
        // down to an actual pool, behind the side lamps.
        for(int s=-1;s<=1;s+=2){
            var baseAt=BankPoint(depth+2.3f,s*.57f);
            var center=baseAt+Y*4.37f;
            var inward=-s*X*.94f+Z*.341f;
            var normal=-Z*.94f-X*s*.341f;
            Vector3 Tide(float f){
                float angle=f*PI*2.67f;
                return center+(inward*Sin(angle)-Y*Cos(angle))*(4.59f-4.03f*f);
            }
            for(int i=0;i<34;i++){
                float t=i/34f;
                var p=Tide(t);var q=Tide(t+1/34f);
                float size=.81f-.68f*t;
                m.Tube(p,q,size,size-.02f,Color.Lerp(shale,water,t),7,0,false);
                m.Tube(p+normal*size,q+normal*(size-.02f),.107f,.095f,light,5,8,false);
                m.Tube(p+normal*size*.79f+Y*size*.58f,q+normal*size*.79f+Y*size*.58f,.047f,.042f,Gilt,4,6,false);
                if(i>=3 && i<=14){
                    var dir=(q-center).normalized;
                    var tip=q+dir*(1.7f+1.2f*Cos(i*2.34f))+(q-p)*.77f;
                    m.Quill(q,tip,(q-p)*.63f,normal*.36f,light,4);
                    haze.EchoHalo(tip,light,.86f);
                }
            }
            haze.EchoHalo(center+normal*.47f,light,4.27f);
            for(int i=0;i<24;i++){
                var pos=Tide(m.Range(.34f,.68f))+normal*m.Range(.86f,1.91f);
                haze.EchoHalo(pos,light,m.Range(.093f,.19f),1);
            }
        }
    }

    void PetalDawn(ForestMesh m,float depth){
        var center=plan.stones[Heart]+Z*5.4f+Y*3.38f;
        var brass=Color.Lerp(Rim,spark,.39f);
        for(int side=-1;side<=1;side+=2){
            // Wings in relief behind the flower. A dark reserve in the
            // centre leaves the twelve moving petals and their seed legible.
            var axis=X*side+Z*.19f;
            var b=center+axis*7.27f;
            var face=-Z+X*side*.19f;
            var stay=b-face*.92f;
            m.Tube(stay-Y*4.78f,stay,.84f,.69f,rock,8,0,false);
            m.Tube(b-face*.41f,b,3.66f,3.58f,rock,plan.Amethyst?8:24,0,false);
            Ring(m,b,axis*3.6f,Y*3.6f,.115f,brass,6,plan.Amethyst?8:28);
            _=new EchoRelief(m,plan.id,b+face*.07f,axis*3.09f,Y*3.03f,face);
            haze.EchoHalo(b+face*.79f,light,4.91f);
        }
        for(int i=-9;i<=9;i++){
            float angle=i*PI/21;
            var dir=X*Sin(angle)+Y*Cos(angle);
            var tangent=X*Cos(angle)-Y*Sin(angle);
            var p=center+dir*4.2f;
            var end=center+dir*(i%2==0?9.42f:7.23f)+Z*1.33f;
            m.Quill(p,end,tangent*.51f,-Z*.48f,i%2==0?brass:shale,i%2==0?6:3);
            m.Tube(p,end,.123f,.037f,i%2==0?spark:light,5,8,false);
            haze.EchoHalo(end,light,1.36f);
        }
        Ring(m,center,X*4.22f,Y*4.22f,.24f,shale,0,42);
        Ring(m,center-Z*.21f,X*4.32f,Y*4.32f,.064f,light,8,42);
        // A wake of light behind the stone, intensifying on bloom.
        haze.EchoVeil(center-Y*4-X*5.3f,center-Y*4+X*5.3f,Y*18,spark,2);
    }
}
