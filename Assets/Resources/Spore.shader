Shader "Kongling/Spore" {
 SubShader { Tags {"Queue"="Transparent+10" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha One
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _GroveMix;
 struct v2f {float4 p:SV_POSITION;float3 uv:TEXCOORD0;float4 c:COLOR;float eyeDepth:TEXCOORD1;};
 v2f vert(appdata_full v){
    v2f o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xyz;
    o.c=v.color;o.eyeDepth=o.p.w;return o;
 }
 float4 frag(v2f i):SV_Target{
    float2 q=i.uv.xy;
    float h=saturate(1-length(q));
    float a=h*h*h;
    float3 c=i.c.rgb;
    if(i.uv.z>2.5){
        float y=q.y*.5+.5;
        float feather=pow(saturate(1-q.x*q.x),2.35);
        float streaks=.91+.06*sin(22*q.x+.4*y)+.03*cos(41*q.x-y);
        feather*=streaks;
        a=feather*smoothstep(0,.29,y)*(1-smoothstep(.86,1,y))*(.62+.65*y);
    }else if(i.uv.z>1.5){
        a=pow(saturate(1-q.x*q.x),3)*saturate(1-q.y*q.y);
    }else if(i.uv.z<.5){
        float core=smoothstep(.835,.957,h);
        a=.5*a+core;
        c+=core*lerp(float3(.48,.48,.48),float3(.92,.40,.12),_GroveMix);
    }
    // A large beam can straddle the camera, so fade per fragment, not per corner.
    float fade=i.uv.z>1.5?smoothstep(2.2,5.5,i.eyeDepth):smoothstep(.6,2.1,i.eyeDepth);
    return float4(c,saturate(i.c.a*a)*fade);
 }
 ENDCG
 } } }
