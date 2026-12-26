Shader "Kongling/BreezeStage" {
 Properties {
    _Light ("Lamp", Float)=1
    _Hour ("Time on stage", Float)=0
    _Dialect ("Island", Float)=0
 }
 SubShader {
    Tags {"Queue"="Geometry+31" "RenderType"="Opaque"}
    Cull Off
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "SongWhale.cginc"
        float _Light,_Hour,_Dialect;
        struct V {
            float4 clip:SV_POSITION;
            float3 pos:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 tint:COLOR;
            float type:TEXCOORD2;
        };
        V vert(appdata_full v){
            V o;
            if(v.texcoord.x>23.5)v.vertex.xyz=SongWhaleStroke(v.vertex.xyz,_Hour);
            o.clip=UnityObjectToClipPos(v.vertex);
            o.pos=v.vertex.xyz;
            o.n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
            o.tint=v.color.rgb;
            o.type=v.texcoord.x;
            return o;
        }
        float speck(float2 p){
            float3 a=frac(p.xyx*float3(.1031,.103,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        float wash(float2 p){
            float2 i=floor(p);
            float2 u=frac(p);u=u*u*(3-2*u);
            return lerp(lerp(speck(i),speck(i+float2(1,0)),u.x),
                lerp(speck(i+float2(0,1)),speck(i+1),u.x),u.y);
        }
        float4 frag(V i):SV_Target{
            float k=i.type;
            float3 n=normalize(i.n+1e-5);
            if(n.z<0)n=-n;
            float3 key=normalize(float3(-.38,.65,.54));
            float face=saturate(dot(n,key)*.62+.37);
            float edge=pow(saturate(1-n.z),2.5);
            float spec=pow(saturate(dot(normalize(key+float3(0,0,1)),n)),39);
            float2 p=i.pos.xy;
            float t=_Hour;
            float3 c=i.tint;
            if(k<.5){
                float grain=wash(p*float2(9,41)+sin(p.yx*7)*.7);
                c*=.55+.31*grain+.38*face;
                c+=edge*float3(.20,.116,.057);
            }else if(k<1.5){
                float grain=wash(p*83);
                c*=.38+.69*face+.21*grain;
                c+=float3(1,.825,.57)*(edge*.58+spec*.973);
            }else if(k<2.5){
                c*=.61+.39*face+.13*wash(p*56);
                c+=edge*float3(.19,.15,.12);
            }else if(k<3.5){
                c*=1.12+.06*sin(5*t+3.7*p.x);
                c+=edge*.28;
            }else if(k<4.5){
                c*=.43+.56*face+.34*saturate(-n.y);
                c+=float3(1,.94,.76)*(spec+.55*edge);
            }else if(k<5.5){
                // A separate ink wash on every island. Recede toward the
                // upper rim so even a thin unlit path stays legible.
                float turn=_Dialect*4.1;
                float2 q=p*float2(.248,.518);
                float fade=saturate(1-.49*dot(q,q));
                c*=.48+.74*fade+.31*wash(p*2)+.152*wash(p*float2(51,206));
                float2 sun=p-float2(2.69*cos(turn),1.05);
                float rad=length(sun);
                c+=float3(.16,.104,.044)*(.26*exp(-rad*1.8)+.71*(1-smoothstep(.34,.35,rad)));
                for(int j=0;j<3;j++){
                    float x=p.x*.72+turn+3.4*j;
                    float y=-1.53-j*.37+.39*wash(float2(x*3,j))+.32*sin(x)+.56*wash(float2(x,turn));
                    c=lerp(c,c*float3(.41,.53,.67)+float3(.018,.031,.034),1-smoothstep(y-.02,y+.02,p.y));
                }
                float2 dust=p*float2(3.3,3.8)+float2(0,-.19*t);
                c+=float3(.41,.29,.12)*(1-smoothstep(0,.043,length(frac(dust)-.5)))*step(.935,speck(floor(dust)));
            }else if(k>23.5){
                float2 skin=i.pos.zy*float2(2.7,8)+i.pos.x*float2(1.73,-1.6);
                float specks=wash(skin)+.52*wash(skin*5.4);
                float rim=pow(saturate(1-n.z),2);
                c*=(.45+.23*specks+.58*face);
                c+=float3(.13,.46,.49)*(rim+.59*spec);
                c+=float3(.04,.102,.16)*pow(.5+.5*sin(.73*t+i.pos.z*3.53+specks),6);
                if(k>24.5)c+=float3(.41,.88,1.32)*(.81+.22*sin(t*1.94-i.pos.z*3.15));
            }else{
                float u=abs(p.y);
                c*=.94-.35*u+.28*pow(saturate(1-u),7);
                c+=.41*pow(saturate(1-abs(frac(p.x-t*.91)-.5)*6),3);
            }
            return float4(c*_Light,1);
        }
        ENDCG
    }
 }
}
