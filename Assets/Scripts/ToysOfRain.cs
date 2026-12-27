using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// These are part of the walkable world. The toy chest opens from the
// object itself. When the traveller returns the mechanism is still running.
internal static partial class RelicWork {
    internal static Mesh MakeToy(int island){
        var m=new ForestMesh(627+island,ForestMesh.Detail.Close);
        switch(island){
            case 0:MayWind(m);break;
            case 1:GoldPost(m);break;
            case 2:EveningBoat(m);break;
            case 3:HarvestHare(m);break;
            case 4:RainChimes(m);break;
            case 5:SkyBasin(m);break;
            default:TwoSides(m);break;
        }
        InkSilk(m,island==5?2:0);
        var mesh=m.Bake(BreezeTrial.Instrument(island));
        var box=mesh.bounds;
        box.Expand(2.1f);mesh.bounds=box;
        return mesh;
    }
    // A turned enamel foot stays round. The rough course of stone below
    // the rim goes into the hill, leaving its engraved top whole.
    static void SightingStone(ForestMesh m,bool stars){
        float r=stars?.962f:.794f;
        var rock=stars?C(0x405467):C(0x817058);
        var edge=stars?C(0x798c94):C(0xb49c71);
        var moss=stars?C(0x244554):C(0x505636);
        // Three staggered courses of split fieldstone. The closed shell
        // follows each chipped joint, including on the uphill side.
        int count=stars?14:11;
        int Course(float u)=>Clamp(FloorToInt((RoundToInt(u*16)-1)/4f),0,2);
        float Joint(float v,int course){
            float along=v*count+(course==1?.5f:0);
            return 1-SmoothStep(0,1,InverseLerp(.011f,.118f,Abs(along-Round(along))));
        }
        m.Enamel(16,count*10,(u,v)=>{
            float a=Tau*v;
            int row=RoundToInt(16*u),course=Course(u);
            var d=Rad(a);
            float flaw=Sin(3*a+.8f)*.045f+Sin(7*a+1)*.038f+.026f*Sin(13*a);
            if(!stars)d*=1+.067f*Cos(4*a);
            float pit=Joint(v,course);
            int brick=FloorToInt(v*count+(course==1?.5f:0))%count;
            float split=.017f*Sin(63.1f*brick+9.2f*course);
            float warp=.026f*Sin(7*a)+.015f*Cos(a*5);
            if(row==0)return d*(r*(1.014f+flaw))-Y*1.24f;
            if(row>=13)return row switch{
                13=>d*(r*(.985f+flaw*.86f))-Y*(.079f+.41f*warp),
                14=>d*(r*(.936f+flaw*.71f))-Y*(.034f+.21f*warp),
                15=>d*(r*(.86f+flaw*.48f)),
                _=>d*(r*.34f)
            };
            int step=(row-1)%4;
            float y=course==0?-.908f:course==1?-.532f:-.309f;
            float h=course==0?.376f:course==1?.223f:.191f;
            float level=y+(step==0?0:step==1?.026f:step==2?h-.021f:h);
            float gap=step==0 || step==3?.047f:.0f;
            var radius=1.117f-.034f*course+flaw+split-gap-.051f*pit;
            return d*(r*radius)+Y*(level+warp);
        },(u,v)=>{
            float a=v*Tau;
            float grain=Sin(a*9)+Sin(a*5+.8f);
            int step=(RoundToInt(u*16)-1)%4;
            float gap=step==0 || step==3?.263f:0;
            var shade=Color.Lerp(moss,rock,SmoothStep(0,1,InverseLerp(.02f,.82f,u+.152f*grain)));
            if(u>.77f)return Color.Lerp(rock,edge,.41f+.13f*grain);
            return shade*(1.05f+.085f*grain-gap-.29f*Joint(v,Course(u)));
        },Rock,true);
        float seat=r*.727f;
        Band(m,Y*.003f,seat,.008f,Aged,Copper,56);
        if(stars){
            for(int j=0;j<32;j++){
                var d=Rad(j*Tau/32);
                var q=d*seat+Y*.003f;
                Rail(m,q,q+d*(j%8==0?.107f:j%2==0?.078f:.041f),.007f,j%8==0?Jade:Brass,Copper,6);
                if(j%8==0)m.Oval(q+d*.075f,new Vector3(.034f,.017f,.034f),Teal,Glaze,9,6);
            }
        }else{
            // A few birch leaves caught under the rim of the letter stand.
            for(int i=0;i<9;i++){
                float a=1.37f+i*2.404f;
                var q=Rad(a)*(.532f+.031f*Sin(5*a))+Y*.008f;
                var d=Rad(a-.44f);
                var cross=Vector3.Cross(Y,d);
                var tip=q+d*.094f+Y*.015f;
                Leaf(m,q-d*.046f,q+d*.039f,tip,cross*.051f,Y*.017f,
                    i%2==0?Maple:Brass,Gold,Petal,false,6);
                Rail(m,q-d*.06f,tip,.003f,Aged,Timber,5);
            }
        }
    }
    static void Slips(ForestMesh m){
        // A pair of worn sleepers and two rope lashings at each end.
        for(int s=-1;s<=1;s+=2){
            var strut=X*(s*.611f);
            m.Box(strut-Y*.202f,new Vector3(.243f,.553f,1.038f),Bark,Timber,false);
            for(int sign=-1;sign<=1;sign+=2){
                var stop=strut+Z*(sign*.398f);
                m.Box(stop+Y*.085f,new Vector3(.208f,.171f,.136f),Wood,Timber,false);
                for(int i=-1;i<=1;i++){
                    var knot=stop+Y*.12f+X*(i*.047f);
                    Line(m,u=>knot+Z*(sign*.081f*Cos(u*PI))+Y*(.078f*Sin(PI*u)),.018f,.018f,
                        i==0?Aged:Brass,Braid,8,6);
                }
            }
        }
    }
    static void MayWind(ForestMesh m){
        LilyBells(m);
        // A windmill leaves a tunnel through the flowers. The four small
        // bound hoops below it count the gates to the end of the path.
        var hub=Y*1.284f+Z*.315f;
        float r=1.029f;
        BreezeStage.Wheel(m,hub,r);
        for(int s=-1;s<=1;s+=2){
            var axle=hub+s*X*r;
            var foot=X*(s*.611f)+Z*.307f-Y*.096f;
            Line(m,u=>Vector3.Lerp(foot,axle,u)+X*(s*.092f*Sin(u*PI)),.079f,.037f,Wood,Timber,14,9);
            Line(m,u=>Vector3.Lerp(foot,axle,u)+X*(s*.092f*Sin(u*PI))-Z*.041f,.012f,.008f,Gold,Gilt,16);
            Rail(m,axle-Z*.08f,axle+Z*.108f,.024f,Brass,Copper);
            m.Oval(axle-Z*.077f,Vector3.one*.071f,Jade,Moon,14,9);
            Tassel(m,axle-Z*.088f,.345f,s*.203f);
            for(int j=0;j<2;j++){
                float a=1.08f-.327f*j;
                var center=hub+r*(X*(s*Sin(a))+Y*Cos(a))-Z*.061f;
                m.SeaRing(center,X,Y,.137f,.015f,Gold,Gilt,26,6);
                m.Oval(center,Vector3.one*.049f,Ivory,Flame,11,6);
            }
        }
    }
    static void CrownFoot(ForestMesh m,float width,float rise,Color glaze){
        Turning(m,Vector3.zero,width,glaze,Glaze,36,
            (-.15f,.45f),(.028f,.48f),(.086f,.481f),(.127f,.391f),
            (.184f,.322f),(.222f,.352f),(.242f,.172f),(.265f,.172f),(.28f,.086f));
        for(int i=0;i<3;i++)Band(m,Y*(width*(.037f+i*.091f)),width*(i==0?.471f:i==1?.401f:.348f),
            .016f,i==1?Teal:Gold,Gilt);
        Turning(m,Y*width*.22f,1,Bark,Timber,20,(0,.137f),(.073f,.157f),(.12f,.124f),(.159f,.082f),
            (rise-.298f,.063f),(rise-.213f,.136f),(rise-.174f,.133f));
        for(int s=-1;s<=1;s+=2){
            var q=X*(s*width*.326f)+Y*(width*.15f);
            Line(m,t=>q+Y*(.461f*t)+X*(.18f*s*Sin(PI*t))-(q-X*(s*.038f))*t,.029f,.012f,Brass,Gilt,14);
        }
    }
    static void GoldPost(ForestMesh m){
        SightingStone(m,false);
        CrownFoot(m,.99f,.531f,Teal);
        var hub=Y*1.413f;
        m.SeaRing(hub,X,Y,.915f,.063f,Wood,Timber,76,9);
        m.SeaRing(hub-Z*.056f,X,Y,.915f,.016f,Gold,Gilt,76,6);
        for(int j=0;j<44;j++){
            float a=j*Tau/44;
            var q=X*Sin(a)+Y*Cos(a);
            var p=hub+q*.847f-Z*.032f;
            Rail(m,p,p-q*(j%11==0?.159f:.079f),j%11==0?.017f:.008f,j%11==0?Ivory:Gold,Gilt,6);
        }
        for(int j=0;j<2;j++){
            int sign=j*2-1;
            var h=hub+X*(sign*.879f);
            Line(m,u=>h+X*(sign*.209f*Sin(u*PI))+Y*(.346f-.692f*u),.035f,.035f,Teal,Glaze,21,8);
            Tassel(m,h-Y*.327f,.318f,sign*.1f);
            Rail(m,hub-Y*.794f+X*(sign*.433f),hub+Y*.794f+X*(sign*.433f),.028f,Teal,Glaze);
            var edge=hub-Y*.723f+X*(sign*.536f);
            Line(m,t=>Vector3.Lerp(Y*.429f,edge,t)-Y*(.134f*Sin(PI*t)),.048f,.034f,Brass,Copper,16);
        }
        for(int j=0;j<4;j++){
            var coord=BreezeTrial.MirrorAt(j);
            var axle=hub+X*(coord.x*.251f+.026f)+Y*(coord.y*.322f-.014f);
            BreezeStage.BoxMirror(m,j,axle-Z*.133f,.559f,BreezeTrial.InitialSlash(j));
            Rail(m,axle-Z*.13f,axle+Z*.062f,.061f,Brass,Copper);
            m.SeaRing(axle+Z*.047f,X,Y,.199f,.022f,Teal,Glaze,28,6);
            if(j<2)Rail(m,axle,hub+X*.454f+Y*(axle.y-hub.y),.021f,Brass,Copper);
        }
        var sun=hub-X*.898f-Y*.283f-Z*.093f;
        m.Oval(sun,Vector3.one*.124f,Peach,Flame,18,11);
        m.SeaRing(sun,X,Y,.177f,.018f,Gold,Gilt,30,7);
        for(int j=0;j<12;j++){
            var d=X*Sin(j*Tau/12)+Y*Cos(j*Tau/12);
            m.Tube(sun+d*.179f,sun+d*.231f,.029f,.002f,Ivory,Gilt,7,false);
        }
        // The thread is tucked behind the four faces. Only after the
        // lenses agree does the complete route light up from sun to post.
        for(int j=0;j<5;j++){
            Vector3 Map(int at){
                if(at<0)return sun;
                if(at==4)return hub+X*.945f-Y*.281f-Z*.118f;
                var q=BreezeTrial.MirrorAt(at);
                return hub+X*(q.x*.251f+.026f)+Y*(q.y*.322f-.014f)-Z*.175f;
            }
            var a=Map(j-1);var b=Map(j);
            Rail(m,a,b,.015f,Ivory,40,8);
        }
        BreezeStage.LetterSeal(m,hub+X*.945f-Y*.281f-Z*.118f);
        var crown=hub+Y*.948f;
        Seal(m,crown-Z*.094f,X,Y,.158f,Gold);
    }
    static void EveningBoat(ForestMesh m){
        Slips(m);
        var center=Y*.597f;
        for(int i=0;i<3;i++){
            var p=center-Y*(.413f-.134f*i);
            var r=new Vector3(1.039f+i*.058f,.147f,.43f+.039f*i);
            m.Oval(p,r,i==0?Wood:i==1?Dark:Teal,i==0?Timber:Glaze,32,9);
            Line(m,t=>p+Y*.047f+Vector3.Scale(Rad(Tau*t),r),.018f,.018f,Gold,Gilt,44);
        }
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<5;j++){
                float s=side;
                var p=X*((j-2)*.387f)+Y*(.461f+.056f*Sin(j*3))+Z*(s*(.418f-.025f*Abs(j-2)));
                float height=.224f+.099f*Sin(j*1.69f);
                for(int k=0;k<3;k++){
                    float r=.229f-.048f*k;
                    Line(m,t=>p+X*(r*Cos(t*PI*1.34f-.38f))+
                        Y*(height*(1+.26f*k)*Sin(t*PI*1.34f-.38f))+Z*(s*k*.021f),
                        .031f,.006f,k==0?Jade:k==1?Azure:Gold,k==2?Gilt:Glaze,18,6);
                }
                m.Oval(p+Y*height+X*.19f,Vector3.one*.031f,Ivory,Moon,7,5);
            }
        }
        BreezeStage.Drift(m,Y*.948f);
    }
    static void HarvestHare(ForestMesh m){
        ShoreHare.Build(m,true,false);
        var basePoint=Y*.257f+Z*.767f;
        Weave(m,basePoint,.354f,.348f,.487f,.286f);
        for(int k=-1;k<=1;k+=2){
            float s=k;
            Line(m,u=>basePoint+X*(s*(.451f-.184f*u))+Y*(.312f+.173f*Sin(u*PI*.73f))-
                Z*(.116f*u),.022f,.019f,Wood,Timber,12);
        }
        for(int k=0;k<5;k++){
            float x=(k-2)*.151f;
            var o=basePoint+X*x+Y*(.323f+.043f*Cos(k*3.1f))+Z*(.024f+.095f*Sin(k*4.19f));
            int start=m.Mark;
            var across=(Z+X*(.41f*Sin(k))).normalized;
            var right=Vector3.Cross(Y,across);
            var stem=(Y+across*.62f).normalized;
            var north=Vector3.Cross(right,stem);
            for(int j=0;j<5;j++){
                float a=j*Tau/5;
                var aim=(right*Sin(a)+north*Cos(a))*.145f;
                var side=Vector3.Cross(aim,stem).normalized;
                Leaf(m,o,o+aim*.672f,o+aim+stem*.064f,side*.066f,stem*.027f,Berry,k%2==1?Ivory:Pink,Petal);
            }
            m.Oval(o+stem*.036f,Vector3.one*.037f,Gold,Flame,9,6);
            m.Pivot(start,18,o);
        }
        Seal(m,basePoint+Z*.311f+Y*.231f,X,Y,.103f,Gold);
    }
    // Each horizontal strip goes alternately over and under the next rib.
    static void Weave(ForestMesh m,Vector3 p,float height,float foot,float mouth,float breadth){
        int ribs=30;
        Vector3 Point(float u,float t,float wave){
            float r=Lerp(foot,mouth,u);
            float bend=r+.012f*wave;
            return p+X*(bend*Cos(Tau*t))+Y*(u*height)+Z*(bend*Sin(Tau*t)*breadth/mouth);
        }
        for(int k=0;k<9;k++){
            int row=k;
            float sign=k%2==0?1:-1;
            m.Enamel(3,90,(u,t)=>Point((row+.884f*u)/9,t,sign*Cos(PI*ribs*t)),
                (u,t)=>Color.Lerp(row%2==0?Maple:Brass,Gold,.107f+.342f*Sin(PI*u)),Paper,true);
        }
        for(int j=0;j<ribs;j++){
            float t=(float)j/ribs;
            Line(m,u=>Point(u,t,0),.013f,.013f,j%3==0?Wood:Brass,Braid,8,5);
        }
        for(int j=0;j<3;j++){
            float u=j==0?.016f:j==1?.93f:.996f;
            Line(m,t=>Point(u,t,.11f),.017f,.017f,j==1?Red:Gold,Braid,45);
        }
    }
    static void RainChimes(ForestMesh m){
        // The three resonators are suspended from their actual pivots.
        const float beam=2.05f;
        for(int s=-1;s<=1;s+=2){
            var foot=X*(1.047f*s);
            m.Box(foot+Y*.067f,new Vector3(.309f,.312f,.671f),Bark,Timber,false);
            Turning(m,foot,1,Wood,Timber,19,(.138f,.092f),(.225f,.144f),(.269f,.141f),
                (.326f,.103f),(.37f,.116f),(.426f,.081f),(1.739f,.067f),(1.78f,.091f),
                (1.83f,.089f),(1.97f,.074f),(2.06f,.115f),(2.159f,.11f));
            for(int k=0;k<4;k++){
                float y=k==0?.26f:k==1?.376f:k==2?1.827f:2.165f;
                Band(m,foot+Y*y,k==0?.144f:k==2?.092f:.115f,.013f,Gold,Gilt,22);
            }
            Line(m,t=>foot+Y*(beam-.47f*(1-t)*(1-t))-X*(s*.32f*t*t),.052f,.041f,Brass,Copper,16);
            var disk=foot+Y*beam-Z*.143f;
            Seal(m,disk,X,Y,.118f,Jade);
        }
        m.Box(Y*beam,new Vector3(2.716f,.147f,.221f),Bark,Timber,false);
        for(int s=-1;s<=1;s+=2){
            var eave=Z*s;
            Vector3 Roof(float u,float v){
                float x=u*2-1;
                return Y*(2.34f-.192f*v+.071f*v*v+(.157f+.061f*v)*Pow(Abs(x),5))+
                    eave*(.32f*v)+X*(x*(1.261f+.145f*v));
            }
            m.Enamel(32,7,Roof,(u,v)=>Color.Lerp(Teal,Dark,.42f+.18f*Sin(u*Tau*16)),Glaze);
            for(int k=0;k<=20;k++){
                float u=k/20f;
                Line(m,v=>Roof(u,v),.029f,.036f,k%5==0?Gold:Teal,k%5==0?Gilt:Glaze,9,7);
                m.Oval(Roof(u,1)+eave*.016f,new Vector3(.03f,.027f,.013f),Gold,Gilt,8,4);
            }
            Line(m,t=>Roof(t,.94f)-Y*.057f,.024f,.024f,Maple,Timber,28);
            Line(m,t=>Roof(t,1)-Y*.081f,.011f,.011f,Gold,Gilt,28);
            Tassel(m,X*(1.302f*s)+Y*1.99f,.348f,.13f*s);
        }
        for(int i=0;i<3;i++){
            var p=Y*(beam-1.69f*.557f)+X*((i-1)*.673f);
            BreezeStage.Resonator(m,i,p,.557f);
            m.SeaRing(p+Y*.865f,X,Y,.072f,.014f,Gold,Gilt,20,6);
        }
    }
    static void SkyBasin(ForestMesh m){
        SightingStone(m,true);
        CrownFoot(m,1.24f,.817f,Azure);
        var center=Y*1.548f;
        var circle=center+Z*.056f;
        m.SeaRing(circle,X,Y,1.127f,.054f,Dark,Copper,76,8);
        m.SeaRing(circle-Z*.034f,X,Y,1.126f,.019f,Gold,Gilt,76,7);
        m.SeaRing(circle,X,Y,1.025f,.014f,Jade,Glaze,72,6);
        m.SeaRing(circle,X,(Y*.28f+Z).normalized,1.044f,.021f,Brass,Copper,72,7);
        for(int i=0;i<60;i++){
            var d=Y*Cos(i*Tau/60)+X*Sin(i*Tau/60);
            var p=circle+d*1.052f;
            Rail(m,p,p+d*(i%5==0?.113f:.048f),i%5==0?.012f:.006f,Gold,Gilt,6);
            if(i%5==0)m.Oval(p,Vector3.one*.035f,i%15==0?Ivory:Teal,i%15==0?Flame:Glaze,9,6);
        }
        for(int k=-1;k<=1;k+=2){
            var pivot=circle+X*(k*1.108f);
            m.Oval(pivot,Vector3.one*.116f,Azure,Glaze,17,9);
            Seal(m,pivot-Z*.116f,X,Y,.097f,Gold);
            Line(m,t=>Vector3.Lerp(Y*.369f,pivot,t)+X*(.467f*k*Sin(t*PI))-Y*(.177f*Sin(t*PI)),
                .054f,.034f,Brass,Copper,22,8);
            Tassel(m,pivot-Y*.099f,.327f,.17f*k);
        }
        m.ClockWhale(center+X*.105f-Y*.117f+Z*.046f);
        BreezeStage.Constellation(m,center-Z*.498f,.303f);
    }
    static void TwoSides(ForestMesh m){
        var center=Y*1.179f;
        BreezeStage.Sides(m,center,.352f);
        for(int i=-1;i<=1;i+=2){
            var d=X*i;
            var half=center+.703f*d+Z*.108f;
            m.Box(half,new Vector3(1.379f,1.456f,.191f),i<0?Wood:Dark,Timber,false);
            m.Box(half+Z*.108f,new Vector3(1.167f,1.216f,.057f),Bark,Timber,false);
            Seal(m,half+Z*.154f,-X,Y,.342f,Gold);
            for(int s=-1;s<=1;s+=2){
                var q=half+Y*(.633f*s);
                Rail(m,q-d*.67f,q+d*.67f,.024f,Gold,Gilt);
                Rail(m,q-d*.67f+Z*.097f,q+d*.67f+Z*.097f,.018f,Brass,Copper);
            }
            var leg=d*1.306f+Z*.085f;
            var hue=i==1?Jade:Gold;
            m.Box(leg+Y*.074f,new Vector3(.279f,.322f,.599f),Bark,Timber,false);
            m.Box(leg+Y*1.102f,new Vector3(.166f,1.933f,.197f),Maple,Timber,false);
            for(int j=0;j<7;j++){
                var q=leg-Z*.118f+Y*(.532f+.213f*j);
                m.Oval(q,Vector3.one*.039f,hue,Glaze,9,5);
            }
            Tassel(m,leg+d*.182f+Y*1.973f,.407f,.11f*i);
            var f=Y*1.904f;
            Line(m,t=>f+d*(1.574f*t)+Y*(.27f*Pow(t,5)),.106f,.054f,Dark,Glaze,23,9);
            Line(m,t=>f+d*(1.574f*t)+Y*(.27f*Pow(t,5))-.093f*Z,.019f,.016f,hue,Gilt,24);
            for(int k=1;k<=16;k++){
                float u=k/16f;
                var a=f+d*(u*1.527f)+Y*(.059f+.211f*Pow(u,5));
                Rail(m,a-Z*.232f,a+Z*.217f,.044f,k%4==0?Dark:Teal,Glaze,10);
                m.Oval(a-Z*.229f,Vector3.one*.028f,hue,Gilt,7,5);
            }
            for(int k=0;k<2;k++){
                float y=.34f+k*1.571f;
                var p=Y*y;
                Line(m,t=>p+Y*(.166f*Pow(1-t,3))+d*(t*1.367f),.043f,.047f,Brass,Copper,12);
            }
        }
        var seal=Y*2.161f;
        m.Oval(seal,Vector3.one*.159f,Teal,Glaze,16,9);
        Seal(m,seal-Z*.153f,X,Y,.164f,Gold);
    }
}

internal sealed partial class ForestMesh {
    internal void ClockWhale(Vector3 center){
        int first=Mark;
        SongWhale();
        var turn=Quaternion.Euler(0,98,6);
        for(int i=first;i<Mark;i++){
            var point=p[i];
            p[i]=center+turn*(point*.265f);
            normals[i]=turn*normals[i];
            uv[i]=new Vector2(uv[i].x==25?RelicWork.Flame:RelicWork.Glaze,20);
            grain[i]=new Vector2(point.z,point.x);
        }
    }
}
