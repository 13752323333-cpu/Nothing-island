using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// A household belongs to the original island. Its address exists before the
// first conversation and independently of the player's personal island save.
internal sealed partial class HearthMap {
    internal readonly House[] addresses=new House[7];
    static readonly Vector4[] lots={
        new Vector4(-15.412f,.011f,3.596f,321.966f),new Vector4(-377.107f,5.883f,291.400f,122.461f),
        new Vector4(79.383f,8.842f,560.641f,167.322f),new Vector4(408.858f,2.573f,233.521f,302.178f),
        new Vector4(304.343f,12.093f,-268.743f,312.492f),new Vector4(-339.381f,6.576f,-383.409f,272.077f),
        new Vector4(-527.022f,7.296f,-94.508f,74.675f)
    };
    internal static readonly string[] Cottages={"苔灯小院","白页书舍","听潮船屋","海棠花舍","炉边铃院","望星小楼","榫木小筑"};
    static readonly int[] colours={0x397969,0x627c99,0x316074,0xa35456,0x804632,0x565489,0x986834};
    internal bool InYard(Bounds b){
        foreach(var home in addresses){
            if(home==null || (b.center-home.center).sqrMagnitude>15*15)continue;
            var q=home.origin.InverseTransformPoint(b.center);
            if(Abs(q.x)<4.72f+b.extents.magnitude && Abs(q.z)<5.77f+b.extents.magnitude &&
                b.min.y<home.center.y+6.4f && b.max.y>home.center.y-2.1f)return true;
        }
        return false;
    }
    // The ferryman's previous patch of shore held one of the 18 lights.
    // Preserve its position in the save bitset and the chart used for pickup,
    // guidance and drawing. The old carpet would have covered its lower half.
    static void MooringLight(ForestMesh m,Place seed,Vector3 center,Quaternion heading){
        var old=Quaternion.Inverse(heading)*(seed.P-center);
        if(Abs(old.x)>4.4f || Abs(old.z)>4.4f)return;
        var baseAt=V(2.204f,.012f,-3.427f);
        var lamp=center+heading*(baseAt+Y*1.387f);
        seed.x=lamp.x;seed.y=lamp.y;seed.z=lamp.z;
        // A spool, two turns of mooring line and an empty offering bowl
        // stay at the foot of the stairs once the traveller takes the light.
        void Turned(float lo,float hi,float r,float s,Color dye,int kind,bool solid=false)=>
            m.Tube(baseAt+Y*lo,baseAt+Y*hi,r,s,dye,14,kind,solid);
        Turned(-.019f,.089f,.354f,.326f,Beam,0,true);
        Turned(.082f,.313f,.201f,.193f,Board,0,true);
        for(int n=0;n<4;n++)m.Hoop(baseAt+Y*(.112f+n*.047f),X,Z,.207f,.026f,C(0xb58957),8,17);
        Turned(.287f,.359f,.313f,.351f,Beam,0,true);
        Turned(.351f,.382f,.353f,.34f,Brass,7);
        Turned(.379f,.439f,.158f,.255f,C(0x408178),7);
        m.Hoop(baseAt+Y*.441f,X,Z,.256f,.014f,Brass,7,21);
    }
    void BuildAddresses(Chart chart){
        for(int id=0;id<lots.Length;id++){
            Vector3 centre=lots[id];
            var turn=Quaternion.Euler(0,lots[id].w,0);
            string name=IslandFolk.Names[id]+"的家 · "+Cottages[id];
            var m=new ForestMesh(8031+id);
            var roof=C(colours[id]);var plaster=Color.Lerp(C(0xf5dcad),roof,.12f);
            var timber=Color.Lerp(Board,Beam,.22f);
            void Box(float x,float y,float z,float w,float h,float d,Color ink,bool solid=true,int kind=0)=>
                m.Box(V(x,y,z),V(w,h,d),ink,kind,solid);
            // A single soil slab underlies the rooms and private garden.
            Box(0,-1.31f,0,8.64f,2.49f,8.33f,C(0x795636),true,8);
            Box(0,-.062f,0,8.68f,.124f,8.35f,C(0x89a950),true,8);
            for(int j=0;j<21;j++)
                Box(0,-.004f,j*.258f-2.89f,6.22f,.037f,.254f,timber*m.Range(.9f,1.09f),false);
            for(int j=0;j<3;j++)Box(0,.007f,-3.25f-j*.366f,2.12f,.027f,.324f,C(0xc4bda1),false,8);
            float gap=centre.y-IslandContact.Surface(centre-turn*Z*5.46f,1.45f);
            gap=Clamp(gap+.14f,.42f,1.55f);
            int steps=CeilToInt(gap/.153f);
            for(int k=0;k<steps;k++){
                float top=-k*gap/steps;
                Box(0,top-.64f,-4.23f-k*.225f,2.46f,1.28f,.232f,Board);
            }
            for(int side=-1;side<=1;side+=2){
                float x=side*2;
                // A framed window on each side of the entrance.
                Box(x,.527f,-1.942f,1.976f,1.054f,.132f,plaster,true,8);
                Box(x,2.658f,-1.942f,1.976f,.682f,.132f,plaster,true,8);
                for(int k=0;k<5;k++)Box(x+(k-2)*.388f,1.687f,-1.955f,.05f,1.316f,.146f,Beam);
                for(int k=0;k<3;k++)Box(x,1.045f+k*.632f,-1.955f,1.99f,.073f,.194f,Beam);
                Box(side*2.99f,1.494f,.187f,.154f,2.988f,4.31f,plaster,true,8);
                foreach(float z in new[]{-1.959f,2.315f})
                    Box(side*2.993f,1.54f,z,.247f,3.08f,.253f,Beam);
                Box(side*1.058f,1.463f,-1.938f,.122f,2.926f,.198f,Beam);
                Box(side*2.779f,1.496f,-2.811f,.133f,2.992f,.133f,timber);
                Box(side*2.779f,2.54f,-2.824f,.319f,.568f,.316f,Brass,false,3);
                Box(side*2.779f,2.214f,-2.824f,.409f,.082f,.409f,Beam,false);
                // Low rail around each private yard, open toward the footpath.
                foreach(float z in new[]{-3.97f,-1.99f,0,2,3.97f})
                    Box(4.13f*side,.455f,z,.115f,.91f,.115f,timber);
                for(int k=0;k<2;k++){
                    float y=.292f+k*.364f;
                    Box(4.13f*side,y,0,.076f,.087f,7.98f,Beam);
                    Box(side*2.921f,y,-3.97f,2.48f,.087f,.076f,Beam);
                    if(side>0)Box(0,y,3.97f,8.28f,.087f,.076f,Beam);
                }
                Box(1.695f*side,.47f,-3.97f,.149f,.94f,.149f,timber);
                Box(1.695f*side,.975f,-3.97f,.227f,.08f,.227f,roof);
            }
            Box(0,1.5f,2.327f,6,3,.132f,plaster,true,8);
            Box(0,2.918f,-1.94f,6.14f,.267f,.219f,Beam);
            // Continuous timber lintel and brass channel, flush with the sill.
            Box(0,2.862f,TrackZ+.091f,4.48f,.156f,.426f,Beam);
            Box(0,2.817f,TrackZ-.126f,4.272f,.027f,.021f,Brass,false,7);
            Box(0,.019f,TrackZ,4.29f,.021f,.158f,timber,false);
            Box(0,.034f,TrackZ,4.165f,.011f,.033f,Brass,false,7);
            // The eaves, gables and ridge use the household's trade colour.
            float lift=1.25f+(id%3)*.206f;
            Box(0,2.994f,0,6.54f,.105f,5.42f,Board);
            for(int side=-1;side<=1;side+=2){
                var ridge=V(0,3.156f+lift,0);
                var bottom=V(side*3.615f,2.912f,0);
                var r=ridge-Z*3.25f;var s=bottom-Z*3.25f;
                if(side==1)m.Quad(r,r+Z*6.19f,s+Z*6.19f,s,roof,8,true);
                else m.Quad(r,s,s+Z*6.19f,r+Z*6.19f,roof,8,true);
                for(int j=0;j<=24;j++){
                    var along=Z*(j*.258f);
                    m.Tube(r+along,s+along,j%6==0?.086f:.048f,.061f,roof*1.13f,6,8,false);
                }
                for(int j=0;j<17;j++){
                    float x=(j+.5f)*.18f,h=(lift+.127f)*(1f-x/3.24f);
                    Box(x*side,3.022f+h*.5f,0,.185f,h,4.872f,timber,false);
                }
                m.Tube(r,s,.094f,.124f,Beam,8,0,false);
            }
            m.Tube(V(0,3.164f+lift,-3.376f),V(0,3.164f+lift,3.05f),.157f,.159f,roof*.74f,9,8,false);
            // Sleeping platform with mattress, folded quilt and pillow.
            Box(-2.263f,.206f,.625f,1.199f,.412f,2.73f,Beam);
            Box(-2.263f,.467f,.625f,1.142f,.11f,2.651f,C(0xffedcf),false,8);
            Box(-2.263f,.554f,.183f,1.171f,.121f,1.686f,roof*1.31f,false,8);
            Box(-2.263f,.621f,.733f,1.184f,.036f,.12f,Brass,false);
            m.Oval(V(-2.263f,.604f,1.577f),V(.469f,.117f,.263f),C(0xffedcf),8,8,5);
            // Family book, crockery and personal belongings.
            Box(1.974f,.805f,1.566f,1.625f,.134f,.853f,Board);
            for(int i=0;i<4;i++)Box(1.974f+((i&1)-.5f)*1.306f,.381f,1.566f+((i>>1)-.5f)*.609f,.097f,.762f,.097f,Beam);
            Box(1.788f,.905f,1.466f,.65f,.067f,.427f,Ink,false);
            for(int i=0;i<2;i++)Box(1.64f+.296f*i,.957f,1.46f,.285f,.044f,.392f,C(0xffeab7),false,8);
            Box(0,.022f,-.096f,2.62f,.023f,1.56f,roof,false,8);
            for(int i=-1;i<=1;i+=2)Box(0,.037f,i*.674f-.096f,2.418f,.01f,.039f,Brass,false,8);
            if(id==2)MooringLight(m,chart.seeds[id*3],centre,turn);
            new Cottage(m,id,roof).Furnish();
            YardCraft(m,id,roof);
            Eaves(m,id,roof,lift);
            var t=Build(m,name,centre,turn);
            RoomLights(t);
            var house=addresses[id]=Add(name,t,9);
            MakeDoors(house,id);
            house.Door(V(0,0,-3.09f),V(0,0,-.724f),"拜访"+IslandFolk.Names[id]);
            house.Bench(V(-1.965f,.589f,.5f),X,0,id,"坐在榻边");
            house.Place(Use.Read,"读"+IslandFolk.Names[id]+"的藏书",V(1.851f,0,.511f),V(1.787f,.98f,1.45f),1.47f,id);
        }
        Physics.SyncTransforms();
    }
    static void Eaves(ForestMesh m,int id,Color ink,float lift){
        var cream=C(0xffeaba);var green=C(0x5c9249);
        float ridge=3.156f+lift;
        var sun=V(0,3.53f,-2.56f);
        void Line(Vector3 a,Vector3 b,float width,Color tint)=>
            m.Tube(a,b,width,width,tint,8,8,false);
        void Post(Vector3 a,float h,Color tint)=>m.Box(a+Y*h*.5f,V(.09f,h,.09f),tint,0,false);
        if(id==0 || id==3){
            int blossoms=id==3?7:0;
            for(int j=0;j<94;j++){
                int side=j%2==0?1:-1;
                float x=m.Range(.72f,3.55f);
                float y=ridge-(ridge-2.912f)*x/3.615f;
                var point=V(side*x,y+.049f,id==0?m.Range(-3.27f,2.57f):m.Range(-3.31f,-2.65f));
                m.Oval(point,V(.28f,.126f,.262f),green*m.Range(.76f,1.36f),5,7,4);
                if(j%4==0 && id==0)m.Oval(point+Y*.148f,V(.057f,.11f,.059f),Brass,3,6,4);
                for(int k=0;k<blossoms;k++)m.Oval(point+Y*.145f+Rad(k*.898f)*.098f,V(.081f,.084f,.081f),
                    j%3==0?cream:C(0xfb7893),8,5,3);
            }
            for(int side=-1;side<=1;side+=2)for(int i=0;i<21;i++){
                var leaf=V((3.2f+i%3*.106f)*side,3.05f-i*.078f,-3.247f);
                m.Oval(leaf,V(.149f,.181f,.132f),i%3==0?green:green*1.24f,5,6,4);
                if(id==3 && i%3==0)m.Oval(leaf-Z*.106f,Vector3.one*.129f,C(0xff9fae),8,7,4);
            }
        }else if(id==1){
            // Drying paper hung between the two rafters.
            for(int side=-1;side<=1;side+=2){
                var start=V(side*.966f,3.649f,-3.36f);
                var end=V(side*3.14f,3.066f,-3.36f);
                Line(start,end,.016f,Cord);
                for(int j=0;j<5;j++){
                    var p=Vector3.Lerp(start,end,.12f+.187f*j);
                    float h=.5f+.087f*(j%3);
                    m.Box(p-Y*h*.5f,V(.306f,h,.024f),j%3==1?C(0x86c0c4):cream,8,false);
                    m.Box(p,V(.073f,.125f,.059f),Beam,0,false);
                    for(int k=0;k<3;k++)m.Box(p+X*(.062f*(k-1))-Y*.292f-Z*.015f,V(.017f,.123f+.058f*k,.012f),Ink,8,false);
                }
            }
        }else if(id==2){
            var mast=V(0,ridge+.057f,-1.57f);
            Post(mast,1.816f,Beam);
            var tip=mast+Y*1.73f;
            for(int side=-1;side<=1;side+=2){
                Line(tip,V(side*3.4f,3.04f,-3.22f),.026f,Cord);
                var a=mast+X*side*.085f;
                var s=a+X*side*(side>0?1.068f:1.446f);
                var flag=side>0?C(0xdc693c):cream;
                var b=a+Y*(side>0?1.511f:1.16f);
                m.Quad(a,b,s+Y*.258f,s,flag,8);
                m.Quad(a,s,s+Y*.258f,b,flag,8);
            }
            m.Hoop(sun,X,Y,.377f,.071f,C(0xc05542),8,20);
            for(int i=0;i<4;i++){
                var axis=i%2==0?X:Y;var hand=i<2?axis:-axis;
                Line(sun+hand*.342f,sun+hand*.409f,.072f,cream);
            }
        }else if(id==4){
            var chimney=V(-1.616f,ridge+.1f,1);
            m.Box(chimney,V(.776f,2.3f,.813f),C(0x834031),8);
            for(int k=0;k<=6;k++)m.Box(chimney+Y*(-.527f+k*.266f),V(.827f,.037f,.853f),C(0xdaa874),8,false);
            m.Box(chimney+Y*1.138f,V(.955f,.235f,.94f),Ink,8);
            for(int k=-2;k<=2;k++){
                var head=V(k*.721f,ridge-.38f-Abs(k)*.286f,-3.367f);
                Line(head,head-Y*.335f,.017f,Cord);
                m.Tube(head-Y*.307f,head-Y*.676f,.094f,.201f,Brass,11,8,false);
                m.Oval(head-Y*.71f,Vector3.one*.068f,Beam,0,7,4);
            }
        }else if(id==5){
            var axis=V(0,ridge+.85f,-.292f);
            Post(axis-Y*.9f,.9f,Brass);
            m.Hoop(axis,X,Y,.994f,.046f,Brass,8,32);
            m.Hoop(axis,X,(Y+Z*2).normalized,.882f,.037f,cream,8,29);
            m.Hoop(axis,(X+Y).normalized,Z,.732f,.041f,Brass,8,27);
            m.Oval(axis,Vector3.one*.207f,cream,3,11,6);
            for(int i=0;i<11;i++){
                float a=i*.5712f;
                m.Oval(axis+X*Cos(a)+Y*Sin(a),Vector3.one*(i%3==0?.104f:.079f),Brass,3,6,4);
            }
        }else{
            for(int j=0;j<3;j++){
                var roof=V(0,3.18f+j*.23f,-3.44f);
                float width=4.97f-j*.916f;
                m.Box(roof,V(width,.112f,.285f),Board,0,false);
                for(int side=-1;side<=1;side+=2){
                    var end=roof+X*side*(width/2-.12f);
                    m.Box(end,V(.13f,.182f,.38f),Brass,8,false);
                    Line(end,roof+Y*.473f+X*side*(width/2-.613f),.068f,Beam);
                }
            }
        }
        if(id!=2){
            m.Hoop(sun-Z*.044f,X,Y,.359f,.046f,Brass,8,20);
            for(int k=-1;k<=1;k++)Line(sun+X*.137f*k-Y*.301f,sun+X*.137f*k+Y*.301f,.022f,ink);
        }
    }
    static void YardCraft(ForestMesh m,int id,Color ink){
        // Outdoor work shown from the lane. Keep the doorway and beds clear.
        var c=V(-2.35f,.078f,-3.45f);
        m.Box(c,V(1.31f,.156f,.686f),Board);
        switch(id){
            case 0:
            case 3:
                for(int i=0;i<11;i++){
                    var at=c+V(m.Range(-.57f,.57f),.097f,m.Range(-.258f,.258f));
                    m.Oval(at,V(.126f,.139f,.129f),C(0x729c41),5,7,4);
                    var flower=at+Y*m.Range(.26f,.6f);
                    m.Tube(at,flower,.021f,.011f,C(0x407043),5,5,false);
                    if(id==0)m.Oval(flower,V(.066f,.114f,.071f),Brass,3,7,4);
                    else for(int k=0;k<5;k++)m.Oval(flower+Rad(k*1.2566f)*.057f,V(.054f,.078f,.056f),C(i%2==0?0xff786d:0xffe6b7),8,7,4);
                }
                break;
            case 1:
                for(int i=0;i<9;i++){
                    var book=c+X*((i-4)*.128f)+Y*.083f;
                    float height=m.Range(.35f,.588f);
                    m.Box(book+Y*(height*.5f),V(.116f,height,.38f),i%2==0?ink:Beam,8,false);
                    m.Box(book+Y*(height*.7f)-Z*.193f,V(.092f,.081f,.01f),Brass,8,false);
                }
                break;
            case 2:
                m.Hoop(c+Y*.486f,X,Y,.352f,.045f,C(0xb84f35),8,18);
                for(int j=-1;j<=1;j+=2){
                    var blade=c+X*(.468f*j)+Y*.93f;
                    m.Tube(c+Y*.096f,blade,.032f,.022f,Beam,8,0,false);
                    m.Oval(blade,V(.132f,.29f,.044f),Board,0,9,5);
                }
                break;
            case 4:
                for(int j=-1;j<=1;j+=2)m.Box(c+X*(j*.539f)+Y*.668f,V(.083f,1.33f,.083f),Beam);
                m.Box(c+Y*1.333f,V(1.27f,.106f,.16f),Beam);
                for(int j=-1;j<=1;j++){
                    var top=c+X*(j*.336f)+Y*1.04f;
                    m.Tube(top+Y*.273f,top,.019f,.019f,Board,6,0,false);
                    m.Tube(top,top-Y*.336f,.072f,.134f,Brass,9,8,false);
                }
                break;
            case 5:
                var middle=c+Y*.764f;
                for(int i=0;i<3;i++)m.Tube(middle,c+Rad(i*2.094f)*.33f+Y*.078f,.032f,.044f,Board,6,0,false);
                m.Hoop(middle+Y*.286f,X,Y,.398f,.025f,Brass,8,21);
                m.Hoop(middle+Y*.286f,X,(Y+Z).normalized,.29f,.021f,Brass,8,21);
                m.Oval(middle+Y*.286f,Vector3.one*.132f,ink,8,9,5);break;
            case 6:
                for(int j=0;j<3;j++){
                    var log=c+Y*(.236f+j*.26f);
                    m.Tube(log-X*.54f,log+X*.54f,.139f,.138f,Board,9,0,false);
                    m.Tube(log-X*.559f,log-X*.541f,.117f,.117f,Brass,9,8,false);
                }
                break;
        }
    }
}
