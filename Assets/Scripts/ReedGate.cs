using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    // Uprights and the lintel keep the same swimming clearance as the stone
    // path. Only the leaf turns around the left stile. +Z is the inner room.
    internal static void ReedGate(ForestMesh frame,ForestMesh door){
        var m=frame;
        var green=C(0x317b6b);
        var stone=C(0x406269);
        for(int i=-1;i<=1;i+=2){
            float side=i;
            var axis=X*i*1.91f;
            m.Tube(axis-Y*.41f,axis+Y*5.29f,.237f,.208f,Bark,18,Timber,true);
            m.Box(axis+Y*.307f,new Vector3(.799f,.952f,.914f),stone,Rock);
            Turning(m,axis,1,stone,Rock,24,(.601f,.477f),(.725f,.487f),(.787f,.414f),
                (.833f,.398f),(.91f,.312f),(1.114f,.281f),(1.179f,.324f),(1.249f,.271f),(1.277f,.207f));
            Band(m,axis+Y*.761f,.451f,.032f,Brass,Copper,28);
            Band(m,axis+Y*1.207f,.303f,.027f,Gold,Gilt,28);
            for(int k=0;k<8;k++){
                float a=Tau*(k+.5f)/8;
                var d=Rad(a);
                Leaf(m,axis+d*.37f+Y*.72f,axis+d*.454f+Y*.926f,axis+d*.296f+Y*1.189f,
                    Rad(a+PI*.5f)*.123f,d*.051f,Dark,Jade,Glaze,true,8);
            }
            for(int k=0;k<4;k++){
                float y=k<2?1.34f+k*.113f:4.626f+(k-2)*.143f;
                Band(m,axis+Y*y,y<2?.239f:.221f,.037f,k%2==0?Aged:Gold,k%2==0?Copper:Gilt,24);
            }
            for(int k=0;k<2;k++){
                float a=k*PI;
                Line(m,u=>axis+Y*(1.42f+3.19f*u)+Rad(a+9.66f*u)*(.237f-.019f*u),
                    .021f,.016f,k==0?Brass:Silk,k==0?Gilt:Braid,48);
            }
            for(int k=0;k<3;k++){
                float y=4.827f+k*.191f;
                float w=.56f+.451f*k;
                m.Box(axis+Y*y,new Vector3(w,.176f,.822f+k*.228f),k==1?green:Maple,Timber,false);
                for(int z=-1;z<=1;z+=2)
                    m.Box(axis+Y*y+Z*(z*(.423f+k*.114f)),new Vector3(w,.041f,.056f),Gold,Gilt,false);
            }
            var foot=axis+Y*4.016f;
            Line(m,t=>foot+Y*(1.175f*t)+X*(side*1.26f*t*t),.092f,.132f,Maple,Timber,13,9);
            Line(m,t=>foot+Y*(1.175f*t)+X*(side*1.26f*t*t)-Z*.115f,.019f,.033f,Gold,Gilt,13);
            var corner=axis+X*(side*.846f)+Y*4.86f;
            m.SeaRing(corner,X,Y,.226f,.046f,Aged,Copper,32);
            Tassel(m,corner-Y*.213f,.644f,.17f*side);
            var hook=axis+X*(1.257f*side)+Y*5.43f-Z*.607f;
            Cord(m,hook,hook-Y*.803f,.019f,.028f,Red);
            m.Oval(hook-Y*.81f,new Vector3(.119f,.213f,.119f),Ivory,Moon,12,9);
        }
        m.Box(Y*5.246f,new Vector3(5.94f,.467f,.74f),Bark,Timber);
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k+=2)
                Rail(m,Y*(5.241f+k*.17f)-X*2.972f+Z*(s*.382f),
                    Y*(5.241f+k*.17f)+X*2.972f+Z*(s*.382f),.034f,Brass,Copper);
            m.Box(Y*5.24f+Z*(s*.44f),new Vector3(3.05f,.403f,.132f),Dark,Glaze,false);
            for(int j=-1;j<=1;j+=2){
                float side=j;
                Line(m,u=>Y*(5.247f+.101f*Sin(u*16.3f))+X*(side*(.36f+1.048f*u))+Z*(s*.524f),
                    .029f,.012f,Gold,Gilt,24);
            }
        }
        var rosette=Y*5.26f-Z*.59f;
        m.Oval(rosette,new Vector3(.427f,.427f,.119f),Teal,Glaze,23,12);
        Seal(m,rosette-Z*.117f,X,Y,.396f,Gold);
        Canopy(m);
        RedLeaf(door);
    }
    static void Canopy(ForestMesh m){
        const int tiles=24;
        for(int i=-1;i<=1;i+=2){
            int s=i;
            Vector3 Tile(float t,float u){
                float edge=Pow(Abs(u*2-1),4);
                float eave=.126f*Cos(tiles*Tau*u)*(.28f+.52f*t);
                float h=5.561f+.772f*Pow(1-t,1.821f)+edge*(.203f+.619f*t*t)+eave;
                return X*((2.92f+.824f*t)*(u*2-1))+Z*(s*1.372f*t)+Y*h;
            }
            m.Enamel(12,tiles*8,Tile,(t,u)=>Color.Lerp(C(0x163449),Teal,.414f+.14f*t+.39f*Cos(Tau*u*tiles)),Glaze);
            Line(m,u=>Tile(1,u),.046f,.046f,Brass,Copper,tiles*8,6);
            for(int j=0;j<=tiles;j++){
                float u=(float)j/tiles;
                bool hip=j==0 || j==tiles;
                Line(m,t=>Tile(t,u),hip?.117f:.048f,hip?.127f:.073f,hip?Brass:C(0x256667),hip?Gilt:Glaze,13,7);
                var stud=Tile(1,u)+Z*(s*.037f);
                m.Oval(stud,Vector3.one*(hip?.146f:.077f),j%3==0?Gold:Brass,j%3==0?Gilt:Copper,8,5);
                if(!hip)continue;
                float edge=u*2-1;
                Line(m,t=>stud+Y*(.557f*t)+X*(edge*.267f*Sin(t*PI*.76f))+Z*(s*.233f*t),
                    .118f,.019f,Gold,Gilt,13,8);
            }
            for(int j=0;j<9;j++){
                float u=j/8f;
                var at=Tile(.991f,u);
                m.Tube(new Vector3(at.x*.82f,5.4f,0),at-Y*.128f,.106f,.08f,Bark,8,Timber,false);
                m.Oval(at-Y*.136f,new Vector3(.105f,.095f,.102f),Maple,Timber,9,6);
            }
        }
        Line(m,u=>Y*(6.342f+.187f*Pow(Abs(u*2-1),4))+X*(6.11f*u-3.055f),.17f,.17f,Teal,Glaze,31,10);
        for(int s=-1;s<=1;s+=2){
            float sign=s;
            var end=X*sign*3+Y*6.513f;
            Line(m,t=>end+X*(sign*.613f*t)+Y*(.634f*t*t),.156f,.022f,Gold,Gilt,13,9);
            Leaf(m,end,end+Y*.637f,end+Y*.736f-X*(.579f*sign),Z*.155f,Y*.041f,Brass,Jade,Glaze,true,15);
        }
        var atTop=Y*6.529f;
        m.SeaRing(atTop,X,Y,.493f,.061f,Gold,Gilt,48);
        m.Oval(atTop+Y*.084f,Vector3.one*.187f,Ivory,Moon,22,14);
    }
    static void RedLeaf(ForestMesh m){
        var vermilion=C(0x9b2622);
        var lacquer=C(0x6e211f);
        void Slat(float x,float y,float w,float h,float z,float depth,Color c,int tag=Timber)=>
            m.Box(new Vector3(x,y,z),new Vector3(w,h,depth),c,tag,false);
        void Panel(float x,float y,float w,float h){
            Slat(x,y,w,h,-.109f,.049f,lacquer);
            for(int s=-1;s<=1;s+=2){
                Slat(x+w*.5f*s,y,.071f,h,-.14f,.08f,Maple);
                Slat(x,y+h*.5f*s,w,.077f,-.14f,.08f,Maple);
                Slat(x+(w*.5f-.066f)*s,y,.016f,h-.131f,-.167f,.02f,Brass,Gilt);
                Slat(x,y+(h*.5f-.066f)*s,w-.131f,.016f,-.167f,.02f,Brass,Gilt);
            }
        }
        for(int j=0;j<9;j++){
            float x=.191f+j*.373f;
            Slat(x,2.528f,.367f,4.975f,0,.22f,Color.Lerp(vermilion,Bark,.18f+.089f*Sin(j*3.6f)));
        }
        for(int k=0;k<2;k++){
            float x=k==0?.125f:3.237f;
            Slat(x,2.533f,.22f,4.982f,0,.34f,vermilion);
            Slat(x,2.523f,.046f,4.97f,-.17f,.029f,Maple);
            for(int j=0;j<9;j++)
                m.Oval(X*x+Y*(.244f+j*.573f)-Z*.187f,Vector3.one*.046f,Gold,Gilt,9,5);
        }
        for(int j=0;j<3;j++){
            float y=.339f+2.163f*j;
            Slat(1.682f,y,3.307f,.185f,.17f,.146f,Maple);
            for(int s=-1;s<=1;s+=2)Slat(1.682f,y+s*.084f,3.318f,.027f,.244f,.027f,Gold,Gilt);
            Slat(.399f,y,.711f,.159f,-.18f,.097f,Aged,Copper);
            for(int k=0;k<3;k++)m.Oval(X*(.178f+k*.231f)+Y*y-Z*.237f,Vector3.one*.046f,Gold,Gilt,8,5);
            var pivot=Y*y;
            Rail(m,pivot-Y*.276f,pivot+Y*.276f,.089f,Brass,Copper,12);
            for(int k=-1;k<=1;k++)Band(m,pivot+Y*.171f*k,.084f,.023f,Gold,Gilt,14);
        }
        Panel(1.649f,3.809f,2.658f,1.363f);
        Slat(1.649f,3.808f,2.432f,1.117f,-.142f,.026f,C(0xfb9a4d),Flame);
        for(int k=0;k<7;k++){
            float x=.452f+k*.397f;
            for(int s=-1;s<=1;s+=2){
                Slat(x+s*.054f,3.81f,.047f,1.13f,-.179f,.06f,Bark);
                float y=3.81f+s*.367f;
                Slat(x,y,.402f,.041f,-.182f,.051f,Maple);
                Slat(x+.196f,y,.044f,.44f,-.182f,.049f,Maple);
            }
        }
        for(int j=0;j<2;j++){
            float x=1.114f+j*1.284f;
            Panel(x,1.302f,1.147f,1.338f);
            var p=X*x+Y*1.304f-Z*.173f;
            Seal(m,p,X,Y,.343f,Brass);
            for(int s=-1;s<=1;s+=2)
                m.Oval(p+Y*(s*.459f),Vector3.one*.053f,Jade,Glaze,10,6);
        }
        Slat(1.734f,2.534f,2.81f,.399f,-.206f,.187f,Aged,Copper);
        for(int i=0;i<7;i++){
            float x=.849f+.123f*i;
            m.SeaRing(new Vector3(x,2.534f,-.218f),Y,Z*.577f,.245f,.047f,i==6?Silk:Red,Braid,27,6);
            var end=new Vector3(x,2.333f,-.34f);
            m.Oval(end,Vector3.one*.036f,Gold,Gilt,7,5);
            if(i!=6)continue;
            Line(m,u=>end+X*(.56f*u+.17f*Sin(u*8))-Y*(1.116f*u)-Z*(.413f*u),
                .033f,.018f,Silk,Braid,27,6);
        }
        // Three long / short / long cuts in the circular escutcheon match the key.
        var lockAt=new Vector3(2.612f,2.572f,-.311f);
        m.Oval(lockAt,new Vector3(.502f,.502f,.113f),Teal,Glaze,21,12);
        m.SeaRing(lockAt-Z*.057f,X,Y,.463f,.042f,Gold,Gilt,47);
        m.SeaRing(lockAt-Z*.085f,X,Y,.372f,.013f,Brass,Gilt,43);
        m.Oval(lockAt-Z*.119f,new Vector3(.313f,.313f,.023f),Brass,Copper,19,9);
        Teeth(m,lockAt-X*.253f+Y*.094f-Z*.152f,X,-Y,.809f,true);
        var pivotPoint=lockAt+Y*.417f-Z*.149f;
        m.Oval(pivotPoint,new Vector3(.111f,.149f,.182f),Gold,Gilt,12,8);
        var ring=pivotPoint-Y*.338f-Z*.211f;
        m.SeaRing(ring,X,Y,.353f,.049f,Brass,Copper,48,9);
        m.SeaRing(ring,X,Y,.404f,.014f,Gold,Gilt,48);
        Tassel(m,ring-Y*.34f,.566f,.276f);
    }
}
