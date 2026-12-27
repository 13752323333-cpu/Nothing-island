using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    void Coiffure(VillageMesh m){
        float split=id==5?.032f:id==6?-.048f:id==3?-.029f:id==1?.051f:.013f;
        Vector3 Crown(float a,float t){
            float front=Cos(a);
            float brow=Lerp(-.127f,.129f,SmoothStep(0,1,InverseLerp(-.21f,.86f,front)));
            brow+=.017f*Sin(a*4+id)*Max(0,front);
            float angle=Lerp(Asin((brow-.002f)/.284f),1.57f,t);
            var q=Rad(a+split*Sin(PI*t));
            return H+V(q.x*(Cheek+.025f)*Cos(angle),.002f+.284f*Sin(angle),-.021f+q.z*.241f*Cos(angle));
        }
        m.Surface(21,57,(u,t)=>Crown(Tau*u,t),hair,Hair,(u,t)=>hair*(.69f+t*.42f));
        // Locks comb back from the temples. The final few at either side
        // turn around the ear rather than ending at a straight hairline.
        int count=id==2?16:24;
        for(int j=0;j<count;j++){
            float a=Tau*(j+.12f)/count;
            float angle=DeltaAngle(0,a*Rad2Deg)*Deg2Rad;
            float tilt=Sin(a*2+id)*.12f-Sign(angle)*.22f;
            float body=1+.19f*Sin(17.17f*j);
            Vector3 Lock(float t){
                float d=a+tilt*t;
                return Crown(d,t)+Rad(d)*(.009f*body*Sin(PI*t))+Y*(.007f*Sin(PI*t));
            }
            var dye=hair*(.865f+.231f*Cos(3.81f*j));
            if(id==4 && j%6==0)dye=Color.Lerp(dye,pearl,.138f);
            m.Sweep(Lock,t=>new Vector2(.034f*body*Cos(1.42f*t),.018f)*(.12f+Sin(PI*Pow(t,.64f))),
                Rad(a+PI*.5f),dye,Hair,15,8);
        }
        for(int s=-1;s<=1;s+=2){
            int countBangs=id==2||id==5?2:4;
            for(int j=0;j<countBangs;j++){
                float b=j/(float)countBangs;
                Vector3 start=H+V(split,.218f+.023f*b,.111f-.061f*b);
                Vector3 finish=H+V((Cheek+.005f)*s,.061f-.184f*b,.048f+.052f*b);
                Vector3 mid=H+V(s*(.177f+.039f*b),.109f+.181f*b,.244f-.065f*b);
                if(id==1 || id==6)mid.y-=.041f*(s==1?1:.53f);
                m.Sweep(t=>Arc(start,mid,finish,t),t=>new Vector2(.055f,.028f)*(.09f+Sin(PI*Pow(t,1.14f))),
                    Y,hair*(1.24f-.113f*j),Hair,21,10);
            }
            if(female){
                var start=H+V((Cheek-.019f)*s,.103f,.093f);
                m.Sweep(t=>Arc(start,H+V(.174f*s,-.031f,.141f),H+V(.163f*s,-.19f,.117f),t)+X*(.014f*Sin(t*Tau)*s),
                    t=>new Vector2(.024f,.013f)*(.025f+1-t*t),X,hair*1.19f,Hair,19,8);
                m.Egg(H+V(s*.072f,-.069f,-.176f),V(.116f,.216f,.082f),hair*.93f,Hair,22,18);
            }
        }
        if(id!=2 && id!=5){
            // A tapered parting and a few loose wisps soften the meeting
            // of the two combed sections without covering the eyebrows.
            for(int j=0;j<4;j++){
                float sign=id==0 || id==3?-1:1;
                float f=j/3f;
                var a=H+V(-sign*.078f,.226f,.112f);
                var b=H+V(sign*(.054f+.089f*f),.091f+.006f*j,.18f-.093f*f);
                var mid=H+V(sign*.012f,.115f+.074f*f,.272f);
                m.Sweep(t=>Arc(a,mid,b,t),t=>new Vector2(.036f,.016f)*(.026f+.91f*Sin(PI*t)),
                    X,hair*(.978f+.134f*Sin(7*j)),Hair,21,9);
            }
        }
        if(id==1){
            // The narrow copper frames rest on the contours of the nose.
            m.Curve(H+V(-.025f,.002f,.205f),H+V(0,.024f,.22f),H+V(.025f,.002f,.205f),.0049f,.0049f,gold,Gold);
            for(int s=-1;s<=1;s+=2){
                var center=H+V(s*.085f,-.007f,.199f);
                var axis=V(.067f*s,0,-.013f);
                m.Ring(center,axis,Y*.058f,.0043f,ochre,Gold,42);
                m.Line(t=>center+axis*Cos(PI*t)+Y*(.058f*Sin(PI*t)),.0051f,.0045f,hide,Wood,23);
                m.Rod(center+axis,H+V(s*.193f,.017f,.148f),.0046f,gold,Gold);
                m.Curve(H+V(s*.193f,.017f,.148f),H+V(.222f*s,.032f,.039f),H+V(s*.19f,-.027f,-.031f),.0053f,.0061f,ochre,Wood);
                m.Egg(center+axis,V(.008f,.008f,.009f),gold,Gold,13,9);
            }
        }
        if(id==0 || id==3){
            // Buds and leaves sit on a comb just behind the front locks.
            var bloom=id==0?Dye(0xe3dab3):Dye(0xffcf9d);
            int side=id==0?-1:1;
            var baseOfComb=H+V(side*.185f,.156f,.099f);
            m.Rod(baseOfComb-V(.037f*side,.066f,0),baseOfComb+V(.054f*side,.087f,0),.0068f,wood,Wood);
            for(int i=0;i<6;i++){
                var d=V(side*Cos(.84f*i),Sin(.84f*i),-.35f);
                var end=baseOfComb+d*(.098f+.044f*Sin(9*i));
                m.Sweep(t=>Arc(baseOfComb,baseOfComb+d*.08f+Y*.038f,end,t),
                    t=>new Vector2(.024f*(.03f+Sin(t*PI)),.007f),V(-d.y,d.x,.1f),
                    i%2==0?lichen:jade,Silk,11,7);
            }
            Bloom(m,baseOfComb+Z*.014f,bloom,.071f);
            Bloom(m,baseOfComb+V(-.054f*side,.036f,.03f),id==0?pearl:robe,.037f);
            for(int i=0;i<2;i++){
                var a=baseOfComb+X*(i*side*.036f);
                var b=a+V(side*.044f,-.081f-i*.059f,.012f);
                m.Curve(a,a+V(side*.039f,0,.011f),b,.0031f,.0025f,gold,Gold);
                m.Egg(b,V(.009f,.019f,.009f),pearl,Glaze,10,8);
            }
        }
        if(id==5){
            var pin=H+V(.186f,.093f,.102f);
            m.Rod(pin+V(-.071f,-.058f,-.088f),pin+V(.064f,.083f,.028f),.0062f,gold,Gold);
            m.Ring(pin,X*.04f-Z*.016f,Y*.045f,.0049f,gold);
            m.Egg(pin,V(.027f,.036f,.018f),jade,Glaze,18,14);
        }
        if(id==6){
            var p=H+V(-.209f,.033f,.018f);
            var d=V(-.18f,-.2f,-1).normalized;
            m.Rod(p-d*.146f,p+d*.171f,.012f,straw,Wood);
            m.Line(t=>p+d*(.171f+.034f*t),.013f,.002f,indigo,Felt,4);
            m.Ring(p-d*.068f,X*.014f,Y*.014f,.0037f,red,Silk);
        }
        if(id==2){
            StrawHat(m);return;
        }
        if(id==4 || id==6){
            var cloth=id==4?red:indigo;
            m.Surface(5,48,(u,t)=>H+Y*(.112f+t*.066f+.022f*Sin(Tau*u))+Rad(Tau*u)*(id==4?.242f-.032f*t:.232f-.031f*t)-Z*.018f,
                      cloth,Silk);
            for(int i=-1;i<=1;i+=2){
                var p=H+V(id==4?-.219f:-.207f,.124f,-.083f);
                m.Sweep(t=>p+V(-.107f*t,-.313f*t,-.174f*t)+V(.037f,.003f,.082f*i)*Sin(PI*t),
                    t=>new Vector2(.028f+.014f*t,.006f),X,cloth,Silk);
            }
        }
        var bun=H+V((id==0?.062f:0),id==5?.117f:.272f,-.111f);
        int bunches=id==3?2:1;
        for(int j=0;j<bunches;j++){
            var b=bunches==1?bun:H+V(j==0?-.166f:.166f,.18f,-.077f);
            var r=id==3?.095f:id==5?.149f:female?.124f:.091f;
            m.Egg(b,V(r,r*.93f,r*.94f),hair,Hair,26,18);
            for(int k=0;k<7;k++){
                float d=(k-3)*.204f;
                float size=Sqrt(1-d*d)*r;
                m.Ring(b+Y*(d*r),X*size,Z*(size*.95f),r*.098f,hair*(.89f+.22f*Sin(k*14)),Hair,23);
            }
            m.Ring(b-Y*(r*.44f),X*(r*.949f),Z*(r*.94f),.013f,red,Silk);
            var stick=V(.189f,.042f,-.067f);
            m.Rod(b-stick,b+stick,.008f,gold);
            m.Egg(b-stick,V(.019f,.025f,.021f),jade,Glaze);
            if(female){
                var tip=b+V(j==0?.089f:-.089f,.037f,.063f);
                Bloom(m,tip,id==3?red:jade,.058f);
                for(int k=0;k<3;k++){
                    var a=tip+X*(k*.017f);
                    var last=a-Y*(.078f+k*.026f);
                    m.Rod(a,last,.0024f,gold);
                    m.Egg(last,V(.009f,.017f,.009f),pearl,Glaze,12,8);
                }
            }
        }
    }
    static void Bloom(VillageMesh m,Vector3 at,Color c,float r){
        for(int k=0;k<5;k++){
            float a=Tau*k/5;
            var d=V(Cos(a),Sin(a));
            // A ridged, slightly cupped silk petal instead of a round bead.
            var side=V(-d.y,d.x,0);
            Vector3 Petal(float u,float v){
                float x=2*u-1;
                float width=Pow(Max(0,Sin(PI*v)),.54f)*(.6f+.52f*v);
                var lift=.11f*x*x+.19f*v*v+.071f*Sin(PI*v)-.049f*Hill(x*3.5f)*v;
                return at+r*(d*(.077f+.99f*v-.09f*v*v*Hill(x*2.89f))+
                    side*(x*.447f*width)+Z*lift);
            }
            m.Surface(9,7,Petal,c,Silk,(u,v)=>Color.Lerp(c*.694f,Color.Lerp(c,pearl,.253f),v),false);
            m.Line(t=>Petal(.5f,.02f+.83f*t)+Z*.0012f,r*.018f,r*.006f,Color.Lerp(c,pearl,.379f),Silk,8,5);
        }
        m.Egg(at+Z*(.15f*r),Vector3.one*(r*.314f),gold,Gold,11,8);
    }
    void StrawHat(VillageMesh m){
        var hat=H+Y*.394f-Z*.022f;
        Vector3 Rim(float a,float r)=>hat+Rad(a)*r+Y*(-.647f*r+.184f*r*r+.009f*Sin(5*a)*r+r*.078f*Cos(a));
        var straw=Dye(0xb27a39);
        m.Surface(12,66,(u,t)=>Rim(u*Tau,t*.507f),straw,Wood,(u,t)=>straw*(.91f+.07f*Sin(110*u)+.09f*Cos(31*t)));
        for(int i=1;i<=13;i++){
            float radius=.507f*i/13;
            m.Line(t=>Rim(Tau*t,radius),i==13?.013f:.0039f,i==13?.013f:.0039f,i==13?dark:straw*.733f,Wood,57,6);
        }
        for(int k=0;k<29;k++){
            float a=Tau*k/29;
            m.Line(t=>Rim(a,.506f*t),.0056f,.003f,straw*.8f,Wood,6,5);
        }
        for(int s=-1;s<=1;s+=2)m.Curve(H+V(.237f*s,.144f,.055f),H+V(.156f*s,-.10f,.095f),
            H+V(0,-.274f,.159f),.0041f,.0054f,dark,Linen,24);
    }
}
