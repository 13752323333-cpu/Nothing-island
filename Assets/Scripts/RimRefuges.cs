using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Each outer walk has a different skyline. The deck has a flat collider
// beneath the individual boards. Only the perimeter carries posts, so a
// traveller can enter on foot or land in the open centre from a low glide.
internal sealed partial class WaysideCraft {
    void Refuge(){
        BoardBox(V(0,.031f,0),V(6.21f,.48f,5.47f),Bark);
        for(int j=-6;j<=6;j++){
            float z=j*.416f;
            BoardBox(V(0,.268f,z),V(6.257f,.067f,.392f),j%2==0?Oak:Cedar,false);
        }
        for(int k=0;k<5;k++){
            var q=V(0,-.016f-k*.193f,2.951f+k*.399f);
            BoardBox(q,V(2.53f,.277f,.414f),k%2==0?Oak:Cedar);
            if(fine)BoardBox(q+Z*.203f+Y*.081f,V(2.44f,.047f,.034f),Gold,false,Metal);
        }
        for(int j=-1;j<=1;j+=2)for(int s=-1;s<=1;s+=2){
            var foot=V(2.807f*j,0,2.37f*s);
            Timber(foot-Y*2.769f,foot+Y*.227f,.258f,Bark,true,1,Trunk);
            if(fine){
                Ring(foot-Y*.131f,X,Z,.266f,.033f,Gold);
                Fan(foot+X*j*.327f-Y*.217f,1.457f);
                Pebbles(foot-X*j*.352f-Y*.246f,.911f);
            }
        }
        switch(design){
            case 0:Library();break;
            case 1:Windmill();break;
            case 2:Weaver();break;
            case 3:Letters();break;
            case 4:Lookout();break;
            case 5:Shipyard();break;
            case 6:ShellStage();break;
        }
    }
    void Pier(Vector3 q,float height,Color color){
        Timber(q,q+Y*height,.142f,color,true,.861f);
        Timber(q,q+Y*.64f,.224f,Slate,true,1,Rock);
        if(!fine)return;
        for(int i=0;i<3;i++){
            var p=q+Y*(i==0?.637f:i==1?height-.431f:height-.17f);
            Timber(p,p+Y*.094f,.184f,Gold,false,1,Metal);
        }
    }
    void CabinRoof(float ridge,float eave,float halfWidth,float depth,Color tile){
        // Overlapping shingles with turned-up ends, exposed purlins
        // and carved fascia rather than a single thin triangular cap.
        for(int s=-1;s<=1;s+=2){
            int shingles=fine?13:4;
            Vector3 Roof(float t,float z)=>V(t*s*halfWidth,
                Lerp(ridge,eave,t)-.466f*Sin(PI*t)+.158f*Pow(Abs(z/depth),4),z);
            for(int k=0;k<shingles;k++){
                float a=(float)k/shingles,b=(k+1f)/shingles;
                var l=Roof(a,0);var r=Roof(b,0);var q=(l+r)*.5f;
                TiltBox(q,V((l-r).magnitude+.114f,.147f,depth*2),V(0,0,Atan2(r.y-l.y,r.x-l.x)*Rad2Deg),
                    k%2==0?tile:tile*.864f,true,Tile);
                if(fine)for(int j=-1;j<=1;j+=2){
                    var edge=Roof(b,depth*j);
                    Timber(Roof(a,depth*j),edge,.117f,Cedar,false);
                    Orb(edge+Z*.111f*j,.048f,Gold,Metal);
                }
            }
            Timber(Roof(1,-depth),Roof(1,depth),.156f,Bark);
            if(fine){
                for(int j=0;j<3;j++){
                    float x=.84f+j*.068f;
                    Vine(Roof(x,depth+.11f),.713f+j*.24f);
                }
                for(int j=0;j<6;j++){
                    float z=(j*.341f-.858f)*depth;
                    Vine(Roof(1,z),.86f+.6f*Sin(j*2.4f),13);
                }
            }
        }
        Timber(V(0,ridge,-depth-.19f),V(0,ridge,depth+.192f),.181f,Gold,true,1,Metal);
    }
    void Library(){
        CabinRoof(6.53f,3.216f,3.648f,3.037f,Teal);
        for(int s=-1;s<=1;s+=2){
            for(int j=-1;j<=1;j+=2)Pier(V(s*2.763f,0,j*2.362f),3.946f,Bark);
            BoardBox(V(s*2.807f,1.876f,-.311f),V(.182f,3.172f,4.147f),Oak);
            var up=V(s*1.939f,3.096f,2.412f);
            Timber(V(s*2.763f,2.69f,2.412f),V(s*1.405f,4.14f,2.412f),.126f,Oak);
            Timber(up+Y*.772f,up,.029f,Gold,false);
            Lantern(up,.298f,Flame);
            if(!fine)continue;
            for(int k=0;k<4;k++){
                var slot=V(2.41f*s,.812f+.629f*k,-.352f);
                BoardBox(slot,V(.719f,.114f,3.87f),Bark);
                for(int j=0;j<20;j++){
                    float y=m.Range(.254f,.471f);
                    var book=slot+V(-.087f*s,.064f+y*.5f,-1.739f+.18f*j);
                    var tint=((j+k)%5) switch{0=>Rose,1=>Teal,2=>Night,3=>Cream,_=>Cedar};
                    BoardBox(book,V(.364f,y,.161f),tint,false,Paint);
                    BoardBox(book+V(-s*.184f,y*.21f,0),V(.019f,.039f,.16f),Gold,false,Metal);
                }
            }
        }
        BoardBox(V(0,2.242f,-2.417f),V(5.624f,4.071f,.197f),Bark);
        BoardBox(V(0,3.861f,2.412f),V(5.729f,.258f,.229f),Oak);
        var rose=V(0,2.601f,-2.282f);
        m.Tube(rose,rose+Z*.083f,1.249f,1.249f,Aqua,32,Lamp,false);
        Ring(rose+Z*.132f,X,Y,1.23f,.116f,Gold);
        for(int j=0;j<12;j++)Timber(rose+Z*.154f,rose+Z*.154f+Axis(PI*j/6)*1.2f,.037f,Bark,false);
        var high=V(0,4.981f,2.671f);
        Ring(high,X,Y,.893f,.079f,Old);
        Chime(high+Y*.637f,.294f,Gold);
        BoardBox(V(0,1.101f,-1.293f),V(2.387f,.129f,1.096f),Oak);
        for(int s=-1;s<=1;s+=2)Timber(V(s*.86f,.243f,-1.293f),V(s*.86f,1.059f,-1.293f),.139f,Bark);
        if(fine){
            for(int s=-1;s<=1;s+=2){
                TiltBox(V(.238f*s,1.257f,-1.294f),V(.531f,.115f,.633f),V(0,0,s*13),Cream,false,Paper);
                for(int j=0;j<8;j++)TiltBox(V(.254f*s,1.323f,-1.482f+j*.053f),V(.332f,.011f,.017f),
                    V(0,0,s*13),Ink,false,Paper);
            }
            var hinge=V(0,1.285f,-1.294f);
            m.Quad(hinge-Z*.291f,hinge+Z*.291f,hinge+V(.478f,.138f,.291f),hinge+V(.478f,.138f,-.291f),Cream,17);
            Pot(V(-.853f,1.174f,-1.326f),.703f);
        }
    }
    void Windmill(){
        var foot=V(0,.231f,-1.376f);
        // The tapered wall has an actual opening, a level mill floor and an
        // arched lintel high enough for the full capsule at hovering height.
        int n=fine?24:12;
        Vector3 Wall(int j,float y)=>foot+Rad(PI*.5f+Tau*j/n)*(2.161f-.154f*y)+Y*y;
        for(int i=0;i<n;i++){
            bool entry=i<n/12 || i>=n-n/12;
            float lo=entry?3.31f:0;
            m.SailPanel(Wall(i,lo),Wall(i+1,lo),Wall(i+1,6),Wall(i,6),i%3==0?Cream:Salt,2);
            for(int j=entry?3:0;j<6;j++){
                float y=.217f+1.086f*j;
                Timber(Wall(i,y),Wall(i+1,y),.057f,Bark,false);
            }
        }
        m.Tube(foot-Y*.443f,foot+Y*.06f,2.211f,2.156f,Bark,18,Board,fine);
        for(int s=-1;s<=1;s+=2){
            var a=Wall(s*(n/12),0);
            Timber(a,Wall(s*(n/12),3.4f),.14f,Oak);
            var side=V(1.367f*s,2.741f,.247f);
            Timber(side,side+Y*.582f,.042f,Bark,false);
            Lantern(side,.211f,Flame);
            var window=V(1.81f*s,2.263f,-1.376f);
            m.Oval(window,V(.144f,.49f,.49f),Flame,Lamp,9,8);
            Ring(window+X*.099f*s,Z,Y,.482f,.076f,Oak,Board);
            Timber(window+X*.156f*s-Y*.473f,window+X*.156f*s+Y*.473f,.052f,Old,false);
        }
        BoardBox(V(0,3.61f,.116f),V(2.264f,.326f,.469f),Bark);
        for(int k=-4;k<=4;k++){
            float a=.338f*k;
            var q=V(.944f*Sin(a),2.764f+.76f*Cos(a),.385f);
            TiltBox(q,V(.331f,.212f,.406f),V(0,0,-a*Rad2Deg),k%2==0?Cedar:Oak,false);
        }
        // The lower stone is fixed. Surface 18 rotates the runner and
        // wooden spindle from the same angle as the four sails.
        var spindle=V(0,.31f,-2.142f);
        Timber(spindle,spindle+Y*.426f,.854f,Slate,true,1,Rock);
        Timber(spindle+Y*.43f,spindle+Y*.689f,.817f,Salt,true,1,18);
        Timber(spindle+Y*.678f,spindle+Y*5.632f,.128f,Bark,true,1,18);
        if(fine){
            for(int k=0;k<12;k++){
                float a=k*Tau/12;
                var q=spindle+Y*.57f+Rad(a)*.809f;
                TiltBox(q,V(.061f,.252f,.09f),V(0,-a*Rad2Deg,0),Old,false,18);
            }
            Ring(spindle+Y*.71f,X,Z,.386f,.037f,Gold);
            for(int s=-1;s<=1;s+=2){
                var sack=V(1.252f*s,.722f,-1.304f);
                m.Oval(sack,V(.441f,.531f,.432f),Cedar,Fibre,12,8);
                Ring(sack+Y*.37f,X,Z,.32f,.04f,Rope,Fibre);
                for(int k=0;k<23;k++){
                    var q=sack+Rad(k*2.399f)*(.05f*Sqrt(k))+Y*m.Range(.494f,.657f);
                    Orb(q,.074f,Gold,Paint);
                }
            }
        }
        m.Tube(foot+Y*6,foot+Y*8.146f,1.801f,.128f,Rose,16,Tile,fine);
        Orb(foot+Y*8.273f,.232f,Flame);
        var hub=V(0,6.397f,1.254f);
        Timber(foot+Y*5.413f,hub,.237f,Bark,true);
        for(int j=0;j<4;j++){
            var d=Axis(j*PI/2+.2618f);var wing=Vector3.Cross(Z,d);
            Timber(hub,hub+d*3.413f,.079f,Oak,false,.67f,16);
            m.Quad(hub+d*.8f,hub+d*3.384f,hub+d*3.26f+wing*.779f,hub+d*1.14f+wing*.56f,
                j%2==0?Cream:Gold,16);
            if(!fine)continue;
            for(int k=0;k<7;k++){
                var a=hub+d*(1.147f+k*.347f)+Z*.043f;
                Timber(a,a+wing*(.548f+k*.04f),.021f,Bark,false,1,16);
            }
        }
        Ring(hub+Z*.194f,X,Y,.534f,.089f,Old);
        Orb(hub+Z*.196f,.326f,Flame);
        for(int s=-1;s<=1;s+=2){
            var g=V(2.193f*s,.27f,1.44f);
            Timber(g,g+Y*1.051f,.417f,Gold,true,.807f,Fibre);
            if(fine){
                for(int j=0;j<37;j++){
                    var d=Rad(j*2.4f);
                    var q=g+d*.368f+Y;
                    var tip=q+d*m.Range(.057f,.34f)+Y*m.Range(.311f,1.039f);
                    Timber(q,tip,.027f,Gold,false,1,Foliage);
                    m.Oval(tip,V(.049f,.187f,.048f),Cream,Foliage,6,4);
                }
                Ring(g+Y*.69f,X,Z,.394f,.047f,Rose,Fibre);
            }
        }
    }
    void Weaver(){
        CabinRoof(5.53f,3.15f,3.329f,2.846f,C(0x5a9644));
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k+=2){
                var q=V(s*2.583f,0,k*2.262f);
                Pier(q,3.781f,Bark);
                m.StemArc(q-X*s*.726f-Y*.412f,q+Y*2.121f,q+Y*3.628f+X*s*.236f,.201f,.101f,Oak,7,Trunk,true);
                if(fine)Vine(q+Y*3.785f+Z*.212f,2.45f,24);
            }
            var trunk=V(s*1.693f,.336f,-1.314f);
            Timber(trunk,trunk+Y*2.953f,.109f,Oak);
            BoardBox(trunk+Y*.123f,V(.39f,.22f,1.937f),Cedar);
            Lantern(V(s*2.122f,2.461f,.292f),.307f,Aqua);
            Timber(V(s*2.122f,2.864f,.292f),V(s*2.122f,4.54f,.292f),.023f,Gold,false);
            if(fine)Fan(V(2.972f*s,.246f,-1.478f),1.682f);
        }
        var top=V(0,3.176f,-1.349f);var basePoint=V(0,.99f,-.841f);
        for(int i=0;i<3;i++){
            var q=Vector3.Lerp(basePoint,top,i*.5f);
            Timber(q-X*1.873f,q+X*1.873f,.093f,Cedar);
        }
        for(int j=0;j<12;j++){
            var left=Vector3.Lerp(basePoint,top,.074f*j);
            var right=Vector3.Lerp(basePoint,top,.074f*j+.073f);
            var tint=j%5==0?Gold:j%5==2?Teal:j%5==3?Rose:warm;
            m.Quad(left-X*1.421f,left+X*1.421f,right+X*1.421f,right-X*1.421f,tint,Silk);
        }
        if(fine){
            for(int k=-18;k<=18;k++){
                var q=X*k*.078f;
                Timber(top+q+Z*.032f,basePoint+q+Z*.032f,.012f,k%2==0?Cream:Gold,false,1,Fibre);
            }
            for(int k=0;k<10;k++){
                var q=V(-2.131f,.443f,.113f+k*.171f);
                m.Oval(q,V(.209f,.139f,.118f),k%3==0?Rose:k%3==1?Teal:Gold,Paper,10,6);
            }
            Pennants(V(-2.51f,3.721f,2.421f),V(2.51f,3.721f,2.421f),13,.349f,.421f);
        }
    }
    void Letters(){
        // Curved, tiled eaves, with high corners and two rows of wind slips.
        int sectors=fine?36:12;
        Vector3 Roof(int j,float t,int storey){
            float a=Tau*j/sectors;
            float wave=.5f+.5f*Cos(6*a);
            float r=Lerp(.116f,storey==0?3.768f:2.24f,t);
            return Rad(a)*(r*(.93f+.07f*wave))+Y*(3.496f+storey*1.146f+
                (1-t)*(1-t)*(storey==0?2.672f:1.86f)+.49f*wave*t*t*t);
        }
        for(int storey=0;storey<2;storey++){
            int rows=fine?7:3;
            for(int i=0;i<sectors;i++)for(int j=0;j<rows;j++){
                float a=(float)j/rows,b=(j+1f)/rows;
                var p=Roof(i,a,storey);var q=Roof(i,b,storey);
                m.SailPanel(p,q,Roof(i+1,b,storey),Roof(i+1,a,storey),i%2==0?Teal:Night,Tile);
                if(fine)Timber(p+Y*.035f,q+Y*.035f,.04f,i%6==0?Gold:Teal,false,1,Tile);
                if(j+1==rows)Timber(q,Roof(i+1,1,storey),.062f,Gold,false,1,Metal);
            }
        }
        for(int j=0;j<6;j++){
            var p=Rad(j*PI/3)*2.681f;
            Pier(p,3.976f,Rose);
            Chime(Roof(sectors*j/6,1,0),.202f,Gold);
            var a=p+Y*3.404f;
            var b=Rad((j+1)*PI/3)*2.681f+Y*3.404f;
            Timber(a,b,.103f,Rose);
            if(!fine)continue;
            int count=j==1?6:11;
            for(int k=0;k<count;k++){
                var q=Vector3.Lerp(a,b,(k+.48f)/count);
                float len=m.Range(.153f,j==1?.317f:1.037f);
                var end=q-Y*len;
                Timber(q,end,.009f,Cedar,false,1,Fibre);
                var dir=(b-a).normalized*.068f;
                m.Quad(end-dir,end+dir,end+dir-Y*.353f,end-dir-Y*.353f,
                    k%3==0?Rose:k%3==1?Cream:ShellPink,Silk);
                Orb(end,.033f,Gold,Metal);
            }
            var lamp=Rad(j*PI/3)*3.083f+Y*3.13f;
            Lantern(lamp,.216f,ShellPink);
            Timber(lamp+Y*.31f,Roof(sectors*j/6,1,0),.019f,Gold,false);
        }
        Timber(Y*6.181f,Y*7.238f,.158f,Old,true,.169f,Metal);
        Orb(Y*6.922f,.243f,Gold,Metal);
        Cord(Y*5.169f,Y*3.437f,0,.056f,Old);
        Lantern(Y*3.008f,.461f,Flame);
        BoardBox(V(0,.871f,-1.223f),V(2.326f,.181f,.791f),Bark);
        for(int s=-1;s<=1;s+=2)Timber(V(s*.796f,.244f,-1.223f),V(s*.796f,.846f,-1.223f),.163f,Rose);
        if(fine){
            Pot(V(.373f,1.029f,-1.217f),.891f);
            BoardBox(V(-.56f,.979f,-1.27f),V(.748f,.029f,.527f),Cream,false,Paper);
        }
    }
    void Lookout(){
        // The lower deck can be walked into directly. The offset middle
        // ledge is within the five metre hover, with a second landing above.
        for(int j=0;j<2;j++){
            float y=j*3.681f;
            for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
                var p=V(1.978f*s,y,1.782f*k);
                Pier(p,3.756f,Bark);
                if(k<0 || s==1)Timber(p+Y*.48f,p+Y*3.462f-X*s*1.562f,.128f,Oak);
                if(s==-1)Timber(p+Y*.46f,p+Y*3.538f-Z*k*2.73f,.116f,Oak);
            }
            var q=Y*(y+3.796f);
            BoardBox(q,V(4.836f,.246f,4.681f),Oak);
            var shelf=q+X*(j==0?3.316f:-3.32f);
            BoardBox(shelf,V(1.963f,.245f,3.348f),Cedar);
            for(int k=-1;k<=1;k+=2){
                Timber(shelf+V(0,-.158f,1.116f*k),
                    shelf+V(j==0?-1.369f:1.369f,-1.744f,1.116f*k),.109f,Bark);
            }
            Timber(q+V(-2.24f,.913f,-2.109f),q+V(2.24f,.913f,-2.109f),.082f,Bark);
            for(int s=-1;s<=1;s+=2){
                var post=q+V(s*2.24f,0,-2.109f);
                Timber(post,post+Y*1.16f,.086f,Bark);
                Lantern(post+Y*1.31f,.183f,Flame);
                var bow=q+V(s*2.24f,0,2.109f);
                Timber(bow,bow+Y*1.041f,.076f,Bark);
                Timber(bow+Y*.881f,bow-X*s*1.544f+Y*.881f,.076f,Cedar);
                Timber(bow-X*s*1.544f,bow-X*s*1.544f+Y*.881f,.051f,Oak);
                if(s==(j==0?-1:1)){
                    Timber(post+Y*.913f,bow+Y*.913f,.076f,Cedar);
                    Cord(post+Y*.62f,bow+Y*.62f,.19f,.034f,Rope);
                    if(fine)for(int k=1;k<=4;k++){
                        var a=Vector3.Lerp(post,bow,.2f*k);
                        Timber(a,a+Y*.93f,.034f,Oak,false);
                    }
                }
                if(fine){
                    for(int k=0;k<3;k++)Ring(bow+Y*(.696f+.049f*k),X,Z,.089f,.024f,Rope,Fibre,12);
                    Chime(bow+Y*.893f-X*s*.343f+Z*.116f,.107f,Gold);
                }
            }
            if(fine){
                for(int s=-1;s<=1;s+=2){
                    var leg=V(2.12f+s*.344f,y+.179f,.762f);
                    Timber(leg,leg+Y*3.51f,.063f,Bark);
                }
                for(int k=0;k<10;k++){
                    var a=V(2.12f,y+.386f+k*.336f,.762f);
                    Timber(a-X*.341f,a+X*.34f,.043f,Cedar,false);
                }
            }
        }
        // The hover limit is relative to the soil, even when standing on a
        // deck. A walkable, inclined gangway behind the tower joins the two
        // projecting landings, so the telescope is usable before free flight.
        var lower=V(3.316f,3.919f,-3.397f);
        var upper=V(-3.32f,7.6f,-3.397f);
        var wing=Z*.957f;
        for(int i=0;i<2;i++){
            var q=(i==0?lower:upper);
            float s=i==0?1:-1;
            // Start the landing at the end of the slope. Extending the
            // slab inside the incline would leave a lip at capsule height.
            var end=q+X*(s*1.77f);
            BoardBox(q+V(.885f*s,-.114f,.775f),V(1.77f,.218f,3.464f),Cedar,false);
            // Continue the top plane through the turn. A vertical lip can
            // catch the leading hemisphere before it has crested the ramp.
            m.SailPanel(q-wing,end-wing,end+Z*2.507f,q+Z*2.507f,Cedar,Board);
            Timber(q+X*(s*.962f)+Z*.237f,q+X*(s*.962f)+Z*.237f-Y*3.194f,.136f,Bark);
            for(int k=-1;k<3;k++){
                var a=q+Z*(k*.948f)+X*(s*1.699f);
                Timber(a-Y*.135f,a+Y*.894f,.062f,Oak);
                if(k<2)Timber(a+Y*.816f,a+Y*.816f+Z*.95f,.055f,Oak);
            }
            Timber(q-wing+Y*.816f,q-wing+Y*.816f+X*(s*1.716f),.066f,Cedar);
        }
        m.SailPanel(lower-wing,upper-wing,upper+wing,lower+wing,Oak,Board);
        for(int k=-1;k<=1;k+=2){
            var a=lower+wing*k;
            var b=upper+wing*k;
            Timber(a-Y*.143f,b-Y*.143f,.137f,Bark);
            Timber(a+Y*.814f,b+Y*.814f,.054f,Cedar);
            for(int j=0;j<7;j++){
                var q=Vector3.Lerp(a,b,j/6f);
                Timber(q-Y*.127f,q+Y*.921f,.049f,Oak);
                if(j%3==0)Orb(q+Y*.934f,.094f,Flame);
            }
        }
        if(fine)for(int j=1;j<23;j++){
            var q=Vector3.Lerp(lower,upper,j/23f);
            Timber(q-wing,q+wing,.018f,Cedar,false);
        }
        var top=Y*7.59f;
        var peak=top+V(-1.72f,5.374f,-1.618f);
        Timber(top+V(-1.72f,0,-1.618f),peak,.115f,Bark,true,.33f);
        m.Quad(peak,peak+X*2.279f,peak+X*2.019f-Y*1.27f,peak-Y, Rose,Silk);
        Orb(peak,.136f,Gold);
        var eye=top+V(.286f,1.502f,.901f);
        Timber(eye-Y*1.53f,eye,.151f,Old,true,1,Metal);
        var axis=V(.57f,.276f,.929f).normalized;
        Timber(eye-axis*.743f,eye+axis*.773f,.157f,Night,false,1.5f,Metal);
        Timber(eye+axis*.682f,eye+axis*.947f,.283f,Gold,false,1,Metal);
        Timber(eye+axis*.947f,eye+axis*.968f,.237f,Aqua,false,1,Glaze);
        if(!fine)return;
        Pennants(top+V(-2.24f,.891f,2.169f),top+V(2.24f,.891f,2.169f),13,.456f,.519f);
        var lathe=Vector3.Cross(axis,Y).normalized;
        var tilt=Vector3.Cross(lathe,axis).normalized;
        for(int k=0;k<4;k++){
            float f=-.642f+.358f*k;
            Ring(eye+axis*f,lathe,tilt,.169f+.019f*k,.028f,Gold);
        }
        Ring(eye+axis*.996f,lathe,tilt,.26f,.033f,Old);
        Ring(eye+axis*1.012f,lathe,tilt,.232f,.017f,Cream);
        Timber(eye-axis*.738f,eye-axis*1.02f,.086f,Ink,false,1,Metal);
        Timber(eye-axis*1.02f,eye-axis*1.108f,.127f,Gold,false,1,Metal);
        for(int i=0;i<3;i++){
            var a=eye-Y*1.507f+Rad(Tau*i/3)*.593f;
            Timber(a,eye-Y*.474f,.061f,Bark);
            Orb(a+Y*.059f,.083f,Old,Metal);
        }
        var stool=top+V(-.347f,0,-.477f);
        Timber(stool,stool+Y*.573f,.143f,Bark);
        Timber(stool+Y*.482f,stool+Y*.616f,.412f,Oak,true);
        m.Oval(stool+Y*.606f,V(.403f,.124f,.403f),Rose,Silk,17,7);
        // The brass star chart on the upper platform.
        var hub=top+Y*.022f;
        Ring(hub,X,Z,1.91f,.024f,Old,Metal,64);
        Ring(hub,X,Z,1.846f,.022f,Gold,Metal,64);
        for(int j=0;j<24;j++){
            var r=Rad(Tau*j/24);
            m.Tube(hub+r*1.951f,hub+r*(j%3==0?1.55f:1.79f),.032f,.014f,Gold,5,Metal,false);
            if(j%3==0)Orb(hub+r*1.438f,.064f,Aqua);
        }
    }
    void Shipyard(){
        // The rib vault of a stranded hull, with a full-height passage
        // through the middle and a different piece of rigging on each side.
        for(int s=-1;s<=1;s+=2){
            for(int k=0;k<6;k++){
                float z=-2.244f+.896f*k;
                float w=2.491f-.081f*z*z;
                var a=V(s*(w-.51f),.27f,z);
                var end=V(s*(w-.36f),3.781f-.131f*z*z+.37f*Sin(k*3.183f+s),z);
                m.StemArc(a,V(s*(w+.963f),1.521f,z),end,.209f,.083f,Salt,9,Shell,true);
                if(k%2==0)Chime(end,.178f,Aqua);
                if(k%2==1 && fine){
                    Cord(end,end-X*s*.22f-Y*.481f,.036f,.018f,Old);
                    Lantern(end-X*s*.22f-Y*.661f,.207f,Aqua);
                }
            }
            BoardBox(V(s*2.483f,.823f,-.124f),V(.117f,.492f,3.93f),Bark);
            if(fine)for(int k=0;k<7;k++){
                var p=V(s*2.613f,.94f,-1.729f+.498f*k);
                Ring(p,Y,Z,.113f,.036f,Gold);
            }
        }
        var foot=V(-.576f,.218f,-1.806f);
        var mast=V(-.819f,8.217f,-1.527f);
        Timber(foot,mast,.194f,Bark,true,.507f,Trunk);
        Timber(mast-Y*.637f-X*2.38f,mast-Y*.637f+X*3.862f,.097f,Oak);
        var cross=mast-Y*.637f;
        for(int i=0;i<9;i++){
            float a=(i+.032f)/9,b=(i+.969f)/9;
            float len=3.973f+.613f*Sin(2.39f*i);
            Vector3 Sail(float u,float t)=>cross+V(-2.32f+6.1f*u-.831f*t,-t*len,Sin(t*PI)*1.169f+.492f*t);
            for(int j=0;j<7;j++){
                float t=j/7f,v=(j+1f)/7f;
                m.Quad(Sail(a,t),Sail(b,t),Sail(b,v),Sail(a,v),i%4==1?Teal:Night,Silk);
            }
            if(fine)Chime(Sail((a+b)*.5f,1),.126f,Aqua);
        }
        for(int s=-1;s<=1;s+=2)Cord(cross+X*(s<0?-2.38f:3.86f),V(2.331f*s,1.42f,2.176f),.441f,.051f,Rope);
        Orb(mast,.229f,Aqua);
        var moon=V(-.72f,2.811f,-1.14f);
        Ring(moon,X,Y,1.11f,.117f,Gold);
        Ring(moon+V(.271f,.092f,.038f),X,Y,.911f,.067f,Aqua,Lamp);
        Orb(moon+X*.81f,.162f,Flame);
        if(fine){
            for(int i=0;i<16;i++){
                var q=V(m.Range(-1.678f,1.837f),.352f,m.Range(-2.329f,-1.211f));
                m.Shale(q,V(.366f,.163f,.28f),Rock,8,5,i);
                m.Tube(q,q+Rad(i*2.4f)*.211f+Y*m.Range(.366f,1.137f),.131f,.017f,Aqua,6,Glaze,false);
            }
        }
    }
    void ShellStage(){
        var origin=V(0,.806f,-2.476f);
        // Radially fluted shell: twelve scallops, each lit from the foot.
        const int lobes=12;
        for(int i=0;i<lobes;i++){
            int rows=fine?12:4,steps=fine?6:2;
            Vector3 Flute(float u,float t){
                float a=PI*(.088f+.824f*(i+u)/lobes);
                float f=.5f-.5f*Cos(u*Tau);
                float r=t*(4.536f+.351f*f);
                return origin+V(.824f*r*Cos(a),1.158f*r*Sin(a),
                    t*(1.614f*t-.719f+.413f*f)+.738f*Pow(Cos(a),2));
            }
            for(int j=0;j<rows;j++)for(int s=0;s<steps;s++){
                float u=(float)s/steps,v=(s+1f)/steps,t=(j+.112f)/rows,w=(j+1.112f)/rows;
                m.SailPanel(Flute(u,t),Flute(v,t),Flute(v,w),Flute(u,w),
                    Color.Lerp(i%2==0?Aqua:Cream,i%2==0?Teal:ShellPink,t*.64f),Shell);
            }
            if(fine){
                for(int j=0;j<rows;j++)Timber(Flute(0,(float)j/rows),Flute(0,(j+1f)/rows),.031f,Gold,false,1,Metal);
                Orb(Flute(.5f,1),.079f,Cream);
            }
        }
        var pearl=origin+Z*.937f+Y*1.01f;
        Orb(pearl,.736f,C(0xb2faff));
        for(int i=0;i<4;i++)Ring(pearl-Y*(.481f+i*.174f),X,Z,.74f+.236f*i,.092f,i%2==0?Gold:Teal);
        for(int s=-1;s<=1;s+=2)for(int i=0;i<5;i++){
            float h=2.761f-.29f*i;
            var p=V(s*(2.749f-.027f*i*i),.304f,-.472f+i*.614f);
            Timber(p,p+Y*h,.15f,i%2==0?Teal:Night,true,.713f,Metal);
            Ring(p+Y*h,X,Z,.154f,.047f,Gold);
            Orb(p+Y*(h+.153f),.123f,i%2==1?Flame:Aqua);
            if(fine && i%2==0)Fan(p+X*.171f*s,.826f);
        }
    }
}
