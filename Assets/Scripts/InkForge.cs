using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The engravings have real thickness on both faces. This is the same
// one-submesh weapon seen in the hand, the other traveller and the shop.
internal sealed partial class InkArsenal {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color brass=C(0xca7432),ebony=C(0x202338),leaf=C(0x08726e),plum=C(0x99334c);
    static void Edge(ForestMesh m,int id,Color hue){
        bool twin=id==InkWeapon.Twins,spear=id==InkWeapon.Spear;
        float start=spear?.93f:.139f;
        float length=spear?.637f:twin?.649f:1.083f;
        float w=spear?.089f:twin?.079f:.064f;
        Vector3 At(float f)=>Y*(start+length*f)+X*(twin?.207f*f*f:0);
        var low=spear?C(0x247493):twin?plum:leaf;
        m.Carve(X,steel,pearl,1,12,.81f,
            new Rib(At(0),w*.76f,.024f),new Rib(At(.096f),w*(spear?.66f:1),.026f),
            new Rib(At(.21f),w*(spear?1.21f:.83f),.021f),
            new Rib(At(.38f),w*(spear?1:.82f),.019f),new Rib(At(.66f),w*(spear?.61f:.73f),.015f),
            new Rib(At(.854f),w*(spear?.42f:.62f),.011f),new Rib(At(.999f),.001f,.0006f));
        for(int s=-1;s<=1;s+=2){
            var norm=Z*s;
            var side=X*s;
            m.Carve(X,low,hue,3,8,.93f,
                new Rib(At(.036f)+norm*.021f,.014f,.006f),
                new Rib(At(.184f)+norm*.019f,w*.45f,.009f),
                new Rib(At(.305f)+norm*.016f,w*.213f,.007f),
                new Rib(At(.79f)+norm*.013f,.002f,.002f));
            // Shoulder and ricasso are separate from the cutting bevel.
            for(int j=-1;j<=1;j+=2){
                var q=At(.05f)+norm*.018f;
                m.Tusk(q-X*(j*w*.94f),At(.19f)+norm*.027f-X*(j*w*.46f),
                    At(.33f)+norm*.022f,.012f,brass,gold,1,6);
                for(int k=0;k<3;k++){
                    var root=At(.195f+k*.066f)+norm*(.029f-k*.003f);
                    m.Scute(root,X*j*w*.38f+Y*.045f,X*.006f,norm*.003f,.003f,gold,hue,1);
                }
            }
            if(spear)continue;
            var guard=Y*.138f;
            var hook=side*(twin?.158f:.251f)+Y*(twin?.246f:.241f);
            m.Tusk(guard,guard+side*.107f-Y*.032f,hook,.043f,ebony,gold,1,12);
            m.Tusk(guard+side*.04f,guard+side*.161f+Y*.162f,hook,.016f,brass,hue,1);
            for(int j=0;j<4;j++){
                var a=guard+side*(.038f+j*.025f);
                var span=side*(.094f+.032f*j)+Y*(.204f-.044f*j);
                if(twin)span*=.66f;
                m.Scute(a,span,(side-Y)*.021f,side*.024f+norm*.014f,.012f,j==0?gold:low,j==0?pearl:hue,1);
            }
        }
        if(twin){
            m.Tusk(-Y*.124f,-X*.169f-Y*.312f,-X*.168f-Y*.061f,.035f,brass,gold,1);
            m.Tusk(-X*.168f-Y*.061f,-X*.15f+Y*.028f,-X*.06f+Y*.131f,.016f,gold,hue,1);
        }
    }

    static void Inlay(ForestMesh m,int id,Color hue,float butt,float top){
        var dark=Color.Lerp(ebony,hue,.21f);
        void R(Vector3 a,Vector3 b,float r,float r2,Color tint,int n=10,int type=1)=>
            m.Tube(a,b,r,r2,tint,n,type,false);
        // Raised leather binding. Leave the grip clear of the hand bones.
        for(int i=0;i<8;i++){
            float h=-.089f+.024f*i;
            var start=Y*h-X*.004f;
            R(start,start+Y*.014f+X*.007f,.0273f,.0277f,i is 0 or 7?gold:dark,10,i is 0 or 7?1:4);
        }
        if(top>.36f){
            for(int i=0;i<4;i++){
                float h=top-.025f-.071f*i;
                R(Y*h,Y*(h+.041f),.035f,.028f,i%2==0?gold:dark);
                R(Y*(h-.015f),Y*(h-.009f),.031f,.031f,hue,10,3);
            }
            R(Y*butt,Y*(butt+.146f),.043f,.021f,brass);
            R(Y*(butt+.023f),Y*(butt+.073f),.044f,.042f,ebony,10,4);
        }
        if(id is InkWeapon.Sword or InkWeapon.Twins or InkWeapon.Fan){
            // A silk knot, a ferrule and split tail below the pommel.
            var hub=Y*(butt-.039f);
            m.Oval(hub,new Vector3(.045f,.058f,.027f),gold,1,12,8);
            for(int j=-1;j<=1;j+=2)m.Oval(hub+Z*.023f*j,new Vector3(.025f,.042f,.012f),hue,3,10,7);
            var q=hub-Y*.122f+X*.056f;
            m.Tusk(hub-Y*.041f,hub-Y*.122f,q,.006f,ebony,hue,4);
            R(q,q-Y*.033f,.022f,.017f,gold,8);
            for(int j=0;j<6;j++){
                float t=j*PI/3;
                var side=Cos(t)*X+Sin(t)*Z;
                m.Tusk(q-Y*.027f,q+side*.028f-Y*.09f,q+X*.042f+side*.039f-Y*(.183f+.023f*Sin(j)),
                    .011f,j%2==0?plum:dark,hue,5,6);
            }
        }
        switch(id){
            case InkWeapon.Spear:
                for(int i=0;i<12;i++){
                    float t=i*PI/6;
                    var d=X*Sin(t)+Z*Cos(t);var axis=X*Cos(t)-Z*Sin(t);
                    var root=Y*.92f+d*.036f;
                    m.Scute(root,d*.14f-Y*(.346f+.061f*Sin(3*t)),axis*.034f,d*.008f,.012f,
                        i%3==0?gold:leaf,i%3==0?pearl:hue,5);
                    if(i%3==0)m.Tusk(root,d*.194f+Y*1.189f,d*.048f+Y*1.25f,.023f,brass,gold,1);
                }
                break;
            case InkWeapon.Fan:
                // Lacquered ribs and mother-of-pearl plum blossoms on each pleat.
                for(int i=0;i<16;i++){
                    float t=-1.17f+2.34f*(i+.5f)/16;
                    var d=X*Sin(t)+Y*Cos(t);
                    var axis=X*Cos(t)-Y*Sin(t);
                    var foot=d*(.427f+.057f*Sin(4*t));
                    int hand=i%2==0?1:-1;
                    var u=(axis-Z*(.75f*hand)).normalized;
                    var normal=Vector3.Cross(u,d);
                    m.Scute(d*.33f,d*.211f,u*.024f,normal*.003f,.0038f,
                        i%2==0?plum:gold,pearl,5);
                    if(i%3!=1)continue;
                    for(int k=0;k<5;k++){
                        var offset=d*Cos(k*1.257f)+u*Sin(k*1.257f);
                        m.Oval(foot+offset*.017f,Vector3.one*.014f,pearl,2,7,5);
                    }
                    m.Oval(foot,Vector3.one*.012f,brass,1,8,6);
                }
                for(int s=-1;s<=1;s+=2){
                    var v=X*(s*.923f)+Y*.391f;
                    m.Carve(Z,dark,gold,1,10,.24f,new Rib(-Y*.047f,.021f,.016f),new Rib(v*.281f,.014f,.021f),
                        new Rib(v*.578f,.014f,.024f),new Rib(v*.647f,.004f,.002f));
                    m.Oval(Z*(s*.023f),new Vector3(.036f,.036f,.013f),plum,3,12,8);
                }
                break;
            case InkWeapon.Hammer:
                var center=Y*.68f;
                for(int s=-1;s<=1;s+=2){
                    var d=X*s;
                    var a=center+d*.165f;
                    R(a,a+d*.055f,.192f,.216f,brass,12);
                    R(a+d*.053f,a+d*.11f,.211f,.197f,ebony,12,4);
                    R(a+d*.109f,a+d*.131f,.194f,.171f,steel,12);
                    R(a+d*.133f,a+d*.142f,.111f,.086f,gold,12);
                    for(int i=0;i<12;i++){
                        float t=i*PI/6+PI/12;
                        var q=Z*Sin(t)+Y*Cos(t);
                        R(a+d*.039f+q*.203f,a+d*.111f+q*.192f,.008f,.012f,gold,6);
                        R(a+d*.124f+q*.135f,a+d*.137f+q*.135f,.014f,.012f,brass,7);
                    }
                    var core=center+Z*(s*.134f);
                    m.Brilliant(core+Z*(s*.042f),X*(s*.058f),Y*.067f,Z*(s*.044f),C(0xfc651f));
                    for(int i=0;i<6;i++){
                        var q=X*Cos(i*PI/3)+Y*Sin(i*PI/3);
                        m.Scute(core+q*.056f,q*.084f,Vector3.Cross(q,Z)*.034f,Z*.024f*s,.014f,brass,hue,1);
                    }
                }
                R(center+Y*.112f,center+Y*.176f,.072f,.042f,gold);
                m.Oval(center+Y*.169f,new Vector3(.045f,.037f,.044f),hue,3,9,6);
                for(int i=0;i<6;i++){
                    var a=Y*(.146f+.032f*i);
                    R(a,a+Y*.023f,.031f,.036f,i%2==0?dark:brass,12,4);
                }
                break;
            case InkWeapon.Bow:
                for(int s=-1;s<=1;s+=2){
                    var y=Y*s;
                    // Continuous recurved limbs with a bow nock and a return hook.
                    m.Carve(Z,dark,hue,4,12,.25f,new Rib(y*.105f,.034f,.041f),
                        new Rib(y*.198f-X*.052f,.049f,.064f),new Rib(y*.344f-X*.105f,.035f,.041f),
                        new Rib(y*.572f-X*.15f,.031f,.032f),new Rib(y*.741f-X*.202f,.017f,.023f),
                        new Rib(y*.816f-X*.139f,.009f,.004f));
                    for(int k=0;k<4;k++){
                        var start=y*(.181f+.083f*k)-X*(.037f+.027f*k);
                        var wing=X*(.197f-.021f*k)+y*(.153f+.041f*k);
                        m.Scute(start,wing,X*.041f,y*.031f,.012f,ebony,k==0?pearl:hue,1);
                        m.Tusk(start,start+(wing+y*.025f)*.5f,start+wing,.013f,brass,gold,1);
                    }
                    m.Tusk(y*.189f-X*.051f,y*.412f-X*.288f,y*.552f-X*.16f,.028f,brass,gold,1);
                    m.Tusk(y*.68f-X*.19f,y*.79f-X*.141f,y*.85f-X*.057f,.019f,gold,pearl,1);
                }
                break;
            case InkWeapon.Staff:
                var hub=Y*1.116f;
                for(int i=0;i<8;i++){
                    float a=PI*i*.25f;
                    var ray=X*Cos(a)+Z*Sin(a);
                    var ax=Z*Cos(a)-X*Sin(a);
                    var stem=hub+ray*.099f-Y*.092f;
                    m.Tusk(Y*.912f+ray*.019f,hub+ray*.211f-Y*.181f,stem+Y*.029f,.024f,leaf,gold,1);
                    m.Scute(stem,ray*.098f+Y*(i%2==0?.379f:.271f),ax*.07f,ray*.072f,.024f,
                        i%2==0?leaf:brass,i%2==0?hue:pearl,3);
                }
                m.Oval(hub,new Vector3(.08f,.12f,.081f),hue,3,13,9);
                break;
        }
    }
}

internal sealed partial class ForestMesh {
    // A pair in the shop has both cutting edges turned outward. The hand
    // meshes remain ordinary one-handed blades with their own pivots.
    internal void DisplayPair(){
        int count=p.Count,triangles=ids.Count;
        for(int i=0;i<count;i++){
            var a=p[i]+Vector3.right*.246f;
            p[i]=a;
            var n=normals[i];a.x=-a.x;n.x=-n.x;
            int j=Point(a,n,colors[i],(int)uv[i].x);
            grain[j]=grain[i];
        }
        for(int i=0;i<triangles;i+=3)Face(ids[i]+count,ids[i+2]+count,ids[i+1]+count,false);
    }
}
