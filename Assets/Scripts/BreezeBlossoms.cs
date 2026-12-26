using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class BreezeStage {
    float slide,lastX,leap;
    static void Courier(ForestMesh m)=>ShoreHare.Build(m,true);
    void CatchFlowers(float t,float dt){
        for(int j=0;j<BreezeTrial.Petals;j++){
            pieces[j].Visible(game.Falling(j,out var at,out _));
            pieces[j].Put(at,58*t+27*j,game.Ink(j)?1.13f:1, .576f+.119f*Sin(t*4.3f+j));
            pieces[j].tr.localRotation*=Quaternion.Euler(Sin(t*4+j)*28,18*Cos(t*3-j),0);
        }
        if(dt>.001f)slide=Lerp(slide,Clamp((game.X-lastX)/dt,-5,5),1-Exp(-dt*11));
        lastX=game.X;
        leap=Lerp(leap,Abs(slide)*.018f,1-Exp(-dt*18));
        float height=game.Jump+leap*Abs(Sin(t*13));
        float roll=game.Miss*8*Sin(t*35)-slide*.72f;
        helper.Put(new Vector2(game.X,waterline+.026f+height),roll*.82f,.893f,.055f);
        helper.tr.localRotation*=Quaternion.Euler(0,180-3.6f*slide,0);
        float ease=1-Clamp01(height);
        wake.Put(new Vector2(game.X,waterline+.049f),0,.55f+.19f*ease+.039f*Sin(t*5.6f),.131f);
        Light(wake,.34f+.43f*ease);
        var basket=new Vector2(game.X+slide*.023f,-1.031f+height);
        token.Put(basket,roll,1,.574f);
        focus.Visible(game.Gust>1.21f);
        focus.Put(basket+Vector2.up*.46f,t*160,Max(0,1.63f-game.Gust)*5.38f,.68f);
        for(int j=0;j<5;j++){
            lights[j].Visible(j<game.Score || game.Assisted);
            lights[j].Put(basket+new Vector2(.169f*(j-2),.101f+.064f*(j%2)),35*j,.536f,.675f);
            Light(lights[j],1+(game.Score==j+1?.84f*game.Pulse:0));
        }
    }
    static void Blossoms(ForestMesh m){
        void Sprig(Vector3 point){
            var direction=Ray(m.Range(0,Tau));
            m.Vane(point,direction*.22f,Vector3.Cross(direction,Z)*.053f,Z*.031f,C(0x276053),Jade,2);
            for(int n=0;n<3;n++){
                var bloom=point+Ray(n*2.2f)*m.Range(.05f,.163f);
                float size=m.Range(.061f,.108f);
                for(int j=0;j<5;j++){
                    var dir=Ray(j*Tau/5+n*.86f);
                    m.Vane(bloom,dir*size,Vector3.Cross(dir,Z)*(.366f*size),-Z*.011f,
                        C(0xa44a5e),n==0?C(0xe78da2):C(0xeeb9b9),2);
                }
                Dot(m,bloom-Z*.01f,size*.14f,Gold);
            }
        }
        // Frame the falling flowers. The distant blossoms are much smaller,
        // muted and fixed to the wood so they never read as catchable pieces.
        for(int side=-1;side<=1;side+=2){
            Vector3 Limb(float u)=>P(side*(5.87f-3.68f*u),
                .54f+1.81f*u+.42f*Sin(PI*u)+.14f*Sin(6.2f*u+side),.21f-u*.82f);
            for(int i=0;i<14;i++){
                float a=i/14f,b=(i+1)/14f;
                var q=Limb(b);
                m.Tube(Limb(a),q,.186f-.174f*a,.186f-.174f*b,C(0x492137),9,0,false);
                var end=q+P(-side*m.Range(.283f,.623f),i%2==0?.541f:-.258f,m.Range(-.103f,.05f));
                m.StemArc(q,q+Y*.088f,end,.041f,.009f,C(0x5c293b),7,0);
                Sprig(end);
                if(i%2==1)Sprig(q);
            }
            for(int i=0;i<8;i++){
                var stem=P(side*m.Range(3.82f,4.94f),-1.68f,m.Range(.2f,1.6f));
                var tip=stem+Y*m.Range(.46f,1.17f)+X*m.Range(-.275f,.275f);
                m.StemArc(stem,stem+Y*.52f,tip,.023f,.005f,Jade,6,2);
                m.Vane(stem,(tip-stem)*.86f,X*.052f,Z*.19f,Blue,Jade,2);
                if(i%3==0)Sprig(tip);
            }
        }
    }
}
