using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using static IslandPigments;
using Wisp=WispCanvas.Ink;

// The two listeners share the hanging bells but not a trigger index.
// Keeping one short strike per crossing prevents a note every frame.
internal sealed class BanyanBells {
    internal const float Pitch=.681f,Hanger=2.84f;
    internal static float Length(int i)=>1.184f-i*.079f;
    internal static float X(int i)=>(i-3)*Pitch;
    static readonly int First=Shader.PropertyToID("_BellLeft"),Last=Shader.PropertyToID("_BellRight");
    readonly float[] stroke={-10,-10,-10,-10,-10,-10,-10};
    int local=-1,friend=-1;
    internal int Struck {get;private set;}
    static int Under(Vector3 feet,int prior){
        if(feet.y< -1.47f || feet.y>2.59f || Abs(feet.z)>3.21f || Abs(feet.x)>Pitch*3.73f)return -1;
        if(prior>=0 && Abs(feet.x-X(prior))<Pitch*.608f)return prior;
        return Clamp(RoundToInt(feet.x/Pitch)+3,0,6);
    }
    void Hear(WildPlaces.Scene s,int previous,int current,IslandSound sound,float now){
        if(current<0 || current==previous || now-stroke[current]<.25f)return;
        Struck|=1<<current;
        stroke[current]=now;
        var q=s.where+s.stop.rotation*new Vector3(X(current),Hanger-.723f,0);
        sound?.Play(IslandSound.Fx.Chimes,q,.181f,17,.062f,.734f+.106f*current);
    }
    internal bool Step(WildPlaces.Scene s,Vector3 p,MeadowWake wake,float t,IslandSound audio,
                       WispCanvas wind,MaterialPropertyBlock block){
        if(!s.inside && local<0 && friend<0 && !s.showing)return false;
        var turn=s.stop.rotation;var inverse=Quaternion.Inverse(turn);
        int a=Under(inverse*(p-s.where),local);
        int b=wake.Guest(out var q)?Under(inverse*(q-s.where),friend):-1;
        Hear(s,local,a,audio,t);Hear(s,friend,b,audio,t);
        local=a;friend=b;
        var left=Vector4.zero;var right=Vector4.zero;
        for(int i=0;i<7;i++){
            float age=t-stroke[i];
            if(age<0 || age>=2.52f)continue;
            float e=Exp(-age*1.947f),angle=Sin(age*(9.12f+.85f*i))*e;
            if(i<4)left[i]=angle;
            else right[i-4]=angle;
            if(!s.close)continue;
            var center=s.where+turn*new Vector3(X(i),Hanger-.173f-Length(i),0);
            float ring=Clamp01(age/1.21f);
            var tone=i%2==0?Gilt:Jade;
            wind.Arc(center+Vector3.up*.024f,turn*Vector3.right,turn*Vector3.forward,
                .267f+.737f*ring,.24f*i,PI*2,.025f,tone,.583f*(1-ring),t,18);
            for(int j=0;j<4;j++){
                var ray=Rad(j*2.371f+age*2.07f);
                wind.Mark(center+ray*(.162f+.327f*ring)+Vector3.up*(age*.571f+.094f*j),
                    .092f,Wick,.612f*e,Wisp.Petal,t+j,.41f);
            }
        }
        block.SetVector(First,left);block.SetVector(Last,right);
        return true;
    }
}

internal sealed partial class WaysideCraft {
    void ChimeStand(){
        var paint=C(0x903d29);var bronze=C(0xa56b35);
        var aged=C(0x346458);var band=C(0xd6ae67);
        // Stepped stone shoes, split brackets and turned spar ends.
        for(int s=-1;s<=1;s+=2){
            var q=X*s*2.597f;
            Stone(q-Y*.281f,V(.638f,.716f,.719f),Slate);
            BoardBox(q+Y*.345f,V(.769f,.205f,1.059f),C(0x70674f),true,Rock);
            Timber(q+Y*.436f,q+Y*3.31f,.168f,paint);
            for(int j=-1;j<=1;j+=2){
                var foot=q+Y*.478f+Z*j*.443f;
                Timber(foot,q+Y*1.26f,.089f,Bark,true,.921f);
                if(fine)Orb(foot,.09f,bronze,Metal);
            }
            foreach(float y in new[]{.492f,1.213f,2.594f,3.207f})
                Timber(q+Y*y,q+Y*(y+.107f),.201f,band,false,1,Metal);
            for(int j=0;j<3;j++)
                BoardBox(q+Y*(2.776f+.118f*j),V(.587f+.298f*j,.142f,.487f),j==1?aged:Bark,false);
            Ring(q+Y*3.584f,X,Y,.247f,.053f,bronze);
            Orb(q+Y*3.634f,.164f,band,Metal);
            var finial=q+V(s*.941f,3.761f,0);
            Timber(q+Y*3.152f,finial,.186f,paint,false,.486f);
            Ring(finial,X,Y,.143f,.044f,band);
            Timber(finial+Y*.124f,finial+Y*.279f,.073f,band,false,.173f,Metal);
            var drop=q+V(s*.713f,3.581f,0);
            Timber(drop,drop-Y*.841f,.021f,bronze,false,1,Fibre);
            Ring(drop-Y*.922f,X,Y,.089f,.032f,band);
            m.Tube(drop-Y*.976f,drop-Y*1.456f,.033f,.081f,C(0xba512b),8,Fibre,false);
        }
        BoardBox(Y*3.136f,V(6.791f,.487f,.324f),paint,true);
        BoardBox(Y*3.398f,V(6.563f,.128f,.483f),aged,false);
        for(int j=-1;j<=1;j+=2){
            BoardBox(Y*3.294f+Z*.172f*j,V(6.757f,.042f,.054f),band,false,Metal);
            BoardBox(Y*2.931f+Z*.172f*j,V(6.757f,.041f,.053f),bronze,false,Metal);
            if(!fine)continue;
            for(int k=-5;k<=5;k++){
                var mid=V(k*.424f,3.112f,j*.183f);
                TiltBox(mid,V(.172f,.172f,.026f),Z*45,band,false,Metal);
                TiltBox(mid+Z*j*.014f,V(.113f,.113f,.029f),Z*45,aged,false,Metal);
            }
        }
        // A low rail guards the mouths of the bells while leaving the
        // whole listening path open. Both sides of the frame can be played.
        BoardBox(Y*.572f,V(5.253f,.159f,.235f),paint,true);
        BoardBox(Y*.657f,V(5.273f,.052f,.236f),band,false,Metal);
        for(int j=0;j<7;j++)Chime(j,aged,bronze,band);
    }
    void Chime(int i,Color enamel,Color bronze,Color band){
        const float height=BanyanBells.Hanger;
        float length=BanyanBells.Length(i),radius=.304f-i*.017f;
        var peg=V(BanyanBells.X(i),height,0);
        int kind=24+i;
        Ring(peg,X,Y,.101f,.029f,bronze);
        var top=peg-Y*.183f;
        Ring(top+Y*.042f,Z,Y,.114f,.023f,band,kind,16);
        Vector3 Point(float u,float a){
            float r=radius*(.614f+.316f*u*u+.091f*Sin(u*PI)+.087f*Pow(u,14));
            float y=-u*length+.083f*Cos(a*2)*u*u;
            return top+V(r*Cos(a),y,r*.776f*Sin(a));
        }
        m.Coat(kind,fine?18:8,fine?28:12,Point,(u,a)=>
            Color.Lerp(enamel,bronze,.323f+.142f*Cos(a*6)+.197f*Sin(u*PI)),0,false);
        if(fine)m.SailSolid((u,v)=>Point(v,u*Tau),true,10,3);
        m.Tube(top-Y*.038f,top+Y*.03f,radius*.634f,radius*.572f,band,16,kind,false);
        foreach(float u in new[]{.084f,.517f,.92f,.992f}){
            int count=fine?26:12;
            var end=Point(u,0);
            for(int k=1;k<=count;k++){
                var q=Point(u,Tau*k/count);
                m.Tube(end,q,.018f,.018f,band,fine?5:3,kind,false);
                end=q;
            }
        }
        if(fine)for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++)for(int k=-2;k<=2;k++){
                float a=PI*.5f*s+k*.412f;
                var q=Point(.224f+.101f*j,a);
                var spike=V(Cos(a),0,Sin(a))*.051f;
                m.Tube(q-spike*.31f,q+spike,.029f,.02f,band,6,kind,false);
            }
            var center=Point(.723f,s*PI*.5f);
            Ring(center,X,Y,.073f,.012f,band,kind,14);
            Orb(center,.046f,band,kind);
        }
        Timber(top,top-Y*(length+.11f),.027f,Bark,false,1,kind);
        Orb(top-Y*(length+.096f),.081f,band,kind);
    }
}
