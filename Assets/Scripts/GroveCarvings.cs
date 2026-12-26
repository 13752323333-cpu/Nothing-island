using UnityEngine;
using static ForestMesh;

// Keep the stone feet, eaves and frame stationary. Each chime has its
// own pivot at the crossbeam and carries its swept shell with it.
internal static class GroveCarvings {
    static readonly Vector3 U=Vector3.up,X=Vector3.right,Z=Vector3.forward;
    static readonly Color Brass=C(0xd3994e),Rope=C(0xb29a71);
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);

    static void Ring(ForestMesh m,Vector3 o,float r,float w,Color color,int kind){
        for(int i=0;i<16;i++)
            m.Tube(o+Rad(i*Mathf.PI/8)*r,o+Rad((i+1)*Mathf.PI/8)*r,w,w,color,5,kind,false);
    }
    public static void Gate(Place a,Material wood,System.Collections.Generic.List<HangingBell> chimes){
        int id=a.isle;
        var m=new ForestMesh(528+id);
        Color frame=C(id==1?0x914b27:id==3?0x864444:0x495968);
        Color roof=C(id==1?0x4d7264:id==3?0x504755:0x38435f);
        Color linen=C(id==1?0xeb7c36:id==3?0xffc4c9:0x7bc3cf);
        Color trim=C(id==5?0xbdd8f0:0xf0bc60);
        for(int sign=-1;sign<=1;sign+=2){
            var x=X*sign*1.69f;
            m.Tube(x-U*.96f,x+U*5.21f,.231f,.155f,frame,16);
            m.Tube(x-U*.41f,x+U*.31f,.34f,.275f,C(0x675c54),10,6);
            foreach(float t in new[]{.34f,3.54f,4.09f,4.52f,5.12f}){
                m.Tube(x+t*U,x+(t+.12f)*U,.228f,.226f,roof,16,7);
                Ring(m,x+(t+.12f)*U,.226f,.017f,trim,7);
            }
            for(int side=-1;side<=1;side+=2){
                var origin=x+Z*side*.11f;
                m.StemArc(origin+U*3.17f,origin+U*3.69f,origin-X*sign*.74f+U*3.84f,.105f,.048f,frame);
                m.StemArc(origin+U*3.24f,origin+U*3.58f,origin+X*sign*.53f+U*3.83f,.094f,.029f,frame);
            }
            m.Tube(x+U*5.17f,x+U*5.56f,.149f,.01f,trim,8,7,false);
            for(int k=0;k<19;k++){
                float f=k/18f;
                var d=Rad(8*f+sign);
                var q=x+U*(f*1.67f+.21f)+d*.23f;
                if(k>0)m.Tube(q,x+U*((f-1/18f)*1.67f+.21f)+Rad(8*(f-1/18f)+sign)*.23f,.016f,.019f,Rope,5,0,false);
                m.Blade(q,(d-U)*.198f,Vector3.Cross(U,d)*.071f,C(id==5?0x6896a1:0x7d994c));
            }
        }
        m.Tube(-2.23f*X+3.83f*U,2.23f*X+3.83f*U,.158f,.158f,frame,14);
        Vector3 Eave(float x)=>P(x,4.67f+.072f*x*x,0);
        for(int k=0;k<32;k++){
            float x=(k-16)*.191f;
            var l=Eave(x);var r=Eave(x+.191f);
            m.Tube(l,r,.254f,.254f,frame,10);
            for(int sign=-1;sign<=1;sign+=2){
                var edge=Z*sign*.57f+U*.035f;
                m.Quad(l+edge,r+edge,r+U*.48f,l+U*.48f,roof*m.Range(.78f,1.12f),6,true);
                m.Tube(l+U*.49f,l+edge,.053f,.048f,roof*1.17f,7,7,false);
                m.Tube(l+edge,r+edge,.043f,.043f,trim,6,7,false);
            }
            m.Tube(l+U*.52f,r+U*.52f,.086f,.086f,roof,8,7,false);
            if(id!=5){
                var q=l+U*.17f-Z*.38f;
                m.Spray(q,Rad(k)*.19f-U*m.Range(.27f,.84f),X*.26f,C(id==3?0xdb9a98:0x9aa348),k%4);
            }
        }
        var stand=new GameObject("回风架").transform;
        stand.position=a.P;
        var gauge=WaterBody.Gauge(stand);
        var post=m.Place("Three bells in weathered timber",wood,a.P);
        post.SetParent(stand,true);
        post.localScale=P(a.s,a.h,a.s);post.rotation=Quaternion.Euler(0,a.r,0);
        // Rim, bowed shoulder, dark open mouth and engraved lines on spun bronze.
        for(int j=-1;j<=1;j++){
            var hang=P(.96f*j,3.8f,0);
            var bronze=new ForestMesh(214+j);
            var o=-U*1.05f;
            bronze.Tube(o+U*.67f,o+U*1.05f,.027f,.036f,Rope,6,0,false);
            var profile=new[]{.386f,.392f,.314f,.257f,.245f,.187f,.055f};
            var ys=new[]{0,.057f,.148f,.35f,.54f,.64f,.697f};
            for(int k=0;k<6;k++){
                var ink=k==0?trim:k%2==0?Brass:Brass*.8f;
                bronze.Tube(o+U*ys[k],o+U*ys[k+1],profile[k],profile[k+1],ink,20,7,false);
            }
            bronze.Tube(o-U*.011f,o-U*.002f,.352f,.35f,C(0x251e1d),18,7,false);
            bronze.Tube(o-U*.17f,o,.093f,.063f,trim,12,7,false);
            Ring(bronze,o+U*.17f,.314f,.014f,trim,7);
            Ring(bronze,o+U*.516f,.25f,.016f,trim,7);
            bronze.SolidSkin(0,ForestMesh.Skin.Structure,.025f);
            for(int k=0;k<10;k++){
                Vector3 Silk(int i)=>o+P(.083f*Mathf.Sin(i*.56f+j),-.13f-i*.077f,-.169f*Mathf.Sin(i*.33f));
                var l=Silk(k);var r=Silk(k+1);var d=X*.077f;
                bronze.Quad(l-d,l+d,r+d,r-d,linen,k==8?7:9);
                bronze.Tube(l+d,r+d,.009f,.009f,trim,4,7,false);
            }
            // Rotate in world space so a tall gate cannot shear a bell.
            var tr=bronze.Place("檐下铜铃",wood,post.TransformPoint(hang));
            tr.SetParent(stand,true);tr.rotation=post.rotation;tr.localScale=post.localScale;
            chimes.Add(new HangingBell(tr,gauge,a.h*1.95f,a.s*.392f));
        }
    }
    public static void Threshold(ForestMesh m){
        // Warm seams between the door boards. Real geometry blocks this light
        // when seen from the side. The knocker is still free to swing.
        var wood=C(0x6c4630);var leaf=C(0x83b53e);
        for(int k=0;k<8;k++){
            var a=P((k-3.5f)*.157f,.035f,0);
            float top=m.Range(1.38f,2.3f);
            m.Quad(a-X*.007f,a+X*.007f,a+U*top+X*.007f,a+U*top-X*.007f,C(0xffb365),10);
        }
        m.Quad(P(-.71f,.023f,-.052f),P(.71f,.023f,-.052f),P(.71f,.065f,-.052f),P(-.71f,.065f,-.052f),C(0xffc377),10);
        for(int sign=-1;sign<=1;sign+=2){
            var a=X*(.855f*sign);
            m.Sweep(new[]{a+X*(.72f*sign)-U*.23f,a+X*(.081f*sign)+U*.35f,
                        a+P(.081f*sign,1.93f,0),a+P(.21f*sign,2.66f,0),P(.31f*sign,2.92f,0)},
                        new[]{.13f,.21f,.134f,.094f,.027f},wood,10);
            m.StemArc(a+U*1.93f,a+P(.18f*sign,2.64f,-.13f),P(-.24f*sign,2.78f,-.19f),.067f,.022f,wood);
            for(int i=0;i<29;i++){
                var q=a+U*m.Range(.04f,2.56f)-Z*.19f+X*m.Range(-.136f,.136f);
                m.Blade(q,Rad(i)*.16f-U*.125f,Rad(i+1.57f)*.067f,leaf*m.Range(.69f,1.17f));
            }
        }
        for(int i=0;i<19;i++){
            var o=P(m.Range(-1.07f,1.07f),2.73f,-.22f);
            m.Spray(o,Rad(i)*.24f-U*m.Range(.24f,.74f),X*.26f,leaf*m.Range(.65f,1.23f),i%4);
        }
        for(int k=0;k<14;k++){
            var q=P(.78f*m.Range(-1,1),2.75f,-.19f);
            for(int j=0;j<6;j++){
                var d=Rad(j*Mathf.PI/3);
                m.Blade(q,(d+U*.57f)*.095f,Vector3.Cross(U,d)*.033f,C(0xffe8ac));
            }
        }
    }

    public static void Hearth(ForestMesh m){
        var bark=C(0x89422c);
        // A split, scarred lip. Leave the original walkable arch clear.
        for(int sign=-1;sign<=1;sign+=2){
            for(int k=0;k<6;k++){
                float x=sign*(2.29f+.116f*k);
                var tip=P(sign*.08f,4.61f+.35f*k,-3.39f+.062f*k);
                var foot=P(x*1.15f,-.39f,-3.68f+.29f*k);
                m.Sweep(new[]{foot,P(x,.87f,-3.34f+.19f*k),P(x*.961f,2.1f,-3.08f+.13f*k),
                    P(x*.78f,3.24f+.12f*k,-3.32f+.15f*k),P(x*.47f,3.8f+.21f*k,-3.59f+.13f*k),tip},
                    new[]{.42f,.31f,.28f,.236f,.18f,.09f},bark*m.Range(.72f,1.24f),11,0,false,.116f);
            }
            for(int k=0;k<35;k++){
                var q=P(sign*m.Range(2.06f,3.18f),m.Range(.11f,2.67f),-3.36f);
                m.Spray(q,Rad(2*k)*.37f-U*m.Range(.32f,.91f),X*.29f,C(0x819535),k%4);
            }
            for(int k=0;k<12;k++){
                var q=P(sign*(2.29f+.37f*Mathf.Sin(k*2.31f)),.47f+k*.118f,-3.37f);
                float r=m.Range(.13f,.31f);
                m.Tube(q,q+U*.068f,r*.72f,r,C(0xe6c896),10,5,false);
                m.Tube(q+U*.068f,q+U*.135f,r*.982f,r*.41f,C(0xb35a2f),10,5,false);
            }
        }
        for(int k=0;k<32;k++){
            var q=P(m.Range(-2.65f,2.65f),3.95f+m.Range(-.24f,.38f),-3.58f);
            m.Spray(q,-U*m.Range(.54f,1.48f)+Rad(k)*.236f,X*.36f,C(0x96943c),k%4);
        }
    }
    public static void WeepingBoughs(Vector3 at,Material mat){
        var trunk=new ForestMesh(366);
        var buds=new ForestMesh(519);
        for(int i=-1;i<=1;i+=2){
            var a=P(0,2.52f,0);var b=P(i*1.15f,3.61f,-1.1f);
            var c=P(i*2.41f,3.34f,-2.63f);var d=P(i*3.04f,3.91f,-4.71f);
            trunk.Sweep(new[]{a,b,c,d},new[]{.252f,.181f,.126f,.033f},C(0x583e41),9,0,true);
            for(int j=0;j<12;j++){
                var node=j<6?Vector3.Lerp(b,c,j/6f):Vector3.Lerp(c,d,(j-6)/6f);
                var reach=node+P(i*trunk.Range(-1.03f,.66f),trunk.Range(-.22f,.54f),-.92f);
                var end=reach-U*trunk.Range(.68f,1.67f)+Rad(j)*.45f;
                var mid=Vector3.Lerp(node,reach,.77f)+U*.16f;
                var bend=Vector3.Lerp(reach,end,.39f)+Rad(j+1.7f)*.13f;
                trunk.Sweep(new[]{node,mid,bend,end},new[]{.039f,.024f,.014f,.003f},C(0x583d45),6);
                trunk.StemArc(bend,bend+Rad(j)*.31f,end+Rad(j+.6f)*.41f,.012f,.002f,C(0x583d45));
                for(int k=0;k<13;k++){
                    float u=k/13f;
                    var q=u<.36f?Vector3.Lerp(node,mid,u/.36f):u<.67f?Vector3.Lerp(mid,bend,(u-.36f)/.31f):Vector3.Lerp(bend,end,(u-.67f)/.33f);
                    float w=.45f-.24f*u;
                    var shade=Color.Lerp(C(0xef6c92),C(0xffebdc),buds.Range(.19f,.99f));
                    buds.Spray(q,(Rad(k*2.4f)*1.34f-U)*w,X*(w*.85f),shade,(k+j)%4);
                    for(int b0=0;b0<6;b0++){
                        var l=Rad(1.0472f*b0);
                        buds.Blade(q,(l-U*.39f)*.099f,Vector3.Cross(l,U)*.048f,shade);
                    }
                }
            }
        }
        trunk.Place("Bare limbs over the steps",mat,at);
        var blossom=buds.Place("Reflected blossom trails",mat,at,false);
        blossom.gameObject.layer=IslandMirror.BlossomLayer;
        blossom.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
