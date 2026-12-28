using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;
using K=Piece;

// Five visible steps form a single walkable ramp. A row of narrow box
// colliders catches the capsule between risers when it steps downhill.
internal sealed partial class ForestMesh {
    internal void StairContact(Vector3 basePoint,Quaternion facing){
        int Node(float x,float y,float z)=>Point(basePoint+facing*new Vector3(x,y,z),Vector3.up,Color.white,0);
        int a=Node(-.5f,0,-.5f),b=Node(.5f,0,-.5f),c=Node(-.5f,1,.5f),d=Node(.5f,1,.5f);
        int e=Node(-.5f,0,.5f),f=Node(.5f,0,.5f);
        Hull(a,c,d);Hull(a,d,b);Hull(a,b,f);Hull(a,f,e);
        Hull(a,e,c);Hull(b,d,f);Hull(e,f,d);Hull(e,d,c);
    }
}

// Geometry uses the same pigments, mist and sun as the island timber.
internal static partial class ParcelArt {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Color Oak=C(0x9c5937),Dark=C(0x603934),Gold=C(0xf4b840),Leaf=C(0x568d41),
        Lime=C(0x9db84b),White=C(0xffefca),Tile=C(0x357472);
    internal static Color Tint(K k)=>C(ParcelLand.Colors[(int)k]);
    internal static void Draw(ForestMesh m,ParcelLand land,Cell q,TileData v,Vector3 origin){
        var point=v.Foot(q)-origin;
        var k=v.kind;
        var tint=Tint(k);
        if(v.Block){MaterialCell(m,land,q,v,point);return;}
        var rot=Quaternion.Euler(0,90*v.turn,0);
        Vector3 At(float x,float y,float z)=>point+rot*V(x,y,z);
        void Beam(float x,float y,float z,float w,float h,float d,Color color,bool hit=true,int type=-1){
            var size=(v.turn&1)==0?V(w,h,d):V(d,h,w);
            m.Joinery(At(x,y,z),size,color,type<0?Sawn(size):type,hit);
        }
        if(v.Animal){
            for(int i=0;i<11;i++){
                var a=Rad(i*.5712f);var b=Rad((i+1)*.5712f);
                m.Tube(point+a*.31f+Y*.047f,point+b*.31f+Y*.047f,.048f,.048f,i%3==0?Gold:Oak,5,0,false);
            }
            m.Oval(point+Y*.04f,V(.313f,.038f,.313f),C(0xe4ae57),8,8,3);
            return;
        }
        if(v.Tree){Tree(m,point,v,land.time);return;}
        if(v.Crop || k==K.Bed){Bed(m,point,v,land.time);return;}
        switch(k){
            case K.Roof:
                var below=land.Get(q+Cell.down);
                bool gable=below.Block || below.kind==K.Window;
                var slope=rot*(Y+Z);
                var normal=rot*(Y-Z).normalized;
                new Surface(m,At(0,.52f,0),rot*Vector3.left,slope,normal,q.x*13+q.z*71).Pantiles(Tile);
                var l=At(-.5f,.02f,-.5f);var r=At(.5f,.02f,-.5f);
                var low=l-Y*(gable?.02f:.112f);var high=gable?low+rot*Z:low+slope;
                m.Bearing(l,l+slope,r+slope,r);
                m.Quad(low,low+rot*X,high+rot*X,high,Oak,Sawn(rot*X),true);
                m.Quad(low,l,r,low+rot*X,Dark,Sawn(rot*X),true);
                m.Quad(high,high+rot*X,r+slope,l+slope,Oak,Sawn(rot*X),true);
                m.Quad(low,high,l+slope,l,Oak,Sawn(rot*Z),true);
                m.Quad(low+rot*X,r,r+slope,high+rot*X,Oak,Sawn(rot*Z),true);
                for(int edge=-1;edge<=1;edge+=2)
                    m.Tube(At(edge*.479f,.004f,-.5f),At(edge*.479f,1.004f,.5f),.051f,.051f,Dark,7,Sawn(rot*Z),false);
                if(gable)for(int j=0;j<4;j++)Beam(0,.11f+j*.211f,.483f,1,.036f,.06f,Dark,false);
                break;
            case K.Stairs:
                m.StairContact(point,rot);
                for(int i=0;i<5;i++){
                    float h=(i+1)*.2f,z=-.4f+i*.2f;
                    Beam(0,h-.041f,z,1,.082f,.208f,Oak,false);
                    Beam(0,h-.13f,z-.048f,.965f,.14f,.041f,Dark,false);
                    Beam(0,h-.023f,z-.099f,1,.038f,.024f,C(0xe1ac67),false);
                }
                for(int s=-1;s<=1;s+=2)
                    m.Tube(At(.39f*s,.023f,-.39f),At(.39f*s,.87f,.46f),.067f,.067f,Dark,8,Sawn(rot*Z),false);
                break;
            case K.Window:
                for(int i=-1;i<=1;i++){
                    Beam(.461f*i,.5f,0,i==0?.033f:.078f,1,.13f,Dark);
                    Beam(0,.5f+.46f*i,0,1,i==0?.035f:.08f,.142f,Oak);
                }
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                    var center=At(i*.235f,.5f+j*.235f,0);
                    for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                        m.Tube(center+rot*X*(.217f*a),center+Y*(.217f*b),.016f,.016f,Tile,6,Glaze,false);
                }
                Beam(0,.036f,0,1,.072f,.217f,Dark,false);
                break;
            case K.Fence:
                m.Tube(point,At(0,1.052f,0),.093f,.077f,Oak,9,GrainY,true);
                m.Tube(At(0,1.046f,0),At(0,1.132f,0),.089f,.013f,Gold,9,7,false);
                for(int i=0;i<2;i++){
                    float y=.32f+i*.47f;
                    m.Tube(At(-.5f,y,0),At(.5f,y,0),.059f,.059f,tint,8,Sawn(rot*X),true);
                    for(int j=-1;j<=1;j+=2)
                        m.Hoop(At(0,y+j*.067f,0),X,Z,.086f,.012f,Gold,8,10);
                }
                break;
            case K.Gate:
                for(int side=-1;side<=1;side+=2){
                    var hinge=At(.5f+.91f*side,0,0);
                    Beam(.5f+.92f*side,1.41f,0,.157f,2.82f,.217f,Dark);
                    Vector3 u=rot*(v.level==0?-X*side:Z);
                    Vector3 n=rot*(v.level==0?Z:X*side);
                    void Plank(float x,float y,float w,float h,Color col,bool solid){
                        var size=(v.level==0)==((v.turn&1)==0)?V(w,h,.11f):V(.11f,h,w);
                        m.Joinery(hinge+u*x+Y*y,size,col,GrainY,solid);
                    }
                    for(int j=0;j<5;j++)Plank(.091f+j*.178f,1.295f,.17f,2.57f,j%2==0?Oak:tint,true);
                    for(int j=0;j<3;j++){
                        float y=.2f+j*1.05f;
                        m.Tube(hinge+Y*y,hinge+u*.9f+Y*y,.077f,.077f,Dark,6,8,false);
                    }
                    for(int face=-1;face<=1;face+=2){
                        var knob=hinge+u*.745f+Y*1.22f+n*(face*.091f);
                        m.Oval(knob,Vector3.one*.058f,Gold,7,8,5);
                        m.Hoop(knob-Y*.057f+n*(face*.044f),u,Y,.067f,.014f,Gold,7,12);
                    }
                }
                Beam(.5f,2.71f,0,2.01f,.22f,.262f,Tile,true,Glaze);
                Beam(.5f,2.65f,0,2,.037f,.286f,Gold,false,7);
                break;
            case K.Lantern:
                Beam(0,.069f,0,.365f,.138f,.365f,Dark,false,Stone);
                m.Tube(point,At(0,1.14f,0),.082f,.051f,Oak,9,GrainY,false);
                m.Oval(point+Y*1.253f,V(.226f,.294f,.226f),v.level==0?Gold:C(0xc68b55),v.level==0?20:8,10,6);
                m.Tube(At(0,1.504f,0),At(0,1.635f,0),.315f,.081f,Tile,8,Glaze,false);
                m.Oval(At(0,1.653f,0),Vector3.one*.059f,Gold,7,8,4);
                for(int j=0;j<4;j++)m.Hoop(point+Y*(1.06f+.122f*j),X,Z,.182f+(j==0 || j==3?0:.046f),.011f,Dark,8,12);
                break;
            case K.Bench:case K.Desk:
                bool desk=k==K.Desk;
                float top=desk?.868f:.54f;
                float depth=desk?.73f:.561f;
                for(int j=-1;j<=1;j++)Beam(0,top-.057f,j*depth/3,1,.114f,depth/3-.003f,j==0?tint:Oak);
                for(int s=-1;s<=1;s+=2){
                    for(int z=-1;z<=1;z+=2)
                        m.Tube(At(.408f*s,0,z*depth*.372f),At(.367f*s,top-.09f,z*depth*.32f),.047f,.062f,Dark,8,GrainY,true);
                    Beam(.37f*s,top-.153f,0,.106f,.093f,depth*.91f,Dark);
                }
                Beam(0,top-.161f,0,.784f,.076f,.084f,Oak);
                if(desk){
                    Beam(0,top+.023f,0,.62f,.046f,.402f,Tile,false,8);
                    for(int s=-1;s<=1;s+=2)Beam(s*.143f,top+.062f,0,.272f,.059f,.373f,White,false,8);
                }else{
                    for(int s=-1;s<=1;s+=2)Beam(s*.408f,top+.15f,.232f,.072f,.317f,.08f,Dark);
                    Beam(0,top+.24f,.232f,1,.151f,.072f,Tile);
                }
                break;
            case K.Water:
                Beam(0,.06f,0,1,.12f,1,C(0x25768b),false,8);
                Beam(0,.126f,0,1,.026f,1,tint,false,7);
                for(int i=0;i<4;i++)Beam(m.Range(-.3f,.3f),.142f,m.Range(-.39f,.39f),.223f,.009f,.022f,White,false,8);
                break;
            case K.Daisy:case K.Tulip:
                for(int j=0;j<6;j++){
                    var q0=point+Rad(2.4f*j)*(.079f*j);
                    var end=q0+V(.053f,m.Range(.29f,.57f),0);
                    m.Tube(q0,end,.014f,.008f,Leaf,5,8,false);
                    m.Oval((q0+end)*.5f,V(.147f,.034f,.058f),Leaf,8,6,3);
                    for(int i=0;i<6;i++)m.Oval(end+Rad(i*PI/3)*.067f,V(.053f,k==K.Tulip?.09f:.025f,.051f),tint,5,6,3);
                    m.Oval(end+Y*.016f,Vector3.one*.045f,Gold,8,6,4);
                }
                break;
        }
    }
    static void Bed(ForestMesh m,Vector3 p,TileData v,int time){
        int stage=v.Stage(time);
        var soil=v.level==0?C(0xb87845):C(0x754225);
        m.Box(p+Y*.05f,V(.998f,.099f,.998f),soil,8,false);
        for(int s=-1;s<=1;s++)m.Box(p+Y*.117f+X*(s*.313f),V(.211f,.08f,.965f),soil*1.13f,8,false);
        if(!v.Crop)return;
        var color=Tint(v.kind);
        int count=v.kind==K.Pumpkin?3:v.kind==K.Wheat?12:6;
        for(int j=0;j<count;j++){
            Vector3 foot=p+X*(j%3-1)*.31f+Y*.14f+Z*((j/3+.5f)*3/count-.5f);
            float h=.085f+stage*m.Range(.105f,.171f);
            var tip=foot+Y*h;
            bool wheat=v.kind==K.Wheat;
            var leaf=wheat && stage>=3?Gold:Leaf;
            m.Tube(foot,tip,.018f,.011f,leaf,5,8,false);
            for(int i=0;i<4;i++){
                var dir=Rad(i*2.4f+j)*(.039f+.034f*stage);
                var a=foot+Y*(h*.36f);var t=a+dir+Y*(.048f+h*.44f);
                var right=Vector3.Cross(dir,Y)*.38f;
                m.Quad(a,(a+t)*.5f+right,t,(a+t)*.5f-right,i==1?Lime:leaf,5);
            }
            if(stage<2)continue;
            if(wheat)m.Oval(tip,V(.049f,.14f,.044f),leaf,8,6,4);
            else if(v.kind==K.Berry){
                for(int i=0;i<3;i++)m.Oval(tip+Rad(i*2.09f)*.065f,Vector3.one*.071f,stage==3?color:Lime,8,6,4);
            }else if(v.kind==K.Carrot)m.Oval(foot+Y*.054f,V(.089f,.115f,.083f),color,8,7,5);
            else for(int i=0;i<7;i++)m.Oval(foot+Y*.123f+Rad(i*.898f)*.079f,V(.116f,.136f,.107f),color,8,7,4);
        }
    }
    static void Tree(ForestMesh m,Vector3 p,TileData v,int time){
        int phase=v.Stage(time),age=v.level==1?3:phase;
        float height=.62f+age*1.064f;
        var head=p+Y*height;
        m.Tube(p,head,age*.068f+.048f,.041f,Oak,9,0,true);
        bool pine=v.kind==K.Pine;
        for(int i=0;i<(pine?4:7);i++){
            var spread=Rad(i*2.4f);
            var start=p+Y*height*(.43f+.046f*i);
            var crown=pine?head-Y*height*(.09f*i):start+spread*height*.221f+Y*height*.152f;
            if(!pine)m.Tube(start,crown,height*.036f,.039f,Dark,7,0,false);
            var tone=Color.Lerp(pine?Tint(v.kind):Leaf,Lime,m.Range(.02f,.44f));
            if(!pine && v.kind==K.Peach && phase==2)tone=C(0xff9fba);
            if(pine)m.Tube(crown-Y*height*.181f,crown+Y*height*.22f,height*(.134f+.049f*i),.015f,tone,10,5,false);
            else m.Oval(crown,V(.243f,.197f,.223f)*height,tone,5,9,6);
            if(pine || phase<3)continue;
            for(int k=0;k<3;k++){
                var apple=crown+Rad(k*2.094f+i)*.719f-Y*.469f;
                m.Oval(apple,V(.138f,.168f,.14f),Tint(v.kind),8,8,5);
                m.Oval(apple+Y*.175f,V(.132f,.037f,.052f),Lime,5,6,4);
            }
        }
    }
}
