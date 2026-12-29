using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Echo=InkEchoes.Echo;
using Mark=WispCanvas.Ink;

internal sealed partial class InkPainter {
    static readonly Color abyss=C(0x163eaa),floe=C(0xacffff),storm=C(0x47288c),arc=C(0xe0caff);
    void IceGarden(Vector3 p,Vector3 x,Vector3 f,float u,float a){
        float radius=.37f+Rise(u)*3.12f;
        Cloud(p+Up*.061f,East*radius,North*radius,blue,ice,.83f*a,u,3,Finish.Wash);
        for(int j=0;j<12;j++){
            float b=Circle*j/12+.22f;
            float seed=Noise(j);
            var ray=Polar(x,f,b);var tangent=Polar(x,f,b+PI*.5f);
            // The crystals erupt from fixed footings, never sliding
            // across the ground. Short ones face the camera.
            float v=Clamp01((u-.23f*seed)*1.31f);
            float lift=Rise(Clamp01(v*2.6f))*(1-.52f*SmoothStep(0,1,(v-.67f)*3));
            if(lift<.01f)continue;
            float scale=(.89f+.3f*seed)*(j%2==0?1.1f:.68f)*
                Lerp(.53f,1.24f,InverseLerp(-1,.35f,Vector3.Dot(ray,f)));
            float h=scale*lift;
            var root=p+ray*(1.56f+.93f*seed)-Up*.26f;
            var tip=root+(Up*1.84f+ray*(.61f+seed*.3f)-tangent*.13f)*h;
            float weight=Envelope(v,.055f,.57f);
            Jewel(root,tip,.33f*h,abyss,floe,weight,b,.69f);
            for(int k=-1;k<=1;k+=2){
                var d=tangent*k;
                var foot=root+d*(.23f*scale)+ray*(.11f*scale);
                var spear=(Up*(.79f+.35f*Noise(j+k+3))+d*.39f+ray*.33f)*h;
                Jewel(foot,foot+spear,.225f*h,blue,ice,weight,b*.3f+k,.55f,5);
            }
            Cloud(root+Up*.41f,right*.69f*scale,up*.42f*scale,blue,floe,.68f*weight,v,b);
            if(Room(3))Flash(tip,.21f*h,ice,weight,b);
            for(int k=0;k<2;k++){
                float z=Noise(k+17*j);
                var at=root+(Up*(.34f+v*(3.9f+z)-v*v*2.23f)+tangent*(z-.5f)*1.32f+ray*v)*scale;
                var d=Polar(tangent,Up,4*v+j)*(.088f+.096f*z);
                Jewel(at-d,at+d,.07f,sea,floe,weight,k,.47f,4);
            }
        }
    }
    // The cage surrounds the frozen target while leaving its face and
    // attack tell clear. Its base stays attached to the hovering spirit.
    void Rime(Vector3 at,float cold,int seed){
        if(!SolidRoom(120))return;
        float w=Clamp01(cold*3);
        for(int i=0;i<8;i++){
            float b=i*Circle/8+seed;
            var d=Rad(b);
            float facing=InverseLerp(-1,1,Vector3.Dot(d,Plane(at-eye)));
            var root=at+d*.68f-Up*.92f;
            var spear=d*.37f+Up*(.48f+facing*1.19f+.4f*Noise(i+7));
            Jewel(root,root+spear*w,.232f*w,abyss,ice,.89f*w,b,.62f,6);
        }
    }

    void StormHead(Vector3 point,Vector3 dir,float age){
        if(!SolidRoom(245))return;
        var root=point-dir*Min(5.6f,age*29);
        for(int k=0;k<7;k++){
            var d=Rad(k*Circle/7);
            Cloud(root+d*1.03f+Up*(.31f*Noise(k)-.68f),right*1.34f,up,.9f*violet,storm,.73f,age,k);
        }
        for(int i=0;i<4;i++){
            var b=point-dir*(.59f*i);
            var a=b-dir*1.36f;
            Jewel(a,b,.281f,arc,white,.94f,i,.58f);
            Cloud(b,right*.82f,up*.96f,violet,arc,.68f,age,i,Finish.Wash);
        }
        if(Room(3))Flash(point,.98f,arc,1,age*6);
    }
    void ChargeStorm(Vector3 hand,Vector3 x,Vector3 f,float u,float a){
        var p=hand+f*.6f;
        float v=Rise(u);
        Cloud(p+Up*.15f,right*1.44f,up*1.31f,storm,violet,.42f*a,u,4,Finish.Wash);
        for(int j=0;j<3;j++){
            float angle=Circle*j/3+v*2.47f;
            var d=Polar(x,Up,angle);
            var tangent=Polar(x,Up,angle+PI*.5f);
            var orb=p+d*(.32f+v*.67f)+Up*.28f;
            var wing=(d+tangent*.54f)*.23f;
            Jewel(orb-wing,orb+wing,.141f,storm,arc,a,j,.59f);
            Fold(orb,-d*.67f+tangent*.88f+f*.29f,d*.176f,d*.32f,arc,violet,a,j);
        }
    }
    // The branch points are deterministic. Thickness collapses after
    // each pulse while the halo and the plume cool more slowly.
    void Stormfall(Vector3 at,float u,float a){
        float flash=1-.34f*SmoothStep(0,1,u*6)+.37f*Exp(-950*(u-.34f)*(u-.34f));
        float r=Rise(Clamp01(u*4));
        var origin=at+Up*4.88f;
        for(int j=0;j<8;j++){
            var d=Rad(j*Circle/8);
            var head=origin+d*(.43f+r*1.19f)+Up*(Noise(j)*.48f-u);
            Cloud(head,right*1.04f,up*.86f,violet,C(0x26205f),a*.74f,u,j);
            var foot=at+d*(.33f+r*(.47f+.64f*Noise(j+21)))+Up*(u*.52f-.48f);
            Cloud(foot,right*.61f,up*.62f,storm,C(0xe397ff),.64f*a,u,13+j);
            var mid=foot+Up*(u*(4.21f-u*3))+d*.11f;
            var shard=Polar(d,Up,u*6.71f+j)*.26f;
            Jewel(mid-shard,mid+shard,.111f,storm,arc,a,j,.36f,4);
        }
        Cloud(at,right*(2.11f*r),up*(1.96f*r),storm,violet,.9f*a,u,2,Finish.Wash);
        Cloud(at-Up*.37f,East*(3*r),North*(3*r),violet,arc,a,u,7,Finish.Wash);
        int tick=FloorToInt(u*6);
        float power=flash*(1-.43f*u);
        var old=origin;
        var dir=Across(at-eye);
        for(int k=1;k<=11;k++){
            float f=k/11f;
            var next=Vector3.Lerp(origin,at,f)+(dir*(Noise(k*7+tick)-.5f)*1.37f+Rad(k*3.71f)*.32f)*Sin(f*PI);
            var d=next-old;
            float width=(.136f+.14f*Noise(k+tick))*power;
            var pad=dir*width;
            Face(old-pad,old+pad,next+pad,next-pad,storm,blue,a,Finish.Silk,u,k);
            Jewel(old-d*.31f,next+d*.24f,width*.91f,arc,white,a,k,.42f,4);
            Cloud(next,right*(width*4.5f),up*.72f,violet,arc,a*.78f,u,k,Finish.Wash);
            if(k==4 || k==6 || k==8){
                float sign=k==6?1:-1;
                var point=next+dir*(sign*(.71f+.48f*Noise(k)))-Up*.81f;
                if(Room(54))Lightning(next,point,u,.86f*a);
                Jewel(next,point,.124f*power,violet,arc,a*.83f,k,.32f,4);
            }
            if(Room(3) && k%3==0)Flash(next,width*2.87f,arc,a,k);
            old=next;
        }
        if(Room(56))Lightning(origin,at,u,Min(1,a*flash));
        if(Room(3))Flash(at,1.7f*power,arc,a,u*1.99f);
    }

    static readonly Color trench=C(0x0f48ae),lagoon=C(0x07dcd3);
    static readonly float[] Spine={.134f,.19f,.266f,.41f,.586f,.73f,.81f,.86f,.85f,.78f,.61f,.41f,.05f};
    static readonly float[] BreakerHeight={0,.05f,.21f,.47f,.69f,.87f,.964f,1,.94f,.79f,.57f};
    static readonly float[] BreakerBend={-.82f,-.35f,-.11f,.023f,.12f,.26f,.46f,.72f,.99f,1.13f,1.1f};

    void Surf(Vector3 root,Vector3 x,Vector3 f,float u,float a){
        float v=Rise(u);
        Vector3 prior=default;
        var center=root+f*(u*7.22f+.35f);
        Cloud(center,East*(1.68f+2.03f*v),North*3.13f,abyss,lagoon,a,u,5,Finish.Wash);
        // The two travelling sheets face away from the player. The thin
        // edge overtakes the base and rolls underneath the foam.
        for(int s=-1;s<=1;s+=2){
            var side=x*s;
            const int count=23;
            for(int i=0;i<=count;i++){
                float h=i/(float)count;
                float envelope=Sin(h*PI);
                float height=Max(0,envelope)*(.97f+.67f*Sin(u*PI))*(.86f+.22f*Cos(15*h+u*5));
                float z=1.9f*v-h*4.46f+.336f*Sin(7*h+4*u);
                var origin=center+side*(.3f+v*(1.14f+1.04f*Sin(PI*h)-h*.83f))+f*z-Up*(.37f+.16f*h);
                Vector3 prev=origin;
                for(int k=0;k<=10;k++){
                    float y=k*.1f;
                    var top=origin+Up*(BreakerHeight[k]*height)+
                        (side+f*.31f)*BreakerBend[k]*(.6f*height+.21f);
                    if(i>0 && k>0){
                        var lo=Color.Lerp(abyss,lagoon,(k-1)*.132f);var hi=Color.Lerp(abyss,lagoon,y*1.32f);
                        Face(prior,prev,top,nodes[k],lo,hi,a,Finish.Water,u,2+s,(i-1f)/count,h,y-.1f,y);
                    }
                    prior=nodes[k];nodes[k]=prev=top;
                }
                if(i%3!=1 || height<.14f)continue;
                var foam=nodes[7];
                float size=.21f+height*.15f;
                Cloud(foam,right*size,up*size*.87f,ice,floe,a*.78f,u,i);
                var spray=foam+side*(.21f+Noise(i)*.76f)+Up*(.19f+.63f*Noise(i+3));
                Pearl(spray,East*.061f,Up*.103f,North*.059f,sea,white,a,5,3);
            }
        }
        // Arc through the spray, pitch down, and let the flukes trail
        // the spine instead of rotating a rigid silhouette.
        var p=center+Up*(Sin(u*PI)*2.68f-.41f)+x*(.68f-.62f*Cos(u*PI));
        var nose=(f+x*(.42f+.32f*Sin(u*PI))+Up*(.94f*Cos(u*PI))).normalized;
        x=Across(nose);
        var yAxis=Vector3.Cross(nose,x);
        var tail=p;
        for(int i=0;i<Spine.Length;i++){
            float t=i/12f;
            var mid=p+nose*(t*4.16f-2.39f)+yAxis*(.62f*Sin(7.4f*u-2.7f*t)*(1-t)*(1-t));
            if(i==0)tail=mid;
            float width=Spine[i];
            Vector3 prev=default;
            for(int j=0;j<=16;j++){
                float q=j/16f;
                var d=Polar(x,yAxis*.78f,q*Circle);
                var next=mid+d*width;
                if(j>0 && i>0){
                    Color from=j>=10 && j<=15?C(0x6fc9f9):j<=8?trench:lagoon;
                    Color to=j>=10 && j<=15?ice:j<=8?Color.Lerp(trench,lagoon,t*.91f):ice;
                    Face(prior,nodes[j],next,prev,from,to,a,Finish.Skin,u,2,(j-1)/16f,q,t-1f/12,t);
                }
                prior=nodes[j];nodes[j]=prev=next;
            }
        }
        for(int j=-1;j<=1;j+=2){
            var side=x*j;
            var fluke=side*1.21f-nose*.61f-yAxis*(.39f*Sin(u*8));
            Fold(tail,fluke,nose*.42f,yAxis*.24f+side*.12f,trench,ice,a,j,Finish.Skin,8);
            var fin=p+nose*.48f+side*.58f;
            Fold(fin,side*1.15f-nose*1.27f-yAxis*.64f,nose*.46f+side*.164f,-yAxis*.23f,blue,lagoon,a,j,Finish.Skin,8);
            var eyeAt=p+nose*.99f+side*.81f;
            Pearl(eyeAt,side*.073f,yAxis*.102f,nose*.157f,indigo,C(0x121433),a,7,4,Finish.Skin);
            if(Room(3))Flash(eyeAt+side*.09f,.157f,honey,a);
            for(int k=0;k<4;k++){
                var dot=p-nose*(k*.28f)+side*(.77f-.092f*k)+yAxis*.24f;
                if(Room(1))Stamp(dot,.087f,ice,a,Mark.Star,k);
            }
        }
        Fold(p+yAxis*.45f,nose*-.69f+yAxis*.61f,nose*.29f,-nose*.12f,trench,lagoon,a,2,Finish.Skin);
    }
}
