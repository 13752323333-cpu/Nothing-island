using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Echo=InkEchoes.Echo;
using Kind=InkEchoes.Kind;
using Mark=WispCanvas.Ink;
using Fx=IslandSound.Fx;

internal sealed partial class InkPainter {
    static readonly Color charcoal=C(0x171324),lapis=C(0x413457),clay=C(0xae6741),dust=C(0xe1c59a),
        cinnabar=C(0xf24524),brass=C(0xffb141),currant=C(0xae2048);
    void EmberCloud(Vector3 p,float size,float age,float seed,float a){
        var hot=up*size*(1.06f+.27f*Noise((int)seed));
        var x=right*size*(.64f+.23f*Sin(seed+age*7));
        Cloud(p,x,hot,sun,brass,a,age,seed,Finish.Flame);
        Cloud(p+hot*.24f,right*size*.89f,hot*.96f,cinnabar,honey,a*.38f,age,seed,Finish.Glow);
    }
    // Each wing sheds a pair of rolling airfoils. They part along the
    // dive path, curl up at the edges and leave tumbling pinions behind.
    void Downwash(Echo e,Vector3 f,Vector3 x,bool rush,bool sweep){
        float u=e.Phase,t=e.age,open=1-Exp(-9*t),fade=Fade(u,.23f);
        var at=e.at;
        var root=at+Up*.13f;
        Cloud(root+Up*.38f,right*2.41f,up*1.65f,violet,arc,.41f*Exp(-9*t),u,1,Finish.Glow);
        for(int j=0;j<6 && SolidRoom(65);j++){
            float k=Clamp01((u-.037f*(j/2))*1.12f);
            float a=Envelope(k,.097f,.27f);
            if(a<=.01f)continue;
            int side=j%2==0?1:-1;
            int tier=j/2;
            var wing=x*side;
            float span=1-Exp(-7*k);
            Vector3 lower=default,spine=default,upper=default;
            const int steps=23;
            for(int i=0;i<=steps;i++){
                float h=i/(float)steps;
                float angle=-1.24f+.93f*k+3.12f*h+tier*.74f;
                var dir=Polar(wing,f,angle);
                var p=root+dir*((1.59f+tier*.49f)*span);
                if(rush){
                    p=root+wing*((.21f+1.91f*span+.26f*tier)*(.68f+.32f*Sin(angle)));
                    p+=f*(Lerp(-4.86f,-.27f,h)+.36f*tier+.92f*k);
                }else if(sweep)p+=f*(.81f*span);
                var edge=rush?wing:dir;
                float bend=Sin(PI*h);
                float w=(.45f+.13f*tier)*bend*(.29f+.71f*span);
                p+=Up*((.17f+1.05f*h*h+.41f*tier)*span+.41f*bend*Sin(angle+k*3.4f));
                var lo=p-edge*w-Up*(w*.49f);
                var hi=p+edge*w*.48f+Up*(w*1.28f);
                var keel=p+Up*(w*.51f)+edge*(w*.39f);
                if(i>0){
                    float prev=(i-1f)/steps;
                    Face(lower,lo,keel,spine,indigo,arc,.62f*a,Finish.Wind,u,j,prev,h,0,.55f);
                    Face(spine,keel,hi,upper,arc,ice,.84f*a,Finish.Wind,u,j,prev,h,.55f,1);
                }
                lower=lo;spine=keel;upper=hi;
            }
        }
        for(int i=0;i<30 && SolidRoom(24);i++){
            float r=Noise(i+e.serial*7),z=Noise(i+31);
            float k=t-.116f*r;
            if(k<=0)continue;
            float a=Clamp01(21*k)*fade;
            float spin=i*2.39996f+k*(1.19f+.57f*z);
            var dir=Polar(f,x,sweep?(z-.5f)*2.45f:spin);
            var bend=Across(dir);
            var p=root+dir*((.23f+open*1.73f+r*(.83f+k))*(rush?.72f:1));
            if(rush)p-=f*(3.68f*z);
            p+=Up*(.12f+k*(3.57f+4*r-4.71f*k));
            float length=.37f+z*.61f;
            var axis=Polar(bend,Up,i+5*k);
            var breadth=Vector3.Cross(dir,axis);
            var span=axis*length;
            var bow=dir*(.17f*length);
            Fold(p-span*.44f,span,breadth*(.18f*length),bow,storm,i%4==0?goldLeaf:arc,a,i,Finish.Wings,6,.33f,.11f);
            Jewel(p-span*.49f,p+bow+span*.25f,.025f,lapis,pollen,.89f*a,k,.37f,3);
            if(i%3==0)Cloud(p-Up*.43f,right*.78f,up*.63f,indigo,arc,.39f*a,u,i,Finish.Smoke);
            if(Room(1))Stamp(p+dir*.33f,.095f,arc,a,Mark.Spark,spin,.26f);
        }
    }
    // Sweep a folded lip around the landing site. Its crest travels
    // inward only on the hollow attack, never into the safe centre.
    void WaterCrown(Echo e,Vector3 f,Vector3 x,bool ring,bool rush,bool sweep){
        float u=e.Phase,a=Envelope(u,.082f,.26f);
        if(a<.01f)return;
        float rise=1-Exp(-9*e.age);
        float height=rise*Fade(u,.17f);
        float radius=ring?Lerp(6.7f,2.87f,rise):.34f+2.08f*rise;
        var at=e.at+Up*.047f;
        if(!ring){
            var foam=rush?at-f*1.75f:at;
            Cloud(foam,x*(radius*1.42f),f*(radius*1.42f),trench,ice,.72f*a,u,0,Finish.Foam);
        }
        Vector3 prior=default;
        const int count=56;
        for(int i=0;i<=count && SolidRoom(32);i++){
            float h=i/(float)count;
            float angle=sweep?Lerp(-1.16f,1.16f,h):Circle*h;
            var d=Polar(f,x,angle);
            float curl=Sin(7*angle+u*4)*.29f+.17f*Cos(13*angle-6*u);
            float crest=height*(.99f+curl+.49f*Pow(Abs(Sin(6*angle+u)),6));
            if(sweep)crest*=Sin(PI*h);
            var basePoint=at+d*radius;
            if(rush)basePoint=at+x*(Sin(angle)*radius*.68f)+f*(Cos(angle)*radius-1.75f);
            var flow=ring?-d:d;
            float fold=ring?.41f:.32f+.19f*crest;
            Vector3 prev=default;
            for(int k=0;k<=10;k++){
                float v=k*.1f;
                var p=basePoint+Up*(BreakerHeight[k]*crest)+flow*(BreakerBend[k]*fold);
                if(i>0 && k>0){
                    var lo=Color.Lerp(trench,lagoon,(k-1)*.144f);
                    var hi=Color.Lerp(trench,lagoon,k*.144f);
                    Face(prior,prev,p,nodes[k],lo,hi,.86f*a,Finish.Water,u,2,(i-1f)/count,h,v-.1f,v);
                }
                prior=nodes[k];nodes[k]=prev=p;
            }
            if(i==count || i%2!=0 || crest<.1f)continue;
            float foam=.22f+crest*.28f;
            Cloud(nodes[7],right*(foam*1.43f),up*foam,lagoon,floe,.84f*a,u,i,Finish.Foam);
            if(i%4==0){
                var spray=nodes[8]+flow*.11f+Up*(crest*.31f);
                Pearl(spray,East*.061f,Up*.145f,North*.061f,sea,floe,a,5,3);
            }
        }
    }
    // Tapered chips fly from the struck surface. Resolve the first bounce
    // analytically so different render rates sample the same trajectory.
    void Fracture(Echo e,bool armor){
        float u=e.Phase;
        float t=e.age;
        var center=e.at;
        bool heavy=armor || e.power>0;
        bool ring=!armor && e.power==(int)InkBlow.Undertow;
        bool water=!armor && e.form==InkForm.Reef;
        bool rush=!armor && e.power==(int)InkBlow.Rush;
        bool sweep=!armor && e.power==(int)InkBlow.Sweep;
        var f=Plane(e.axis);var x=Across(f);
        if(!armor && e.form==InkForm.Gale){Downwash(e,f,x,rush,sweep);return;}
        if(water)WaterCrown(e,f,x,ring,rush,sweep);
        float rise=1-Exp(-10*t);
        float radius=armor?1.76f:heavy?2.89f:1.93f;
        var hue=water?lagoon:armor && e.power==2?brass:cinnabar;
        var tip=water?floe:armor?goldLeaf:clay;
        float flash=Exp(-9*t);
        Cloud(center+Up*.55f,right*radius,up*radius,hue,white,flash*(armor?.42f:water?.38f:.58f),u,0,Finish.Glow);
        int n=armor?33:heavy?46:23;
        for(int i=0;i<n && SolidRoom(19);i++){
            float seed=Noise(i+e.serial*7);
            float z=Noise(i+7);
            float k=t-.1f*seed;
            if(k<=0)continue;
            float a=Fade(u,.32f)*Clamp01(k*31);
            float angle=sweep?Lerp(-1.16f,1.16f,i/(n-1f)):i*2.39996f+.23f*z;
            var dir=Polar(f,x,angle);
            float spread=ring?InkForecast.Inner+.22f:rush?.38f:armor?.17f:.32f;
            float speed=(.43f+z*.79f)*radius;
            var start=center+dir*spread;
            if(sweep)start+=f*(.64f*Sin(angle)-.22f);
            if(rush)start-=f*(2.51f*z);
            float lift=1.73f+(heavy?5.1f:3.6f)*seed;
            float bounce=lift/6.81f;
            float h=k*(lift-6.81f*k);
            if(!armor && k>bounce){
                float tail=k-bounce;
                h=Max(0,tail*(lift*.37f-6.81f*tail));
            }
            var at=start+dir*(speed*(1-Exp(-2.32f*k)))+Up*(h+.077f);
            float r=(.056f+.113f*Noise(i+27))*(heavy?1:.74f);
            var turn=Polar(dir,Up,4.15f*seed+k*(4+7.17f*z));
            if(armor && i%3==0){
                var longAxis=turn*r*4.7f;
                Fold(at-longAxis*.47f,longAxis,Across(dir)*r*1.48f,
                     Vector3.Cross(turn,Across(dir))*r,lapis,tip,a,seed,Finish.Basalt,6,.7f,.12f);
            }else Jewel(at-turn*r,at+turn*r*1.68f,r,water?trench:charcoal,tip,a,angle+k*7,.42f,4,water?Finish.Dew:Finish.Basalt);
            if(i%3==0){
                float size=(water?.66f:armor?1:.81f)*(.42f+(.82f+.62f*z)*rise);
                var cloud=start+dir*(speed*rise*.81f)+Up*(.21f+k*(.54f+seed*.39f));
                Cloud(cloud,right*size,up*size*.81f,water?sea:armor?charcoal:clay,water?floe:armor?lapis:dust,
                    (water?.53f:armor?.83f:.57f)*a,u,i*.74f,water?Finish.Foam:Finish.Smoke);
            }
            if(Room(2)){
                var spark=at+Up*(.34f+k*1.46f)-dir*.34f;
                Stamp(spark,.088f,hue,a,Mark.Spark,angle+k,.38f);
                Stamp(at,.13f,tip,.73f*a);
            }
        }
        if(armor || water)return;
        // Raised roots and displaced soil linger a little beyond the hit.
        for(int j=0;j<14 && SolidRoom(40);j++){
            float k=u-.069f*Noise(j+19);
            if(k<=0)continue;
            float a=Fade(u,.56f);
            float angle=sweep?Lerp(-1.16f,1.16f,j/13f):j*2.39996f;
            var dir=Polar(f,x,angle);
            var q=center+dir*(ring?6.7f-4.42f*rise:(.31f+.71f*rise)*radius*(.68f+.34f*Noise(j+21)));
            if(rush)q-=f*(1.28f*Noise(j));
            float h=(.61f+.79f*Noise(j+3))*(1-Exp(-21*k))*a;
            var tipAt=q+Up*h+dir*.36f;
            Jewel(q-Up*.36f,tipAt,.21f+.16f*Noise(j+7),charcoal,clay,a,angle,.34f,5,Finish.Basalt);
            if(j%2==1)EmberCloud(q+Up*.16f,.21f+h*.33f,u,j,a*.74f);
        }
    }
    // The boss tells are part of the same simulation as the five volumes.
    // Concentrate the effect at the head, the edges and the actual landing.
    void BeastSigns(InkDuel fight){
        var foe=fight.Foes[0];
        var f=fight.BeastAxis;
        var x=Across(f);var head=foe.Position;
        var hue=C(fight.Threat.Hue);
        float u=fight.Charge;
        float t=fight.Age;
        float v=fight.Morph;
        if(v<1){
            float a=Sin(v*PI);
            for(int j=0;j<17;j++){
                var d=Rad(j*2.4f+v*3.17f);
                var q=fight.BodyBase+d*(.28f+2.16f*Noise(j+3)*v);
                var tip=q+Up*((1.28f+Noise(j+7)*3.47f)*a)+d*.47f;
                Fold(q,tip-q,Across(d)*.57f,-d*.37f,charcoal,lapis,a,j,Finish.Lacquer,7);
                Cloud(tip,right*.97f,up*1.03f,charcoal,hue,.68f*a,v,j,Finish.Smoke);
            }
        }
        if(fight.Broken>0){
            float life=Clamp01(fight.Broken*2);
            var crown=head+f*1.07f;
            for(int i=0;i<8;i++){
                float angle=i*PI*.25f+1.75f*t;
                var d=Polar(x,Up,angle);
                var q=crown+d*.71f;
                Jewel(q,q+d*(.17f+.16f*Cos(7*t+i)),.086f,brass,pollen,life,t);
            }
            Scatter(crown,honey,2.38f,life*.62f);
            return;
        }
        if(!foe.Charging)return;
        var b=fight.Forecast;
        bool gale=fight.Threat.Form==InkForm.Gale,reef=fight.Threat.Form==InkForm.Reef;
        bool spine=b.Move==InkBlow.Spines;
        var warning=fight.Lull>0?ice:cinnabar;
        float grow=SmoothStep(0,1,Min(1,u*4));
        float power=SmoothStep(0,1,u);
        var throat=head+f*1.13f;
        Scatter(throat,warning,2.92f,grow*(.64f+u*.53f));
        if(spine){
            int each=fight.Raging?2:1;
            var z=(foe.Lock-head).normalized;
            for(int i=-each;i<=each;i++){
                var dir=Quaternion.AngleAxis(i*15,Up)*z;
                var p=head+dir*(1.27f+power*.88f)+x*i*.71f+Up*.16f;
                var tip=p+dir*(.31f+power*.87f);
                Cloud(tip,right*.64f,up*.76f,currant,warning,grow,u,i,Finish.Glow);
                Jewel(p-dir*.47f,tip,.25f,charcoal,warning,grow,t,.48f,6,Finish.Lacquer);
                for(int k=0;k<3;k++){
                    var side=Polar(Across(dir),Vector3.Cross(dir,Across(dir)),k*Circle/3+4*t);
                    Jewel(p+side*.4f-dir*.51f,p+side*.18f+dir*.56f,.093f,warning,brass,grow,t,.69f,4);
                }
            }
        }else if(b.Move==InkBlow.Crush){
            float a=Clamp01(2.7f*u);
            float dive=SmoothStep(0,1,InverseLerp(.45f,1,u));
            var p=Vector3.Lerp(throat,b.To,dive)+Up*(3.97f*Sin(dive*PI)-dive*.42f);
            float r=.21f+.78f*power;
            for(int k=0;k<8;k++){
                var d=Rad(t*3.46f+k*PI*.25f);
                var q=p+d*r*.47f;
                var tail=(Up-d*.28f)*(.68f+1.19f*dive);
                if(reef){
                    Fold(q-d*r-Up*r*.62f,tail+d*r+Up*r*.62f,Across(d)*r*.56f,d*r*.53f,trench,ice,a,k,Finish.Water,7);
                    Cloud(q+tail*.71f,right*.67f,up*.78f,lagoon,floe,a*.57f,u,k,Finish.Foam);
                }else if(gale){
                    Fold(q-d*r-Up*r*.62f,tail+d*r+Up*r*.62f,Across(d)*r*.34f,Across(d)*r*.46f,storm,arc,a,k,Finish.Wings,7);
                    Cloud(q+tail*.51f,right*.6f,up*.79f,indigo,arc,a*.44f,u,k,Finish.Smoke);
                }else{
                    Jewel(q-d*r-Up*r*.62f,q+tail,r*.46f,warning,lapis,a,t,.49f,5,Finish.Basalt);
                    Cloud(q+tail*.48f,right*.7f,up*.83f,currant,charcoal,a*.78f,u,k,Finish.Smoke);
                }
            }
            Scatter(p,warning,4,a*.87f);
        }else{
            bool rush=b.Move==InkBlow.Rush;
            bool sea=b.Move==InkBlow.Undertow;
            int count=rush?14:24;
            for(int i=0;i<count;i++){
                float s=i/(count-1f);
                var d=Polar(f,x,sea?s*Circle:Lerp(-1.19f,1.19f,s));
                var q=b.From-Up+d*(sea?Lerp(b.Width,InkForecast.Inner,power):b.Width*.89f);
                if(rush){
                    float k=Repeat(s+u*.37f,1);
                    q=Vector3.Lerp(b.From,b.To,k)-Up+x*((i%2==0?1:-1)*b.Width*.88f);
                    d=x*(i%2==0?1:-1);
                }
                float size=(.57f+.41f*Noise(i))*(.52f+power*.63f);
                var tail=Up*size+(rush?f*size:sea?-d*.48f:d*.37f);
                Fold(q,tail,Across(tail)*size*.45f,-d*.19f,reef?trench:gale?storm:charcoal,
                    reef?ice:gale?arc:warning,grow,i,reef?Finish.Water:gale?Finish.Wings:Finish.Lacquer,5);
                Cloud(q+Up*.26f,right*size,up*size,warning,reef?ice:gale?arc:brass,grow*.59f,u,i,reef?Finish.Foam:Finish.Smoke);
            }
        }
    }
}

public sealed partial class IslandGame {
    void BeastSounds(){
        if(duel.ArmContact is Vector3 point && !duel.Shattered){
            bool hammer=duel.Arts.Weapon==InkWeapon.Hammer;
            float pitch=duel.Arts.Weapon switch{
                InkWeapon.Twins=>1.29f,InkWeapon.Spear=>.88f,InkWeapon.Fan or InkWeapon.Staff=>1.16f,_=>1
            };
            sound.Reply(hammer?Fx.MaulHit:Fx.SharpHit,point,duel.Crushed?.35f:hammer?.31f:.195f,35,.085f,pitch);
        }
        if(!duel.Giant)return;
        var form=duel.Threat.Form;
        var head=duel.Foes[0].Position;
        if(duel.Roared){
            var voice=form==InkForm.Gale?Fx.InkGale:form==InkForm.Crag?Fx.InkCrag:Fx.InkReef;
            sound.Reply(voice,head,form==InkForm.Gale?.31f:.41f,44,.23f,duel.Raging?1.11f:1);
            sound.Play(Fx.Drum,head,.17f,35,.21f,.69f);
        }
        if(duel.Struck){
            var b=duel.Forecast;
            var hit=b.Move switch{
                InkBlow.Spines=>Fx.Dart,InkBlow.Undertow when form==InkForm.Reef=>Fx.Splash,
                InkBlow.Rush=>Fx.Swoop,_=>form==InkForm.Reef?Fx.Fluke:form==InkForm.Gale?Fx.Wings:Fx.Rock};
            sound.Play(hit,b.To,.37f,42,.14f,.74f);
            if(b.Move!=InkBlow.Spines){
                if(form==InkForm.Gale)sound.Play(hit==Fx.Wings?Fx.Swoop:Fx.Wings,b.To,.21f,37,.21f,.68f);
                else if(form==InkForm.Reef)sound.Play(hit==Fx.Splash?Fx.Fluke:Fx.Splash,b.To,.21f,37,.21f,.86f);
                sound.Play(Fx.Thunder,b.To,form==InkForm.Crag?.21f:.116f,37,.27f,.81f);
            }
        }
        if(duel.Shattered){
            sound.Reply(Fx.ShellRupture,head,.45f,42,.21f,1);
            sound.Play(Fx.Chimes,head,.19f,37,.23f,1.39f);
        }
    }
}
