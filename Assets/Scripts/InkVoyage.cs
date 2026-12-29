using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Mark=WispCanvas.Ink;
using Echo=InkEchoes.Echo;

internal sealed partial class InkPainter {
    void Second(Echo e,bool guest){
        float u=e.Phase,a=Envelope(u),v=Rise(u);
        var f=Plane(e.axis);var side=Across(f);
        var hand=e.at;
        var root=hand-Up*.86f+f*.62f;
        switch(e.sign){
            case Thunder:
                for(int j=0;j<3;j++){
                    float b=j*Circle/3+u*2.2f;
                    var end=hand+Rad(b)*1.54f+Up*(.26f+2.57f*v);
                    Lightning(hand,end,u,a*.88f);
                    Flash(end,.361f,violet,a);
                }
                Stamp(hand+Up*.55f,.77f,violet,.75f*a,Mark.Scroll,u*1.5f);
                break;
            case Crane:
                for(int j=-1;j<=1;j++){
                    var axis=(f+side*(j*.74f)).normalized;
                    var bird=hand+axis*(.32f+u*4.83f)+side*j*Sin(PI*u)*.76f+Up*(v*(1.4f+.71f*Abs(j))-u*u*.71f);
                    var back=Vector3.Lerp(hand,bird,.37f);
                    Beam(back,bird,Up*.51f,.086f,honey,white,a,16);
                    if(guest)Bird(bird,axis,Across(axis),Up,.79f,u+j*.35f,a);
                    else Stamp(bird,.233f,white,a,Mark.Feather,1.43f*j+u*3);
                }
                Rainfall(hand,u,white,Mark.Feather,18,.117f,2.49f,1.07f,1.03f);
                break;
            case Tide:
                var keel=root+f*(u*7.28f)+Up*(Sin(PI*u)*2.44f-.45f);
                var nose=(f+Up*(1.43f*Cos(u*PI))).normalized;
                Whale(keel,nose,side,Vector3.Cross(nose,side),a,u);
                for(int s=-1;s<=1;s+=2){
                    var dir=side*s;
                    var baseAt=root+f*(.23f+u*7.4f);
                    for(int j=0;j<3;j++){
                        var curve=baseAt+dir*(.53f+v*(1.35f+.41f*j))-f*(j*.54f);
                        var crest=curve+Up*(.39f+.54f*Sin(u*PI));
                        Sweep(crest,dir,Up,.96f,-1.48f,4.54f,.19f,blue,ice,a,-.63f,-.21f,20);
                    }
                    Rainfall(baseAt+dir*1.13f,u,ice,Mark.Drop,21,.16f,1.66f,3.26f);
                }
                break;
            case Dream:
                for(int k=0;k<9;k++){
                    float b=Circle*k/9+u*3.2f;
                    var dir=Rad(b);
                    var moth=hand+dir*(.28f+v*2.35f)+Up*(.48f+v*.36f+.42f*Sin(k*1.18f+u*6));
                    Beam(hand+dir*v,moth,Rad(b+PI*.5f)*.41f,.056f,indigo,pink,a*.72f,10);
                    Stamp(moth,.47f,k%2==0?blush:violet,a,Mark.Moth,.39f*Sin(b*3.41f));
                    Stamp(moth,.59f,pink,.49f*a);
                }
                Rainfall(root,u,blush,Mark.Star,36,.163f,2.45f,3.59f,2.1f);
                break;
            case InkSigns.Ember:
                Wings(hand+f*.39f,side,Up,f,u,sun,honey);
                Rainfall(root,u,honey,Mark.Feather,36,.164f,1.96f,3.3f,2.16f);
                break;
            case Comet:
                for(int j=0;j<5;j++){
                    float b=Circle*j/5+.2f+u*.38f;
                    var origin=hand+f*2.72f+Up*2.86f;
                    var point=origin+Polar(side,Up,b)*1.89f;
                    var to=origin+Polar(side,Up,b+Circle*.4f)*1.89f;
                    Beam(point,to,f*.11f,.039f,ice,violet,a,12);
                    Flash(point,.4f,ice,a,b);
                    if(!guest)continue;
                    float fall=Clamp01((u-j*.071f)*1.78f);
                    var tip=point+f*(fall*3.73f)-Up*(fall*fall*3.41f);
                    Beam(point,tip,side*Sin(b)*.47f,.123f,blue,ice,a,16);
                    Flash(tip,.37f,white,a);
                }
                Rainfall(hand,u,violet,Mark.Spark,27,.133f,2.36f,3.71f,2.61f);
                break;
            case Bamboo:
                for(int k=0;k<7;k++){
                    float b=Circle*k/7;
                    var baseAt=root+Rad(b)*1.4f;
                    var axis=(Up+Rad(b)*.16f).normalized;
                    float height=(1.53f+Noise(k)*1.18f)*v;
                    var edge=Rad(b+PI*.5f);
                    for(int j=0;j<3;j++){
                        var p=baseAt+axis*height*(j/3f);
                        var next=p+axis*height/3;
                        Beam(p,next,Vector3.zero,.098f,jade,mint,a*.92f,5);
                        Ring(next,East,North,.109f,.026f,honey,a,8);
                        int s=j%2==0?1:-1;
                        Petal(next,(axis*.48f+edge*(s*.57f))*v,Up*.16f,(edge-axis*s)*.084f,
                            jade,white,a,b,5);
                    }
                }
                Rainfall(root,u,jade,Mark.Leaf,21,.18f,1.66f,2.68f,1.44f);
                break;
        }
    }
    void Lightning(Vector3 cloud,Vector3 ground,float phase,float a){
        if((cloud-ground).sqrMagnitude<.01f)return;
        int tick=FloorToInt(phase*7);
        for(int i=0;i<=15;i++){
            float f=i/15f;
            var noise=right*(Noise(i+tick*21)-.5f)+up*(Noise(i*3+9)-.5f);
            nodes[i]=Vector3.Lerp(cloud,ground,f)+noise*(.79f*Sin(f*PI));
        }
        pen.Stroke(nodes,16,.16f,indigo,violet,.91f*a,tick);
        pen.Stroke(nodes,16,.054f,ice,white,a,tick);
        var top=nodes[5];var mid=nodes[9];
        Beam(top,top+right*.91f-Up,up*.26f,.043f,white,violet,a*.8f,5);
        Beam(mid,mid-right*.79f-Up*.41f,-up*.24f,.046f,ice,violet,a*.84f,5);
    }
    void Bird(Vector3 p,Vector3 f,Vector3 x,Vector3 y,float size,float age,float a){
        f*=size;x*=size;y*=size;
        var head=p+f*.67f+y*.27f;
        var wing=y*(.17f+.56f*Sin(age*13));
        for(int j=-1;j<=1;j+=2){
            var axis=x*j;
            Petal(p,axis*.96f-f*.42f+wing,axis*.04f+y*.19f,f*.279f,honey,white,a,2,4);
            Petal(p,axis*.71f-f*.59f+wing*.78f,y*.13f,f*.153f,white,blush,.9f*a,1,4);
        }
        Petal(p-f*.67f,f*1.02f,y*.051f,y*.145f,blush,white,a,1,4);
        Beam(p,head,-y*.062f,.082f*size,honey,white,a,6);
        Beam(head,head+f*.26f-y*.088f,Vector3.zero,.052f*size,sun,honey,a,4);
        Stamp(head,size*.121f,white,a);
    }

    // Spiralling fins follow the change in pitch. The flukes lag the torso.
    void Whale(Vector3 p,Vector3 f,Vector3 x,Vector3 y,float a,float u){
        var tail=p-f*1.49f+y*(.29f*Sin(8*u));
        var head=p+f*1.27f;
        Petal(tail,head-tail,y*.11f,x*.57f,blue,ice,a,0,14);
        Petal(tail,head-tail,y*.08f,y*.49f,indigo,mint,a,.5f,14);
        for(int j=-1;j<=1;j+=2){
            var edge=x*j;
            var fin=p+f*.36f+edge*.33f;
            var end=tail+edge*.74f-f*.42f-y*(.17f+.23f*Sin(8*u));
            Petal(tail,end-tail,edge*.09f+y*.14f,f*.23f,blue,ice,a,1,8);
            Petal(fin,edge*.88f-f*.73f-y*.45f,-y*.16f,f*.24f,sea,white,a,1,8);
            var side=p+edge*.46f;
            Beam(side-f*1.04f,head,edge*.14f+y*.09f,.17f,blue,sea,a,12);
            for(int k=0;k<3;k++){
                var q=head-edge*.04f-y*.076f;
                Beam(q,p-y*.32f+edge*(.26f-k*.065f),edge*.23f-y*.13f,.034f,white,mint,.93f*a,13);
            }
            Flash(head-f*.51f+edge*.41f+y*.053f,.135f,honey,a);
        }
        Petal(p-f*.51f+y*.31f,y*.43f-f*.32f,f*.05f,f*.2f,blue,mint,a,0,6);
        Stamp(p,1.41f,sea,.47f*a,Mark.Fog);
    }
    void Boon(Vector3 center,InkBlessings status,InkDuel fight){
        if(status.fire>0){
            float a=Min(1,status.fire*3);
            for(int i=0;i<2;i++){
                float b=time*4+i*PI;
                Sweep(center,East,North,.87f,b,2.45f,.08f,sun,honey,a,.13f,.28f,14);
                Flash(center+Rad(b+2.45f)+Up*.28f,.22f,honey,a);
            }
        }
        if(status.leaves>0){
            for(int i=0;i<status.leaves;i++){
                float b=time*1.42f+i*Circle/status.leaves;
                var point=center+Rad(b)*1.17f-Up*.17f;
                var axis=Rad(b+PI*.5f);
                Petal(point,Up*.51f+axis*.39f,Up*.13f,(axis-Up)*.132f,jade,white,Clamp01(status.screen*3),b);
                Stamp(point,.31f,jade,.69f);
            }
        }
        if(status.dream>0 && fight==null)
            for(int j=0;j<3;j++)Stamp(center+Rad(time*2+j*2.09f)*1.25f+Up*.69f,.26f,
                blush,Clamp01(status.dream*3),Mark.Moth,Sin(time+j));
        if(fight==null)return;
        for(int k=0;k<fight.Petals;k++){
            var offset=Rad(k*Circle/fight.Arts.Petals-time*.77f);
            var at=center+offset*.79f-Up*.38f;
            Stamp(at,fight.Ready?.206f:.137f,honey,.86f,Mark.Petal,time+k);
            if(fight.Ready)Stamp(at,.36f,honey,.45f);
        }
    }
    void Enemy(InkDuel fight){
        for(int k=0;k<fight.Count;k++){
            var shade=fight.Foes[k];
            if(shade.Hearts==0 || !Visible(shade.Position,3))continue;
            var at=shade.Position;
            if(fight.Retry<=0)Omen(fight,k);
            if(fight.Frost>0){
                Cold(at,fight.Frost,1.26f);
                for(int i=0;i<7;i++){
                    var n=Rad(i*Circle/7);
                    var root=at+n*.81f-Up*.84f;
                    Petal(root,Up*(.96f+.51f*Noise(i))+n*.36f,n*.08f,
                        Rad(i*Circle/7+PI*.5f)*.22f,blue,ice,.72f*Clamp01(fight.Frost*3),i,5);
                }
            }
            if(fight.blessings.dream>0){
                for(int j=0;j<5;j++){
                    var q=at+Rad(time*2+Circle*j/5)*1.25f+Up*(.51f*Sin(2*time+j)+.4f);
                    Stamp(q,.33f,j%2==0?pink:violet,Min(1,fight.blessings.dream*3),Mark.Moth,.6f*Sin(j+time*3));
                }
            }
        }
        foreach(var shot in fight.Sparks){
            if(shot.Life<=0 || !Visible(shot.At,3))continue;
            if(!shot.Friendly){
                if(fight.Frost>0)Cold(shot.At,fight.Frost,.42f);
                continue;
            }
            if(!Room(85))break;
            int power=shot.Heavy?Min(7,shot.Power+2):shot.Power>=2?3:1;
            Bolt(shot.At,shot.Velocity,shot.Lotus?InkManual.Bloom:shot.Sign,power,
                Max(0,(shot.Returned?3:4.5f)-shot.Life));
        }
    }
}
