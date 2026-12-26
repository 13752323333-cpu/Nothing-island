using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal {
    void Hedgehog(){
        var sable=C(0x492432);var rust=C(0x975443);var cream=C(0xffdb96);
        var warm=C(0xc77944);var smoke=C(0x75413b);var foot=C(0x653638);
        // Soft belly, pear-shaped cheeks and a tapered, upturned snout.
        Limb(Down,V(0,.268f,-.47f),V(0,.341f,-.08f),V(0,.261f,.352f),X,
            t=>V(.317f,.263f,0)*Sqrt(4*t*(1-t)),
            (t,a)=>Color.Lerp(cream,rust,SmoothStep(0,1,Sin(a)+.67f)),18,24);
        var coat=V(0,.328f,-.112f);
        Ellipse(coat,V(.336f,.308f,.405f),sable,Spine,22);
        Vector3 Face(float t,float a){
            float f=Sin(t*PI),z=.325f-.262f*Cos(t*PI);
            float mask=SmoothStep(0,1,InverseLerp(.43f,.93f,t));
            return V(.277f*Cos(a)*f*(1-.58f*mask),.328f-.069f*mask+
                .224f*Sin(a)*f*(1-.49f*mask),z);
        }
        m.Coat(Down,close?27:13,close?32:16,Face,(t,a)=>{
            float mask=SmoothStep(0,1,InverseLerp(.62f,.92f,t));
            var color=Color.Lerp(cream,warm,SmoothStep(0,1,Sin(a)*.82f+.38f));
            return Color.Lerp(color,Bone,mask*.78f);
        });
        int nose=m.VertexCount;
        Ellipse(V(0,.268f,.567f),V(.079f,.059f,.067f),Dark,Glass,16);
        Ellipse(V(-.022f,.296f,.616f),V(.021f,.009f,.01f),Bone,Glint,10);
        if(close){
            for(int s=-1;s<=1;s+=2){
                Ellipse(V(.05f*s,.267f,.612f),V(.011f,.008f,.009f),sable,Down,8);
                Stem(V(0,.222f,.57f),V(.032f*s,.186f,.527f),V(.074f*s,.217f,.499f),.006f,.004f,sable,Down,5);
                for(int k=0;k<3;k++){
                    var a=V(s*(.093f+.012f*k),.267f-.018f*k,.515f-.012f*k);
                    Pearl(a,.0065f,rust,Down,6);
                    Stem(a,a+V(.071f*s,.024f,.042f),a+V(.152f*s,.05f-k*.038f,.057f-.038f*k),
                        .0019f,.00074f,C(0xb48762),Down,5);
                }
            }
        }
        m.BindJoint(nose,Snout);
        // Staggered rows following the ellipsoid normal. The front fringe
        // is shorter, exposing the ears and giving a soft widow's peak.
        int first=m.VertexCount;
        int rows=close?12:6;
        for(int j=0;j<rows;j++){
            float a=(j+.56f)/rows*1.941f;
            int around=RoundToInt((close?37:19)*Sin(a))+3;
            for(int k=0;k<around;k++){
                float b=Tau*(k+(j%2)*.5f+m.Range(-.19f,.19f))/around;
                var normal=Rad(b)*Sin(a)+Y*Cos(a);
                if(normal.z>.88f-.58f*Max(0,.88f-normal.y))continue;
                float length=m.Range(.113f,.196f)*(1-.42f*Max(0,normal.z));
                float width=(close?.028f:.062f)*m.Range(.85f,1.18f);
                var n=(normal+V(.06f*Cos(5*b),.29f,-.76f)).normalized;
                var basePoint=coat+Vector3.Scale(normal,V(.326f,.298f,.393f));
                var tip=basePoint+n*length;
                var along=Vector3.Cross(n,Abs(n.y)>.88f?X:Y).normalized;
                var tone=Color.Lerp(smoke,C(0xb86d43),m.Range(.1f,.95f));
                var end=Color.Lerp(cream,C(0xe49653),m.Range(.01f,.94f));
                Limb(Spine,basePoint-normal*.024f,basePoint+normal*length*.67f,tip,along,
                    u=>new Vector2(width,width*.79f)*(1.53f*Pow(1-u,.79f)),
                    (u,v)=>u<.36f?Color.Lerp(sable,tone,u/.36f):u<.66f?tone:Color.Lerp(end,cream,(u-.67f)*2),
                    5,5,Quill);
            }
        }
        m.BindJoint(first,Quill);
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            var ear=V(.224f*s,.497f,.198f);
            first=m.VertexCount;
            var turn=Quaternion.Euler(-12,23*s,-22*s);
            m.Coat(Down,close?19:10,close?22:12,(t,r)=>{
                float w=Sin(PI*t),z=-.041f*Cos(PI*t);
                return ear+turn*V(.092f*Cos(r)*w,.102f*Sin(r)*w,z-.042f*SmoothStep(0,1,(t-.66f)*3));
            },(t,r)=>t<.54f?C(0x693438):Color.Lerp(C(0xffaa88),rust,SmoothStep(0,1,(t-.596f)*3)));
            m.BindJoint(first,Ear);
            var pupil=V(.162f*s,.353f,.455f);
            Eye(pupil,V(.71f*s,.094f,.79f),.051f,.054f,.033f,smoke,C(0xba7436),Down,EyeLid);
            if(close){
                var q=V(.192f*s,.287f,.434f);
                Ellipse(q,V(.027f,.014f,.008f),C(0xf3a071),Down,10,Quaternion.Euler(0,49*s,6*s));
            }
            for(int k=-1;k<=1;k+=2){
                first=m.VertexCount;
                var q=V(s*.173f,.047f,k*.239f);
                Bud(Down,q+Y*.218f,q+V(.014f*s,.078f,-.023f),q-Y*.022f,X,.068f,.064f,rust,foot);
                Ellipse(q+Z*.024f,V(.064f,.044f,.095f),foot,Down);
                if(close)for(int j=-1;j<=1;j++){
                    var toe=q+V(.031f*j,-.017f,.087f-.01f*Abs(j));
                    Ellipse(toe,V(.021f,.021f,.041f),C(0xb77058),Down,8);
                    Bud(Down,toe+Z*.01f,toe+Z*.046f,toe+Z*.056f-Y*.013f,X,.011f,.012f,Bone,Gold,6,6);
                }
                m.BindJoint(first,Paw, k*s);
            }
        }
    }
}
