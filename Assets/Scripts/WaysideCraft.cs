using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Feature=WildAtlas.Feature;

// Render shells and simple collision parts share the same local anchors.
// The atlas retains a collider at every solid site when the art is culled.
internal sealed partial class WaysideCraft {
    readonly ForestMesh m;
    readonly bool fine;
    readonly int design;
    const int Board=0,Trunk=1,Rock=2,Metal=3,Silk=4,Foliage=5,Lamp=6,Water=7,
        Paper=8,Paint=9,Bell=10,Shell=11,Fibre=12,Tile=13,Flower=14,Glaze=15;
    const float Tau=PI*2;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Axis(float a)=>new Vector3(Cos(a),Sin(a),0);
    static readonly Color Bark=C(0x674331),Oak=C(0xad714b),Cedar=C(0xc89459),Rope=C(0xe2b676),
        Teal=C(0x247b7e),Ink=C(0x27243a),Gold=C(0xeeb454),Old=C(0x97662d),Cream=C(0xffe8b9),
        Flame=C(0xffc754),ShellPink=C(0xffab89),Rose=C(0xcb4951),Leaf=C(0x428548),
        Moss=C(0xa3b83d),Aqua=C(0x6cf7d8),Night=C(0x32536b),Slate=C(0x716962),Salt=C(0xcac3ab);
    readonly Color accent,warm;
    internal WaysideCraft(Feature feature,int version,bool near){
        fine=near;design=version;
        int seed=47413+(int)feature*197+version*921;
        m=new ForestMesh(seed,near?ForestMesh.Detail.World:ForestMesh.Detail.Distant);
        accent=feature==Feature.Refuge?C(RainBell.Pigment(version)):
            version==0?Teal:version==1?Rose:Night;
        warm=Color.Lerp(Cream,accent,.28f);
        switch(feature){
            case Feature.Refuge:Refuge();break;
            case Feature.Nursery:Basin();break;
            case Feature.MossLog:Log();break;
            case Feature.Birdhouse:Nest();break;
            case Feature.StoneGate:Gate();break;
            case Feature.Tea:Camp();break;
            case Feature.Kites:Kite();break;
            case Feature.Cairn:Cairn();break;
            case Feature.Apiary:Honey();break;
            case Feature.Tidal:Dinghy();break;
            case Feature.Dial:SunDial();break;
            case Feature.MoonBloom:MoonBloom();break;
            case Feature.Pipes:Panpipes();break;
            case Feature.Geode:Vein();break;
            case Feature.Conch:Conch();break;
            case Feature.Chimes:ChimeStand();break;
            case Feature.Ledge:RockSeat();break;
            case Feature.Arch:Arch();break;
            case Feature.Scree:case Feature.FernBed:case Feature.Meadow:Outlying(feature);break;
        }
    }
    internal Mesh Bake(string label,bool solid){
        var mesh=m.Bake(label,solid);
        if(!solid){
            var b=mesh.bounds;b.Expand(1.16f);mesh.bounds=b;
            mesh.UploadMeshData(true);
        }
        return mesh;
    }
    void Timber(Vector3 a,Vector3 b,float r,Color tint,bool solid=true,float tip=1,int surface=Board){
        m.Tube(a,b,r,r*tip,tint,fine?9:5,surface,solid && fine);
    }
    void BoardBox(Vector3 q,Vector3 size,Color tint,bool solid=true,int surface=Board)=>
        m.Box(q,size,tint,surface,solid && fine);
    void TiltBox(Vector3 q,Vector3 size,Vector3 euler,Color tint,bool solid=true,int surface=Board){
        int start=m.VertexCount;BoardBox(q,size,tint,solid,surface);
        m.RotateFrom(start,q,Quaternion.Euler(euler));
    }
    void Stone(Vector3 q,Vector3 size,Color tint,bool solid=true){
        int first=m.SkinStart;
        m.Oval(q,size,tint,Rock,fine?10:6,fine?6:4);
        if(fine && solid)m.SolidSkin(first,ForestMesh.Skin.Structure,.113f);
    }
    void Cord(Vector3 a,Vector3 b,float sag,float radius,Color tint,int k=Fibre){
        int n=fine?9:3;
        var last=a;
        for(int j=1;j<=n;j++){
            float u=(float)j/n;
            var q=Vector3.Lerp(a,b,u)-Y*(sag*4*u*(1-u));
            m.Tube(last,q,radius,radius,tint,fine?5:3,k,false);last=q;
        }
    }
    void Ring(Vector3 at,Vector3 x,Vector3 y,float r,float tube,Color tint,int kind=Metal,int steps=24){
        m.SeaRing(at,x,y,r,tube,tint,kind,fine?steps:Max(7,steps/2),fine?6:4);
    }
    void Orb(Vector3 at,float r,Color tint,int k=Lamp){
        m.Oval(at,Vector3.one*r,tint,k,fine?9:6,fine?6:4);
    }
    void Chime(Vector3 q,float r,Color tint){
        var end=q-Y*r*2.28f;
        m.Tube(q,end,.11f*r,.11f*r,Rope,5,Fibre,false);
        m.Tube(end,end-Y*r*1.23f,.34f*r,r,tint,fine?11:6,Bell,false);
        if(fine)Ring(end-Y*r*1.23f,X,Z,r,.078f*r,Gold,Bell,16);
        Orb(end-Y*r*1.46f,r*.35f,Flame);
        if(fine){
            var tail=end-Y*(r*1.57f);
            m.Quad(tail-X*r*.42f,tail+X*r*.42f,tail+V(.821f,-2.2f,.27f)*r,tail+V(-.013f,-2.2f,.27f)*r,warm,Silk);
        }
    }
    void Lantern(Vector3 q,float r,Color tint){
        m.Oval(q,V(r,r*1.327f,r),tint,Lamp,fine?12:6,fine?8:4);
        m.Tube(q-Y*r*1.37f,q-Y*r*1.13f,.626f*r,.779f*r,Old,8,Metal,false);
        m.Tube(q+Y*r*1.06f,q+Y*r*1.41f,.856f*r,.383f*r,Gold,8,Metal,false);
        if(!fine)return;
        Ring(q+Y*r*1.416f,X,Y,.472f*r,.058f*r,Gold,Metal,16);
        for(int i=0;i<7;i++){
            var d=Rad(Tau*i/7);
            m.StemArc(q-Y*r*1.234f+d*r*.501f,q+d*r*1.227f,q+Y*r*1.14f+d*r*.49f,
                .036f*r,.036f*r,Old,5,Metal);
        }
        Ring(q,X,Z,r,.029f*r,Gold,Metal);
    }
    void Vine(Vector3 q,float h,int n=12){
        var last=q;
        for(int i=1;i<=n;i++){
            float f=(float)i/n;
            var next=q+V(.093f*Sin(i*.923f),-f*h,.063f*Cos(1.07f*i));
            m.Tube(last,next,.024f,.019f,Leaf,4,Foliage,false);
            var d=Rad(2.399f*i);
            var w=Vector3.Cross(Y,d);
            m.BankLeaf(next,d*(.15f+.132f*(1-f))-Y*.178f,w*.111f,i%3==0?Moss:Leaf,Foliage);
            if(i%4==1)Orb(next+d*.079f,.073f,ShellPink,Flower);
            last=next;
        }
    }
    void Fan(Vector3 q,float size,int total=13){
        int n=fine?total:4;
        for(int j=0;j<n;j++){
            var d=Rad(2.39996f*j);
            var end=(d*m.Range(.42f,.82f)+Y*m.Range(.29f,.89f))*size;
            var w=Vector3.Cross(Y,d)*(.159f*size);
            if(fine)m.BankLeaf(q,end,w,j%3==0?Moss:Leaf,Foliage,true);
            else m.Quad(q,q+end*.54f-w,q+end,q+end*.59f+w,Leaf,Foliage);
        }
    }
    void Pebbles(Vector3 q,float span){
        for(int i=0;i<(fine?7:3);i++){
            var off=Rad(2.39996f*i)*m.Range(.48f*span,span);
            float s=m.Range(.147f,.37f);
            Stone(q+off-Y*.072f,V(s,s*.593f,s*.827f),i%3==2?Slate:Salt,false);
            if(fine && i%2==1)Fan(q+off-Y*.15f,s*2.37f,8);
        }
    }
    void Pennants(Vector3 a,Vector3 b,int count,float sag,float size){
        Cord(a,b,sag,.024f,Rope);
        Vector3 At(float t)=>Vector3.Lerp(a,b,t)-Y*(4*sag*t*(1-t));
        for(int i=0;i<count;i++){
            var l=At((i+.1f)/count);var r=At((i+.9f)/count);
            var tail=(l+r)*.5f-Y*size+Z*(.169f*size);
            var tone=i%3==0?Cream:i%3==1?accent:Rose;
            m.Quad(l,r,tail+(r-l)*.096f,tail-(r-l)*.096f,tone,Silk);
            if(fine){
                var u=Vector3.Lerp(l,tail,.159f);var v=Vector3.Lerp(r,tail,.159f);
                m.Quad(u+Z*.008f,v+Z*.008f,Vector3.Lerp(v,tail,.062f)+Z*.008f,Vector3.Lerp(u,tail,.062f)+Z*.008f,Gold,Silk);
            }
        }
    }
    void Basin(){
        // A rock cup, lotus pads and a bamboo spillway for the frogs.
        Stone(-Y*.095f,V(1.576f,.55f,1.37f),Slate);
        Ring(Y*.414f,X,Z,1.126f,.181f,Salt,Rock);
        m.Tube(Y*.42f,Y*.509f,1.121f,1.115f,Teal,24,Water,false);
        for(int i=0;i<(fine?8:3);i++){
            var q=Y*.528f+Rad(i*2.4f)*(.615f+.147f*Sin(i));
            m.Oval(q,V(.189f,.022f,.233f),i%2==1?Moss:Leaf,Foliage,7,3);
            if(i%3!=0 || !fine)continue;
            for(int j=0;j<8;j++){
                var d=Rad(Tau*j/8);
                m.BankLeaf(q,d*.144f+Y*.123f,Vector3.Cross(Y,d)*.067f,warm,Flower);
            }
            Orb(q+Y*.1f,.048f,Gold);
        }
        var post=V(-.92f,0,-1);
        Timber(post-Y*.94f,post+Y*1.779f,.126f,Moss);
        var head=post+V(.464f,1.235f,.773f);
        Timber(post+Y*1.532f,head,.109f,Cedar,false);
        Ring(head,X,Y,.109f,.018f,Oak);
        if(fine){
            for(int i=0;i<5;i++){
                var q=post+Y*(.42f+i*.314f);
                Ring(q,X,Z,.126f,.018f,Gold);
            }
            var prev=head;
            for(int j=1;j<=10;j++){
                float t=j*.1f;
                var q=head+V(.217f*t,-.781f*t*t,.31f*t);
                Timber(prev,q,.026f,Aqua,false,.872f,Water);prev=q;
            }
            for(int i=0;i<2;i++)Ring(prev+Y*(.067f+i*.005f),X,Z,.149f+i*.123f,.007f,Aqua,Water);
            Vine(post+Y*1.726f,.973f);
        }
        Fan(V(1.1f,-.1f,-.943f),1.277f);
        Pebbles(Vector3.zero,1.811f);
    }
    void Log(){
        float len=1.637f+design*.178f;
        var core=V(0,.311f,0);
        Timber(core-X*len,core+X*len,.54f,Bark,true,.842f,Trunk);
        for(int s=-1;s<=1;s+=2){
            var end=core+s*X*(len+.007f);
            float r=s<0?.458f:.4f;
            Timber(end,end+X*s*.026f,r,Cedar,false,.995f);
            if(fine)for(int k=1;k<6;k++)Ring(end+X*s*.032f,Y,Z,r*k*.164f,.009f,Oak,Board,20);
            Orb(end+X*s*.034f,.051f,Oak,Trunk);
        }
        var twig=core+V(-.766f,.123f,.129f);
        Timber(twig,twig+V(-.47f,1.027f,.159f),.202f,Bark,true,.63f,Trunk);
        Fan(twig+Y*.267f,.816f);
        for(int i=0;i<(fine?16:6);i++){
            var q=core+V(m.Range(-1.43f,1.34f),.388f,m.Range(-.275f,.287f));
            float h=m.Range(.19f,.446f);
            Timber(q,q+Y*h,.042f,Cream,false,.614f);
            m.Oval(q+Y*h,V(.159f,.094f,.162f),i%3==0?Rose:accent,Glaze,8,5);
            if(fine){
                for(int k=0;k<4;k++)Orb(q+Y*(h+.071f)+Rad(1.57f*k)*.079f,.021f,Cream);
                if(i%3==0)Fan(q,.483f,7);
            }
        }
        if(fine)for(int j=0;j<5;j++){
            var q=core+V(.33f+j*.17f,.027f+.199f*Cos(j),.426f);
            m.Oval(q,V(.18f,.067f,.194f),j%2==0?Gold:Cedar,Shell,8,5);
        }
        Pebbles(-Y*.061f,1.487f);
    }
    void Nest(){
        float h=2.68f+.198f*design;
        var perch=Y*h;
        Timber(-Y*1.447f,perch,.137f,Bark,true,.69f,Trunk);
        Timber(perch-Y*.74f,perch+X*1.197f,.083f,Oak,false,.42f);
        Timber(perch-Y*.83f,perch-X*.911f+Y*.256f,.081f,Bark,false,.41f);
        BoardBox(perch,V(1.243f,.144f,1.092f),Cedar);
        BoardBox(perch+Y*.49f,V(.876f,.901f,.757f),accent,true,Paint);
        for(int s=-1;s<=1;s+=2){
            TiltBox(perch+V(.314f*s,1.021f,0),V(.876f,.098f,1.154f),V(0,0,-s*35),s<0?Night:Teal,false,Tile);
            if(fine)for(int j=0;j<4;j++)
                BoardBox(perch+V(.444f*s,.167f+j*.213f,0),V(.044f,.189f,.751f),j%2==0?Oak:Cedar,false);
        }
        var door=perch+V(0,.572f,.392f);
        Timber(door,door+.023f*Z,.181f,Ink,false,1,Paint);
        Ring(door+Z*.033f,X,Y,.186f,.026f,Cream);
        Timber(perch+V(0,.241f,.39f),perch+V(0,.241f,.879f),.048f,Gold,false);
        var nest=perch+V(.97f,-.038f,.034f);
        for(int k=0;k<(fine?6:2);k++)
            Ring(nest+.032f*k*Y,X,Z,.236f+k*.029f,.04f,k%2==1?Oak:Cedar,Fibre,17);
        for(int i=0;i<3;i++){
            var q=nest+Y*.112f+Rad(i*Tau/3)*.118f;
            m.Oval(q,V(.111f,.151f,.111f),i==1?Aqua:Cream,Shell,8,5);
            if(fine)for(int j=0;j<4;j++)Orb(q+Rad(j*2.4f)*.077f+Y*.106f,.013f,Oak,Trunk);
        }
        Chime(perch-X*.831f,.151f,Gold);
        if(fine)Vine(perch-X*.471f+Z*.44f,2.461f,22);
        Fan(-Y*.143f,1.4f);Pebbles(Vector3.zero,.97f);
    }
    void Gate(){
        for(int s=-1;s<=1;s+=2){
            var foot=X*s*1.549f;
            Stone(foot-Y*.138f,V(.761f,.571f,.687f),Slate);
            for(int j=0;j<5;j++){
                float width=j==0?1.02f:j==4?.97f:.723f;
                var q=foot+Y*(.159f+j*.671f);
                BoardBox(q,V(width,.659f,width),j%2==0?Salt:Slate,true,Rock);
                if(j==0 || j==4)BoardBox(q+Y*.306f,V(width*1.093f,.095f,width*1.056f),Old,false,Metal);
            }
            Fan(foot+Z*.464f,1.214f);
        }
        const int blocks=11;
        for(int i=0;i<blocks;i++){
            float a=PI*(i+.5f)/blocks;
            var q=Y*3.027f+Axis(a)*1.557f;
            TiltBox(q,V(i==5?.941f:.717f,.524f,.875f),V(0,0,a*Rad2Deg),
                i==5?accent:i%3==0?Salt:C(0xa59675),true,i==5?Paint:Rock);
        }
        var high=Y*4.082f;
        Ring(high,X,Y,.459f,.046f,Gold);
        Chime(high+Y*.111f,.21f,accent);
        if(fine){
            for(int k=0;k<9;k++){
                var q=Y*3.14f+Axis(k*.352f+.109f)*1.671f+Z*.557f;
                if(k<3 || k>5)Vine(q,m.Range(.542f,2.17f),13);
                else Orb(q,.113f,Flame);
            }
            Pennants(V(-1.67f,3.406f,.521f),V(1.67f,3.46f,.522f),7,.32f,.31f);
        }
    }
    void Camp(){
        // A small timber lean-to. The raised ridge leaves the front open.
        for(int s=-1;s<=1;s+=2){
            var a=V(0,2.527f,s*1.156f);
            var b=V(-1.668f,-.411f,s*1.156f);var c=V(1.668f,-.411f,s*1.156f);
            Timber(b,a,.083f,Bark);Timber(c,a,.083f,Bark);
            if(s==-1)continue;
            var back=-Z*2.342f;
            m.SailPanel(a,b,b+back,a+back,accent,Silk);
            m.SailPanel(a,a+back,c+back,c,warm,Silk);
            Timber(a-Z*2.781f,a+Z*.538f,.063f,Oak);
            for(int j=-1;j<=1;j+=2){
                var edge=j==-1?b:c;
                if(fine)for(int k=2;k<=7;k++){
                    var p=Vector3.Lerp(a,edge,k*.103f);
                    m.Quad(p,p+back,p+back+V(.04f*j,-.057f,0),p+V(.04f*j,-.057f,0),k%2==0?Gold:Cream,Paint);
                }
            }
        }
        BoardBox(V(0,.029f,-.029f),V(2.377f,.369f,2.51f),Bark);
        BoardBox(V(0,.231f,0),V(1.531f,.077f,1.846f),Rose,false,Paint);
        var p0=V(-.66f,.45f,.27f);
        m.Oval(p0,V(.416f,.21f,.398f),warm,Paper,8,5);
        Lantern(V(0,2.097f,1.414f),.213f,Flame);
        Cord(V(0,2.58f,1.414f),V(0,2.416f,1.414f),0,.022f,Bark);
        if(fine){
            Pot(V(.536f,.314f,.659f),.862f);
            for(int j=0;j<4;j++)BoardBox(V(.534f,.358f+.116f*j,-.375f),
                V(.571f,.113f,.376f),j%2==0?Teal:Gold,false,Paper);
            Vine(V(-1.038f,.78f,1.221f),.782f);
        }
        Pebbles(-X*.981f,1.158f);
    }
    void Pot(Vector3 p,float size){
        var q=p+Y*(size*.227f);
        m.Oval(q,V(.289f,.224f,.274f)*size,Teal,Glaze,12,8);
        m.Oval(q+Y*.212f*size,V(.186f,.066f,.182f)*size,Cream,Glaze,12,6);
        Orb(q+Y*.291f*size,.054f*size,Gold,Metal);
        Ring(q+Y*.203f*size,X,Y,.276f*size,.022f*size,Rope,Fibre);
        m.StemArc(q+X*.147f*size,q+X*.417f*size,q+V(.517f,.227f,0)*size,
            .111f*size,.057f*size,Teal,8,Glaze);
        for(int j=-1;j<=1;j+=2){
            var cup=p+V(j*.281f,0,.409f)*size;
            Timber(cup,cup+Y*.141f*size,.078f*size,Cream,false,1.31f,Glaze);
            Ring(cup+Y*.141f*size,X,Z,.101f*size,.011f*size,Gold,Metal,16);
        }
    }
    void Kite(){
        var top=V(.213f,3.421f,-.092f);
        Timber(-Y*.913f,top,.114f,Bark,true,.599f);
        Timber(top-X*.723f,top+X*.718f,.047f,Cedar,false);
        var center=V(.431f,4.857f+.431f*design,.331f);
        var a=center+Y*.792f;var b=center-Y*1.137f;
        Timber(a,b,.021f,Gold,false);
        for(int s=-1;s<=1;s+=2){
            var tip=center+X*(s*1.297f)+Y*.052f-Z*.189f;
            var half=Vector3.Lerp(tip,b,.591f)+X*(s*.158f);
            Timber(center,tip,.021f,Cedar,false);
            m.Quad(a,tip,half,center,accent,Silk);
            m.Quad(center,half,Vector3.Lerp(half,b,.84f),b,Cream,Silk);
            var line=top+X*s*.711f;
            Cord(tip,line,.211f,.012f,Rope);
            if(fine){
                Chime(line,.113f,Cream);
                for(int i=0;i<5;i++){
                    var joint=Vector3.Lerp(a,tip,.196f+.139f*i)+Z*.032f;
                    Timber(joint,Vector3.Lerp(center,half,.196f+.139f*i)+Z*.032f,.011f,Gold,false,1,Silk);
                }
            }
        }
        var q=b;
        for(int j=0;j<14;j++){
            var tail=q+V(.226f,.08f*Cos(j)-.162f,.164f*Sin(1.331f*j));
            m.Quad(q-Y*.086f,q+Y*.086f,tail+Y*.091f,tail-Y*.091f,j%3==1?Cream:Rose,Silk);q=tail;
        }
        Ring(center+Z*.09f,X,Y,.319f,.03f,Gold);
        Orb(center+Z*.091f,.131f,Flame);
        Fan(-X*.215f,1.018f);
        Pebbles(Vector3.zero,1.136f);
    }
    void Cairn(){
        float h=-.352f;
        int count=5+design;
        for(int i=0;i<count;i++){
            float size=.976f-.625f*i/count;
            var q=V(.163f*Sin(design+i),h+size*.311f,.113f*Cos(i*3.62f));
            Stone(q,V(size,size*.427f,size*(.821f+.121f*Sin(i))),i%2==0?Slate:Salt);
            if(fine && i%2==1){
                var d=Y*(size*.107f)+Z*size*.866f;
                Orb(q+d,.069f,Aqua);
            }
            h+=size*.669f;
        }
        var tip=V(0,h+.532f,0);
        if(design==2){
            for(int i=0;i<5;i++){
                var ray=Rad(i*2.4f);
                var a=tip-Y*.541f+ray*.213f;
                var b=a+ray*.266f+Y*(.482f+.291f*i);
                m.Tube(a,b,.129f,.09f,i%2==0?Teal:Night,6,Glaze,false);
                m.Tube(b,b+Y*.252f,.091f,.002f,Aqua,6,Lamp,false);
            }
        }else{
            Ring(tip+X*.071f,X,Y,.56f,.048f,Old);
            Lantern(tip+X*.071f,.206f,design==0?Aqua:Flame);
            if(fine){
                var post=V(-1.42f,3.18f,.011f);
                Timber(post,V(-1.62f,-1.28f,.133f),.071f,Oak);
                Pennants(tip+Y*.548f,post,4,.219f,.337f);
            }
        }
        Pebbles(-Y*.071f,1.35f);
    }
    void Honey(){
        for(int i=-1;i<=1;i+=2){
            var q=V(.417f*i,0,.47f*i);
            Timber(q-Y*1.13f,q+Y*.731f,.093f,Bark);
            q.z=-q.z;
            Timber(q-Y*1.13f,q+Y*.731f,.093f,Bark);
            TiltBox(V(.402f*i,1.884f,0),V(1.004f,.152f,1.698f),V(0,0,-i*22),accent,false,Tile);
        }
        BoardBox(Y*.623f,V(1.781f,.193f,1.439f),Oak);
        for(int j=0;j<5;j++){
            BoardBox(Y*(.793f+j*.204f),V(1.361f,.181f,1.121f),j%2==1?Cedar:Gold);
            if(fine)BoardBox(V(.023f,.764f+j*.204f,.583f),V(1.124f,.043f,.048f),Oak,false);
        }
        var door=V(0,.863f,.61f);
        BoardBox(door,V(.477f,.118f,.073f),Ink,false,Paint);
        BoardBox(door-Y*.073f+Z*.142f,V(.801f,.069f,.436f),Oak,false);
        for(int j=0;j<7;j++){
            var q=V(0,1.37f,.635f)+(j==0?Vector3.zero:Axis(j*PI/3)*.186f);
            m.Tube(q,q+Z*.037f,.104f,.094f,j%3==0?Flame:Gold,6,Lamp,false);
        }
        if(fine){
            for(int s=-1;s<=1;s+=2){
                var jar=V(s*.634f,.883f,.668f);
                m.Oval(jar,V(.144f,.216f,.136f),C(0xf2ac24),Glaze,10,7);
                Timber(jar+Y*.134f,jar+Y*.231f,.116f,Cream,false);
                Ring(jar+Y*.123f,X,Z,.126f,.01f,Rose,Fibre,14);
            }
            Vine(V(-.613f,1.802f,.844f),1.154f,11);
        }
        Fan(X*.99f,.899f);Pebbles(-X*.697f,.977f);
    }
    void Dinghy(){
        // Keel, lapped strakes, open interior, two thwarts and a folded sail.
        float len=2.133f;
        int n=fine?14:7;
        Vector3 Rail(float t,float h,int side){
            float x=2*t-1;
            float width=(.048f+.748f*(1-x*x))*(.553f+.457f*h);
            return V(x*len,h*(.669f+.206f*Pow(x,4))+.342f*x*x-.084f,width*side);
        }
        for(int j=0;j<n;j++){
            float a=(float)j/n,b=(float)(j+1)/n;
            m.SailPanel(Rail(a,0,-1),Rail(a,0,1),Rail(b,0,1),Rail(b,0,-1),Bark,Board);
            for(int s=-1;s<=1;s+=2){
                int planks=fine?4:1;
                for(int k=0;k<planks;k++){
                    float u=(float)k/planks,v=(k+1f)/planks;
                    m.SailPanel(Rail(a,u,s),Rail(b,u,s),Rail(b,v,s),Rail(a,v,s),
                        k==3?accent:k==1?Oak:Cedar,k==3?Paint:Board);
                }
                Timber(Rail(a,1,s),Rail(b,1,s),.041f,Cream,false);
                if(fine && j%2==0)Timber(Rail(a,0,s),Rail(a,1,s),.041f,Bark,false);
            }
        }
        for(int s=-1;s<=1;s+=2)BoardBox(V(s*.914f,.392f,0),V(.361f,.126f,1.28f),Oak);
        var peak=V(-.458f,3.28f+design*.316f,0);
        Timber(V(-.37f,-.293f,0),peak,.081f,Bark,true,.73f);
        Timber(peak-X*.774f,peak+X*1.27f,.049f,Oak,false);
        if(design!=1){
            Vector3 Sail(float u,float t)=>peak+V(1.976f*u-.752f,-1.688f*t-.116f,.021f+.44f*Sin(t*PI)+u*.21f*t);
            for(int j=0;j<7;j++){
                float a=j/7f,b=(j+1)/7f;
                m.Quad(Sail(0,a),Sail(1,a),Sail(1,b),Sail(0,b),j==5?accent:warm,Silk);
            }
        }else Pennants(peak+X*1.266f,V(len,1.143f,0),6,.446f,.341f);
        Cord(peak-X*.736f,V(-len,1.124f,0),.269f,.02f,Rope);
        Lantern(peak+X*1.157f-Y*.52f,.197f,Aqua);
        Timber(peak+X*1.157f,peak+X*1.157f-Y*.269f,.017f,Gold,false);
        if(fine)for(int j=0;j<5;j++){
            var coil=V(.971f,.511f+.046f*j,.023f);
            Ring(coil,X,Z,.26f+j*.009f,.029f,Rope,Fibre,21);
        }
        Fan(-X*1.81f+Z*.43f,1.034f);
    }
}
