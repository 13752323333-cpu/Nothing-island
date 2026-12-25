Shader "Kongling/SkyIslands" {
 SubShader {Tags {"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "IslandAir.cginc"
 // Outer peaks are scenery around the six islands. Ease them into the
 // lower bank before they can intersect the repeating high-altitude route.
 float4 Terrace(appdata_full v){
    float4 p=v.vertex;
    if(v.texcoord.x>2.5)p.y-=387*smoothstep(66,151,_Traveller.y);
    return p;
 }
 ENDCG
 Pass {Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 float _Breeze,_Dusk,_HighView,_Woods,_WaterView,_GroveMix;
 float3 _GroveFog;
 struct io {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float kind:TEXCOORD2;};
 io vert(appdata_full v){
    io o;float4 p=Terrace(v);o.pos=UnityObjectToClipPos(p);o.world=p.xyz;
    o.n=v.normal;o.c=v.color;o.kind=v.texcoord.x;return o;
 }
 float hash(float2 x){return frac(sin(dot(x,float2(41.41,13.18)))*11421.63);}
 float grain(float2 p){
    float2 a=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),u.x),lerp(hash(a+float2(0,1)),hash(a+1),u.x),u.y);
 }
 float4 frag(io i):SV_Target{
    float3 p=i.world,view=_WorldSpaceCameraPos-p;
    float d=length(view);view/=max(.01,d);
    float3 n=normalize(i.n);
    float light=saturate(dot(n,normalize(float3(.47,.77,.39))));
    float2 coord=p.xz+p.y*float2(.24,.57);
    float g=grain(coord*2)+grain(coord*15)*.42;
    float3 c=i.c.rgb*(float3(.49,.61,.73)+light*float3(.69,.62,.39))*(.86+.19*g);
    if(i.kind>.5 && i.kind<1.5)
        c=i.c.rgb*(1.22+.21*sin(_Breeze*1.4+p.y*.23))+pow(1-saturate(abs(dot(view,n))),3)*.45;
    if(i.kind>1.5 && i.kind<2.5){
        float u=p.x+p.z*.37+.18*sin(.32*p.y);
        float v=p.y+_Breeze*12;
        float a=grain(float2(3*u,v*.19))*.7+grain(float2(11*u,v*.43))*.3;
        c=lerp(float3(.11,.54,.67),float3(.96,1,1),smoothstep(.15,.77,a));
    }
    if(i.kind>2.5){
        float snow=smoothstep(105,158,p.y+g*15);
        c=lerp(c,float3(.9,.93,.98),snow);
    }
    float3 haze=lerp(float3(.65,.83,.92),float3(.99,.76,.66),_Dusk);
    haze=lerp(haze,float3(.15,.46,.51),_Woods);
    float fog=1-exp(-max(0,d-12)*lerp(.0041,.00275,_HighView));
    fog=max(fog,smoothstep(4,63,-p.y));
    fog=max(fog,smoothstep(820,1100,d));
    haze=lerp(haze,_GroveFog*float3(.94,1.02,1.04),_GroveMix);
    fog=max(fog,_GroveMix*smoothstep(19,74,d)*.989);
    c=lerp(c,haze,fog);
    float3 ceiling=lerp(_IslandMist,_IslandSky,smoothstep(-.03,.62,-view.y));
    c=lerp(c,ceiling,_IslandPresence*smoothstep(24,93,d));
    return float4(lerp(c,float3(.037,.34,.4),_WaterView*smoothstep(0,18,d)),1);
 }
 ENDCG
 }
 Pass { Tags {"LightMode"="ShadowCaster"} Cull Off
 CGPROGRAM
 #pragma vertex depthVert
 #pragma fragment depthFrag
 float4 depthVert(appdata_full v):SV_POSITION{return UnityObjectToClipPos(Terrace(v));}
 float4 depthFrag():SV_Target{return 0;}
 ENDCG
 }
 } }
