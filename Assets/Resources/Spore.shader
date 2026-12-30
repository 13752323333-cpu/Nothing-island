Shader "Kongling/Spore" {
 SubShader { Tags {"Queue"="Transparent+10" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha One
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SilkPaint.cginc"
 float _GroveMix,_SunPath;
 struct v2f {float4 p:SV_POSITION;float3 uv:TEXCOORD0;float4 c:COLOR;float eyeDepth:TEXCOORD1;};
 v2f vert(appdata_full v){
    v2f o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xyz;
    o.c=v.color;
    if(abs(v.texcoord.z-3)<.49)o.c.a*=1-.93*_SunPath;
    o.eyeDepth=o.p.w;return o;
 }
 float4 frag(v2f i):SV_Target{
    float2 q=i.uv.xy;
    float h=saturate(1-length(q));
    float a=h*h*h;
    float3 c=i.c.rgb;
    if(i.uv.z>3.5){
        // Golden abdomen with two tiny pale wings. Keep a wide, soft halo
        // so a distant firefly remains visible when the core is subpixel.
        float beat=i.uv.z-4;
        float2 wing=float2(abs(q.x)-.136+.15*beat,q.y-.122-.24*beat);
        wing.y-=.55*wing.x;
        float glimmer=1-smoothstep(.061,.11,length(wing*float2(1,1.94)));
        float core=smoothstep(.87,.957,h);
        a=.53*a+core+.34*glimmer;
        c+=float3(.5,.48,.31)*core+float3(.22,.31,.46)*glimmer;
    }else if(i.uv.z>2.5){
        float y=q.y*.5+.5;
        float feather=pow(saturate(1-q.x*q.x),2.35);
        float streaks=.91+.06*sin(22*q.x+.4*y)+.03*cos(41*q.x-y);
        feather*=streaks;
        a=feather*smoothstep(0,.28,y)*(1-smoothstep(.7,1,y))*(.71+.84*y);
    }else if(i.uv.z>1.5){
        a=pow(saturate(1-q.x*q.x),3)*saturate(1-q.y*q.y);
    }else if(i.uv.z<.5){
        float core=smoothstep(.835,.957,h);
        a=.5*a+core;
        c+=core*lerp(float3(.48,.48,.48),float3(.92,.40,.12),_GroveMix);
    }
    // A large beam can straddle the camera, so fade per fragment, not per corner.
    float fade=(i.uv.z>1.5 && i.uv.z<3.5)?smoothstep(2.2,5.5,i.eyeDepth):smoothstep(.6,2.1,i.eyeDepth);
    return float4(SilkDye(c),saturate(i.c.a*a)*fade*.83);
 }
 ENDCG
 } } }
