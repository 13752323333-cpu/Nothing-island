using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Six communities, with three different makers for each craft. Every
// counter faces the arrival lawn. The return path goes behind the counter.
internal sealed partial class WaysideCraft {
    internal WaysideCraft(int island,bool near){
        fine=near;
        design=island/6;
        m=new ForestMesh(3429+island*179,near?ForestMesh.Detail.World:ForestMesh.Detail.Distant);
        int[] dyes={0x268594,0xef8f4d,0xcb555a,0x5172af,0x669765,0xb59361,
            0xa94036,0x75818b,0x35499c,0x547a8f,0xa86534,0x905788,
            0x289575,0x287fb7,0xe07128,0x9b4f49,0x939247,0x47847e};
        accent=C(dyes[island]);warm=Color.Lerp(Cream,accent,.24f);
        switch(island%6){
            case 0:BeaconHouse();break;
            case 1:Rigger();break;
            case 2:PrintHouse();break;
            case 3:Orrery();break;
            case 4:Pottery();break;
            case 5:Rookery();break;
        }
        Postbox(island%6);
        if(fine){
            for(int j=-1;j<=1;j+=2){
                Pebbles(V(j*2.27f,.03f,.61f),.62f);
                Fan(V(j*2.21f,-.08f,1),.92f);
            }
        }
    }
    void Postbox(int craft){
        var q=V(0,1.097f,1.483f);
        Timber(q-Y*1.72f,q,.13f,Oak);
        Timber(q-Y*1.48f,q-Y*.78f,.222f,Slate,true,1,Rock);
        BoardBox(q,V(.784f,.514f,.43f),accent);
        BoardBox(q-Y*.271f,V(.887f,.092f,.546f),Oak);
        for(int i=-1;i<=1;i+=2)
            TiltBox(q+V(.215f*i,.326f,0),V(.522f,.092f,.618f),V(0,0,-25*i),Bark,false,Tile);
        BoardBox(q+V(0,.129f,.218f),V(.53f,.067f,.021f),Ink,false,Metal);
        if(!fine)return;
        BoardBox(q+V(0,-.093f,.235f),V(.354f,.196f,.021f),Cream,false,Paper);
        Seal(q,craft);
        for(int i=-1;i<=1;i+=2){
            Timber(q+V(.17f*i,0,.248f),q+V(0,-.106f,.248f),.0081f,Old,false,1,Metal);
        }
        Ring(q+V(0,-.538f,0),X,Z,.136f,.017f,Gold);
        Timber(q+V(.392f,.013f,.015f),q+V(.392f,.758f,.015f),.028f,Gold,false);
        m.Web(Pennon,7,4,(u,v)=>q+V(.394f+u*(.449f+.129f*Cos(PI*2*v)),
            .847f-v*.296f-.071f*u,.016f+.086f*Sin(6.1f*u)),
            (u,v)=>v<.026f || v>.973f || u>.974f?Gold:Rose);
    }
    void BeaconHouse(){
        var foot=V(0,0,-.453f);
        float deck=4.23f+design*.671f;
        // A tapering limewash tower with a winding run of portholes.
        for(int i=0;i<7;i++){
            float y=deck*i/7;
            float r=Lerp(1.486f,.836f,i/7f);
            m.Tube(foot+Y*(i==0?-.861f:y),foot+Y*(y+deck/7),r,r-.092f,
                i==0?Slate:(i+design)%3==2?accent:Cream,fine?18:9,Rock,fine);
            if(!fine)continue;
            Ring(foot+Y*y,X,Z,r,.046f,i==0?Oak:Salt,Rock);
            float a=.91f+i*1.11f;
            var axis=Rad(a);
            var window=foot+Y*(y+.352f)+axis*(r-.031f);
            Ring(window,Vector3.Cross(Y,axis),Y,.164f,.039f,Gold,Metal,18);
            m.Tube(window-axis*.031f,window+axis*.031f,.151f,.148f,Night,13,Glaze,false);
            Timber(window-Y*.158f+axis*.046f,window+Y*.151f+axis*.046f,.014f,Old,false);
        }
        var head=foot+Y*deck;
        LanternHouse(foot,head);
        Timber(head-Y*.143f,head+Y*.167f,1.27f,Oak,true);
        for(int i=0;i<12;i++){
            float a=Tau*i/12;
            var post=head+Rad(a)*1.18f;
            Timber(post,post+Y*.796f,.039f,Teal,false,1,Metal);
            if(i%2==0)Timber(head+Rad(a)*.714f,head+Rad(a)*.714f+Y*1.89f,.053f,Bark,false);
            if(fine)Timber(post,post-Y*.89f-Rad(a)*.337f,.078f,Bark,false);
        }
        Ring(head+Y*.815f,X,Z,1.184f,.056f,Gold);
        Ring(head+Y*.44f,X,Z,1.184f,.031f,Teal);
        Lantern(head+Y*.995f,.528f,Flame);
        m.Tube(head+Y*1.862f,head+Y*2.898f,1.18f,.153f,accent,12,Tile,fine);
        Ring(head+Y*1.889f,X,Z,1.18f,.085f,Gold);
        Timber(head+Y*2.71f,head+Y*3.66f,.052f,Old,false,.82f);
        Orb(head+Y*3.695f,.127f,Gold,Metal);
        if(fine){
            var door=foot+V(0,.764f,1.38f);
            BoardBox(door,V(.863f,1.531f,.082f),Teal,false);
            for(int s=-1;s<=1;s+=2){
                Timber(door+V(s*.472f,-.78f,0),door+V(s*.472f,.773f,0),.075f,Cedar,false);
                Vine(head+Rad(.638f+s)*1.26f,1.489f+s*.4f,15);
            }
            Orb(door+X*.293f+Z*.096f,.052f,Gold,Metal);
        }
    }
    void Rigger(){
        float height=4.348f+.438f*design;
        var mast=V(-.786f,0,-.257f);
        Rigging(mast,height);
        Timber(mast-Y*.618f,mast+Y*height,.142f,Oak,true,.422f);
        Timber(mast+V(-1.52f,height*.83f,0),mast+V(2.711f,height*.83f,0),.088f,Cedar);
        var beam=mast+Y*(height*.837f);
        for(int side=-1;side<=1;side+=2){
            var d=side==1?X*2.57f:-X*1.34f;
            Vector3 Sail(float u,float v)=>beam+d*(.062f+u*(.31f+.563f*v))-
                Y*(v*height*.587f)+Z*(.498f*Sin(PI*u)*Sin(PI*v)+.193f*v);
            int across=fine?9:4,down=fine?9:4;
            for(int i=0;i<across;i++)for(int j=0;j<down;j++){
                float u=i/(float)across,v=j/(float)down,b=(i+1f)/across,w=(j+1f)/down;
                var c=i==0 || i==across-1?accent:j%4==1?warm:Cream;
                m.Quad(Sail(u,v),Sail(b,v),Sail(b,w),Sail(u,w),c,Silk);
                if(j==0)Timber(Sail(u,v),Sail(b,v),.034f,Old,false);
                if(i==across-1)Timber(Sail(b,v),Sail(b,w),.034f,Gold,false);
            }
            var pole=V(side*2.08f,0,.66f);
            Pier(pole-Y*.54f,2.51f,Cedar);
            Pennants(mast+Y*height,pole+Y*1.94f,5+design,.316f,.317f);
            Ring(pole+V(0,1.22f,.108f),X,Y,.43f,.106f,Rose,Fibre);
            if(!fine)continue;
            for(int k=0;k<4;k++){
                var v=Axis(k*PI*.5f);
                Timber(pole+v*.41f+V(0,1.22f,.111f),pole+v*.45f+V(0,1.22f,.111f),.114f,Cream,false,1,Fibre);
                Ring(pole+V(.42f*side,.18f+.069f*k,-.642f),X,Z,.421f-k*.038f,.05f,Rope,Fibre);
            }
        }
        for(int i=0;i<9;i++)BoardBox(V(0,-.082f,-1.13f+i*.28f),V(4.37f,.268f,.259f),i%2==0?Cedar:Oak);
        Chime(beam+X*2.48f,.156f,Aqua);
        if(fine){
            for(int s=0;s<2;s++)BoardBox(V(.823f+s*.5f,.33f,-.351f),V(.462f,.573f,.64f),s==0?Oak:Cedar);
            Pot(V(-1.363f,.077f,-.41f),.74f);
        }
    }
    void PrintHouse(){
        Loom();
        var dye=Color.Lerp(accent,Night,.28f);
        for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2)
            Pier(V(1.84f*s,-.63f,1.06f*j),4.19f,Bark);
        CabinRoof(4.58f,3.45f,2.26f,1.526f,dye);
        var beam=V(0,2.986f,-.976f);
        Timber(beam-X*2,beam+X*2,.109f,Cedar);
        for(int s=-1;s<=1;s+=2){
            Timber(beam+X*1.85f*s,beam+X*1.85f*s+2.1f*Z,.091f,Cedar);
            Lantern(V(s*1.746f,2.653f,1.146f),.294f,s==1?warm:Rose);
        }
        // Bolts of dyed fabric hang individually from the back rail.
        for(int j=0;j<5;j++){
            float x=(j-2)*.665f;
            float length=1.56f+.281f*Sin(3.48f*j+1.1f*design);
            var q=beam+V(x,.021f,.127f);
            var tone=design==0 && j==2?Cream:design==1 && j%2==1?Night:
                j%3==0?accent:j%3==1?warm:dye;
            int n=fine?21:7;
            Vector3 Cloth(float u,float v)=>q+V(u*.282f,-v*length,.109f*Sin(5*v)+.036f*Cos(6*u));
            for(int i=0;i<n;i++){
                float v=i/(float)n,b=(i+1f)/n;
                m.Quad(Cloth(-1,v),Cloth(1,v),Cloth(1,b),Cloth(-1,b),i==n-2?Gold:tone,Silk);
            }
            if(!fine)continue;
            DyeMark(j,Cloth,j%3==1?accent:Cream);
            for(int i=-4;i<=4;i++){
                var p=Cloth(i*.22f,1);
                m.Tube(p,p-Y*(.093f+.036f*Cos(i*3)),.014f,.01f,Rope,4,Silk,false);
            }
        }
        BoardBox(V(0,.856f,-.262f),V(3.11f,.166f,.865f),Bark);
        for(int s=-1;s<=1;s+=2){
            BoardBox(V(s*1.264f,.114f,-.253f),V(.177f,1.529f,.73f),Cedar);
            Pot(V(1.286f*s,.898f,-.23f),.58f);
        }
        for(int j=0;j<(fine?7:3);j++){
            var q=V((j%3-1)*.476f,1.021f+(j/3)*.186f,-.21f);
            Timber(q-Z*.257f,q+Z*.282f,.103f,j%2==0?warm:accent,false,1,Silk);
        }
        Pennants(V(-1.842f,3.162f,1.12f),V(1.849f,3.162f,1.12f),9,.311f,.354f);
    }
    void Orrery(){
        var q=Y*2.841f-Z*.557f;
        Almanac(q);
        Timber(V(0,-.52f,-.557f),q-Y*1.286f,.545f,Slate,true,.43f,Rock);
        for(int j=0;j<3;j++){
            float r=.828f-.112f*j;
            var at=V(0,.151f+.191f*j,-.557f);
            Timber(at-Y*.153f,at+Y*.063f,r,j==1?Gold:Night,true,.93f,Rock);
        }
        Orb(q,.47f,Flame);
        for(int i=0;i<4;i++){
            var rot=Quaternion.Euler(29+i*42,37*i+design*24,i*53);
            float r=.79f+.258f*i;
            var a=rot*X;var b=rot*Z;
            Ring(q,a,b,r,i==3?.088f:.047f,i%2==0?Gold:accent,Metal,44);
            var v=i%2==0?a:-b;
            Orb(q+v*r,.151f,i%2==0?Aqua:Rose,Glaze);
            if(!fine)continue;
            for(int k=0;k<24;k++){
                float phase=k*PI/12;
                var arm=a*Cos(phase)+b*Sin(phase);
                Timber(q+arm*r,q+arm*(r+(k%6==0?.188f:.09f)),.017f,Salt,false,1,Metal);
            }
        }
        for(int s=-1;s<=1;s+=2){
            var pier=q+X*1.789f*s;
            Timber(pier-Y*3.62f,pier,.173f,Teal,true,.643f);
            Timber(pier,pier-X*.248f*s,.113f,Old,true);
            Timber(pier-Y*2.262f,pier-Y*1.037f-X*.561f*s,.09f,Bark);
            Orb(pier+Y*.06f,.164f,Gold,Metal);
            Lantern(pier+V(0,-.574f,.22f),.191f,Aqua);
            Ring(pier,Y,Z,.274f,.043f,Gold);
        }
        Ring(q,X,Y,1.594f,.066f,Gold,Metal,46);
        if(fine)for(int i=0;i<8;i++){
            float a=i*PI/4;var axis=Axis(a);
            var at=q+axis*1.591f;
            var across=Axis(a+PI*.5f)*.079f;
            m.Facet(at+across,at+axis*.21f+Z*.071f,at-across,Cream,Metal,true);
        }
    }
    void Pottery(){
        var kiln=V(-.745f,.426f,-.575f);
        int steps=fine?11:7;
        for(int i=0;i<steps;i++){
            float a=(float)i/steps,b=(i+1f)/steps;
            var lo=kiln+Y*(i==0?-1.342f:2.179f*a);
            var hi=kiln+Y*(2.179f*b);
            float R(float u)=>1.097f-.79f*Pow(u,2.48f);
            m.Tube(lo,hi,R(a),R(b),i%2==0?Oak:Old,14,Tile,fine);
            if(fine)Ring(hi,X,Z,R(b),.034f,Cedar,Tile);
        }
        int chimneys=1+design;
        for(int j=0;j<chimneys;j++){
            var at=kiln+V((j-(chimneys-1)*.5f)*.579f,1.79f,-.205f);
            var end=at+Y*(2.413f-.617f*j);
            Timber(at,end,.284f,Slate,true,.72f,Rock);
            Ring(end,X,Z,.23f,.063f,accent,Tile);
            if(fine)Ring(end-Y*.16f,X,Z,.202f,.039f,Salt,Rock);
        }
        var mouth=kiln+Z*1.082f+Y*.229f;
        Ring(mouth,X,Y,.429f,.098f,Salt,Rock);
        m.Tube(mouth-Z*.04f,mouth+Z*.072f,.451f,.426f,Ink,19,Rock,false);
        m.Tube(mouth+Z*.072f,mouth+Z*.091f,.347f,.321f,Flame,17,Lamp,false);
        var rack=V(1.237f,0,-.394f);
        Firing(kiln,rack,mouth);
        for(int s=-1;s<=1;s+=2)Pier(rack+V(s*.756f,-.7f,0),3.29f,Bark);
        for(int j=0;j<3;j++){
            var board=rack+Y*(.31f+j*.721f);
            BoardBox(board,V(1.641f,.104f,.714f),Cedar);
            for(int k=0;k<3;k++){
                var q=board+V((k-1)*.445f,.072f,0);
                float r=.172f+.034f*Sin(j*33+k*2.481f);
                float h=r*(1.63f+.853f*Cos(k+design+3*j));
                var color=(k+j)%2==0?warm:accent;
                m.Tube(q,q+Y*h*.63f,r*.561f,r,color,fine?12:6,Glaze,false);
                m.Tube(q+Y*h*.63f,q+Y*h,r,r*.53f,color,fine?12:6,Glaze,false);
                if(fine)Ring(q+Y*h,X,Z,r*.571f,.023f,Gold,Glaze,14);
            }
        }
        Vine(rack+V(.816f,2.546f,0),1.81f,14);
    }
    void Rookery(){
        // The central roost is a woven bowl on a forked trunk. Each lower
        // house gets a separate platform, entrance, perch and tiled cap.
        float h=3.541f+design*.313f;
        var perch=V(0,h,-.536f);
        Colony(perch);
        Timber(perch-Y*(h+.811f),perch-Y*.072f,.297f,Bark,true,.583f,Trunk);
        for(int i=0;i<5;i++){
            var d=Rad(i*Tau/5);
            Timber(perch-Y*1.151f,perch+d*.784f,.092f,Oak,false,.705f,Trunk);
            Timber(perch+Y*.31f+d*.961f,perch+Y*.586f+d*1.276f,.046f,Cedar,false,.43f,Trunk);
        }
        Timber(perch-Y*.142f,perch+Y*.043f,.993f,Cedar);
        int n=fine?36:13;
        for(int i=0;i<n;i++){
            float a=Tau*i/n;
            var q=perch+Y*(.11f+.031f*Sin(3*a))+Rad(a)*.817f;
            var e=perch+Y*(.397f+.052f*Cos(a*7))+Rad(a+.41f)*1.114f;
            Timber(q,e,.051f,Cedar,false,.69f,Fibre);
        }
        for(int j=0;j<(fine?6:3);j++){
            float f=j/(fine?5f:2f);
            var axis=Quaternion.Euler(4*Cos(j*4),0,3*Sin(j*4));
            Ring(perch+Y*(.066f+.297f*f),axis*X,axis*Z,.817f+.183f*f,.09f,j%2==0?Old:Rope,Fibre,23);
        }
        for(int j=0;j<3;j++){
            var q=perch+Y*.253f+Rad(Tau*j/3)*.23f;
            m.Oval(q,V(.148f,.226f,.149f),j==0?Cream:Aqua,Glaze,fine?9:5,5);
        }
        for(int s=-1;s<=1;s+=2){
            float height=2.064f+s*(.286f-.279f*design);
            var q=V(s*1.552f,height,.099f);
            Pier(q-Y*(height+.704f),height+.704f,Cedar);
            BoardBox(q,V(1.324f,.127f,1.024f),Bark);
            Timber(q-Y*.969f,q-X*(s*.574f),.092f,Oak);
            BoardBox(q+Y*.461f,V(.904f,.831f,.693f),s==1?accent:warm);
            var hole=q+V(0,.546f,.352f);
            m.Tube(hole,hole+Z*.022f,.156f,.146f,Ink,13,Paint,false);
            Ring(hole+Z*.019f,X,Y,.171f,.027f,Gold);
            Timber(hole-Y*.243f,hole-Y*.243f+Z*.296f,.044f,Oak,false);
            for(int sign=-1;sign<=1;sign+=2){
                TiltBox(q+V(sign*.269f,.969f,0),V(.695f,.113f,.972f),V(0,0,-31*sign),accent,true,Tile);
                if(fine)Timber(q+V(0,1.169f,.467f),q+V(sign*.558f,.818f,.467f),.052f,Cedar,false);
            }
            Chime(q+V(s*.573f,0,.31f),.131f,Gold);
            Vine(q+V(.447f*s,.024f,.47f),1.186f,11);
            Pennants(perch-Y*.486f,q+Y*1.18f,4,.208f,.221f);
            if(!fine)continue;
            Timber(V(.281f*s,-.417f,.663f),perch+V(.281f*s,-.127f,.894f),.061f,Cedar,false);
        }
        if(fine)for(int i=0;i<10;i++){
            var q=Vector3.Lerp(V(0,.019f,.627f),perch+V(0,-.12f,.894f),(i+.12f)/10);
            Timber(q-X*.32f,q+X*.32f,.043f,Oak,false);
        }
    }
}
