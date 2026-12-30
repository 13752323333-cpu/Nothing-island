using UnityEngine;
using static UnityEngine.Mathf;
using static InkSigns;
using static ForestMesh;
using Kind=InkEchoes.Kind;

internal sealed partial class InkPainter {
    struct Spill {
        internal Vector4 body,color;
        internal float rank;
    }
    static readonly int lampA=Shader.PropertyToID("_InkLampA"),lampB=Shader.PropertyToID("_InkLampB"),
        lightA=Shader.PropertyToID("_InkLightA"),lightB=Shader.PropertyToID("_InkLightB");
    static InkPainter lighting;
    Spill first,second;
    void Extinguish(){
        if(lighting!=this)return;
        lighting=null;
        Shader.SetGlobalVector(lampA,Vector4.zero);
        Shader.SetGlobalVector(lampB,Vector4.zero);
        Shader.SetGlobalVector(lightA,Vector4.zero);
        Shader.SetGlobalVector(lightB,Vector4.zero);
    }
    void LightScene(){
        if(first.rank<=0){Extinguish();return;}
        lighting=this;
        Shader.SetGlobalVector(lampA,first.body);
        Shader.SetGlobalVector(lampB,second.body);
        Shader.SetGlobalVector(lightA,first.color);
        Shader.SetGlobalVector(lightB,second.color);
    }
    void Scatter(Vector3 at,Color dye,float radius,float power){
        if(power<.02f)return;
        float r=power*radius/(1+.008f*(eye-at).sqrMagnitude);
        if(r<=second.rank)return;
        var lamp=new Spill{rank=r,body=new Vector4(at.x,at.y,at.z,1/(radius*radius)),
            color=new Vector4(dye.r*power,dye.g*power,dye.b*power,0)};
        // A fan of arrows landing together shares one reflection.
        if(first.rank>0 && (at-(Vector3)first.body).sqrMagnitude<.78f){
            if(r>first.rank)first=lamp;
        }else if(r>first.rank){second=first;first=lamp;}
        else second=lamp;
    }
    void Illuminate(InkEchoes.Echo e){
        float u=e.Phase;
        switch(e.kind){
            case Kind.Cast:
                bool spell=e.sign>0;
                if(!spell && e.power<4)return;
                var hot=e.sign switch{
                    InkSigns.Ember=>C(0xff5912),Thunder=>C(0x8558ff),Tide or Frost=>C(0x299aff),
                    Dream or Rain=>pink,Bamboo or Dew=>jade,InkManual.Bloom=>honey,
                    0=>e.weapon>0?C(InkWeapon.Rack[e.weapon].Hue):e.power==7?mint:sun,_=>Pigment(e.sign)
                };
                float pulse=Envelope(u,.078f,.28f);
                var pos=e.at+Plane(e.axis)*(e.sign==Tide?5.78f*u:1.04f);
                if(e.sign==InkSigns.Ember)pulse*=1+.24f*Sin(e.age*29);
                Scatter(pos,hot,spell?4.33f:3.52f,pulse*(spell?.99f:.74f));
                break;
            case Kind.Reply:
                Scatter(e.at,C(InkWeapon.Rack[e.power].Hue),4.21f,1.19f*Fade(u,.13f));
                break;
            case Kind.Quake:case Kind.Crack:
                var glow=e.kind==Kind.Crack?C(0xffb037):e.form switch{
                    InkForm.Gale=>C(0x9061f6),InkForm.Reef=>C(0x0ecbff),_=>C(0xff451d)
                };
                Scatter(e.at+Up*.64f,glow,4.31f,(e.kind==Kind.Crack?.83f:1.03f)*Fade(u,.06f));
                break;
            case Kind.Strike:case Kind.Return:case Kind.Shatter:case Kind.Clear:
                if(e.weapon>0){
                    Scatter(e.at,C(InkWeapon.Rack[e.weapon].Hue),2.17f,.51f*Exp(-9*u));
                    break;
                }
                int sign=Clamp(e.sign,0,InkSigns.Count);
                bool storm=sign==Thunder;
                bool heavy=e.power>=4 || sign==InkManual.Bloom;
                float flash=Pow(1-u,5)*(heavy?1.49f:.78f);
                if(storm)flash+=.97f*Exp(-198*Pow(u-.37f,2));
                var light=storm?C(0x917bff):sign>0?Pigment(sign):e.power==7?mint:honey;
                Scatter(e.at,light,storm?5.83f:heavy?4.11f:2.86f,flash);
                break;
        }
    }
}
