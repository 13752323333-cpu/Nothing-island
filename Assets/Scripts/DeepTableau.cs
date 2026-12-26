using UnityEngine;
using static ForestMesh;

// Everything here is in local metres around the encounter. The lit path,
// ruin and the separate through-cave continue beyond it.
public sealed partial class DeepSea {
    static readonly Color oak=C(0x864d36),teak=C(0xc88752),bronze=C(0xd09852),gold=C(0xffce71);
    Vector3 anchor,lastVisitor;
    Transform moving,detail,unfolded,setting;
    float unroll;
    Transform[] foam;
    AudioSource voice,answer;
    AudioClip whaleCall;
    Font letterInk;
    Material glass;
    float reply;
    float previousTime,voicePhase;
    public TideMoment Story {get;private set;}
    public Vector3 Encounter=>isle==TideMoment.Whale?animals[0].position:
        isle==TideMoment.Bubbles?moving.position:
        Origin+anchor+(isle==TideMoment.Ship?keel*(Y*3.48f):Y*(isle==6?2.1f:isle==0?1.27f:2.41f));
    public bool TouchStory(Vector3 player){
        if(!Active || !Story.InReach || Vector3.Distance(Encounter,player+Y)>14)return false;
        if(EchoWindow)WelcomeAnswer();
        return Story.Touch();
    }
    ForestMesh BuildStory(){
        moving=detail=unfolded=setting=null;foam=null;letterLine=null;

        // The path rises towards the spring. Rest each prop on its own bed.
        var m=new ForestMesh(1160+isle).TrackHulls().InCurrent(blades,anchor);
        var a=new ForestMesh(1334+isle);
        var b=new ForestMesh(1780+isle);
        switch(isle){
            case TideMoment.Shell:
                RelicWork.Scallop(m,false);RelicWork.Scallop(a,true);
                b.Oval(Vector3.zero,Vector3.one*.49f,C(0xffe5be),RelicWork.Moon,32,20);
                break;
            case TideMoment.Letter:
                letterInk=RelicWork.Hand();
                var skin=new ForestMesh(1335);
                RelicWork.Letter(a,b,m,skin,letterInk);
                mat.SetTexture("_InkSheet",letterInk.material.mainTexture);
                var fastening=LetterEye;
                a.SeaRing(fastening,X,Y,.084f,.023f,bronze,RelicWork.Copper,20,6);
                a.Oval(fastening-X*.074f,new Vector3(.056f,.072f,.052f),teak,RelicWork.Braid,10,6);
                letterLine=new MooringLine(root,mat,RelicWork.Braid,C(0xb78954),.029f,.158f);
                moving=Add(a,"潮息");
                var bottle=AddGlass(skin,false);
                bottle.SetParent(moving,false);
                unfolded=Add(m,"蜡印里 · 那半行字");
                break;
            case TideMoment.Ship:Wreck(m,a);m.SetKeel(keel);break;
            case TideMoment.Bubbles:
                RelicWork.CrescentKey(a,b);
                RelicWork.LastDrop(m);
                unfolded=Add(m,"追着钥匙的墨雨");
                break;
            case TideMoment.Pearl:RelicWork.MoonWell(m,a,b);break;
            case TideMoment.Whale:MakeVoice();return null;
            case TideMoment.Door:Door(m,a,b);break;
        }
        if(isle!=TideMoment.Letter && isle!=TideMoment.Bubbles){
            m.SolidSkin(0,isle==TideMoment.Door?ForestMesh.Skin.Prop:ForestMesh.Skin.Structure);
            setting=Add(m,TideMoment.Titles[isle],true);
            setting.localPosition=anchor;
        }
        if(isle==TideMoment.Shell)a.SolidSkin(0,ForestMesh.Skin.Structure,.104f);
        if(!moving)moving=Add(a,"潮息",isle==TideMoment.Shell);
        moving.localPosition=anchor;
        if(isle!=TideMoment.Ship){
            if(isle==TideMoment.Pearl)b.SolidSkin(0,ForestMesh.Skin.Structure,.051f);
            detail=isle==TideMoment.Bubbles?AddGlass(b,true):Add(b,"余光",isle==TideMoment.Pearl);
            detail.localPosition=anchor;
        }
        if(isle==TideMoment.Bubbles){
            foam=new Transform[21];
            for(int j=0;j<foam.Length;j++){
                foam[j]=j==0?detail:Object.Instantiate(detail,root);
                foam[j].localScale=Vector3.one*(.12f+.24f*(.5f+.5f*Sin(j*7.13f)));
                foam[j].gameObject.SetActive(false);
            }
        }
        return isle==TideMoment.Letter || isle==TideMoment.Bubbles?null:m;
    }
    Transform AddGlass(ForestMesh shell,bool bubble){
        glass=new Material(Resources.Load<Shader>("TideGlass"));
        glass.SetColor("_Mist",mist);glass.SetFloat("_Bubble",bubble?1:0);
        var lens=Add(shell,bubble?"气泡":"琉璃瓶身");
        lens.GetComponent<Renderer>().sharedMaterial=glass;
        return lens;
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
        // Anchor the old forestay on the last surviving bow rib. The
        // catenary hangs behind the roof, out of the opening for the diver.
        var stem=Hull(15/16f,1,1);
        var eye=stem+Y*1.38f;
        m.Tube(Hull(15/16f,.41f,1),stem,.194f,.161f,oak,8,2);
        m.Tube(stem,eye+Y*.214f,.16f,.116f,teak,8,2);
        for(int k=-2;k<=2;k++)m.SeaRing(eye+Y*(k*.054f),X,Z,.132f,.028f,
            k==0?bronze:C(0x917552),RelicWork.Braid,12,5);
        Cable(m,top,eye,-Y*1.06f+Z*.32f,.045f,C(0xa0885c),RelicWork.Braid,26);
        for(int i=0;i<6;i++){
            var a=top-Y*(2-.17f*i)+X*(i*.66f-1.88f);
            m.Quad(a,a+X*.58f,a+X*.66f-Y*m.Range(1,2.9f)+Z*.64f,a-Y*m.Range(.5f,2.74f)+Z*.61f,C(0xc1b99b),3);
        }
        m.Tube(Y*5.47f,Y*5.31f,.236f,.163f,teak,10,2,false);
        m.Tube(Y*5.31f,Y*4.98f,.048f,.051f,bronze,7,RelicWork.Copper,false);
        m.SeaRing(Y*4.936f,Y,Z,.119f,.035f,bronze,RelicWork.Copper,24,6);
        RelicWork.Lantern(lamp,Vector3.zero,1);
    }
    void Door(ForestMesh m,ForestMesh door,ForestMesh fireflies){
        RelicWork.ReedGate(m,door);
        RelicWork.RainShelter(m,shelter-anchor);
        for(int i=0;i<94;i++){
            float x=(i%2==0?1:-1)*m.Range(2.85f,8.64f);
            float z=m.Range(-3.42f,4);
            var q=Bottom(anchor.x+x,anchor.z+z)-anchor;
            float fringe=Mathf.InverseLerp(2.85f,6.52f,Mathf.Abs(x));
            float h=m.Range(.86f,2.16f)+fringe*m.Range(1.87f,4.16f);
            Frond(m,q-Y*.156f,Rad(i*2.4f),h,m.Range(.119f,.269f),Color.Lerp(green,light,.13f*i%1),.38f);
            if(i%7==0)Coral(m,q,new Vector3(m.Range(-.32f,.32f),m.Range(.411f,.781f),.16f),.087f,3);
        }
        for(int i=0;i<45;i++){
            var q=Rad(i*2.4f)*fireflies.Range(.14f,2.41f)+Y*fireflies.Range(.3f,4.4f);
            fireflies.Oval(q,Vector3.one*fireflies.Range(.03f,.09f),light,7,6,4);
        }
    }
    void ResetStory(){
        Story=new TideMoment(isle);
        partner=null;
        if(isle==TideMoment.Bubbles)moving.gameObject.SetActive(true);
        unroll=reply=0;
        previousTime=-100;voicePhase=6;answered=false;joining=-1;
        if(isle==TideMoment.Whale){
            companion.gameObject.SetActive(false);
            adultBody.Reset();
        }
        if(foam!=null)foreach(var f in foam)f.gameObject.SetActive(false);
        PositionStory(0);
        afloat?.Reset();halo?.Reset();
        if(letterLine!=null)TieLetter(Arrival(isle),-1);
        DriftLights(0,-1,Arrival(isle));
    }
    void AdvanceStory(float t,Vector3 p){
        float dt=previousTime<0?0:Mathf.Clamp(t-previousTime,0,.12f);
        float speed=previousTime<0||dt<=0?0:Vector3.Distance(p,lastVisitor)/dt;
        lastVisitor=p;previousTime=t;
        Story.Advance(dt,Vector3.Distance(p+Y,Encounter),speed,saveProgress && Application.isPlaying,gate);
        if(Story.Answered)reply=Mathf.MoveTowards(reply,1,dt*.84f);
        if(isle==TideMoment.Letter)unroll=Mathf.MoveTowards(unroll,Story.Reading?1:0,dt*1.55f);
        if(isle==TideMoment.Whale){Sing(dt);FollowSong(t,dt);}
        PositionStory(t);
        MoveFittings(dt);
        DriftLights(t,dt,p);
    }
    void PositionStory(float t){
        Vector3 glow=anchor+Y*2.41f;
        float level=0;
        if(glass)glass.SetFloat("_T",t);
        switch(isle){
            case TideMoment.Shell:
                moving.localPosition=anchor+Z*1.65f+Y*1.18f;
                moving.localRotation=Lid(Story.Opening);
                detail.localPosition=glow=anchor+Y*(1.04f+.36f*Story.Opening);
                detail.localScale=Vector3.one*Mathf.SmoothStep(.01f,1,Story.Opening);
                level=Story.Opening*.8f;
                break;
            case TideMoment.Letter:
                float open=Mathf.SmoothStep(0,1,unroll);
                moving.localPosition=glow+Y*.18f*Sin(t)-X*(.58f*open)-Z*.28f;
                moving.localRotation=Quaternion.Euler(4,13*Sin(t*.42f),-24+6*Sin(t*.86f)+17*open);
                detail.localPosition=moving.localPosition+moving.localRotation*(-Y*.24f);
                detail.localRotation=moving.localRotation;
                unfolded.gameObject.SetActive(open>.001f);
                unfolded.localPosition=moving.localPosition+X*.58f+Y*.19f-Z*.65f;
                unfolded.localRotation=Quaternion.Euler(6,14*Sin(t*.52f),4*Sin(t*.61f));
                unfolded.localScale=new Vector3(.01f+open,.14f+.86f*open,open);
                level=.28f+.31f*open;
                break;
            case TideMoment.Ship:
                glow=anchor+keel*(Y*3.48f);
                moving.localRotation=Quaternion.Euler(0,0,2.8f*Sin(.97f*t)+8*Sin(8*reply)*(1-reply));
                moving.localPosition=glow+keel*(Y*1.379f)-moving.localRotation*(Y*1.379f);
                level=.14f+.83f*reply+.064f*Sin(t*3.29f);break;
            case TideMoment.Bubbles:
                float f=Story.Rise;
                float h=Mathf.SmoothStep(0,1,f);
                glow=Vector3.Lerp(glow,new Vector3(anchor.x,-.55f,anchor.z),h)+X*.87f*Sin(f*10);
                float recoil=TideResponseCamera.Knock((f-.28f)*14);
                // At rest the tip sits in the eye of the lock. Turn in
                // the socket before lifting free with the escaping water.
                float free=S(.013f,.084f,f);
                float twist=S(0,.042f,f);
                var inserted=Quaternion.Euler(-3,-11+49*twist,3+1.36f*Sin(t));
                var seat=anchor+Y*.186f+inserted*(Y*1.649f);
                glow=Vector3.Lerp(seat,glow,free);
                moving.localPosition=glow+X*(.083f*recoil);
                moving.localRotation=Quaternion.Slerp(inserted,Quaternion.Euler(8*recoil,240*f,27+11*Sin(t)+18*recoil),free);
                moving.localScale=Vector3.one*Mathf.Max(.018f,1-S(.88f,1,f));level=.45f*(1-f);
                float chase=S(.017f,.16f,f)*(1-S(.953f,1,f));
                unfolded.gameObject.SetActive(chase>0);
                unfolded.localPosition=glow+X*(.943f*Sin(f*18)*chase)-Y*(1.632f+.349f*Sin(f*26))-Z*.52f;
                unfolded.localScale=Vector3.one*chase;
                for(int j=0;j<foam.Length;j++){
                    var b=foam[j];
                    bool trickle=j<4 && f<.057f;
                    bool live=trickle || (f>j*.007f && f<.99f);
                    if(b.gameObject.activeSelf!=live)b.gameObject.SetActive(live);
                    if(live){
                        float u=Mathf.Repeat(t*.38f+j*.31f,1);
                        var stream=glow+Rad(j*2.4f+t*.63f)*(.46f+.5f*u)+Y*(u*3.45f-1.37f-f*1.34f);
                        float first=trickle?1-S(0,.057f,f):0;
                        float size=.12f+.24f*(.5f+.5f*Sin(j*7.13f));
                        b.localScale=Vector3.one*Mathf.Lerp(size,.059f*Sin(Mathf.PI*u),first);
                        b.localPosition=Vector3.Lerp(stream,anchor+Y*(.33f+u*2.21f)+
                            Rad(j*2.4f+.36f*t)*(.19f+.48f*u),first);
                    }
                }
                break;
            case TideMoment.Pearl:
                float wake=Mathf.SmoothStep(0,1,reply);
                moving.localPosition=detail.localPosition=glow+Y*(.345f+.113f*Sin(t*.75f)+.186f*wake);
                moving.localScale=Vector3.one*(.98f+.039f*Sin(t*1.32f)+.068f*wake);
                detail.localRotation=Quaternion.Euler(3*Sin(t*.42f),21*Sin(t*.37f),
                    (Story.Days%7+wake)*(360f/7)+12*Sin(t*.49f));
                level=Story.Radiance+.34f*wake;
                detail.localScale=Vector3.one*(1+.15f*Sin(Mathf.PI*reply));break;
            case TideMoment.Door:
                moving.localPosition=anchor-X*1.69f;
                moving.localRotation=LeafTurn(Story.Opening);
                detail.localPosition=anchor+Z*3;detail.localRotation=Quaternion.Euler(0,7*t,0);
                glow+=Z*1.41f;level=.18f+.5f*Story.Opening;break;
        }
        var pos=Origin+glow;
        mat.SetVector("_Memory",new Vector4(pos.x,pos.y,pos.z,level));
        mat.SetColor("_MemoryColor",isle==2?C(0xffa045):isle==4?C(0xffedb9):light);
    }
}
