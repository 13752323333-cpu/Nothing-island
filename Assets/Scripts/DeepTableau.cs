using UnityEngine;
using static ForestMesh;

// Everything here is in local metres around the encounter. The lit path,
// ruin and the separate through-cave continue beyond it.
public sealed partial class DeepSea {
    static readonly Color oak=C(0x864d36),teak=C(0xc88752),bronze=C(0xd09852),gold=C(0xffce71);
    Vector3 anchor,lastVisitor;
    Transform moving,detail;
    Transform[] foam;
    AudioSource voice,answer;
    AudioClip whaleCall;
    float previousTime,voicePhase;
    public TideMoment Story {get;private set;}
    public Vector3 Encounter=>isle==TideMoment.Whale?animals[0].position:
        isle==TideMoment.Bubbles?moving.position:
        Origin+anchor+Y*(isle==2?3.48f:isle==6?2.1f:isle==0?1.27f:2.41f);
    public bool TouchStory(Vector3 player){
        if(!Active || !Story.InReach || Vector3.Distance(Encounter,player+Y)>14)return false;
        return Story.Touch();
    }
    void BuildStory(){
        moving=detail=null;foam=null;
        anchor=Bottom(isle==2?-1:0,-26);
        // The path rises towards the spring. Rest each prop on its own bed.
        var m=new ForestMesh(1160+isle);
        var a=new ForestMesh(1334+isle);
        var b=new ForestMesh(1780+isle);
        switch(isle){
            case TideMoment.Shell:
                Shell(m,false);Shell(a,true);
                b.Oval(Vector3.zero,Vector3.one*.49f,C(0xffe5be),15,20,12);
                break;
            case TideMoment.Letter:Bottle(a,b);break;
            case TideMoment.Ship:Wreck(m,a);break;
            case TideMoment.Bubbles:Key(a,b);break;
            case TideMoment.Pearl:Cradle(m,a,b);break;
            case TideMoment.Whale:MakeVoice();return;
            case TideMoment.Door:Door(m,a,b);break;
        }
        if(isle!=TideMoment.Letter && isle!=TideMoment.Bubbles){
            var solid=Add(m,TideMoment.Titles[isle],isle==TideMoment.Ship || isle==TideMoment.Door);
            solid.localPosition=anchor;
        }
        moving=Add(a,"潮息");moving.localPosition=anchor;
        if(isle!=TideMoment.Ship){
            detail=Add(b,"余光");detail.localPosition=anchor;
        }
        if(isle==TideMoment.Bubbles){
            foam=new Transform[21];
            for(int j=0;j<foam.Length;j++){
                foam[j]=j==0?detail:Object.Instantiate(detail,root);
                foam[j].localScale=Vector3.one*(.12f+.24f*(.5f+.5f*Sin(j*7.13f)));
                foam[j].gameObject.SetActive(false);
            }
        }
    }
    void Shell(ForestMesh m,bool lid){
        // Both valves meet along the fluted lip. The upper valve pivots
        // from the hinge on the far side, facing the swimmer from the south.
        Vector3 Lip(float f,float u){
            float a=(u-.5f)*2.68f;
            float r=f*(3.61f+.11f*Cos(u*Tau*13));
            float curve=Sin(f*Mathf.PI)*(.78f+.12f*Cos(u*Tau*13));
            return new Vector3(r*Sin(a)*.79f,curve*(lid?1:-1),-r*Cos(a));
        }
        for(int j=0;j<52;j++)for(int k=0;k<9;k++){
            float u=j/52f,v=(j+1)/52f;
            var p=Lip(k/9f,u);var q=Lip(k/9f,v);
            var r=Lip((k+1)/9f,v);var s=Lip((k+1)/9f,u);
            var offset=lid?Vector3.zero:Y*1.18f+Z*1.65f;
            Color tint=Color.Lerp(C(0x428c94),C(0xffe3cb),k/9f);
            m.Quad(p+offset,q+offset,r+offset,s+offset,tint,14);
            if(k==8)m.Tube(r+offset,s+offset,.054f,.054f,gold,5,14,false);
            if(j%4==0)m.Tube(p+offset,s+offset,.027f,.021f,C(0xf6ccb5),5,14,false);
        }
        if(!lid)m.Oval(Vector3.zero,new Vector3(2.77f,.52f,2.23f),stone,0,15,7);
    }
    void Bottle(ForestMesh glass,ForestMesh scroll){
        // Blown glass, a cork and a rolled page with its last line unfinished.
        glass.Tube(-Y*1.41f,Y*.78f,.75f,.75f,C(0x85e7ce),24,13,false);
        glass.Tube(Y*.78f,Y*1.16f,.75f,.29f,C(0x85e7ce),24,13,false);
        glass.Tube(Y*1.16f,Y*1.82f,.29f,.29f,C(0x98fce0),18,13,false);
        glass.Tube(Y*1.67f,Y*2.07f,.23f,.27f,teak,12,2,false);
        glass.Hoop(-Y*1.35f,X,Z,.73f,.045f,green,14);
        glass.Hoop(Y*1.76f,X,Z,.32f,.065f,light,14);
        for(int j=0;j<4;j++)glass.Hoop(Y*(1.21f+j*.069f),X,Z,.329f,.045f,bronze,2);
        glass.Oval(-Z*.4f+Y*1.32f,new Vector3(.15f,.19f,.07f),C(0xbb4837),14);
        for(int j=0;j<3;j++)glass.Hoop(Y*(.53f*j-.74f),X,Z,.74f,.016f,C(0xb7fff9),14);
        var paper=C(0xffdfa7);
        scroll.Tube(-Y*1.04f,Y*1.03f,.36f,.36f,paper,24,14,false);
        scroll.Hoop(Y*1.027f,X,Z,.24f,.034f,oak,14);
        scroll.Hoop(Vector3.zero,X,Z,.37f,.04f,C(0xd63738),14);
        for(int k=0;k<6;k++){
            var p=-X*.21f+Y*(.78f-.21f*k)-Z*.36f;
            scroll.Tube(p,p+X*(k==5?.18f:.39f),.012f,.012f,oak,5,2,false);
        }
    }
    void Wreck(ForestMesh m,ForestMesh lamp){
        // Open ribs, staggered planks, a broken mast and a lamp inside
        // the stern cabin. A broad breach on the near side stays swimmable.
        Vector3 Hull(float f,float h,float side){
            float u=Sin(Mathf.PI*f);
            return X*((f-.5f)*14)+Y*(h*3.78f-1.36f+1.53f*(1-u)+f*.5f)
                +Z*(side*(.53f+2.96f*u)*(.4f+.6f*h));
        }
        for(int j=0;j<16;j++){
            float u=j/16f,v=(j+1)/16f;
            for(int side=-1;side<=1;side+=2){
                if(side==-1 && j>=6 && j<11)continue;
                var low=Hull(u,0,side);var high=Hull(u,1,side);
                m.Tube(low,high,.17f,.12f,teak,7,2,true);
                for(int k=0;k<7;k++){
                    if((j+3*k)%17==0||j>12 && k>4)continue;
                    float h=k/7f,l=h+.132f;
                    var a=Hull(u,h,side);var b=Hull(v,h,side);
                    var c=Hull(v,l,side);var d=Hull(u,l,side);
                    var color=Color.Lerp(oak,teak,m.Range(.02f,.83f));
                    m.Quad(a,b,c,d,color,2,true);m.Quad(d,c,b,a,color,2,true);
                }
            }
        }
        // Cabin faces the player. A warm light pools underneath its roof.
        m.Box(new Vector3(0,.37f,.56f),new Vector3(7.4f,.37f,4.2f),teak,2);
        m.Box(new Vector3(0,5.57f,.89f),new Vector3(6.34f,.35f,4.33f),oak,2);
        for(int k=-1;k<=1;k+=2){
            for(int j=-1;j<=1;j+=2){
                var v=X*k*2.58f+Z*(.84f+j*1.72f);
                m.Tube(v,v+Y*5.48f,.23f,.16f,teak,8,2);
            }
        }
        for(int n=0;n<9;n++)
            m.Box(new Vector3(0,.73f+n*.53f,2.81f),new Vector3(5.53f,.49f,.11f),n%2==0?teak:oak,2);
        var baseMast=X*-4.3f;
        var top=baseMast+Y*11-X*3;
        m.Tube(baseMast-Y,top,.38f,.21f,oak,9,2);
        m.Tube(top+new Vector3(-2,-2,0),top+new Vector3(3,-.8f,0),.17f,.12f,teak,8,2);
        m.StemArc(top,top-Y*5+X*5,X*5+Y*3,.047f,.062f,bronze,5,2);
        for(int i=0;i<6;i++){
            var a=top-Y*(2-.17f*i)+X*(i*.66f-1.88f);
            m.Quad(a,a+X*.58f,a+X*.66f-Y*m.Range(1,2.9f)+Z*.64f,a-Y*m.Range(.5f,2.74f)+Z*.61f,C(0xc1b99b),3);
        }
        m.Tube(Y*5.5f,Y*4.42f,.048f,.051f,bronze,6,2,false);
        lamp.Oval(Vector3.zero,new Vector3(.43f,.71f,.43f),C(0xffb035),15,12,8);
        lamp.Tube(Y*.65f,Y*1.05f,.81f,.17f,bronze,9,5,false);
        lamp.Tube(-Y*.78f,-Y*.66f,.63f,.63f,bronze,9,5,false);
        for(int j=0;j<6;j++){
            var q=Rad(j*Tau/6)*.56f;
            lamp.Tube(q-Y*.71f,q+Y*.71f,.041f,.041f,bronze,5,5,false);
        }
    }
    void Key(ForestMesh key,ForestMesh bubble){
        key.Hoop(Y*.54f,X,Y,.48f,.108f,bronze,5);
        key.Hoop(Y*.54f,X,Y,.31f,.043f,gold,14);
        key.Tube(Y*.1f,-Y*1.52f,.117f,.124f,bronze,9,5,false);
        key.Box(-Y*1.2f+X*.26f,new Vector3(.51f,.19f,.19f),bronze,5,false);
        key.Box(-Y*1.41f+X*.38f,new Vector3(.23f,.32f,.19f),gold,14,false);
        key.Oval(Y*.54f,Vector3.one*.132f,light,15);
        bubble.Oval(Vector3.zero,Vector3.one,C(0xbdfff6),13,11,8);
        bubble.Oval(new Vector3(-.37f,.51f,-.73f),Vector3.one*.15f,Color.white,14,6,4);
    }
    void Cradle(ForestMesh m,ForestMesh pearl,ForestMesh orbit){
        m.Tube(-Y,Y*.65f,2.46f,1.81f,stone,16,2,false);
        m.Hoop(Y*.63f,X,Z,1.79f,.091f,bronze,5);
        for(int j=0;j<13;j++){
            var d=Rad(j*Tau/13);
            var w=Vector3.Cross(d,Y)*.46f;
            var v=Y*1.21f+d*1.37f;
            m.Quad(Y*.44f,v-w,v+Y*(j%2==1?1.33f:.77f)+d*.51f,v+w,Color.Lerp(bud,green,.45f),14);
        }
        pearl.Oval(Vector3.zero,Vector3.one*1.03f,C(0xffedac),15,32,20);
        for(int j=0;j<28;j++){
            var q=Rad(j*2.39996f)*(1.3f+j*.033f)+Y*.7f*Sin(j*2.3f);
            orbit.Oval(q,Vector3.one*(j%5==0?.072f:.037f),light,4,6,4);
        }
    }
    void Door(ForestMesh m,ForestMesh door,ForestMesh fireflies){
        var basePoint=-Y*.41f;
        for(int j=-1;j<=1;j+=2){
            m.Box(basePoint+X*j*1.91f+Y*2.85f,new Vector3(.42f,5.7f,.68f),oak,2);
            m.Box(X*j*1.91f+Y*.42f,new Vector3(.76f,1.1f,.91f),stone,2);
        }
        m.Box(Y*5.25f,new Vector3(4.84f,.42f,.81f),teak,2);
        m.Hoop(Y*5.87f,X,Y,.71f,.16f,bronze,5);
        for(int j=0;j<7;j++)door.Box(X*(.24f+j*.475f)+Y*2.51f,new Vector3(.46f,4.97f,.25f),
            Color.Lerp(oak,teak,.5f+.41f*Cos(j*2.43f)),2,false);
        for(int j=0;j<3;j++)door.Box(X*1.68f+Y*(.63f+j*1.88f)-Z*.16f,new Vector3(3.26f,.19f,.15f),bronze,5,false);
        door.Hoop(X*2.89f+Y*2.14f-Z*.36f,X,Y,.21f,.05f,gold,14);
        for(int i=0;i<117;i++){
            var q=X*(i%2==0?1:-1)*m.Range(2.56f,7.14f)+Z*m.Range(-3,4);
            Frond(m,q-Y*.33f,Rad(i*2.4f),m.Range(3.8f,9.21f),m.Range(.22f,.52f),green,.23f);
        }
        for(int i=0;i<45;i++){
            var q=Rad(i*2.4f)*fireflies.Range(.14f,2.41f)+Y*fireflies.Range(.3f,4.4f);
            fireflies.Oval(q,Vector3.one*fireflies.Range(.03f,.09f),light,7,6,4);
        }
    }
    void ResetStory(){
        Story=new TideMoment(isle);
        previousTime=-100;voicePhase=6;answered=false;
        if(foam!=null)foreach(var f in foam)f.gameObject.SetActive(false);
        PositionStory(0);
    }
    void AdvanceStory(float t,Vector3 p){
        float dt=previousTime<0?0:Mathf.Clamp(t-previousTime,0,.12f);
        float speed=previousTime<0||dt<=0?0:Vector3.Distance(p,lastVisitor)/dt;
        lastVisitor=p;previousTime=t;
        Story.Advance(dt,Vector3.Distance(p+Y,Encounter),speed,saveProgress && Application.isPlaying);
        if(isle==TideMoment.Whale)Sing(dt);
        PositionStory(t);
    }
    void PositionStory(float t){
        Vector3 glow=anchor+Y*2.41f;
        float level=0;
        switch(isle){
            case TideMoment.Shell:
                moving.localPosition=anchor+Z*1.65f+Y*1.18f;
                moving.localRotation=Quaternion.Euler(58*Story.Opening,0,0);
                detail.localPosition=glow=anchor+Y*(1.04f+.36f*Story.Opening);
                detail.localScale=Vector3.one*Mathf.SmoothStep(.01f,1,Story.Opening);
                level=Story.Opening*.8f;
                break;
            case TideMoment.Letter:
                moving.localPosition=glow+Y*.24f*Sin(t);
                moving.localRotation=Quaternion.Euler(4,13*Sin(t*.42f),-24+6*Sin(t*.86f));
                detail.localPosition=moving.localPosition+moving.localRotation*(-Y*.24f);
                detail.localRotation=moving.localRotation;level=.28f;
                break;
            case TideMoment.Ship:
                moving.localPosition=glow=anchor+Y*3.48f;
                moving.localRotation=Quaternion.Euler(0,0,3*Sin(.97f*t));level=.91f+.074f*Sin(t*3.29f);break;
            case TideMoment.Bubbles:
                float f=Story.Rise;
                float h=Mathf.SmoothStep(0,1,f);
                glow=Vector3.Lerp(glow,new Vector3(anchor.x,-.55f,anchor.z),h)+X*.87f*Sin(f*10);
                moving.localPosition=glow;moving.localRotation=Quaternion.Euler(0,240*f,27+11*Sin(t));
                moving.localScale=Vector3.one*(1-S(.88f,1,f));level=.45f*(1-f);
                for(int j=0;j<foam.Length;j++){
                    var b=foam[j];
                    bool live=f>j*.007f && f<.99f;
                    if(b.gameObject.activeSelf!=live)b.gameObject.SetActive(live);
                    if(live){
                        float u=Mathf.Repeat(t*.38f+j*.31f,1);
                        b.localPosition=glow+Rad(j*2.4f+t*.63f)*(.46f+.5f*u)+Y*(u*3.45f-1.37f-f*1.34f);
                    }
                }
                break;
            case TideMoment.Pearl:
                moving.localPosition=detail.localPosition=glow+Y*(.29f+.22f*Sin(t*.75f));
                detail.localRotation=Quaternion.Euler(0,t*13,0);
                level=Story.Radiance;detail.localScale=Vector3.one*(.7f+level*.65f);break;
            case TideMoment.Door:
                moving.localPosition=anchor-X*1.69f;
                moving.localRotation=Quaternion.Euler(0,-29-61*Story.Opening,0);
                detail.localPosition=anchor+Z*3;detail.localRotation=Quaternion.Euler(0,7*t,0);
                glow+=Z*1.41f;level=.18f+.5f*Story.Opening;break;
        }
        var pos=Origin+glow;
        mat.SetVector("_Memory",new Vector4(pos.x,pos.y,pos.z,level));
        mat.SetColor("_MemoryColor",isle==2?C(0xffa045):isle==4?C(0xffedb9):light);
    }
}
