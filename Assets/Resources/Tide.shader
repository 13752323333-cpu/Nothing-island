Shader "Kongling/Tide" {
 SubShader { Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 Pass { Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #include "ReefStroke.cginc"
    #include "ReefTone.cginc"
    float4 _AnimalPortrait;
    #include "MarineWater.cginc"
    #include "YieldingLeaves.cginc"
    float3 _IslandSun;
    float _T,_Level,_WaterView;
    float4 _Deep,_GlowTint,_Echo;
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float kind:TEXCOORD2;float4 c:COLOR;
        float4 skin:TEXCOORD3;float2 ink:TEXCOORD4;};
    io vert(appdata_full v){
        io o;
        float k=v.texcoord.x;
        o.skin=float4(v.vertex.xyz,-v.texcoord.y-72.);
        o.ink=v.texcoord1.xy;
        if(o.skin.w>-.5){
            ReefStroke(v.vertex.xyz,v.normal,6.,k);
        }else if(k>3.5){
            v.vertex.x+=.13*saturate(-v.vertex.z*2)*sin(_T*8+unity_ObjectToWorld._m03*.65+v.vertex.z*9);
        }
        float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
        float wave=sin(_T*1.77+p.x*.82+p.z*.718+p.y*2);
        if(abs(k-1)<.2){
            float2 drift=float2(.056,.034)*wave;
            if(v.texcoord.y<-.5)p=SwayFrond(p,v.texcoord1.xy,-1-v.texcoord.y,drift);
            else p.xz+=drift;
        }
        if(abs(k-3)<.2){
            p+=float3(.146*wave,.21*sin(_T*.82+p.x+p.y*4),.13*cos(_T+p.y));
            if(_WakeActors>.5){
                p=LeanAround(p,p.xz,_BrushNow,1,.99);
                if(_WakeActors>1.5)p=LeanAround(p,p.xz,_BrushGuest,1,.99);
            }
        }
        o.p=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.n=UnityObjectToWorldNormal(v.normal);
        o.kind=k;o.c=v.color;return o;
    }
    float4 frag(io i):SV_Target{
        float3 v=_WorldSpaceCameraPos-i.p;
        float d=length(v);v/=max(.01,d);
        float nearFade=abs(i.kind-1)<.2?smoothstep(.09,.18,d):smoothstep(.45,.89,d);
        if(i.skin.w>-.5 && _AnimalPortrait.w>0 && distance(i.p,_AnimalPortrait.xyz)<1.5*_AnimalPortrait.w)
            nearFade=1.;
        clip(nearFade-.0001-frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584)))));
        float3 n=normalize(i.n+.00001);
        if(dot(v,n)<0)n=-n;
        float rim=pow(1-saturate(dot(v,n)),3);
        float3 sunRay=WetRay(_IslandSun);
        float depth=max(0,_Level-i.p.y);
        float2 hit=i.p.xz+depth*sunRay.xz/sunRay.y;
        float caustics=FocusedLight(hit*2.83,depth,_T*.71);
        float sun=saturate(.34+.66*dot(n,sunRay));
        float3 c=i.c.rgb*(.24+.59*sun+caustics*.30)+_Deep.rgb*.11+_GlowTint.rgb*.12*rim;
        if(abs(i.kind-1)<.2)c*=.76+.15*sin(i.p.y*8+i.p.z*7)+.061*sin(i.p.x*27+i.p.z*35);
        if(i.kind>1.5 && i.kind<3.5)c=i.c.rgb*(1.17+.18*sin(_T*2+i.p.z*4.28))+.085;
        if(i.skin.w>-.5){
            c=ReefTone(c+i.c.rgb*.22,float3(6.,i.skin.w,_FinBeat.w),i.skin.xyz,i.ink,i.c.rgb,n,v,d);
        }else if(i.kind>3.5)c+=i.c.rgb*.28+rim*.19;
        float t=max(0,_T-_Echo.w);
        float r=length(i.p-_Echo.xyz)-t*3.4;
        c+=_GlowTint.rgb*.48*exp(-r*r*2.1-t*.45);
        float path=lerp(min(d,depth/max(.19,v.y)),d,_WaterView);
        float3 trans=exp(-float3(.198,.069,.048)*path);
        float3 scatter=lerp(float3(.071,.278,.321),_Deep.rgb,.35);
        c=sqrt(max(0,c*c*trans+scatter*scatter*(1-trans)));
        return float4(c,1);
    }
    ENDCG
 }
 } }
