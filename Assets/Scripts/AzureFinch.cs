using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    internal static void AzureFinch(ForestMesh m)=>new BlueFinch(m).Build();
}

// A perching songbird. The masked cheek, wing bars and blue tail keep its
// island colours. The primary feathers sweep back while it is on the ground.
internal sealed class BlueFinch : CreatureArt {
    const int Plume=-11,Horn=-14,Body=60,Face=61,EyeJoint=62,Wing=63,Tail=64;
    internal BlueFinch(ForestMesh source):base(source,true){}
    internal void Build(){
        var ink=C(0x192d42);var cobalt=C(0x2d5777);var sky=C(0x598fb2);
        var cheek=C(0xe6eee3);var breast=C(0xe2ba8c);var slate=C(0x344454);
        int start=m.VertexCount;
        Loft(Plume,Body,30,32,(t,a)=>{
            float light=Ramp(.28f,-.19f,Sin(a)-.11f*Cos(9*a));
            return Color.Lerp(Color.Lerp(cobalt,sky,t),Color.Lerp(cheek,breast,t),light);
        },Section(-.929f,.426f,0,0),Section(-.771f,.46f,.121f,.141f),Section(-.498f,.541f,.228f,.241f),
            Section(-.206f,.592f,.296f,.317f),Section(.076f,.627f,.318f,.37f),Section(.311f,.688f,.273f,.327f),
            Section(.453f,.76f,.188f,.225f),Section(.527f,.793f,0,0));
        m.Pelt(start,-Z-Y*.45f,.017f,2);
        start=m.VertexCount;
        Loft(Plume,Face,29,31,(t,a)=>{
            float band=Sin(a);
            var feather=Color.Lerp(cobalt,sky,Ramp(.08f,.91f,band));
            var mask=Ramp(.32f,.55f,t)*(1-Ramp(.065f,.27f,Abs(band-.071f)));
            var cap=Color.Lerp(feather,ink,.91f*mask);
            return Color.Lerp(cap,cheek,Ramp(-.06f,-.33f,band));
        },Section(.046f,.896f,0,0),Section(.188f,.927f,.22f,.247f),
            Section(.333f,.939f,.255f,.256f),Section(.468f,.936f,.221f,.223f),
            Section(.598f,.929f,.14f,.137f),Section(.668f,.91f,0,0));
        m.Pelt(start,-Z,.013f,2);
        for(int s=-1;s<=1;s+=2){
            var eye=V(.212f*s,.976f,.469f);
            Eye(eye,V(.841f*s,.099f,.543f),.048f,.046f,.022f,ink,C(0x55372a),Plume,EyeJoint);
            for(int i=0;i<4;i++){
                var p=V(s*(.172f+.009f*i),1.021f+.01f*i,.486f);
                Feather(Plume,Face,p,V(.271f*s,1.066f+i*.006f,.347f),V(.202f*s,1.014f,.149f),Y*.016f,
                    cheek,i==0?sky:cobalt,8);
            }
            WingFan(s,Wing,V(s*.237f,.724f,.126f),1.887f,.891f,ink,cobalt,cheek);
            Talons(s,Body,V(.133f*s,.062f,.041f),1,C(0x81573d));
            var root=V(0,.918f+.026f*s,.549f);
            Limb(Horn,root,V(0,.925f+.042f*s,.675f),V(0,.894f+.003f*s,.847f),
                X,t=>new Vector2(.107f,s>0?.061f:.036f)*Pow(4*t*(1-t),.35f)*(1.2f-.93f*t),
                (t,a)=>Color.Lerp(s>0?slate:C(0x988478),ink,t),15,14,65+(s>0?1:0));
        }
        for(int k=-4;k<=4;k++){
            float side=k/4f;
            var p=V(side*.091f,.485f,-.642f);
            var tip=V(side*.21f,.417f-.083f*Abs(side),-1.614f-.151f*Abs(side));
            Feather(Plume,Tail,p,(p+tip)*.5f+Y*.046f,tip,X*.058f,cobalt,
                Abs(k)==4?cheek:Color.Lerp(sky,ink,.26f+.35f*Abs(side)),16);
        }
    }
}
