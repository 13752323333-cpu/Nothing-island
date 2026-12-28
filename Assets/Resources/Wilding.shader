Shader "Kongling/Wilding" {
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+4"}
 Pass { Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 #include "IslandAir.cginc"
 float _Breeze,_GroveCalm,_VergeLoss;
 #include "BranchWake.cginc"
 #include "LeafPaint.cginc"
 #include "SunGrass.cginc"
 struct io {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 blade:TEXCOORD2;
    float3 tint:COLOR;
    SHADOW_COORDS(3)
 };
 io vert(appdata_full v){
    io o;
    float3 p=v.vertex.xyz;
    float h=max(0,v.texcoord1.x),flex=v.texcoord1.y;
    float d=distance(p,_Traveller);
    float fade=max(smoothstep(13,19,d),_VergeLoss);
    float wave=sin(dot(p.xz,float2(.75,.36))-_Breeze*1.46+.82*sin(.63*_Breeze+p.z*.84));
    if(flex>1.2){
        float sweep=GrassWave(p.xz,_Breeze);
        wave=.37*wave+(.55+1.28*sweep)*v.texcoord.y;
    }
    float3 touch=PlantContact(p);
    if(flex<-.5){
        // Loose leaves lift in the bow wave, pads drift, gravel stays put.
        if(flex<-2.5){
            p.xz+=touch.xy*.16;
            p.y+=.013*wave+.023*touch.z;
        }else if(flex>-1.5){
            float gust=LeafGust(p);
            float kick=saturate(touch.z*(1.3+.31*wave))*gust;
            p.xz+=touch.xy*(.21*gust);
            p.y+=kick*(.036+.093*v.texcoord.y);
        }
    }else{
        p.xz+=flex*h*(float2(.129,.056)*wave*(1-.87*_GroveCalm)+touch.xy*.89);
        p.y-=h*flex*.71*touch.z*touch.z+(h+.09)*TrampledGrass(p);
    }
    p.y-=fade*(h+.13);
    o.world=p;o.n=v.normal;o.tint=v.color.rgb;o.blade=float4(v.texcoord.xy,fade,flex);
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    TRANSFER_SHADOW(o);return o;
 }
 float4 frag(io i):SV_Target{
    clip(.999-i.blade.z);
    float3 eye=_WorldSpaceCameraPos-i.world;
    UNITY_BRANCH if(_AnimalPortrait.w>0 && i.blade.w>=0)ClearPortrait(-eye,i.pos.xy);
    float d=length(eye);eye/=max(d,.001);
    float3 n=normalize(i.n);
    float3 L=normalize(_IslandSun);
    float shadow=SHADOW_ATTENUATION(i);
    if(i.blade.w>1.2){
        float blade=smoothstep(.35,.94,i.blade.y);
        float back=pow(saturate(dot(-eye,L)),4);
        float lit=smoothstep(.32,.49,dot(n,L));
        float3 c=i.tint*(float3(.68,.79,.87)+_IslandLight*(.19+.19*lit)*shadow);
        c+=_IslandLight*blade*shadow*(.066+.27*back);
        return float4(IslandAir(c*ShadeAtFeet(i.world),i.world,d),1);
    }
    if(i.blade.w<-3.5){
        float3 pad=i.tint*(float3(.46,.64,.72)+_IslandLight*.57*saturate(dot(n,L))*shadow);
        pad=LilyDetail(pad,i.blade.xy,n,eye,L,shadow);
        return float4(IslandAir(pad*ShadeAtFeet(i.world),i.world,d),1);
    }
    if(abs(i.blade.w+2)<.1){
        float3 stone=i.tint*(float3(.81,.79,.66)+_IslandLight*.57*saturate(dot(n,L))*shadow);
        return float4(IslandAir(stone*ShadeAtFeet(i.world),i.world,d),1);
    }
    float mid=abs(i.blade.x-.5);
    float edge=smoothstep(.34,.48,mid);
    float ribs=cos((i.blade.y-mid*.27)*93);
    float vein=(1-smoothstep(.014,.062,mid)+.14*ribs)*(1-smoothstep(1.1,5,d));
    float green=(1-smoothstep(.7,.99,i.tint.r))*step(-.5,i.blade.w);
    float base=lerp(.67,.97,1-green)+green*.46*smoothstep(.02,.95,i.blade.y);
    float back=pow(saturate(dot(-eye,L)),4);
    float lit=.46+.54*abs(dot(n,L));
    float3 c=SilkLeaf(i.tint*base)*(float3(.51,.69,.76)+_IslandLight*(lit+.66*back)*shadow);
    c+=i.tint*(.14*vein+.12*edge)*base;
    c+=_IslandLight*pow(saturate(dot(n,normalize(L+eye))),24)*shadow*.054;
    c=lerp(c,c*float3(1.13,.98,.82)*(.88+shadow*.18),green);
    float3 painted=IslandAir(c*ShadeAtFeet(i.world),i.world,d);
    // Only the folded tips of the night flowers carry light.
    if(i.blade.w>1.09 && i.blade.w<1.17)
        painted+=i.tint*(.48+.14*sin(_Breeze*1.47+i.world.x*.61+i.world.z*.24))*(1-i.blade.z);
    return float4(painted,1);
 }
 ENDCG
 }
 }
}
