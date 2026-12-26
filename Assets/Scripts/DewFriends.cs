using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Companion geometry is shared between the terrace, field and wardrobe.
// Joint IDs 10–17 mark the fox, 20–26 the owl, 30–33 the whale, 40+ the jelly.
internal sealed partial class DewFriends : CreatureArt {
    const int Russet=-10,Plume=-11,Whalebone=-12,Bell=-13,Ink=-14,Glow=-15,Filament=-16;
    static readonly Color Ochre=C(0xff8236),Brick=C(0xc34824),Wine=C(0x602137),Coal=C(0x371c2d),
        Haze=C(0xffda98),Shell=C(0xfff1cb),Leaf=C(0x15b99c),PearlWhite=C(0xfffcee);
    internal DewFriends(ForestMesh source):base(source,true){}
    public void Make(int i){
        switch(i){
            case 2:Fox();break;
            case 4:Owl();break;
            case 5:Whale();break;
            case 6:Jelly();break;
        }
    }
    void Fox(){
        int first=m.VertexCount;
        Limb(Russet,V(0,.594f,-.712f),V(0,.52f,.005f),V(0,.652f,.594f),X,
            t=>new Vector2(.333f-.083f*Sin(PI*t),.331f-.049f*Sin(PI*t))*Pow(4*t*(1-t),.33f),
            (t,a)=>Color.Lerp(Color.Lerp(Brick,Ochre,t),Shell,SmoothStep(0,1,(-Sin(a)-.36f)*2)),26,24);
        Bud(Russet,V(0,.559f,.247f),V(0,.724f,.432f),V(0,1.137f,.387f),X,.24f,.264f,Brick,Ochre);
        for(int j=-2;j<=2;j++){
            var q=V(.091f*j,.78f,.607f-.029f*Abs(j));
            Bud(Russet,q,q+V(j*.02f,-.222f,.041f),q+V(j*.009f,-.401f+.06f*Abs(j),-.073f),
                X,.104f,.082f,Haze,Shell,11,10);
        }
        m.BindJoint(first,10);
        Limb(Russet,V(0,.553f,-.446f),V(.041f,.403f,-1.148f),V(.472f,1.168f,-1.259f),X,
            t=>new Vector2(.246f,.229f)*Pow(Max(0,Sin(t*PI)),.61f)*(.616f+.843f*t),
            (t,a)=>Color.Lerp(Color.Lerp(Brick,Ochre,t),Shell,SmoothStep(0,1,(t-.55f+.037f*Sin(9*a))*21)),30,25,11);
        first=m.VertexCount;
        // The nose is the converging end of the cheek volume.
        Vector3 Head(float t,float a){
            float p=SmoothStep(0,1,InverseLerp(.421f,.856f,t));
            float w=Sin(t*PI);
            return V(.434f*w*Cos(a)*(1-.57f*p),1.065f+.376f*w*Sin(a)*(1-.64f*p)-.126f*p,.524f-.485f*Cos(PI*t));
        }
        m.Coat(Russet,34,36,Head,(t,a)=>{
            float mask=SmoothStep(0,1,(-Sin(a)+.076f*Cos(6*a)+.13f)*7);
            var coat=Color.Lerp(Brick,Ochre,SmoothStep(0,1,1.32f*t+.28f));
            return Color.Lerp(coat,Shell,Max(mask,SmoothStep(0,1,(t-.724f)*8.7f)));
        });
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<4;j++){
                var cheek=V(.199f*s,1.06f-j*.054f,.516f);
                Limb(Russet,cheek,cheek+V(.139f*s,-.031f,.012f),
                    cheek+V((.298f-.011f*j)*s,.094f-.038f*j,-.083f),Y,
                    t=>new Vector2(.093f,.123f)*(1.9f*Pow(1-t,.84f)),
                    (t,a)=>Color.Lerp(j==0?Ochre:Shell,j==0?Brick:Bone,t),12,12);
            }
            Bud(Russet,V(.096f*s,1.187f,.76f),V(.146f*s,1.248f,.728f),
                V(.21f*s,1.219f,.728f),Y,.022f,.021f,Shell,Haze);
            Stem(V(0,.894f,.985f),V(.053f*s,.863f,.959f),V(.123f*s,.915f,.934f),.006f,.003f,Wine,Russet);
        }
        Ellipse(V(0,.966f,.989f),V(.086f,.052f,.047f),Coal,Ink,16);
        for(int s=-1;s<=1;s+=2){
            Ellipse(V(s*.049f,.965f,1.028f),V(.014f,.009f,.008f),Dark,Ink,8);
            for(int j=0;j<3;j++){
                var a=Head(.709f+j*.009f,s==1?-.19f-.14f*j:PI+.19f+.14f*j);
                Pearl(a,.0072f,Wine,Russet,6);
                Stem(a,a+V(s*.09f,.012f,.019f),a+V(s*.221f,.046f-j*.041f,.044f-j*.013f),
                    .0021f,.0006f,Coal,Russet,4);
            }
        }
        m.BindJoint(first,12);
        for(int s=-1;s<=1;s+=2){
            Eye(V(s*.183f,1.073f,.802f),V(s*.562f,.134f,.874f),.071f,.079f,.031f,Coal,C(0x4fc4ab),Russet,13);
            m.Coat(Russet,20,25,(t,a)=>{
                float edge=Sqrt(t)*(1-t)*2.43f;
                float v=Sin(a);
                return V(s*(.228f+.156f*t)+.183f*edge*Cos(a),1.174f+.532f*t,
                    .412f-.09f*t+edge*(.123f*v-.068f*Max(0,v*v-.43f)));
            },(t,a)=>{
                float margin=SmoothStep(0,1,(-Sin(a)+.66f)*4);
                float tip=SmoothStep(0,1,(t-.72f)*8.7f);
                return Color.Lerp(Color.Lerp(Pink,Color.Lerp(Ochre,Brick,t),margin),Coal,tip);
            },14);
            for(int j=-1;j<=1;j+=2){
                int paw=m.VertexCount;
                var q=V(.17f*s,0,.319f*j);
                Limb(Russet,q+Y*.049f,q+Y*.348f-Z*(.086f+.041f*j),q+Y*.756f,X,
                    t=>new Vector2(.069f,.084f)*(1-.232f*Sin(2*PI*t)+.661f*t*t)*(1-.74f*SmoothStep(0,1,(t-.8f)*5)),
                    (t,a)=>Color.Lerp(Coal,Ochre,SmoothStep(0,1,(t-.27f+.04f*Sin(a))*8)),14,12);
                Ellipse(q+Y*.077f+Z*.015f,V(.09f,.076f,.131f),Coal,Russet);
                for(int k=-1;k<=1;k++)
                    Ellipse(q+V(k*.048f,.047f,.099f-.017f*Abs(k)),V(.036f,.044f,.061f),C(0x643240),Russet,8);
                m.BindJoint(paw,15+(s==j?0:1));
            }
        }
    }
    void Owl(){
        var umber=C(0x6d3635);var cinnamon=C(0xb05d39);var tawny=C(0xec974d);
        int first=m.VertexCount;
        Ellipse(Y*.206f,V(.445f,.585f,.414f),umber,Plume,22);
        Ellipse(Y*.162f+Z*.152f,V(.341f,.45f,.326f),Bone,Plume,17);
        for(int j=0;j<4;j++)for(int i=-2;i<=2;i++){
            if(j==3 && Abs(i)==2)continue;
            float x=.101f*i+.036f*(j%2),y=.363f-.113f*j-.021f*Abs(i);
            float depth=.152f+.326f*Sqrt(Max(0,1-Pow(x/.341f,2)-Pow((y-.162f)/.45f,2)));
            var a=V(x,y,depth);
            for(int s=-1;s<=1;s+=2)
                Bud(Plume,a-Y*.029f+Z*.004f,a+V(.024f*s,-.017f,.016f),a+V(.046f*s,.032f,-x*s*.087f),
                    X,.013f,.011f,j%2==0?cinnamon:tawny,Haze,7,7);
        }
        for(int i=-3;i<=3;i++){
            var q=V(i*.052f,.097f,-.261f);
            Bud(Plume,q,q-Z*.317f,V(i*.125f,-.106f,-.917f+.029f*Abs(i)),X,.113f,.046f,umber,cinnamon);
        }
        m.BindJoint(first,20);
        first=m.VertexCount;
        Ellipse(Y*.741f+Z*.047f,V(.518f,.411f,.439f),cinnamon,Plume,22);
        for(int s=-1;s<=1;s+=2){
            var eye=V(.203f*s,.762f,.391f);
            var tilt=Quaternion.Euler(6,14*s,-12*s);
            Ellipse(eye-Z*.057f,V(.269f,.292f,.168f),umber,Plume,17,tilt);
            Ellipse(eye,V(.238f,.258f,.158f),Haze,Plume,24,tilt);
            Ellipse(eye+Z*.06f,V(.193f,.214f,.121f),Shell,Plume,21,tilt);
            for(int j=0;j<3;j++){
                var p=V(s*(.281f+.066f*j),.933f-.051f*j,.14f-.01f*j);
                Bud(Plume,p,p+V(s*.068f,.238f,.081f),p+V(s*(.193f+.022f*j),.34f-.05f*j,.04f),X,
                    .117f,.107f,cinnamon,umber,12,12);
            }
            Bud(Plume,V(.018f*s,.893f,.518f),V(.231f*s,1.073f,.493f),V(.449f*s,1.107f,.254f),
                Y,.062f,.077f,Shell,tawny);
        }
        Bud(Ink,V(0,.797f,.507f),V(0,.693f,.715f),V(0,.558f,.611f),X,.082f,.073f,Gold,C(0xb86025),14,12);
        m.BindJoint(first,21);
        for(int s=-1;s<=1;s+=2){
            Eye(V(s*.204f,.777f,.551f),V(s*.23f,.015f,1),.135f,.143f,.062f,Coal,C(0xffa825),Plume,22);
            first=m.VertexCount;
            // Several ranks of primaries, coverts and a continuous leading edge.
            for(int rank=0;rank<3;rank++)for(int j=0;j<8-rank;j++){
                float f=j/(7f-rank);
                var joint=V(s*.373f,.475f,.226f-.391f*f);
                var tip=V(s*(1.441f-.612f*f-.227f*rank),
                    .728f-.215f*f+.062f*rank,.048f-.789f*f+.118f*rank);
                var mid=(joint+tip)*.5f+V(.083f*s,.172f-.047f*rank,.032f);
                var root=rank==2?tawny:rank==1?cinnamon:umber;
                Limb(Plume,joint,mid,tip,Z,t=>new Vector2(.141f,.043f)*Sqrt(4*t*(1-t)),
                    (t,a)=>Color.Lerp(root,(rank+j)%2==0?Haze:tawny,SmoothStep(0,1,(t-.654f)*8)),12,8);
            }
            m.BindJoint(first,23);
            first=m.VertexCount;
            var toe=V(.157f*s,-.249f,.016f);
            Pearl(toe,.097f,Gold,Ink);
            for(int i=-1;i<=1;i++){
                var tip=toe+V(.064f*i,-.046f,.216f-.033f*Abs(i));
                Bud(Ink,toe,(toe+tip)*.5f-Y*.046f,tip,X,.036f,.036f,Gold,Gold,8,7);
                Bud(Ink,tip-Z*.068f,tip+Z*.038f,tip-Y*.061f+Z*.026f,X,.021f,.017f,Coal,Dark,7,6);
            }
            m.BindJoint(first,20);
        }
    }
}
