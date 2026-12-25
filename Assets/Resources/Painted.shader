Shader "Kongling/Painted" {
 Properties { _Kind ("Surface", Float)=0 }
 SubShader { Tags { "RenderType"="Opaque" }
 CGINCLUDE
 #include "UnityCG.cginc"
 float _Kind, _Breeze;
 float4 _BrushNow, _BrushNear, _BrushFar, _BrushGuest, _BrushTail;
 // Distance to a swept path, with a smooth falloff at its ends. The fixed
 // part of a stationary plant just yields around the hovering feet.
 float2 Brush(float3 p,float4 head,float4 tail,float start,float end){
    float3 path=tail.xyz-head.xyz;
    float t=saturate(dot(p-head.xyz,path)/max(.0001,dot(path,path)));
    float3 d=p-lerp(head.xyz,tail.xyz,t);
    float force=lerp(head.w,tail.w,t);
    float reach=1-smoothstep(.18,1.23,length(d.xz));
    float contact=reach*(1-smoothstep(.38,1.09,abs(d.y-.24)))*lerp(start,end,t);
    float2 away=d.xz*rsqrt(.039+dot(d.xz,d.xz));
    float2 drag=-path.xz*rsqrt(.063+dot(path.xz,path.xz));
    return (away*(.67+.21*force)+drag*force*.55)*contact;
 }
 float3 AnimatedPosition(float3 pos,float2 bend) {
    float3 p=mul(unity_ObjectToWorld,float4(pos,1)).xyz;
    UNITY_BRANCH if(bend.x>0 && bend.y>0){
        float2 push=0;
        float2 delta=p.xz-_BrushNow.xz;
        if(dot(delta,delta)<132){
            push=Brush(p,_BrushNow,_BrushNear,1,.67);
            push+=Brush(p,_BrushNear,_BrushFar,.52,0)*_BrushNear.w;
        }
        if(_BrushGuest.y>-100)
            push+=Brush(p,_BrushGuest,_BrushTail,1,0);
        push*=rsqrt(max(1,dot(push,push)));
        float wind=sin(_Breeze*2.4+p.x*1.2+p.z*.39);
        p.xz+=bend.x*(bend.y*push+float2((_Kind==1||_Kind==14)?.052:.019,.009)*wind);
        p.y-=bend.x*bend.y*dot(push,push)*((_Kind==7||_Kind==18)?.18:.46);
    }
    if(_Kind==2) p.x+=.115*smoothstep(4,11,pos.y)*sin(_Breeze*1.3+p.z*.58);
    return p;
 }
 ENDCG
 Pass { Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma multi_compile_local __ GROVE_STUDY
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "AutoLight.cginc"
 #include "GroveLight.cginc"
 float _Dusk, _Woods, _HasPaint;
 sampler2D _BarkPaint;
 float noise2(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
    float4 h=frac(sin(dot(a,float2(51.741,19.07))+float4(0,51.741,19.07,70.811))*18527.57);
    return lerp(lerp(h.x,h.y,b.x),lerp(h.z,h.w,b.x),b.y);
 }
 struct v2f { float4 pos:SV_POSITION; float3 col:TEXCOORD0; float3 world:TEXCOORD1; SHADOW_COORDS(2) };
 v2f vert(appdata_full v) {
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;
    float3 p=AnimatedPosition(v.vertex.xyz,v.texcoord.xy);
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.world=p;
    o.col=v.color.rgb;TRANSFER_SHADOW(o);return o;
 }
 #ifdef GROVE_STUDY
 #include "TreeStudy.cginc"
 #endif
 float4 frag(v2f i):SV_Target {
    float d=distance(i.world,_WorldSpaceCameraPos);
    if(_Kind==2)clip(d-1.12);
    #ifdef GROVE_STUDY
    return float4(GroveFloor(i.world,i.col,d,SHADOW_ATTENUATION(i)),1);
    #endif
    float fog=1-exp(-pow(d*.009,1.63));
    float3 cloud=lerp(float3(1,.955,.85),float3(.99,.659,.654),_Dusk);
    float3 mist=lerp(float3(.71,.884,.975),float3(.827,.624,.798),_Dusk);
    float3 c=i.col*lerp(float3(1.055,1.015,1.01),float3(1.06,.768,.854),_Dusk);
    if(_Kind==3)c=lerp(c*float3(.91,.95,1.08),cloud,.48);
    float2 x=i.world.xz-i.world.y*float2(.51,.21);
    float f=sin(x.x*1.3+x.y*.74+sin(x.y*2.5))+.57*cos(x.y*3.52-x.x+.47*sin(_Breeze*.92))+.31*sin(6*x.x+x.y*4);
    float lit=smoothstep(.59,1.75,f);
    float3 shade=i.col*(float3(.19,.48,.67)+float3(.36,.42,.21)*lit)+float3(.004,.025,.06);
    if(_Kind==2)shade*=.79;
    if(_Kind==0||_Kind==2||_Kind==9||_Kind==12) {
        float2 pore=i.world.xz+float2(.16,.47)*i.world.y;
        if(_Kind==2)pore=i.world.xz*float2(2.2,2.7)+i.world.y*.14;
        float pigment=noise2(pore*8.2)*.49+noise2(pore*23.2)*.33+noise2(pore*53.3)*.18;
        shade*=.85+.30*pigment;
        if(_Kind==9||_Kind==12){
            float sun=smoothstep(.57,1.13,i.world.y)*saturate(1.15-abs(i.world.x+2.14)*.285);
            shade=i.col*lerp(float3(.58,.81,.79),float3(1.38,1.34,1.14),sun)*(.62+.84*pigment);
            float2 coord=float2(.50+i.world.x*.056,.272+(i.world.y-1.09)*.128+.018*sin(i.world.x*1.9));
            float4 brush=tex2D(_BarkPaint,coord);
            shade=lerp(shade,brush.rgb,saturate(_HasPaint*brush.a*.72)*(1-smoothstep(.72,1.08,i.world.y)));
            shade+=sun*float3(.31,.33,.077)*smoothstep(.36,.74,pigment);
        }
    }
    // Colour comes from the mesh. Reserve the root brush for the bridge and banks.
    if(_Kind==2){
        float height=mul(unity_WorldToObject,float4(i.world,1)).y;
        float leaves=smoothstep(4.2,7.7,height);
        float3 bark=lerp(float3(.105,.095,.099),float3(.322,.211,.147),saturate(i.col.g*1.8+.25*lit));
        float3 crown=i.col*float3(.74,1.03,.88);
        float3 coat=lerp(bark,crown,leaves)*(.78+.32*lit);
        shade=lerp(shade,coat,.78);
    }
    if(_Kind==8)shade=i.col*float3(.94,.99,.96);
    if(_Kind==7)shade=i.col*1.07+float3(.02,.026,.064);
    float3 grove=0;
    UNITY_BRANCH if(_GroveMix>0)
        grove=GroveSurface(i.world,i.col,shade,_Kind,SHADOW_ATTENUATION(i));
    float3 deepMist=lerp(float3(.09,.31,.37),float3(.147,.474,.51),smoothstep(17,45,d));
    shade=lerp(shade,deepMist,ForestFogAmount(d));
    c=lerp(lerp(c,mist,min(.97,fog)),shade,_Woods);
    if(_Kind!=4 && _Kind!=5)c=lerp(c,grove,_GroveMix);
    if(_Kind==4)c=i.col+float3(.31,.22,.087);
    if(_Kind==5||_Kind==6)c=lerp(i.col,i.col*1.057+float3(.072,.06,.044),smoothstep(.23,.6,i.col.g));
    if(_Kind==5)c=lerp(c,grove,_GroveMix);
    return float4(c,1);
 }
 ENDCG
 }
 Pass {
    Name "SHADOWCASTER"
    Tags { "LightMode"="ShadowCaster" }
    Cull Off ZWrite On ZTest LEqual
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex caster
    #pragma fragment depth
    #pragma multi_compile_shadowcaster
    #pragma multi_compile_instancing
    struct shadowVarying { V2F_SHADOW_CASTER; };
    shadowVarying caster(appdata_base v){
        UNITY_SETUP_INSTANCE_ID(v);
        shadowVarying o;
        float3 world=AnimatedPosition(v.vertex.xyz,v.texcoord.xy);
        o.pos=UnityApplyLinearShadowBias(mul(UNITY_MATRIX_VP,float4(world,1)));
        #if defined(SHADOWS_CUBE) && !defined(SHADOWS_CUBE_IN_DEPTH_TEX)
            o.vec=world-_LightPositionRange.xyz;
        #endif
        return o;
    }
    float4 depth(shadowVarying i):SV_Target{ SHADOW_CASTER_FRAGMENT(i) }
    ENDCG
 }
 } }
