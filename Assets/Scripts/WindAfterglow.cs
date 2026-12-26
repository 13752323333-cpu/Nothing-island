using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class WindMotes {
    static Ink Memory(int id)=>id switch{
        0=>Ink.Bubble,1=>Ink.Scroll,2=>Ink.Spark,3=>Ink.Petal,4=>Ink.Seed,5=>Ink.Feather,_=>Ink.Moth
    };
    void Blossom(Vector3 at,float size,float age,Color hue,float opacity){
        if(size<.035f || opacity<.01f)return;
        for(int j=0;j<7;j++){
            float a=Tau*j/7+age*.182f;
            var d=Rad(a);
            var tangent=Rad(a+PI*.5f);
            var v=d*size+Y*(size*(.487f+.177f*Sin(1.7f*age+j)));
            v=Quaternion.AngleAxis(22,Rad(.26f*age))*v;
            var bow=(Y*.124f+tangent*.134f)*size;
            brush.Lobe(at,v,bow,tangent*(size*.246f),C(0xffb01b),hue,opacity,a,12);
            Dot(at+v,.068f*size,shell,opacity,Ink.Star,.27f*a);
        }
        Dot(at,.341f*size,hue,opacity*.59f);
        Dot(at,.121f*size,shell,opacity,Ink.Star,-age*.2f);
    }
    void Burst(Vector3 at,int island,float seconds,bool wide){
        float u=seconds/(wide?6:2.6f);
        if(u<0 || u>=1)return;
        var color=C(RainBell.Pigment(island));
        var memory=Memory(island);
        if(island==4)color=C(0xff9a37);
        if(island==5)color=C(0x9c61ed);
        float beat=RainFinale.Ease(u,0,.19f)*(1-RainFinale.Ease(u,.27f,.78f));
        float spread=wide?3.46f:1;
        float ribbons=wide?1-.653f*RainFinale.Ease(u,.11f,.38f):1;
        var core=at+Y*(wide?2.391f:1.16f);
        float ripple=1-Pow(1-u,4);
        float release=SmoothStep(0,1,u*5.82f)*(1-SmoothStep(0,1,(u-.21f)*2.77f));
        // First the old soot comes back into the centre, then the light
        // escapes along seven curved streams. A second wave follows below.
        for(int j=0;j<7;j++){
            float a=j*Tau/7;
            var d=Rad(a);
            var side=Rad(a+PI*.5f);
            float pulse=Clamp01((u-.012f*j)*1.461f);
            float reach=1-Pow(1-pulse,3);
            if(pulse==0 || pulse==1)continue;
            float alpha=Sin(PI*pulse)*ribbons;
            for(int k=0;k<=19;k++){
                float f=k/19f;
                float v=reach*(.16f+.84f*f);
                float r=(1.731f+.832f*Sin(5.36f*j))*v;
                var pos=Rad(a+v*1.718f+pulse*.47f)*r;
                pos+=Y*((1.863f+1.12f*Sin(j*1.374f))*v+.716f*Sin(v*PI)-pulse*pulse*.883f);
                strand[k]=core+pos*spread;
            }
            brush.Stroke(strand,20,(wide?.061f:.081f)*spread,color,j%2==0?shell:color,alpha*.838f,j*.141f);
            Dot(strand[19],(wide?.114f:.172f)*spread,color,alpha,Ink.Star,.41f*j);
            if(u<.32f){
                float f=u/.32f;
                var q=core+spread*(d*(1.61f*(1-f))+Y*(.716f+.558f*Sin(a))*(1-f)+side*.36f*Sin(PI*f));
                Dot(q,.478f*spread,ash,.533f*(1-f),Ink.Fog);
                Dot(q,.124f*spread,color,.78f*(1-f),Ink.Feather,a);
            }
        }
        Dot(core,1.12f*spread,color,.231f*release*ribbons);
        Dot(core,(wide?.274f:.57f)*spread,color,release*(wide?.59f:.84f),Ink.Star,seconds*.46f);
        var foot=at+Y*.262f;
        brush.Arc(foot,X,Z,(.26f+2.684f*ripple)*spread,0,Tau,.083f*spread,color,.842f*beat,0,52);
        for(int j=0;j<3;j++){
            float a=j*Tau/3+seconds*.79f;
            brush.Arc(foot+Y*(.162f+.36f*u)*spread,X,Z,(.273f+2.315f*ripple)*spread,a,1.53f,
                .063f*spread,light,.824f*beat,j*.271f,21);
        }
        int n=wide?157:73;
        for(int i=0;i<n;i++){
            // Vary mass, launch time and drift independently. Flowers and
            // pages flutter back down. Bubbles and seeds keep climbing.
            float a=Tau*i*.618034f;
            float seed=Repeat(i*.721f,1),size=Repeat(i*.417f,1);
            float age=Clamp01((u-seed*.236f)/(1-.236f*seed));
            if(age<=0 || age>=1)continue;
            bool gliding=memory==Ink.Feather || memory==Ink.Petal || memory==Ink.Scroll;
            float wind=Sin(age*9+.47f*i);
            float radius=(1-Pow(1-age,3))*(.94f+size*(wide?4.27f:2.86f));
            float launch=1.72f+Repeat(i*.147f,1)*(gliding?6.32f:4.57f);
            float gravity=gliding?launch+.541f:(memory==Ink.Bubble || memory==Ink.Seed?.78f:1.46f);
            float y=age*launch-age*age*gravity+.154f*wind;
            var q=core+spread*(Rad(a+age*.745f+.139f*wind)*radius+Y*y);
            float fade=Sin(PI*age);
            float extent=(wide?.261f:.128f)*(.736f+.661f*seed);
            var tint=Color.Lerp(color,shell,.24f*seed);
            if(i%3==0){
                var icon=memory==Ink.Seed && i%2==0?Ink.Leaf:memory;
                float tilt=icon==Ink.Seed?.53f*wind:a+wind*.922f;
                Dot(q,extent*(gliding?1.225f:1),tint,fade*.959f,icon,tilt,
                    gliding?.681f+.312f*Cos(19*age+i):1);
            }else if(i%3==1)Dot(q,extent*(wide?.62f:.837f),i%4==1?light:tint,fade*.89f,Ink.Star,a+age);
            else Dot(q,extent*.574f,tint,fade*.818f,Ink.Spark,wind*.378f);
        }
        if(wide)Coda(at,island,u);
    }
    void Coda(Vector3 at,int island,float u){
        var hue=C(RainBell.Pigment(island));
        float show=RainFinale.Ease(u,.07f,.32f)*(1-RainFinale.Ease(u,.736f,.991f));
        float open=RainFinale.Ease(u,.079f,.69f);
        if(show<.002f)return;
        var core=at+Y*(1.96f+open*5.867f);
        if(island==4){
            // A seven-petalled corona gathers around the seed.
            float span=1.26f+6.58f*open;
            Blossom(core,span,u*5,C(0xfa2242),show*.965f);
            Blossom(core+Y*.317f,span*.566f,u*5+2.41f,C(0xff6a1c),show*.838f);
            for(int j=0;j<3;j++)brush.Arc(core+Y*.166f,X,Z,span*(.416f+j*.274f),u*4+j*2.094f,
                4.21f,.086f,C(0xffbd32),show*.781f,j*.51f,41);
            return;
        }
        for(int j=0;j<7;j++){
            float a=j*Tau/7;
            var d=Rad(a);
            var side=Rad(a+PI*.5f);
            float s=Clamp01(u*1.324f-.039f*j);
            if(s<=0 || s>=1)continue;
            float life=Sin(PI*s)*show;
            switch(island){
                case 0:{
                    // A pearl inside a fluted shell which unfolds overhead.
                    var p=at+Y*1.386f;
                    var delta=(Y*(7.81f+1.023f*Cos(a))+d*(1+8.181f*open))*s;
                    brush.Lobe(p,delta,d*(4.16f*s),side*(2.11f*s),pale,hue,.613f*life,j);
                    Ray(p,p+delta,d*(4.16f*s),.138f,pale,shell,.766f*life,j,26);
                    Dot(p+delta,.647f,pale,life,Ink.Bubble);
                    if(j==0)Dot(core,.844f,light,show,Ink.Star);
                    break;
                }
                case 1:{
                    // The unfinished sentence unrolls into seven ribbons.
                    for(int i=0;i<=28;i++){
                        float f=i/28f;
                        float v=s*(j==6?.71f:1)*f;
                        var q=at+d*(.826f+v*12)+Y*(1.076f+9*s*v+Sin(v*12+a)*1.24f);
                        strand[i]=q+side*(Cos(v*13)*.688f+v*1.41f);
                        if(i%7==0)Dot(strand[i],.397f,hue,life,Ink.Scroll,Sin(11*v+a));
                    }
                    brush.Stroke(strand,29,.317f,light,hue,life,j/7f);
                    Dot(strand[28],.587f,shell,life,Ink.Feather,-.48f);
                    break;
                }
                case 2:{
                    // Lantern boats fan out, leaving a paired wake.
                    var boat=at+d*(1+16*s)+Y*(1.29f+.43f*Sin(s*Tau*2+a)+s*4);
                    for(int k=-1;k<=1;k+=2){
                        var start=boat-d*(4.7f*s)-Y*1.193f+side*(.751f*k);
                        Ray(start,boat,side*(k*.178f),.121f,light,hue,life*SmoothStep(0,1,s*4),a+k);
                    }
                    Dot(boat,1.23f,hue,.61f*life);
                    Dot(boat,.492f,light,life,Ink.Spark);
                    Dot(boat,.713f,hue,life,Ink.Star);
                    break;
                }
                case 3:{
                    var curve=at+Rad(a+2.46f*open)*(1+open*8)+Y*(1.08f+(1-open)*8.443f);
                    var dir=Rad(a+2.46f*open);
                    brush.Lobe(curve,dir*2.272f+Y*(.886f+.573f*Sin(a)),Y*.67f,
                        Vector3.Cross(dir,Y)*.719f,C(0xe74374),hue,life*.65f,a);
                    for(int i=0;i<13;i++){
                        float v=i/13f;
                        var q=at+Rad(a+s*3+v*2)*(2+v*7+s*5)+Y*(.824f+(9+5*v)*(1-s)+Sin(a+9*v)*.48f);
                        Dot(q,.308f,hue,life,Ink.Petal,a+s*11+v);
                    }
                    break;
                }
                case 5:{
                    float ripple=Clamp01(u*1.62f-.117f*j);
                    float fade=Sin(PI*ripple)*show;
                    if(fade<.002f)break;
                    for(int k=0;k<=80;k++){
                        float v=k*Tau/80;
                        float crest=Pow(.5f+.5f*Sin(v*3+a+ripple*6),3);
                        var q=at+Rad(v)*(1+14*ripple)+Y*(1.347f+1.871f*crest+ripple*7.32f);
                        strand[k]=q;
                        if(k%20==0 && k<80)Dot(q+Y*.176f,.318f,j%2==0?hue:pale,fade,Ink.Chord,.272f*Sin(a+v));
                    }
                    var shade=j%2==0?C(0x3edbcf):C(0x8f65fd);
                    brush.Stroke(strand,81,.145f,shade,shade,.86f*fade,a,true,true);
                    break;
                }
                default:{
                    var color=C(RainBell.Pigment(j));
                    for(int k=0;k<=32;k++){
                        float v=(.148f+.852f*k/32f)*s;
                        var q=at+Rad(a+v*6.88f)*(2.51f+Sin(v*PI)*6.142f)+Y*(.611f+v*19.63f);
                        strand[k]=q;
                        if(k%4==0)Dot(q,.326f,color,life,Ink.Moth,j+v);
                    }
                    brush.Stroke(strand,33,.267f,color,shell,life,a);
                    Dot(strand[32],.697f,color,life,Ink.Star,s*4+a);
                    break;
                }
            }
        }
    }
}
