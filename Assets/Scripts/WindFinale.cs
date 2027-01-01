using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class WindMotes {
    // Sound starts in the plane of the answering palm. Keep each soft
    // front hollow so a second voice can be read through the first one.
    void Answer(Vector3 origin,Transform camera,float age,Color color){
        if(age<0 || age>=1.6f)return;
        var x=camera.right;var up=camera.up;
        for(int j=0;j<2;j++){
            float u=Clamp01((age-j*.196f)/(1.6f-.196f*j));
            float alpha=Min(1,u*13)*Pow(1-u,1.387f);
            if(alpha<.002f)continue;
            float r=.106f+(1-Pow(1-u,2.17f))*(2.227f-j*.384f);
            var at=origin+camera.forward*(u*.276f);
            var tint=j==0?color:Color.Lerp(color,shell,.546f);
            brush.Arc(at,x,up,r,0,Tau,.044f+u*.047f,tint,alpha,.463f*j,42);
            for(int k=0;k<9;k++){
                float a=k*Tau/9+.51f*u+j*.3f;
                var d=x*Cos(a)+up*Sin(a);
                var q=at+d*(r+.19f*Sin(a*6+u*5)*u);
                Dot(q,.074f+.042f*Sin(PI*u),tint,alpha,k%3==0?Ink.Star:Ink.Spark,a);
            }
        }
        float glow=1-SmoothStep(0,1,age/.574f);
        Dot(origin,.252f,color,glow*.53f);
        Dot(origin,.131f,color,glow,Ink.Star,.243f*age);
    }
    void DoorLight(Vector3 door,Vector3 player,float t,int first){
        if(t<0 || t>2.39f)return;
        var axis=Vector3.Cross(Y,player-door).normalized;
        if(axis.sqrMagnitude<.1f)axis=lens.right;
        var end=player+Y*.34f;
        float fade=1-RainFinale.Ease(t,1.52f,2.321f);
        for(int j=0;j<7;j++){
            float u=Clamp01((t-j*.096f)/1.093f);
            if(u<=0)continue;
            float a=Tau*j/7;
            var from=door+(axis*Cos(a)+Y*Sin(a))*.263f;
            var to=first==2?Vector3.Lerp(door-Y*.75f,end,(j+1)/7f):end+Rad(a)*.319f;
            var bend=axis*(Cos(a)*.653f)+Y*(.71f+.36f*Sin(a));
            var tone=C(RainBell.Pigment(j));
            for(int k=0;k<=15;k++){
                float v=Max(0,u-.53f*(1-k/15f));
                float f=SmoothStep(0,1,v);
                strand[k]=Vector3.Lerp(from,to,f)+bend*Sin(PI*f);
            }
            float lift=Sin(PI*u);
            brush.Stroke(strand,16,.067f,tone,light,lift*.864f,j*.163f);
            var q=strand[15];
            Dot(q,.287f,tone,.391f*fade*lift);
            Dot(q,.121f,tone,fade,u>.87f?Ink.Moth:Ink.Star,a);
        }
        if(t>=1.13f)brush.Arc(end,X,Z,.217f+1.133f*RainFinale.Ease(t,1.13f,2.171f),
            0,Tau,.053f,light,fade*RainFinale.Ease(t,1.13f,1.504f),0,38);
    }
    // Draw a true flight path from the bronze to each mapped island,
    // including the western cove. Arrival and the seven lines share a clock.
    void SevenShores(Chart chart,Vector3 tower,float t,RainStory story){
        var source=tower+Y*9;
        for(int j=0;j<7;j++){
            float reply=RainFinale.Beat(story,j);
            if(reply<0)continue;
            float age=t-reply;
            if(age<0)continue;
            var foot=(j==HiddenCove.Index?HiddenCove.Center:chart.islands[j].P)+Y*37;
            var color=C(RainBell.Pigment(j));
            float reach=RainFinale.Ease(age,0,1.19f);
            var side=Vector3.Cross(Y,foot-source).normalized;
            float fade=1-.67f*RainFinale.Ease(age,1.56f,4.67f);
            for(int k=0;k<=51;k++){
                float u=reach*k/51;
                strand[k]=Vector3.Lerp(source,foot,u)+Sin(u*PI)*
                    (Y*(89+8*j)+side*(32+14*Sin(Tau*u+j)));
                if((k+2*j)%4==0){
                    var bead=strand[k]+side*Sin(k*.67f+t*2.18f)*11.46f;
                    Dot(bead,7.51f,color,reach*fade*(.61f+.28f*Cos(t*5-k*.271f)),Ink.Spark,k);
                }
            }
            float power=SmoothStep(0,1,age*6);
            brush.Stroke(strand,52,11.48f,color,color,power*fade,j*.24f);
            float flight=power*(1-RainFinale.Ease(age,1.18f,1.46f));
            Dot(strand[51],31.26f,color,flight*.836f);
            Dot(strand[51],22.64f,color,flight,Ink.Star,age*1.15f);
            if(age<1.19f)continue;
            float ring=RainFinale.Ease(age,1.19f,2.76f);
            float lift=RainFinale.Ease(age,1.19f,3.38f);
            float weight=RainFinale.Ease(age,1.19f,1.464f);
            float span=Max(46,(j==HiddenCove.Index?HiddenCove.Size:chart.islands[j].s)*.594f);
            var root=foot+Y*3;
            brush.Arc(root,X,Z,6+ring*span,0,Tau,7.93f,color,weight*(.958f-.2f*ring),j*.135f,49);
            for(int k=0;k<7;k++){
                float a=Tau*k/7+t*.243f;
                var node=root+Rad(a)*(6+ring*span);
                Dot(node,10.62f,color,weight,Ink.Star,a);
            }
            for(int n=0;n<2;n++){
                for(int k=0;k<=29;k++){
                    float u=k/29f*lift;
                    float a=j+u*Tau*1.27f+t*.842f+n*PI;
                    var axis=Rad(a);
                    var pos=root+Y*(u*157)+axis*(7+Sin(PI*u)*14);
                    strand[k]=pos;
                    if(k%6==2)Dot(pos+axis*9,7.62f,color,weight*lift,Ink.Spark,u);
                }
                brush.Stroke(strand,30,n==0?8.947f:5.19f,color,n==0?shell:color,
                    weight*lift*(n==0?.961f:.674f),j*.11f+n*.481f);
            }
            ReplayStroke(story,j,root+Y*63,span*.81f,(age-1.19f)*.52f);
            Dot(root,47.8f,color,.627f*weight);
            Dot(root,24.7f,color,.911f*weight,Ink.Star,-age*.186f);
        }
        Dot(source,56,light,.576f);
        Dot(source,28,shell,.91f,Ink.Star);
    }
    void Skyfall(Meadow world,Vector3 p,Transform camera,float t,RainStory story,Spirit player){
        int ending=story.Ending;
        if(RainFinale.Overhead(t)){
            SevenShores(world.chart,RainRitual.Bell(Vector3.zero),t,story);
            return;
        }
        if(t<RainFinale.Wide){
            var striker=RainRitual.Bell(p)+Y*2.18f;
            for(int j=0;j<7;j++){
                if(!story.Free(j))continue;
                float u=RainFinale.Ease(t,RainFinale.Bronze+j*.31f,3.84f+j*.31f);
                if(u<=0)continue;
                var color=C(RainBell.Pigment(j));
                float fade=SmoothStep(0,1,u*12);
                for(int k=0;k<=46;k++){
                    float f=u*k/46;
                    float a=Tau*j/7+1.74f*f+t*.15f;
                    float r=1+f*f*18;
                    var q=striker+Rad(a)*r+Y*(f*16+Sin(f*PI)*2);
                    strand[k]=q;
                    if(k%3==2)Dot(q+Rad(a+PI*.5f)*(.136f+.62f*f)*Cos(t*3+k),
                        .19f+u*.139f,color,fade,k%2==0?Ink.Star:Ink.Spark,.36f*k);
                }
                brush.Stroke(strand,47,.241f,color,shell,fade*.918f,j/7f);
                Dot(strand[46],.641f,color,fade,Ink.Star,u);
            }
            float shock=RainFinale.Ease(t,RainFinale.Bronze,4.42f);
            float alpha=(1-shock)*Min(1,shock*18);
            for(int j=0;j<3;j++){
                var y=(Z+Y*((j-1)*.103f)).normalized;
                brush.Arc(striker,X,y,1+(33-3*j)*shock,0,Tau,.261f,j==1?light:pale,alpha,j/3f,72);
            }
            return;
        }
        // One or two real palms receive the first drops before the shower.
        for(int j=0;j<ending;j++){
            var hand=player!=null?player.Palm(1-j)+Y*.045f:
                p+Y*1.22f+camera.right*(j==0?.39f:-.39f)-camera.forward*.18f;
            float hit=RainFinale.Drop+j*.38f;
            float u=RainFinale.Ease(t,hit-1.8f,hit);
            var q=hand+Y*(1-u)*2.1f+camera.right*((1-u)*.08f*Sin(t*6+j));
            var color=j==0?light:pale;
            float show=1-RainFinale.Ease(t,hit,hit+.28f);
            Dot(q,.278f,color,show*.398f);
            Dot(q,.104f,color,show,Ink.Drop,.091f*Sin(t*4));
            if(t>=hit)Answer(hand,camera,t-hit,color);
        }
        float rain=RainFinale.Ease(t,RainFinale.Shower,18.93f)-RainFinale.Ease(t,20.6f,RainFinale.Duration);
        if(rain<=0)return;
        for(int k=0;k<428;k++){
            float u=Repeat(t*(.71f+.25f*Repeat(k*.62f,1))+k*.381966f,1);
            var q=p+Rad(k*2.4f)*(1.62f+Repeat(k*.417f,1)*8)+Y*(7-u*12)+camera.right*(.45f*u);
            Dot(q,.22f+.21f*Repeat(k*.37f,1),k%7==0?light:pale,.59f*Sin(PI*u)*rain,Ink.Rain);
        }
        for(int k=0;k<19;k++){
            float u=Repeat(t*1.73f+k*.381966f,1);
            var q=p+Rad(k*2.4f)*(.81f+Repeat(k*.24f,1)*2.361f)+Y*.072f;
            brush.Arc(q,X,Z,.034f+u*.283f,0,Tau,.016f,pale,.794f*rain*(1-u),0,12);
            if(u<.563f)Dot(q+Y*(.147f*Sin(PI*u/.563f)),.046f,pale,rain*(1-u),Ink.Drop);
        }
    }
}
