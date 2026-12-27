using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// A returned witness stays beside the original one. The dialogue points
// its lens at the actual things on the slope, even after a save is loaded.
internal sealed partial class ShoreKin {
    Vector4 homeFeet;
    static readonly int HomeGround=Shader.PropertyToID("_HomeGround");
    static readonly int HomeFrame=Shader.PropertyToID("_HomeFrame");
    static readonly int HomePads=Shader.PropertyToID("_HomePads");

    // The restored objects have different supports from the original clues.
    // Keep the four corners in the same order as the vertex and hull passes.
    void SetHome(Transform tr,int island){
        homeFeet=Vector4.zero;
        if(island<2)return; // moving leveret, letter already on the seat
        float Foot(float x,float z){
            var p=tr.TransformPoint(x,0,z);
            return Clamp(IslandContact.Surface(p,.86f)-p.y,-.49f,.166f);
        }
        Vector2 size,pad;
        if(island==2){
            pad=new Vector2(.636f,.382f);
            size=new Vector2(.914f,.568f);
            homeFeet=new Vector4(Foot(-pad.x,-pad.y),Foot(pad.x,-pad.y),
                                 Foot(-pad.x,pad.y),Foot(pad.x,pad.y));
        }else if(island==3){
            pad=Vector2.zero;
            size=new Vector2(.609f,.504f);
            // A single woven base should stay continuous across its axes.
        }else if(island==6){
            pad=new Vector2(0,.633f);
            size=new Vector2(.249f,.893f);
            float a=Foot(0,-pad.y),b=Foot(0,pad.y);
            homeFeet=new Vector4(a,a,b,b);
        }else{
            bool birds=island==5;
            pad=new Vector2(birds?.752f:.627f,birds?.034f:.067f);
            size=new Vector2(birds?1.123f:.98f,birds?.362f:.308f);
            float a=birds?Foot(-.69f,.04f):Foot(-pad.x,-pad.y);
            float b=birds?Foot(.811f,.034f):Foot(pad.x,pad.y);
            homeFeet=new Vector4(a,b,a,b);
        }
        var skin=tr.GetComponent<Renderer>();
        skin.GetPropertyBlock(props);
        props.SetVector("_Floor",homeFeet);
        skin.SetPropertyBlock(props);
        var p=tr.position;
        var f=tr.forward;
        Shader.SetGlobalVector(HomeGround,new Vector4(p.x,p.y,p.z,1));
        Shader.SetGlobalVector(HomeFrame,new Vector4(f.x,f.z,1/size.x,1/size.y));
        Shader.SetGlobalVector(HomePads,new Vector4(pad.x,pad.y,island==4?.41f:1,island==3?1:0));
    }

    Transform BuildReturn(int island){
        var m=new ForestMesh(8341+island,ForestMesh.Detail.Close);
        RelicWork.HomeThings(m,island);
        var tr=m.Place("雨后 · "+RainLines.ReturnTitles[island],ink,Vector3.zero,false);
        props.Clear();props.SetFloat("_Ease",1);
        var skin=tr.GetComponent<Renderer>();
        skin.SetPropertyBlock(props);
        skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
        return tr;
    }
    internal bool HasVisit(int island)=>island>=0 && island==Island && returned[island] &&
        returned[island].gameObject.activeSelf;
    float curtainSide;
    internal RelicView VisitShot(bool detail){
        var tr=returned[Island];
        var center=tr.position;
        var dir=Island==0?tr.forward:-tr.forward;
        RelicView Frame(float h,float tilt,float wide,float turn,float shift=0,float depth=0){
            var point=center+Y*h+tr.right*shift+dir*depth;
            var towards=dir+Y*tilt+tr.right*turn;
            return new RelicView(point,towards,Max(1.306f,wide*1.29f),wide);
        }
        if(Island==0 || Island==5){
            bool rabbit=Island==0;
            var small=center+Y*(rabbit?.593f:1.046f);
            var adult=Heart+Y*(rabbit?1.51f:2.27f);
            var pair=Vector3.Lerp(small,adult,rabbit?.49f:.324f);
            float span=rabbit?3.263f:3.426f;
            var away=Vector3.ProjectOnPlane(center-Heart,Y).normalized;
            if(detail)return new RelicView(small+away*.082f,dir-away*.278f+Y*.14f,
                rabbit?2.204f:2.013f,rabbit?1.604f:1.412f);
            return new RelicView(pair,dir+Y*.174f,4.392f,span);
        }
        return Island switch{

            1=>detail?Frame(.885f,1.578f,.797f,-.274f,0,.062f):Frame(1.026f,.498f,2.428f,.27f),
            2=>detail?Frame(.674f,1.093f,1.161f,.211f,0,.076f):Frame(.95f,.47f,2.635f,-.441f),
            3=>detail?Frame(.714f,.419f,1.248f,.169f,0,.054f):Frame(.87f,.316f,2.374f,-.176f),
            4=>detail?Frame(1.288f,.368f,1.688f,-.336f):Frame(.933f,.329f,2.46f,.198f),

            _=>detail?Frame(1.396f,.151f,2.172f,curtainSide*1.71f):Frame(1.298f,.145f,3.476f,curtainSide*1.21f,-curtainSide*.54f)
        };
    }
    internal void PoseFamily(){
        if(Island!=0 && Island!=5 || !HasVisit(Island))return;
        bool rabbit=Island==0;
        var newcomer=returned[Island];
        var parent=models[ShoreVisit.Heart(Island)];
        var forward=rabbit?newcomer.forward:-newcomer.forward;
        var next=Vector3.ProjectOnPlane(newcomer.position-Heart,Y).normalized;
        // Preserve the sidestep already resolved against both visitors.
        parent.rotation=Quaternion.LookRotation(forward+next*(rabbit?.48f:.712f));
    }
    internal void FrameVisit(RainRitual visit,float aspect,ref Vector3 eye,ref Vector3 focus,out float lens){
        // Hold each line as long as desired. A new page moves closer instead
        // of cutting across the table or resetting the orbit.
        var start=VisitShot(false);
        var end=VisitShot(true);
        float fraction=SmoothStep(0,1,InverseLerp(.03f,1.926f,visit.SceneAge));
        float amount=.19f*fraction;
        amount+=.81f*SmoothStep(0,1,InverseLerp(0,1.07f,visit.VisitTime));
        var shot=RelicView.Interpolate(start,end,amount);
        lens=62;
        // Lift the subject above the lower dialogue panel.
        var up=Vector3.ProjectOnPlane(Y,shot.direction).normalized;
        TideResponseCamera.Compose(shot.center-up*shot.height*.103f,shot.direction,shot.reach,shot.height*1.187f,
            1,aspect,ref eye,ref focus,ref lens,new RelicSubject(returned[Island],models[ShoreVisit.Heart(Island)]));
    }
}

internal sealed partial class RainRitual {
    internal float VisitTime {get;private set;}
}

internal static partial class RelicWork {
    internal static void HomeThings(ForestMesh m,int island){
        switch(island){
            case 0:
                ShoreHare.Build(m,false);
                var p=Y*.19f+Z*.88f;
                m.Oval(p,Vector3.one*.139f,Heart,Flame,19,12);
                for(int j=0;j<7;j++){
                    var d=Rad(j*Tau/7);
                    Leaf(m,p-Y*.141f,p+d*.236f,p+d*.225f-Y*.041f,Vector3.Cross(d,Y)*.061f,d*.041f,Teal,Jade,Lining);
                }
                break;
            case 1:LetterBuds(m);break;
            case 2:Supper(m);break;
            case 3:Nest(m);break;
            case 4:Umbrellas(m);break;
            case 5:FrontRow(m);break;
            default:ShadeWeave(m);break;
        }
    }
    static void LetterBuds(ForestMesh m){
        var origin=Y*.733f;
        Vector3 Page(float u,float v){
            float x=(u-.5f)*.872f;
            float z=(v-.5f)*.59f;
            float y=.011f*Sin(6*u)+.01f*Sin(9*v)+.119f*Pow(u,6)*Pow(v,3);
            return origin+X*(x+.074f*z)+Y*y+Z*(z-.099f*x);
        }
        m.Enamel(18,15,Page,(u,v)=>Color.Lerp(C(0xe6b47b),Ivory,.6f+.11f*Sin(v*19)),Paper);
        for(int k=0;k<2;k++)Line(m,t=>Page(.057f+t*.886f,.09f+k*.82f)+Y*.003f,.004f,.004f,Maple,Timber,17,5);
        for(int j=0;j<3;j++){
            float u=.4f+.156f*j;
            var o=Page(u,.5f)+Y*.005f;
            m.Oval(o,new Vector3(.027f,.006f,.028f),Ink,Timber,12,6);
            if(j!=2)continue;
            var stem=o+Y*.243f-X*.052f;
            Line(m,t=>Vector3.Lerp(o,stem,t)+Z*.024f*Sin(PI*t),.012f,.006f,Moss,Petal,12);
            for(int i=-1;i<=1;i+=2){
                var d=X*i;
                var tip=stem+d*(.185f+.051f*i)+Y*(.081f+.057f*i);
                Leaf(m,stem,stem+d*.148f+Y*.153f,tip,(Z+Y*.43f)*.081f,Y*.034f,Moss,Lime,Petal,true);
                m.Oval(tip-Y*.018f,new Vector3(.013f,.022f,.013f),Jade,Moon,9,6);
            }
        }
        var pin=Page(.107f,.39f)+Y*.031f;
        m.Oval(pin,new Vector3(.085f,.024f,.085f),Red,Braid,18,6);
        Seal(m,pin+Y*.021f,X,Z,.071f,Gold);
    }
    static void Supper(ForestMesh m){
        // A little vermilion lacquer tray with mismatched bowls. On the
        // farther side a second scoop of rice rises above the blue rim.
        var tray=Y*.382f;
        m.Box(tray,new Vector3(1.555f,.111f,.965f),Bark,Timber,false);
        m.Box(tray+Y*.057f,new Vector3(1.438f,.015f,.863f),C(0x812d24),Timber,false);
        for(int s=-1;s<=1;s+=2){
            var u=X*s;
            var v=Z*s;
            m.Box(tray+u*.728f,new Vector3(.073f,.227f,.968f),Wood,Timber,false);
            m.Box(tray+v*.449f,new Vector3(1.529f,.145f,.046f),Red,Timber,false);
            Rail(m,tray+v*.449f+Y*.076f-X*.718f,tray+v*.449f+Y*.076f+X*.718f,.011f,Gold,Gilt);
            for(int j=-1;j<=1;j+=2){
                var foot=u*.636f+Z*(.382f*j);
                Turning(m,foot,1,Wood,Timber,13,(-.286f,.069f),(.109f,.076f),(.14f,.051f),
                    (.207f,.048f),(.263f,.076f),(.305f,.089f),(.347f,.056f));
                Turning(m,foot,1,Aged,Copper,14,(-.123f,.081f),(.038f,.097f),(.059f,.094f),(.083f,.073f));
                Band(m,foot+Y*.064f,.089f,.008f,Brass,Gilt,15);
                Band(m,foot+Y*.256f,.079f,.008f,Gold,Gilt,13);
            }
            var p=tray+u*.331f+Y*.069f+v*.046f;
            var paint=s==1?Azure:Teal;
            Turning(m,p,1,Ivory,Glaze,36,(0,.127f),(.039f,.131f),(.063f,.157f),
                (.096f,.213f),(.162f,.247f),(.215f,.263f),(.233f,.269f),
                (.246f,.253f),(.234f,.242f),(.148f,.211f),(.073f,.127f),(.066f,0));
            Band(m,p+Y*.036f,.134f,.011f,paint,Glaze,31);
            Band(m,p+Y*.206f,.264f,.008f,paint,Glaze,32);
            Band(m,p+Y*.238f,.264f,.005f,Gold,Gilt,31);
            for(int j=0;j<16;j++){
                var d=Rad(j*Tau/16);
                var tip=p+d*.257f+Y*.176f;
                Leaf(m,p+d*.189f+Y*.076f,p+d*.271f+Y*.137f,tip,Vector3.Cross(d,Y)*.034f,d*.019f,
                    paint,Teal,Glaze,false,6);
                m.Oval(tip,Vector3.one*.014f,paint,Glaze,6,4);
            }
            var fill=p+Y*.205f;
            if(s==1){
                m.Oval(fill,new Vector3(.242f,.101f,.242f),Ivory,Paper,24,10);
                for(int k=0;k<107;k++){
                    float r=.233f*Sqrt(k/107f);
                    var q=fill+Rad(k*2.39996f)*r+Y*(.099f*Sqrt(1-r*r/.058f));
                    m.Oval(q,new Vector3(.028f,.017f,.019f),k%7==0?C(0xffce7d):Ivory,Paper,7,4);
                }
            }else{
                m.Oval(fill,new Vector3(.241f,.016f,.241f),C(0xaa4020),Glaze,24,7);
                for(int j=0;j<12;j++){
                    var q=fill+Rad(j*2.12f)*(.07f+.086f*j/12)+Y*.018f;
                    if(j%3==2)m.SeaRing(q,X,Z,.023f,.009f,Lime,Petal,12,5);
                    else m.Oval(q,new Vector3(.046f,.019f,.028f),j%2==0?Peach:Ivory,Glaze,9,5);
                }
            }
            // Two curls of steam use thin, fading strands in the same mesh.
            for(int j=0;j<2;j++){
                int start=m.Mark;
                var origin=fill+X*(j==0?-.074f:.081f);
                float size=j==0?.39f:.551f;
                Line(m,t=>origin+Y*(size*t)+X*(.07f*Sin(t*6.42f+j))+
                    Z*(.04f*Cos(t*5.7f+s)),.013f,.002f,Ivory,41,16,5);
                m.Pivot(start,24,origin);
            }
            for(int j=-1;j<=1;j+=2){
                var a=tray-v*(.327f+.028f*j)+Y*.089f;
                m.Tube(a-X*.619f,a+X*.491f,.014f,.006f,Wood,8,Timber,false);
                Rail(m,a-X*.557f,a-X*.451f,.015f,Gold,Gilt,7);
            }
        }
    }
    static void Hatchling(ForestMesh m,Vector3 at,float size,float yaw,Color plumage,bool sleepy){
        var look=Quaternion.Euler(0,yaw,0);
        var across=look*X;
        var outwards=look*Z;
        Vector3 Point(float x,float y,float z=0)=>at+size*(x*across+y*Y+z*outwards);
        var warm=C(0xffda97);
        int start=m.Mark;
        m.Oval(Point(0,.192f),new Vector3(.185f,.203f,.195f)*size,plumage,Plume,19,12);
        m.Oval(Point(0,.168f,.085f),new Vector3(.139f,.156f,.137f)*size,warm,Plume,15,10);
        m.Oval(Point(0,.361f,.036f),Vector3.one*(.198f*size),plumage,Plume,24,15);
        for(int k=-1;k<=1;k+=2){
            float side=k;
            var d=across*k;
            var eye=Point(k*.087f,.382f,.207f);
            m.Oval(eye-Y*(.052f*size),new Vector3(.051f,.026f,.021f)*size,Peach,Plume,10,7);
            if(sleepy){
                Line(m,t=>eye+across*((t-.5f)*.083f*size)-Y*(.012f*size*Sin(t*PI)),
                    .006f*size,.007f*size,Ink,Glaze,10,6);
            }else{
                m.Oval(eye,new Vector3(.031f,.038f,.029f)*size,Black,Glaze,12,8);
                m.Oval(eye+(Y*.012f+outwards*.025f+X*.006f)*size,Vector3.one*.009f*size,Ivory,Flame,7,4);
            }
            for(int j=0;j<5;j++){
                var a=Point(side*.163f,.273f-j*.021f);
                var b=Point(side*.229f,.209f-j*.032f,-.061f);
                var c=Point(side*.149f,.19f-j*.026f,-.241f);
                Leaf(m,a,b,c,Y*.053f*size,d*.029f*size,plumage,Ivory,Plume,false,8);
            }
            var leg=Point(.076f*k,.037f);
            for(int j=-1;j<=1;j++)Rail(m,leg,Point(.076f*k+.021f*j,0,.077f),.012f*size,Peach,Copper,6);
        }
        for(int j=-1;j<=1;j++)Leaf(m,Point(j*.022f,.536f),Point(j*.042f,.611f,-.047f),
            Point(j*.068f,.617f-.023f*Abs(j),.05f),across*.026f*size,Y*.014f*size,plumage,Ivory,Plume,false,7);
        m.Tube(Point(0,.337f,.209f),Point(0,.313f,.299f),.054f*size,.008f*size,Gold,12,Copper,false);
        m.Pivot(start,25,at);
    }
    static void ReedBase(ForestMesh m){
        // Flatten a bundle of willow into the wet hollow. The outer coils
        // turn up into the basket rim, and hide the seam on a cross-slope.
        Vector3 Rim(float a)=>X*(Cos(a)*.451f)+Z*(Sin(a)*.372f);
        m.Enamel(4,42,(u,t)=>Rim(Tau*t)*(.93f+.041f*Sin(PI*u))+Y*(u*.303f-.226f),
            (u,t)=>Color.Lerp(Bark,Maple,u),Timber,true);
        for(int i=0;i<4;i++){
            float h=-.037f+i*.028f;
            float sign=(i&1)==0?1:-1;
            Line(m,t=>Rim(Tau*t)*(1+.018f*sign*Sin(14*Tau*t))+Y*(h+.008f*Cos(7*Tau*t)),
                 .019f,.019f,i==2?Maple:Wood,Braid,84,6);
        }
        for(int i=0;i<14;i++){
            float a=Tau*i/14;
            Line(m,t=>Rim(a+.049f*t)*(1.035f+.023f*Sin(PI*t))+Y*(t*.099f-.026f),
                 .014f,.014f,i%3==1?Red:Brass,Braid,7,5);
        }
        // Run two bent canes from the basket up to the broad sheltering leaf.
        var stem=Y*.046f+Z*.484f-X*.623f;
        for(int j=-1;j<=1;j+=2){
            var start=Rim(2.43f+j*.41f)+Y*.034f;
            var b=stem+Y*.092f-X*.041f;
            Line(m,t=>Vector3.Lerp(start,b,t)-Y*(.063f*Sin(PI*t)),.024f,.018f,Wood,Braid,13);
        }
    }
    static void Nest(ForestMesh m){
        ReedBase(m);
        var at=Y*.046f;
        Weave(m,at,.42f,.433f,.686f,.553f);
        for(int i=0;i<63;i++){
            float a=i*2.4f;
            var d=Rad(a);
            float r=.581f*Sqrt(i/63f);
            var root=at+Y*.367f+Vector3.Scale(d,new Vector3(1,1,.74f))*r;
            var petalTip=root+d*.173f+Y*(.05f+.082f*Sin(a));
            Leaf(m,root,root+d*.12f+Y*.121f,petalTip,Vector3.Cross(Y,d)*.085f,Y*.031f,
                i%4==0?Red:Pink,i%3==0?Pink:Ivory,Petal,false,7);
        }
        Hatchling(m,ChickFoot(3,0),.804f,151,Teal,true);
        Hatchling(m,ChickFoot(3,1),.949f,181,Peach,true);
        Hatchling(m,ChickFoot(3,2),.782f,223,Azure,true);
        var stalk=at+Z*.484f-X*.623f;
        var bud=at+Y*1.173f+Z*.41f-X*.128f;
        Line(m,u=>Vector3.Lerp(stalk,bud,u)-X*.32f*Sin(PI*u),.023f,.013f,Moss,Petal,17);
        int mark=m.Mark;
        var tip=Y*1.119f-Z*.357f+X*.842f;
        Leaf(m,bud,Y*1.74f+Z*.111f+X*.71f,tip,(Z*.593f+X*.193f),Y*.144f,Moss,Lime,Petal,true,26);
        m.Oval(tip-Y*.047f,new Vector3(.041f,.063f,.041f),Jade,Moon,13,8);
        m.Pivot(mark,26,bud);
    }
    static void Umbrellas(ForestMesh m){
        for(int s=-1;s<=1;s+=2){
            bool red=s==-1;
            float r=red?.671f:.729f;
            var pole=X*(s*.627f)+Z*(s*.067f);
            // A glazed drain socket catches the drips from each paper canopy.
            var ceramic=red?Teal:Red;
            Turning(m,pole,1,ceramic,Glaze,22,(-.207f,.129f),(.018f,.162f),(.044f,.178f),
                (.074f,.173f),(.113f,.132f),(.139f,.089f),(.178f,.073f),(.179f,.028f));
            Band(m,pole+Y*.052f,.176f,.008f,Brass,Gilt,23);
            Band(m,pole+Y*.176f,.072f,.011f,Gold,Gilt,19);
            for(int k=0;k<8;k++){
                var d=Rad(Tau*k/8);
                Rail(m,pole+Y*.092f+d*.155f,pole+Y*.126f+d*.112f,.009f,Brass,Gilt,5);
            }
            var up=(Y+X*(s*.118f)-Z*.153f).normalized;
            var side=Vector3.Cross(up,Z).normalized;
            var across=Vector3.Cross(side,up);
            var tip=pole+up*(red?1.526f:1.773f);
            m.Tube(pole-up*.347f,tip+up*.104f,.026f,.021f,Maple,11,Timber,false);
            m.Oval(tip+up*.052f,Vector3.one*.069f,Brass,Gilt,13,7);
            for(int j=0;j<3;j++){
                var bottom=pole+up*(.188f+j*.334f);
                Rail(m,bottom,bottom+up*.041f,.031f,Brass,Gilt);
            }
            Vector3 Cap(float t,float v){
                float a=v*Tau;
                var d=side*Cos(a)+across*Sin(a);
                return tip+r*t*(d*(.979f+.018f*Cos(16*a))-up*(.242f+.31f*t+.028f*Cos(16*a)));
            }
            m.Enamel(13,96,Cap,(t,v)=>Color.Lerp(red?Red:Teal,red?Peach:Jade,
                .52f+.21f*Cos(Tau*16*v)-.146f*Sin(11*t)),Paper,true);
            for(int i=0;i<16;i++){
                float v=i/16f;
                Line(m,t=>Cap(t,v),.009f,.012f,Wood,Timber,13,5);
                Rail(m,tip-up*.57f,Cap(.697f,v),.012f,Gold,Copper,7);
                var edge=Cap(1,v);
                m.Oval(edge,Vector3.one*.026f,Gold,Gilt,8,6);
                var leaf=Cap(.781f,v+.03125f);
                Leaf(m,leaf,leaf+up*.089f,Cap(.512f,v+.03125f)+up*.011f,
                    Vector3.Cross(leaf-tip,up)*.114f,up*.021f,Gold,Ivory,Paper,false,7);
                if(i%3==1){
                    int mark=m.Mark;
                    var drop=edge-Y*.057f;
                    m.Oval(drop,new Vector3(.019f,.039f,.019f),Jade,Moon,10,7);
                    m.Pivot(mark,27,drop);
                }
            }
            Line(m,u=>Cap(1,u),.013f,.013f,Gold,Gilt,96,5);
            Line(m,u=>Cap(.882f,u),.006f,.006f,Ivory,Paper,96,5);
            Tassel(m,Cap(1,s==1?.875f:.622f),.241f,.28f*s);
        }
    }
    static Vector3 ChickBranch(float u)=>X*(2.37f*u-1.17f)+Y*(.584f+.279f*u+.053f*Sin(PI*2*u))+Z*(.114f*Cos(6*u));
    internal static Vector3 ChickFoot(int island,int i){
        if(island==5)return ChickBranch(.303f+.219f*i)+Y*(.111f-.019f*i);
        var at=Y*.046f;
        return i==0?at+Y*.386f-X*.364f:i==1?at+Y*.401f+Z*.099f:at+Y*.381f+X*.353f;
    }
    static void FrontRow(ForestMesh m){
        Line(m,ChickBranch,.137f,.051f,Maple,Timber,27,11);
        for(int i=0;i<2;i++){
            var root=ChickBranch(.202f+i*.634f);
            // The bend returns to the foot before the roots branch. Keep a
            // solid trunk across the collar even on the low side of a slope.
            Vector3 Stem(float t){
                float y=root.y-1.17f*t;
                float curve=Sin(PI*t)*SmoothStep(0,1,InverseLerp(.023f,.328f,y));
                return root-Y*(1.17f*t)+X*((i==0?.093f:-.093f)*curve);
            }
            Line(m,Stem,.076f,.137f,Wood,Timber,24,10);
            // Fork the planted ends of the driftwood instead of sawing them
            // off in mid-air. Each root follows the leg's own patch of shore.
            var foot=new Vector3(root.x,0,root.z);
            for(int j=0;j<4;j++){
                float a=.37f*i+Tau*(j+.26f)/4;
                var d=Rad(a);
                float spread=.298f+.057f*Cos(a*1.4f);
                Line(m,t=>foot+d*(.062f+spread*t)+Y*(.178f-.308f*t-.044f*Sin(PI*t))+
                     Rad(a+PI*.5f)*(.051f*Sin(PI*t)),.081f,.027f,j==2?Maple:Wood,Timber,10,7);
            }
            for(int j=0;j<3;j++)
            {
                float u=(root.y-.178f-.024f*j)/1.17f;
                Band(m,Stem(u),Lerp(.076f,.137f,u),.014f,j==1?Red:Brass,Braid,15);
            }
            var q=ChickBranch(.061f+.911f*i);
            var b=q+Y*.331f+X*(i==0?-.123f:.086f);
            Rail(m,q,b,.031f,Wood,Timber);
            for(int k=-1;k<=1;k+=2){
                var d=Rad(k*1.21f+i*2.7f);
                Leaf(m,b,b+Y*.142f+d*.151f,b+d*.289f,Vector3.Cross(d,Y)*.098f,Y*.053f,Teal,Lime,Petal,true);
            }
        }
        for(int i=0;i<3;i++){
            Hatchling(m,ChickFoot(5,i),i==1?1.091f:.866f,158+i*28,
                i==0?Azure:i==1?Teal:Maple,false);
        }
        var top=Y*1.779f+Z*.283f+X*.816f;
        var hook=ChickBranch(.939f);
        Line(m,t=>Vector3.Lerp(hook,top,t)+X*.329f*Sin(t*PI),.043f,.021f,Wood,Timber,16);
        Lantern(m,top-Y*.272f,.219f);
    }
    static void ShadeWeave(ForestMesh m){
        for(int s=-1;s<=1;s+=2){
            var post=Z*(s*.633f);
            Turning(m,post,1,Ash,Rock,10,(-.27f,.132f),(.047f,.186f),(.113f,.134f),(.118f,.066f));
            Band(m,post+Y*.123f,.079f,.016f,Brass,Gilt,16);
            Turning(m,post,1,Wood,Timber,13,(-.263f,.062f),(.193f,.061f),(.221f,.086f),(.274f,.058f),
                (2.28f,.043f),(2.3f,.079f),(2.361f,.061f));
            for(int j=0;j<8;j++)Band(m,post+Y*(.286f+.284f*j),.06f,.008f,Gold,Gilt,14);
            m.Oval(post+Y*2.396f,Vector3.one*.069f,Jade,Glaze,11,7);
        }
        Rail(m,Y*2.226f-Z*.66f,Y*2.226f+Z*.66f,.049f,Teal,Copper);
        int weave=m.Mark;
        for(int k=0;k<21;k++){
            float top=2.211f-.087f*k;
            m.Enamel(17,3,(t,v)=>X*(.048f*Sin(7.11f*t+.127f*k)+.026f*(v-.5f))+
                Z*(1.194f*t-.597f)+Y*(top-v*.073f),
                (t,v)=>Color.Lerp(Moss,Jade,.271f+.183f*Sin(k*3.1f)+.126f*Sin(v*PI)),Paper);
        }
        for(int s=-2;s<=2;s++){
            float t=.5f+.221f*s;
            Vector3 At(float v)=>X*(.048f*Sin(7.11f*t+.127f*20*v)+.026f*Cos(PI*20*v))+
                Z*(1.194f*t-.597f)+Y*(2.217f-1.863f*v);
            Line(m,At,.008f,.009f,Gold,Braid,74,5);
            m.Oval(At(1),new Vector3(.029f,.076f,.029f),Teal,Glaze,11,7);
            if(s%2==0)Tassel(m,At(1),.141f,.09f);
        }
        m.Pivot(weave,28,Y*2.216f);
    }
}
