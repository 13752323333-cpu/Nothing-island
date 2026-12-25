Shader "Kongling/IslandWood" {
 Properties {
    _Sprigs ("Leaf sprays",2D)="white"{}
    _Fiber ("Wood",2D)="white"{}
    _Grain ("Normal",2D)="bump"{}
    _Rough ("Surface",2D)="white"{}
 }
 SubShader {Tags {"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "LeafPaint.cginc"
 sampler2D _Sprigs;
 float _Breeze,_GroveCalm;
 float3 WoodPoint(appdata_full v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(v.texcoord.x==1)p.x+=sin(_Breeze*1.4+p.x*1.74+p.z*.83)*.068*(1-.88*_GroveCalm)*smoothstep(.21,4,v.vertex.y);
    return p;
 }
 ENDCG
 Pass {Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_instancing
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 #include "IslandAir.cginc"
 sampler2D _Fiber,_Grain,_Rough;
 struct io {
    float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1;
    float3 chart:TEXCOORD5;
    float3 local:TEXCOORD2; float3 rgb:COLOR; float type:TEXCOORD3; SHADOW_COORDS(4)
 };
 io vert(appdata_full v){
    UNITY_SETUP_INSTANCE_ID(v);
    io o;
    o.local=v.vertex.xyz;
    o.p=WoodPoint(v);
    o.type=v.texcoord.x;o.chart=float3(v.texcoord1.xy,v.texcoord.y);
    o.rgb=v.color.rgb;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
    TRANSFER_SHADOW(o);return o;
 }
 float4 frag(io i):SV_Target{
    float d=distance(i.p,_WorldSpaceCameraPos);
    // Retract only the very near geometry that can sit inside the lens.
    clip(d-.49);
    float3 v=normalize(_WorldSpaceCameraPos-i.p),n=normalize(i.n);
    if(dot(n,v)<0)n=-n;
    float3 sun=normalize(lerp(float3(.41,.86,.29),_IslandSun,_IslandPresence));
    float3 H=normalize(v+sun);
    float3 pigment=i.rgb;
    float2 coords=float2(i.p.x*.76+i.p.z*.55+i.p.y*.04,i.p.y*.38);
    float2 uv=coords+float2(.024*sin(coords.y*7+i.p.x),.017*sin(i.p.z*4));
    if(i.chart.z>.5)uv=i.chart.xy;
    float3 grain=tex2D(_Fiber,uv).rgb;
    float3 detail=tex2D(_Grain,uv).rgb*2-1;
    float3 packed=tex2D(_Rough,uv).rgb;
    float rough=.88;
    if(i.type<.5 || abs(i.type-4)<.1){
        float3 tangent=normalize(float3(-n.z,.014,n.x));
        n=normalize(n+.52*(tangent*detail.x+cross(n,tangent)*detail.y));
        rough=clamp(.63+.29*packed.g,.48,.93);
        if(i.type>3.5){
            float3 p=i.local;
            float scar=sin(p.y*69+1.9*sin(p.z*15+p.x*11))+.6*sin(p.y*109+p.z*14);
            pigment*=.96+grain*.19-.57*smoothstep(1.36,1.59,scar);
            // A dark lenticel slowly narrows into a seam near the observer.
            float closeness=1-smoothstep(1.8,7,distance(_Traveller.xz,i.p.xz));
            float closed=closeness*smoothstep(-.76,.68,sin(_Breeze*.66+i.p.z*.056));
            float2 eye=float2((p.x-.063)*6.3,(p.y-1.52)*11.9);
            float width=saturate(1-eye.x*eye.x);
            float aperture=lerp(1,.048,closed);
            float crease=abs(eye.y-.08*eye.x);
            float shape=(1-smoothstep(.94,1,abs(eye.x)))*(1-smoothstep(.02,.14,crease-width*aperture));
            float iris=(1-smoothstep(.29,.39,length(eye*float2(1,.66))));
            pigment=lerp(pigment,lerp(float3(.51,.38,.29),float3(.089,.074,.063),max(iris,closed)),shape);
            pigment*=1-.7*(1-smoothstep(.026,.129,abs(crease-width*aperture)))*(1-smoothstep(.92,1.24,abs(eye.x)));
        }else{
            pigment*=.66+grain*.91;
            float moss=(1-smoothstep(.24,2.08,i.local.y))*(.32+.68*packed.b);
            pigment=lerp(pigment,float3(.22,.33,.14)*(.58+packed.b),moss);
        }
    }
    if(i.type==2)rough=.34;
    float diffuse=saturate(dot(n,sun));
    float shadow=SHADOW_ATTENUATION(i);
    float3 c=pigment*(float3(.46,.51,.56)+.15*n.y+.77*diffuse*shadow*lerp(1,_IslandLight,_IslandPresence));
    float gloss=pow(saturate(dot(n,H)),lerp(132,6,rough));
    c+=gloss*(1-rough)*shadow*.38;
    UNITY_BRANCH if(abs(i.type-1)<.1){
        float2 paint=0;
        if(i.chart.z>1.5){
            float3 sprig=tex2D(_Sprigs,i.chart.xy).rgb;
            clip(sprig.b-.36);
            paint=sprig.rg/max(.36,sprig.b);
        }else{
            paint=OrchardLeaf(float4(i.local,1),d);
        }
        float view=1-smoothstep(12,34,d);
        float veins=smoothstep(.61,.87,paint.g)*view;
        c*=lerp(1,.47+.85*paint.r+.26*(paint.g-.44),view);
        c+=float3(.051,.059,.014)*veins*shadow;
        c+=pigment*saturate(-dot(n,sun))*(.29+.21*paint.r)*shadow;
    }
    if(abs(i.type-5)<.1)c+=pigment*.18*saturate(-dot(n,sun));
    if(i.type==3)c=pigment*(1.55+.08*sin(_Breeze*5.24));
    float distanceFog=1-exp(-pow(max(0,d-9)*.0037,1.45));
    c=lerp(c,float3(.63,.81,.93),distanceFog);
    return float4(IslandAir(c,i.p,d),1);
 }
 ENDCG
 }
 Pass {
    Tags { "LightMode"="ShadowCaster" }
    Cull Off ZWrite On ZTest LEqual
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex caster
    #pragma fragment depth
    #pragma multi_compile_shadowcaster
    #pragma multi_compile_instancing
    struct ShadowTree { V2F_SHADOW_CASTER; float4 branch:TEXCOORD1; float dist:TEXCOORD2; float3 chart:TEXCOORD3; };
    ShadowTree caster(appdata_full v){
        UNITY_SETUP_INSTANCE_ID(v);
        ShadowTree o;
        float3 world=WoodPoint(v);
        o.chart=float3(v.texcoord1.xy,v.texcoord.y);
        o.branch=float4(v.vertex.xyz,v.texcoord.x==1?1:0);
        o.dist=distance(world,_WorldSpaceCameraPos);
        o.pos=UnityApplyLinearShadowBias(mul(UNITY_MATRIX_VP,float4(world,1)));
        #if defined(SHADOWS_CUBE) && !defined(SHADOWS_CUBE_IN_DEPTH_TEX)
            o.vec=world-_LightPositionRange.xyz;
        #endif
        return o;
    }
    float4 depth(ShadowTree i):SV_Target{
        if(i.chart.z>1.5)clip(tex2D(_Sprigs,i.chart.xy).b-.36);
        else if(i.branch.w>.5 && i.dist<34)OrchardLeaf(i.branch,i.dist);
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG
 }
 }
}
