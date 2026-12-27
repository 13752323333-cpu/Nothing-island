using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Fawn proportions. The spine, face and each cannon bone have independent
// longitudinal profiles. Spots follow the hide, even while the neck bends.
internal sealed class VelvetDeer : CreatureArt {
    const int Hide=-1,Velvet=-3,Nose=-4,Dawn=-5,Ear=-6,Spots=-7;
    const int Lid=1,Flick=2,Brush=3;
    static readonly Color Chestnut=C(0x9d482d),Fawn=C(0xda7840),Sun=C(0xffb36b),
        Flax=C(0xffe7b7),Milk=C(0xfff5dc),Cocoa=C(0x45202a),Blush=C(0xf78b72);
    internal VelvetDeer(ForestMesh mesh):base(mesh,true){}
    // Sections store the centre, then the semiaxes. Smooth shaping
    // at either end keeps the closed poles smooth without rings of zero area.
    static Vector4 At(Vector4[] row,float t){
        float u=t*(row.Length-1);
        int i=Min(FloorToInt(u),row.Length-2);
        float f=u-i;
        var a=row[Max(0,i-1)];var b=row[i];var c=row[i+1];var d=row[Min(row.Length-1,i+2)];
        return b+.5f*f*((c-a)+f*(2*a-5*b+4*c-d+f*(3*(b-c)+d-a)));
    }
    static Vector4 R(float depth,float h,float rx,float ry)=>new Vector4(depth,h,rx,ry);
    static Vector3 Along(Vector4[] row,float t,float a){
        var r=At(row,t);
        return V(Cos(a)*r.z,r.y+Sin(a)*r.w,r.x);
    }
    static Color Belly(Color baseCoat,float side,float front){
        var tint=Color.Lerp(Sun,baseCoat,.48f+.51f*side);
        return Color.Lerp(tint,Milk,SmoothStep(0,1,(-side-.49f+front)*4.65f));
    }
    internal void Build(){
        var spine=new[]{
            R(-.713f,.976f,0,0),R(-.646f,.947f,.213f,.232f),R(-.424f,.927f,.323f,.348f),
            R(-.188f,.912f,.298f,.342f),R(.036f,.889f,.275f,.351f),
            R(.298f,.912f,.313f,.394f),R(.487f,.97f,.251f,.355f),R(.601f,1.07f,0,0)
        };
        m.Coat(Spots,35,36,(t,a)=>Along(spine,t,a),
            (t,a)=>Belly(Color.Lerp(Fawn,Chestnut,Max(0,Sin(a)*1.8f-.96f)),Sin(a),Max(0,t-.78f)));
        Limb(Hide,V(0,.84f,.268f),V(0,1.04f,.523f),V(0,1.654f,.501f),X,
            t=>new Vector2(.279f-.098f*t,.255f-.061f*t)*(1-.21f*Sin(PI*t)),
            (t,a)=>Belly(Color.Lerp(Fawn,Chestnut,t*.71f),Sin(a),.158f),22,28);
        for(int s=-1;s<=1;s+=2){
            LowerLeg(s,true);
            LowerLeg(s,false);
            for(int i=0;i<3;i++){
                var a=V(s*(.051f+.041f*i),1.158f+.048f*i,.631f-.018f*i);
                Bud(Hide,a,a+V(.013f*s,-.134f,.039f),a+V(.048f*s,-.211f,.028f),
                    X,.063f,.033f,Flax,Milk);
            }
        }
        int tail=m.VertexCount;
        Bud(Hide,V(0,1.014f,-.572f),V(0,1.113f,-.814f),V(0,1.347f,-.853f),X,.116f,.101f,Chestnut,Sun,13,12);
        Bud(Hide,V(0,.98f,-.598f),V(0,1.023f,-.911f),V(0,1.337f,-.858f),X,.099f,.075f,Flax,Snow,11,12);
        m.BindJoint(tail,Brush);
        Face();
        Talisman();
    }
    void LowerLeg(int s,bool fore){
        float x=s*(fore?.171f:.181f),z=fore?.341f:-.374f;
        var line=new[]{
            R(.044f,z+.031f,.042f,.043f),R(.117f,z,.055f,.064f),
            R(.191f,z-.017f,.059f,.064f),R(.303f,z+(fore?-.012f:-.052f),.046f,.049f),
            R(.442f,z+(fore?.014f:-.078f),.063f,.077f),R(.533f,z+(fore?-.006f:-.009f),.076f,.089f),
            R(.669f,z+(fore?-.055f:.077f),.103f,fore?.133f:.168f),
            R(.829f,z-.02f,fore?.127f:.151f,fore?.163f:.214f),
            R(.981f,z-.023f,.102f,.145f),R(1.085f,z-.013f,0,0)
        };
        int first=m.VertexCount;
        m.Coat(Hide,32,16,(t,a)=>{
            var r=At(line,t);
            return V(x+r.z*Cos(a),r.x,r.y-r.w*Sin(a));
        },(t,a)=>Color.Lerp(Color.Lerp(Cocoa,Flax,SmoothStep(0,1,t*6.3f)),
            Belly(Fawn,Cos(a)*s,.01f),SmoothStep(0,1,(t-.25f+.052f*Cos(a)*s)*5.7f)));
        for(int h=-1;h<=1;h+=2){
            m.Coat(Nose,10,12,(t,a)=>{
                float w=Pow(Max(0,4*t*(1-t)),.32f)*(1.164f-.495f*t);
                return V(x+h*(.029f+.006f*Sin(a))+Cos(a)*.036f*w,
                    .123f*t,z+.071f-.076f*t-Sin(a)*.094f*w);
            },(t,a)=>Color.Lerp(Dark,C(0x874638),t*.73f));
        }
        m.BindJoint(first,(fore?6:4)+(s>0?1:0));
    }
    void Face(){
        var brow=new[]{
            R(.236f,1.494f,0,0),R(.316f,1.519f,.212f,.237f),R(.485f,1.541f,.328f,.332f),
            R(.636f,1.522f,.343f,.327f),R(.747f,1.498f,.309f,.273f),R(.837f,1.46f,.234f,.196f),
            R(.911f,1.409f,.185f,.146f),R(.994f,1.41f,.15f,.108f),R(1.044f,1.417f,0,0)
        };
        m.Coat(Hide,42,44,(t,a)=>Along(brow,t,a),(t,a)=>{
            float cheek=SmoothStep(0,1,(-Sin(a)+.13f)*4.3f)*SmoothStep(0,1,t*6-2);
            var tone=Color.Lerp(Chestnut,Sun,t*.88f+.21f);
            float blaze=SmoothStep(0,1,(.27f-Abs(Cos(a)))*8)*SmoothStep(0,1,Sin(a));
            tone=Color.Lerp(tone,Flax,blaze*SmoothStep(0,1,(t-.417f)*4.2f));
            return Color.Lerp(tone,Milk,Max(cheek,SmoothStep(0,1,(t-.731f)*6)));
        });
        Ellipse(V(0,1.448f,1.009f),V(.097f,.059f,.055f),Cocoa,Nose,14);
        for(int s=-1;s<=1;s+=2){
            Eye(V(s*.204f,1.555f,.839f),V(s*.648f,.131f,.793f),.075f,.086f,.034f,
                Cocoa,C(0xb1692f),Hide,Lid);
            Bud(Hide,V(s*.162f,1.65f,.798f),V(s*.225f,1.693f,.742f),
                V(s*.267f,1.63f,.679f),Y,.024f,.028f,Milk,Flax,9,9);
            Ellipse(V(s*.057f,1.448f,1.05f),V(.017f,.011f,.009f),Dark,Nose,7,Quaternion.Euler(0,s*24,s*29));
            Stem(V(0,1.353f,1.032f),V(s*.061f,1.315f,1.021f),V(s*.12f,1.37f,1.003f),
                .005f,.003f,Cocoa,Hide,7);
            for(int j=0;j<3;j++){
                float t=.59f+.024f*j;
                var spot=Along(brow,t,s==1?-.13f-.083f*j:PI+.13f+.083f*j);
                Pearl(spot,.018f-.002f*j,Flax,Hide,8);
            }
            Antler(s);
            Pinna(s);
        }
        for(int j=-1;j<=1;j++){
            var a=V(.071f*j,1.751f,.593f);
            Bud(Hide,a,a+V(-.024f,.13f,.139f),a+V(-.047f,.042f-Abs(j)*.038f,.178f),
                X,.058f,.061f,Chestnut,Sun,10,10);
        }
    }
    void Pinna(int s){
        // A concave inner bowl and a rolled, cream coloured margin. The
        // inside is part of the same shell; no pink insert through the back.
        Vector3 EarPoint(float t,float a){
            float width=Sin(t*PI),u=Cos(a),v=Sin(a);
            return V(s*(.206f+.432f*t-.061f*width*u),1.62f+.306f*t+.137f*width*u,
                .504f-.083f*t+width*(s*.078f*v-.061f*(1-u*u)+.042f*Pow(Abs(u),4)));
        }
        m.Coat(Ear,25,26,EarPoint,(t,a)=>{
            if(Sin(a)*s<=0)return Color.Lerp(Fawn,Chestnut,t);
            float margin=SmoothStep(0,1,(Abs(Cos(a))-.62f)*4.6f);
            return Color.Lerp(Color.Lerp(C(0x862a32),Blush,t),Milk,Max(margin,SmoothStep(0,1,4.2f*t-3)));
        },Flick);
    }
    void Antler(int s){
        var start=V(s*.162f,1.736f,.498f);
        var fork=V(s*.196f,2.031f,.429f);
        var end=V(s*.374f,2.307f,.421f);
        void Tip(Vector3 a,Vector3 b,Vector3 c,float r){
            Limb(Velvet,a,b,c,Z,t=>new Vector2(r,r)*(1.17f-.89f*t*t),
                (t,u)=>Color.Lerp(C(0xb66532),C(0xffe899),t),12,10);
        }
        m.Coat(Velvet,25,12,(t,a)=>{
            float w=.065f*(1-.58f*t-.34f*Pow(t,8));
            var core=Vector3.Lerp(start,end,t)+V(-s*.079f*Sin(t*PI+.38f),0,-.035f*Sin(PI*t));
            return core+V(w*Cos(a),0,-w*Sin(a));
        },(t,a)=>Color.Lerp(Chestnut,C(0xffe899),t*t));
        Ellipse(start+Y*.064f,V(.073f,.028f,.07f),Gold,Velvet,10);
        Tip(fork-Y*.117f,fork+V(-s*.136f,.03f,.089f),fork+V(-s*.086f,.176f,.098f),.032f);
        Tip(fork+V(s*.058f,.083f,-.024f),fork+V(s*.214f,.097f,.038f),fork+V(s*.265f,.165f,.013f),.026f);
        Bud(Dawn,fork+Y*.097f+V(s*.066f,0,-.015f),fork+V(s*.053f,.197f,.03f),
            fork+V(s*.034f,.224f,-.036f),X,.027f,.014f,C(0xff9f34),Milk,10,8);
    }
    void Talisman(){
        // Follow the changing neck width up over the shoulders, and let
        // both strands drape down over the bib to the jade pendant.
        for(int s=-1;s<=1;s+=2){
            Vector3 Knot(float t){
                float a=PI*t,lift=Cos(a);
                return V(s*Sin(a)*(.195f-.031f*lift),1.218f+.132f*lift-.061f*Pow(t,6),
                    .49f-.212f*lift+.018f*t);
            }
            int start=m.VertexCount;
            m.Coat(Hide,30,9,(t,a)=>{
                var tangent=(Knot(t+.002f)-Knot(t-.002f)).normalized;
                var normal=Vector3.Cross(tangent,Y).normalized;
                return Knot(t)+.017f*(Cos(a)*normal+Sin(a)*Vector3.Cross(tangent,normal));
            },(t,a)=>Color.Lerp(C(0x28574e),C(0x56958a),.5f+.5f*Sin(55*t-2*a)),0,false);
            m.BindJoint(start,0);
            for(int j=0;j<3;j++)
                Pearl(Knot(.71f+j*.072f),j==1?.03f:.021f,j==1?C(0x96432f):Gold,Velvet);
        }
        var pivot=V(0,.992f,.726f);
        Pearl(pivot+Y*.038f,.026f,Gold,Velvet);
        m.Hoop(pivot,X,Y,.041f,.009f,Gold,Velvet,16);
        Bud(Dawn,pivot-Y*.153f,pivot-Y*.094f+Z*.036f,pivot-Y*.005f,X,.058f,.04f,
            C(0x43cba7),C(0xfff4a5),16,14);
    }
}
