using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

// Read the posed mesh and its own local clock. The light cannot open a
// shell, make a reply on the diver's behalf or change the calendar.
public sealed partial class DeepSea {
    internal Vector3 CallPoint {get;private set;}
    internal float CallAge=>previousTime-echo;
    internal float AnswerLevel=>reply;
    internal bool ReadingPage=>Active && Isle==TideMoment.Letter && (Story.Reading || unroll>.01f);
    internal float PaperWidth=>unroll;
    internal float Breath=>voicePhase;
    internal float JoinedFor=>joining;
    internal Vector3 PearlLight=>detail.position;
    internal Vector3 TideLight=>moving.position;
    internal Vector3 BorderPoint(float x,float y)=>unfolded.TransformPoint(new Vector3(x,y,-.077f));
    internal Vector3 Mouth(bool calf){
        var singer=calf?companion:animals[0];
        return singer.TransformPoint(new Vector3(0,.159f,2.56f));
    }
}

internal sealed partial class WindMotes {
    void Currents(DeepSea ocean,float t){
        var scene=ocean.Story;
        var p=ocean.Encounter;
        var tint=C(RainBell.Pigment(scene.Id));
        // The visible wave starts at the original bell position, even when
        // its owner swims away. Light dies away before the distant fog wall.
        if(ocean.CallAge>=0 && ocean.CallAge<2.32f){
            var from=ocean.CallPoint+Y*.947f;
            float age=ocean.CallAge/2.32f;
            for(int i=0;i<2;i++){
                float u=Clamp01(age*(1.136f-.136f*i)-.118f*i);
                float life=Min(1,u*16)*(1-u);
                float r=.264f+u*14.312f;
                brush.Arc(from,X,(Z+Y*(i==0?.209f:-.372f)).normalized,r,
                    0,Tau,.081f+u*.087f,i==0?pale:tint,life,t*.035f+i*.57f,68);
                for(int k=0;k<23;k++){
                    var q=from+Rad(k*2.4f)*r+Y*(u*1.371f*Cos(k+t));
                    Dot(q,.122f+.13f*u,i==0?pale:tint,life,k%3==1?Ink.Bubble:Ink.Spark,k);
                }
            }
        }
        bool whale=scene.Id==TideMoment.Whale;
        float distance=Vector3.Distance(p,lens.position);
        float near=1-InverseLerp(whale?24:12,whale?36:23,distance);
        if(near<.004f)return;
        switch(scene.Id){
            case TideMoment.Shell:{
                float f=scene.Opening;
                float listen=scene.Listening;
                var at=ocean.PearlLight;
                // A quiet breath collects around the lip as the visitor
                // holds still. When the shell opens the beads rise instead.
                for(int j=0;j<2;j++){
                    float a=PI*j-.36f+t*.317f;
                    brush.Arc(at-Y*.417f,X,Z,2.16f-.658f*listen,a,PI*.947f*listen,
                        .041f,pale,near*.871f*(1-f),a,27);
                    brush.Arc(at,X,(Z+Y*(j==0?.283f:-.463f)).normalized,
                        .622f+.206f*f,a,1.731f,.031f,j==0?light:pale,f*near,a,19);
                }
                for(int j=0;j<37;j++){
                    float u=Repeat(t*(.224f+.09f*Repeat(j*.763f,1))+j*.381966f,1);
                    float a=j*2.4f+t*.453f;
                    var q=at+Rad(a+.21f*Sin(t+j))*(1.426f+.35f*Cos(j)-f*(.638f-.626f*u));
                    q+=Y*(-.462f+u*(.537f+f*3.08f));
                    float fade=near*(.19f+.459f*listen+.251f*f)*Sin(PI*u);
                    Dot(q,.089f+.067f*Repeat(j*.918f,1),j%3==0?light:tint,fade,
                        j%3==0?Ink.Star:Ink.Bubble,.17f*j);
                }
                Dot(at,.948f,tint,.246f*f*near);
                break;
            }
            case TideMoment.Letter:{
                float reveal=ocean.PaperWidth;
                var bottle=ocean.TideLight;
                for(int i=0;i<13;i++){
                    float f=Repeat(t*.237f+i*.438f,1);
                    var q=bottle+X*(-.971f+.267f*Sin(4*f+i))+Y*(f*3.86f-1.47f)+Z*.22f*Sin(i);
                    Dot(q,.051f+.057f*Repeat(.718f*i,1),pale,near*.79f*Sin(PI*f),Ink.Bubble);
                }
                if(reveal<.003f)break;
                // Follow the wooden rollers. No marks on the writing.
                for(int j=-1;j<=1;j+=2){
                    float y=j*1.037f;
                    var from=ocean.BorderPoint(-.043f,y);
                    var to=ocean.BorderPoint(2.226f,y);
                    Ray(from,to,Y*(.113f*j),.027f,tint,light,.828f*reveal*near,j*.23f);
                    for(int i=0;i<9;i++){
                        float u=Repeat(i*.11111f+t*.292f,1);
                        var q=Vector3.Lerp(from,to,u)+Y*(.121f*j*Sin(u*PI));
                        Dot(q,.057f,i%2==0?light:pale,.791f*near*reveal*Sin(PI*u),Ink.Spark,.31f*i);
                    }
                    Dot(to,.157f,light,reveal*near,Ink.Star,.29f*j);
                }
                break;
            }
            case TideMoment.Ship:{
                var flame=ocean.TideLight;
                float lit=ocean.AnswerLevel;
                var ember=C(0xff7829);
                for(int j=0;j<3;j++){
                    float a=t*.872f+Tau*j/3;
                    var start=flame+Rad(a)*.227f;
                    var end=flame+Y*(1.363f+lit*.975f)+Rad(a+2.71f)*.382f;
                    Ray(start,end,Rad(a+1.6f)*.55f,.059f,ember,light,lit*.773f*near,a,19);
                }
                for(int i=0;i<32;i++){
                    float f=Repeat(t*.367f+i*.618034f,1);
                    float a=2.4f*i+.926f*t+f;
                    var q=flame+Rad(a)*(.287f+f*.381f)+Y*(f*(1.202f+1.425f*lit)-.371f);
                    Dot(q,.047f+.083f*Repeat(i*.77f,1),i%2==0?light:ember,
                        (.41f+.556f*lit)*Sin(PI*f)*near,i%3==0?Ink.Bubble:Ink.Spark,.31f*Sin(i+t));
                }
                Dot(flame,1.182f,ember,(.24f+.323f*lit)*near);
                break;
            }
            case TideMoment.Bubbles:{
                float f=scene.Rise;
                float lift=RainFinale.Ease(f,.011f,.093f)*(1-RainFinale.Ease(f,.82f,.992f));
                for(int j=0;j<3;j++){
                    float a=j*Tau/3+t*.79f;
                    for(int i=0;i<=25;i++){
                        float u=i/25f;
                        var pos=p+Rad(a-u*3.631f)*(.443f+u*.573f)-Y*(.632f+2.291f*u);
                        strand[i]=pos;
                        if(i%4==1)Dot(pos,.054f+.052f*u,j==0?light:pale,lift*(1-u)*near,Ink.Bubble);
                    }
                    brush.Stroke(strand,26,.041f,j==0?light:tint,pale,lift*near*.72f,a);
                }
                // Match the two real knocks on the shaft, including pauses.
                for(int j=0;j<2;j++){
                    float u=Clamp01(((f-.28f)*14-j*.92f)*.83f);
                    brush.Arc(p,lens.right,lens.up,.324f+u*1.651f,0,Tau,
                        .073f,j==0?light:pale,near*Sin(PI*u),0,41);
                }
                break;
            }
            case TideMoment.Pearl:{
                float pulse=Sin(PI*ocean.AnswerLevel);
                float energy=near*(.42f+.41f*scene.Radiance+.17f*ocean.AnswerLevel);
                var at=ocean.TideLight;
                for(int i=0;i<7;i++){
                    // Seven days on the dial. No synthetic days are counted.
                    float a=(scene.Days%7+i)*Tau/7+t*.317f;
                    var q=at+Rad(a)*(1.821f+.481f*pulse)+Y*(.615f*Sin(2*a+t*.471f));
                    var col=C(RainBell.Pigment(i));
                    Dot(q,.324f,col,energy*.456f);
                    Dot(q,.166f+.066f*Cos(t+i),col,energy,Ink.Star,.278f);
                    Ray(q,q-Y*1.173f,Rad(a+1.57f)*.311f,.038f,col,light,energy*.834f,a);
                    if(pulse>0)Ray(at,q,Y*.371f,.064f,tint,col,near*pulse,a);
                }
                break;
            }
            case TideMoment.Whale:{
                if(!scene.Echoing && !ocean.Duet)break;
                var from=ocean.Mouth(false);
                var calf=ocean.Duet?ocean.Mouth(true):from;
                for(int i=0;i<2;i++){
                    if(i==1 && !ocean.Duet)break;
                    var mouth=i==0?from:calf;
                    var hue=i==0?pale:C(0xb986ff);
                    float wait=i==0?1:RainFinale.Ease(ocean.JoinedFor,0,1.54f);
                    for(int j=0;j<3;j++){
                        float v=(ocean.Breath-i*1.15f-.362f*j)/3.02f;
                        if(v<=0 || v>=1)continue;
                        float show=near*wait*Sin(v*PI);
                        float r=(.651f+v*4.27f)*(i==0?1:.743f);
                        brush.Arc(mouth,lens.right,lens.up,r,0,Tau,.088f,hue,show*.875f,j*.17f,41);
                        for(int k=0;k<7;k++){
                            float a=Tau*k/7-t*.639f;
                            var n=lens.right*Cos(a)+lens.up*Sin(a);
                            Dot(mouth+n*r,.192f,hue,show,Ink.Spark,a);
                        }
                    }
                }
                if(ocean.Duet){
                    float paired=RainFinale.Ease(ocean.JoinedFor,.32f,2.86f)*near;
                    var bow=Y*3.19f;
                    Ray(from,calf,bow,.129f,pale,tint,paired*.808f,t*.12f,37);
                    for(int i=0;i<26;i++){
                        float u=Repeat(t*.22f+i*.381966f,1);
                        var q=Vector3.Lerp(from,calf,u)+bow*Sin(u*PI)+Y*(.217f*Sin(t+i));
                        Dot(q,.203f,i%2==0?pale:tint,paired*Sin(PI*u),i%4==0?Ink.Star:Ink.Bubble);
                    }
                }
                break;
            }
            case TideMoment.Door:{
                float f=scene.Opening;
                var start=p+Z*2.78f;
                for(int j=0;j<39;j++){
                    float v=Repeat(.219f*t+j*.61803f,1);
                    float a=j*2.4f+t*.69f;
                    var q=start+(X*Cos(a)+Y*Sin(a))*(.427f+v*1.316f);
                    q-=Z*v*(2.64f+2.068f*f);
                    q+=Y*(v*v*1.344f);
                    Dot(q,.124f+.083f*Sin(j),j%3==0?light:pale,near*f*Sin(PI*v),
                        j%3==0?Ink.Moth:Ink.Spark,.461f*Sin(a));
                }
                for(int k=-1;k<=1;k+=2){
                    var a=start+X*(.46f*k);
                    Ray(a,p+X*(1.65f*k)-Z*2.21f+Y*.813f,Y*(k*1.19f),
                        .072f,light,pale,.641f*f*near,k,27);
                }
                break;
            }
        }
    }
}
