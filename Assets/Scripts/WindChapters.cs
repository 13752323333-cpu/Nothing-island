using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class WindMotes {
    // Gold is the first footfall, jade the delayed companion. Shape and
    // elevation are preserved on the seabed and in the answering bell.
    void LiveStroke(Vector3 site,WindTrace stroke,float t){
        var root=site+Y*.47f;
        var gold=root+stroke.Start;
        brush.Arc(gold,X,Z,.67f+.07f*Sin(t*3),0,Tau,.064f,light,.96f);
        Dot(gold+Y*.16f,.26f,light,.96f,Ink.Star,t*.4f);
        // Place alternating leaves by distance, not by frame number. When
        // the player stops, a clump of overlapping marks would hide Feng.
        var last=gold;
        int leaves=0;
        for(int k=0;k<=64;k++){
            float f=k/64f;
            var at=root+stroke.Sample(f);
            strand[k]=at+Y*(.058f*Sin(f*Tau*2-t*4));
            var d=at-last;
            if(d.sqrMagnitude<.1024f)continue;
            var side=Vector3.Cross(Y,d).normalized;
            float sign=(leaves++&1)==0?1:-1;
            if(side.sqrMagnitude<.5f)side=lens.right;
            var leaf=at+side*(sign*.24f)+Y*(.09f+.08f*Sin(t*3-k));
            Dot(leaf,.17f,sign>0?light:pale,1,Ink.Leaf,.64f*sign);
            Dot(leaf,.24f,sign>0?light:pale,.32f);
            last=at;
        }
        brush.Stroke(strand,65,.175f,light,pale,.56f);
        brush.Stroke(strand,65,.062f,shell,Color.white,1);
        var echo=root+stroke.Echo;
        Dot(echo+Y*.53f,.51f,pale,.51f);
        brush.Arc(echo,X,Z,.46f,t*1.57f,1.61f*PI,.052f,pale,.93f);
    }
    void ReplayStroke(RainStory story,int island,Vector3 center,float size,float phase,bool inWater=false){
        var shape=story.Imprint(island);
        if(shape==null)return;
        Color tint=C(RainBell.Pigment(island));
        float u=Repeat(phase,1);
        if(inWater){
            // Float on the near side of the relic, clear of the shell lid.
            // Project the same two axes as the journal seal into its bubble.
            float range=Vector3.Distance(lens.position,center);
            center+=Vector3.ClampMagnitude(lens.position-center,Min(3.4f,range*.38f));
            center-=lens.right*Min(2.2f,range*.27f);
            var offset=center-lens.position;
            float depth=Vector3.Dot(offset,lens.forward);
            if(depth<.75f)return;
            // Looking down on the shell sends its hinge to the top of the
            // frame. Float the print lower so it stays clear of the lid.
            float high=Vector3.Dot(offset,lens.up);
            center-=lens.up*Max(0,high-depth*.105f);
            size=Min(size,depth*.156f);
            Dot(center,size*1.24f,C(0x11435c),.52f,Ink.Eclipse);
            Dot(center,size*1.24f,tint,.83f,Ink.Bubble);
            brush.Arc(center,lens.right,lens.up,size*1.12f,phase,1.75f*PI,size*.034f,pale,.88f);
        }
        for(int k=0;k<shape.Length;k++){
            var v=shape[k];
            if(inWater)v=lens.right*v.x+lens.up*(island==3?v.y:v.z);
            else if(island==3 && size>10)v=new Vector3(v.x,0,v.y);
            strand[k]=center+v*size;
        }
        int n=shape.Length-1;
        brush.Stroke(strand,shape.Length,size*(inWater?.072f:.043f),tint,light,inWater?1:.84f);
        int head=Min(n-1,(int)(u*n));
        var at=Vector3.Lerp(strand[head],strand[head+1],u*n-head);
        Dot(center,size*.098f,light,.98f,Ink.Star,phase);
        Dot(at,size*.19f,tint,.56f);
        Dot(at,size*.105f,shell,.95f,Ink.Moth,Sin(phase*Tau));
    }
    readonly float[] floor=new float[64];
    int threshold=-1;
    Vector3 floorAnchor;
    void Border(Meadow world,Vector3 p,float radius,float elapsed,Color tint){
        // A threshold has a gameplay radius. Keep the marks at that radius
        // on slopes and bends instead of burying a flat circle in the hill.
        bool sample=threshold!=RoundToInt(radius*10) || (floorAnchor-p).sqrMagnitude>.18f;
        if(sample){threshold=RoundToInt(radius*10);floorAnchor=p;}
        for(int j=0;j<floor.Length;j++){
            float a=Tau*j/floor.Length;
            var q=p+Rad(a)*radius;
            if(sample){
                float y=world.pools.FlightFloor(q);
                floor[j]=y< -78?p.y:y;
            }
            q.y=floor[j]+.283f+.086f*Sin(3*a+elapsed*2);
            strand[j]=q;
            if(j%4==0){
                float t=Repeat(elapsed*.569f+j*.07261f,1);
                Dot(q+Y*.74f*t,.137f,tint,Sin(PI*t),j%8==0?Ink.Star:Ink.Spark,a*.5f);
            }
        }
        strand[floor.Length]=strand[0];
        brush.Stroke(strand,floor.Length+1,.068f,tint,tint,.877f,.5f,true,true);
    }
    void TraceScene(Meadow world,ShoreKin kin,ShoreVisit scene,Vector3 player,float t,Spirit actor){
        int i=scene.Site;
        var p=kin.Sites[i];
        var actorHand=actor!=null?actor.Palm(1)+Y*.083f:player+Y*1.2f;
        var subject=kin.Subject(i);
        var front=kin.Front(i).normalized;
        var side=Vector3.Cross(Y,front);
        float f=scene.Progress;
        float age=scene.Age;
        Color color=C(RainBell.Pigment(kin.Island));
        if(scene.Chapter<0){
            // The optional encounters are living things, flowers or crafted
            // objects. They respond to waiting, offering or ringing twice.
            switch(i%3){
                case 0:
                    for(int k=0;k<9;k++){
                        float a=t*.927f+k*2.4f;
                        float u=Repeat(.41f*t+.61803f*k,1);
                        var q=subject+Rad(a)*(.711f-.31f*f)+Y*(u*.813f-.27f);
                        Dot(q,.14f,k%2==0?color:light,(.34f+.66f*f)*Sin(PI*u),
                            i==3?Ink.Feather:i==6?Ink.Leaf:Ink.Moth,Sin(a)*.54f);
                    }
                    brush.Arc(p+Y*.19f,X,Z,1.06f,t*.24f,Tau*f,.054f,light,.86f,0,38);
                    break;
                case 1:
                    var end=subject+Y*.21f;
                    for(int k=0;k<3;k++){
                        var bow=side*(.326f*Sin(k*2.4f+t))+Y*(.279f+.157f*Cos(k*2.4f+t));
                        Ray(actorHand,end,bow,.045f,pale,color,.452f+.39f*f,k*.24f);
                        float u=Repeat(t*.89f+k*.364f,1);
                        var q=Vector3.Lerp(actorHand,end,u)+bow*Sin(PI*u);
                        Dot(q,.128f,light,Sin(PI*u),Ink.Drop,u*PI);
                    }
                    Blossom(end,f*.548f,t,color,.493f*f);
                    break;
                default:
                    var center=subject+front*.16f;
                    float echo=Repeat(t*(scene.Reply?1.281f:.729f),1);
                    brush.Arc(center,side,Y,.25f+echo*.712f,-2*echo,Tau,.041f,color,(1-echo)*.786f);
                    Dot(center+Y*.563f,.262f,light,.44f+.467f*f,Ink.Chord,.33f*Sin(t*3));
                    if(scene.Reply)Ray(center,actorHand,Y*.45f,.063f,light,color,.661f);
                    break;
            }
            return;
        }
        if(scene.Drawing)LiveStroke(p,scene.Trace,t);
        switch(scene.Chapter){
            case 0:{
                // Curl up next to the hare. When the choice becomes available,
                // one light remains at its feet, the other leaves for home.
                var at=p+Y*.241f;
                float r=1.72f-.711f*f;
                brush.Arc(at,X,Z,r,t*.43f,Tau*Max(.09f,f),.062f,light,.884f,0,42);
                for(int k=0;k<12;k++){
                    float u=Repeat(t*.26f+k*.618034f,1);
                    var q=p+Rad(Tau*k/12+t*.41f)*(r+.175f*Sin(u*PI))+Y*(.362f+.95f*u);
                    Dot(q,.124f,k%3==0?pale:shell,Sin(PI*u)*(.46f+.46f*f),
                        k%3==0?Ink.Feather:Ink.Spark,.72f*Sin(t+k));
                }
                if(scene.Choosing){
                    Dot(at+front*.626f,.317f,light,.99f,Ink.Star);
                    var along=Rad(.76f);
                    var start=at+along*.9f;
                    Ray(start,at+along*3.77f,Y*.372f,.091f,color,pale,.926f);
                    for(int k=0;k<5;k++){
                        float u=Repeat(t*.319f+k*.2f,1);
                        Dot(start+along*(u*2.87f)+Y*(.54f*Sin(PI*u)),.172f,pale,Sin(PI*u),Ink.Moth);
                    }
                }
                break;
            }
            case 1:{
                // Gold handwriting never draws the last line. The quill
                // lifts from the page exactly when the player can let go.
                var surface=p+front*.073f+Y*1.839f;
                for(int k=0;k<3;k++){
                    float reach=Clamp01(f*3-k);
                    if(reach<=0)continue;
                    for(int j=0;j<=32;j++){
                        float u=j*reach/32;
                        float curl=Sin(Tau*4*u+k)+.336f*Sin(Tau*9*u);
                        strand[j]=surface+side*((u-.5f)*(k==2?1.03f:1.803f)-(k==2?.384f:0))+
                            Y*(.062f*curl-.207f*k)+front*(.271f+.036f*Cos(28*u));
                    }
                    brush.Stroke(strand,33,.037f,light,shell,.96f,.386f*k);
                    if(reach<1 || k==2){
                        var end=strand[32]+Y*(scene.Reply?.214f+.067f*Sin(t*3):.119f);
                        Dot(end,.296f,shell,.997f,Ink.Feather,-.438f);
                        Dot(strand[32],.128f,light,.696f,Ink.Star,t*.71f);
                    }
                }
                if(scene.Reply)for(int j=1;j<4;j++)Dot(strand[32]+side*(j*.14f),.058f,light,.89f,Ink.Spark);
                break;
            }
            case 2:{
                Border(world,p+scene.Trace.Start,2.6f,age,light);
                var lamp=subject+Y*.276f;
                Dot(lamp,.784f,light,.374f+.219f*Sin(age*3));
                for(int k=0;k<7;k++){
                    float u=Repeat(age*.43f+k*.37f,1);
                    var q=lamp+Rad(k*2.399f+u)*(.153f+u*.368f)+Y*(u*(1.13f+1.16f*f));
                    Ray(lamp,q,side*(.236f*Sin(t+k)),.054f,C(0xff883b),light,Sin(PI*u)*.674f);
                    Dot(q,.131f,light,Sin(PI*u),Ink.Spark,Sin(t+k));
                }
                break;
            }
            case 3:{
                var flower=kin.Falling;
                float glow=Clamp01(age*3.2f);
                for(int k=0;k<2;k++){
                    float a=t*1.47f+k*PI;
                    var bow=Rad(a)*(.361f*(1-f));
                    Ray(flower,actorHand,bow,.032f+.017f*Sin(t+k),color,light,glow*.718f,k*.37f);
                    brush.Arc(flower,X,Z,.273f+.136f*(1-f),a,PI*.781f,.026f,color,.618f*glow,k*.42f,18);
                }
                Dot(flower,.451f,C(0xff97ac),.473f*glow);
                for(int k=0;k<12;k++){
                    float u=Repeat(age*.59f+k*.618f,1);
                    var v=Rad(k*2.4f+u*3.2f)*(.139f+u*.42f);
                    Dot(flower+v+Y*(.342f-u*.624f),.061f+.032f*Cos(k),k%2==0?color:shell,
                        glow*.822f*Sin(PI*u),Ink.Petal,t+k,.75f+.24f*Sin(k*1.72f+t*3));
                }
                if(f>.73f)Answer(actorHand,lens,(f-.73f)*3.57f,color);
                break;
            }
            case 4:{
                float r=2.6f;
                var dir=player-p;dir.y=0;
                if(dir.sqrMagnitude<.01f)dir=front;
                dir.Normalize();
                for(int k=0;k<7;k++){
                    float u=Repeat(t*.419f+k/7f,1);
                    float s=scene.Reply?1-u:u;
                    var q=subject+dir*(s*r)+Y*(.826f*Sin(PI*s));
                    Dot(q,.142f,shell,Sin(PI*u),k%2==0?Ink.Seed:Ink.Star,Sin(t+k)*.45f);
                }
                Dot(subject,.471f,light,.412f);
                if(scene.Reply)Dot(subject+Y*.453f,.231f,pale,.882f,Ink.Moth);
                break;
            }
            case 5:{
                // A breath, two calls and an empty space for the third.
                var beak=subject+front*.327f+Y*.15f;
                if(scene.Beat==0 && age<1.55f){
                    for(int j=0;j<7;j++){
                        var q=beak+Rad(Tau*j/7)*(.451f*(1-f))*(1-.63f*age);
                        Dot(q,.082f,color,.689f,Ink.Seed);
                    }
                }
                for(int k=0;k<scene.Beat;k++){
                    float u=Clamp01((age-(k==0?.53f:1.55f))/1.32f);
                    var q=beak+Y*(.31f+.639f*u)+side*(k==0?-.297f:.297f);
                    Dot(q,.227f,k==0?color:light,.947f-.471f*u,Ink.Chord,(k*2-1)*.173f);
                    brush.Arc(beak,side,Y,.168f+u*1.362f,t*.6f,Tau,.068f,k==0?color:pale,1-u);
                    for(int j=0;j<6;j++){
                        var v=Rad(Tau*j/6+u)*(u*.84f);
                        Dot(beak+v+Y*(u*.86f),.117f,pale,.861f*Sin(PI*u),Ink.Feather,Sin(t+j));
                    }
                }
                if(scene.Reply){
                    float u=Repeat((age-1.55f)*.83f,1);
                    var q=Vector3.Lerp(beak,actorHand,u)+Y*(.586f*Sin(PI*u));
                    Ray(beak,actorHand,Y*.586f,.057f,color,light,.514f);
                    Dot(q,.203f,light,Sin(PI*u),Ink.Chord);
                }
                break;
            }
            case 6:{
                // The two halves come to rest. Leave the face out of the
                // ribbon and let the scene go quiet when the eyes close.
                var seat=p+Y*1.09f;
                for(int j=-1;j<=1;j+=2){
                    var bow=side*(j*(1-f)*.48f)+Y*((1-f)*.817f);
                    Ray(seat,actorHand,bow,.053f,pale,light,.863f*(1-f),j*.33f);
                    float u=Repeat(age*.43f+j*.261f,1);
                    var q=Vector3.Lerp(seat,actorHand,u)+bow*Sin(PI*u);
                    Dot(q,.165f,pale,Sin(PI*u)*(1-f),Ink.Feather,u*1.1f);
                }
                brush.Arc(seat,X,Z,.694f*(1-f),age,Tau,.046f,shell,1-f);
                break;
            }
        }
    }
}
