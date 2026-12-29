Shader "Kongling/WindSilk" {
 SubShader {Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 float _WindClock,_Reveal;
 float4 _SaddleBeat;
 #include "VistaFade.cginc"
 float3 glide(appdata_full v){
    float3 p=v.vertex.xyz;
    if(v.texcoord.x>1.5){
        // The wild shoal uses position to stagger its wings. After boarding,
        // use a continuous phase so flying west cannot reverse the beat.
        float wave=lerp(_WindClock*1.75+unity_ObjectToWorld._m03*.09,_SaddleBeat.x,_SaddleBeat.y);
        float u=saturate(abs(p.x)/13);
        float tail=saturate((-p.z-4)*.058);
        p.y+=u*u*(4.67*sin(wave-u*1.46+p.z*.153)+1.7)+tail*2.21*sin(wave*1.73+p.z*.34);
        p.x+=tail*1.8*cos(wave*1.58+p.z*.38);
    }
    return mul(unity_ObjectToWorld,float4(p,1)).xyz;
 }
 void visible(float3 p,float4 screen){
    float fade=(1-smoothstep(235,361,distance(p,_WorldSpaceCameraPos)))*_Reveal;
    float v=VistaNoise(screen.xy);
    if(v<_VistaCut.x || v>=1.-_VistaCut.y || v>=fade)discard;
 }
 ENDCG
 Pass {Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UpperSky.cginc"
    struct io {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 c:COLOR;float kind:TEXCOORD1;float3 n:TEXCOORD2;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
        o.c=v.color;o.kind=v.texcoord.x;o.n=UnityObjectToWorldNormal(v.normal);return o;
    }
    float4 frag(io i):SV_Target{
        visible(i.p,i.pos);
        float3 toEye=_WorldSpaceCameraPos-i.p;
        float d=length(toEye);
        float3 view=toEye/max(d,.01);
        float3 n=normalize(i.n+.00001);
        if(i.kind>1.5){
            float3 normal=cross(ddy(i.p),ddx(i.p));
            n=normalize(n+.48*normal*rsqrt(.00000001+dot(normal,normal)));
        }
        if(dot(view,n)<0)n=-n;
        float rim=pow(1-saturate(dot(n,view)),2);
        float sun=saturate(dot(n,Morning)*.6+.4);
        float3 c=i.c.rgb*(float3(.6,.68,.87)+float3(.57,.45,.23)*sun);
        c+=rim*float3(.28,.36,.32);
        if(i.kind>1.5){
            float facing=saturate(dot(n,view));
            float3 silk=.5+.5*cos(float3(1.9,3.2,4.7)+facing*5.1+sun*2.7);
            c+=float3(.024,.066,.102)*(.5+.5*sin(i.p.y*1.37+_WindClock));
            c+=silk*(.026+rim*.122)*(1-smoothstep(18,87,d));
        }
        if(i.kind>.5 && i.kind<1.5)c=i.c.rgb*1.21+float3(.15,.12,.02)*sin(i.p.y+_WindClock*3);
        c=lerp(c,ClearAir(-view),smoothstep(70,342,d)*.92);
        return float4(c,1);
    }
    ENDCG
 }
 Pass {Tags {"LightMode"="ShadowCaster"} Cull Off ZWrite On
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));return o;
    }
    float4 frag(io i):SV_Target{visible(i.p,i.pos);return 0;}
    ENDCG
 }
 } }
