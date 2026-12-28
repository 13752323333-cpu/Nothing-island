Shader "Kongling/IslandWood" {
 Properties {
    _Door ("Light behind the door", Float)=0
    _Sprigs ("Leaf sprays",2D)="white"{}
    _Fiber ("Wood",2D)="white"{}
    _Grain ("Normal",2D)="bump"{}
    _Rough ("Surface",2D)="white"{}
 }
 SubShader {Tags {"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "LeafPaint.cginc"
 #include "WindowLight.cginc"
 #include "BranchWake.cginc"
 sampler2D _Sprigs;
 float _Breeze,_GroveCalm;
 float3 WoodPoint(appdata_full v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(v.texcoord.x==1)p.x+=sin(_Breeze*1.4+p.x*1.74+p.z*.83)*.068*(1-.88*_GroveCalm)*smoothstep(.21,4,v.vertex.y);
    if(v.texcoord.x==9)p.z+=.033*sin(_Breeze*1.88+p.y*4+p.x);
    if(v.texcoord.x==1 || v.texcoord.x==5 || v.texcoord.x==11){
        float flex=v.texcoord.x==11?saturate(abs(v.texcoord.y)-1):1;
        p=lerp(p,PartLeaves(p,BranchRoot(v.texcoord2.xyz)),flex);
    }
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
 float _Door;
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
    if(abs(i.type-1)<.1)ClearCanopy(i.p,i.pos.xy);
    float3 v=normalize(_WorldSpaceCameraPos-i.p),n=normalize(i.n);
    if(dot(n,v)<0)n=-n;
    float3 sun=_IslandSun;
    float3 H=normalize(v+sun);
    float3 pigment=i.rgb;
    float2 coords=float2(i.p.x*.76+i.p.z*.55+i.p.y*.04,i.p.y*.38);
    float2 uv=coords+float2(.024*sin(coords.y*7+i.p.x),.017*sin(i.p.z*4));
    if(i.chart.z>.5)uv=i.chart.xy;
    float3 grain=tex2D(_Fiber,uv).rgb;
    float3 detail=tex2D(_Grain,uv).rgb*2-1;
    float3 packed=tex2D(_Rough,uv).rgb;
    float rough=.88;
    float relief=1-smoothstep(11,30,d);
    float mossNoise=tex2D(_Rough,i.p.xz*.29+i.p.y*.11).b;
    float3 micro=tex2D(_Fiber,uv*float2(3.71,2.19)+.57).rgb;
    float pore=dot(micro,float3(.3,.5,.2));
    if(i.type<.5 || abs(i.type-4)<.1){
        float3 tangent=normalize(float3(-n.z,.014,n.x));
        float2 fold=tex2D(_Grain,uv*float2(3.71,2.19)+.57).rg*2-1;
        float2 ridge=detail.xy+.47*fold*relief;
        n=normalize(n+(.52+.49*relief)*(tangent*ridge.x+cross(n,tangent)*ridge.y));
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
            // Sapwood, deep furrows and damp green growth occupy different
            // slopes. The second scale breaks up repeated vertical bands.
            float occlusion=lerp(1,.64+.46*packed.r,relief);
            pigment*=occlusion*(.42+grain*1.29)*(.74+.83*pore);
            pigment*=1+relief*clamp(1.24*(grain.g-.31)+.66*(pore-.32),-.35,.32);
            float roots=(1-smoothstep(.26,2.96,i.local.y));
            float patches=smoothstep(.32,.81,packed.b*.62+mossNoise*.54+.27*n.y+.27*roots);
            float3 felt=lerp(float3(.095,.18,.098),float3(.44,.56,.128),saturate(.42*packed.b+.73*pore));
            if(_IslandNumber!=5)pigment=lerp(pigment,felt,.58*patches*saturate(roots+.71*n.y));

            float moss=roots*(.14+.61*packed.b)*patches;
            pigment=lerp(pigment,float3(.22,.33,.14)*(.58+packed.b),moss);
        }
    }
    if(abs(i.type-6)<.1){
        float2 rock=float2(i.p.x*.44+i.p.z*.53,i.p.y+.31*i.p.z);
        float3 wear=tex2D(_Rough,rock).rgb;
        float3 flake=tex2D(_Grain,rock*2.83).xyz*2-1;
        n=normalize(n+.31*flake.xzy);
        pigment*=.51+.43*wear.r+.48*pore;
        pigment=lerp(pigment,float3(.21,.29,.12)*(.71+mossNoise),smoothstep(.56,.84,wear.b*.65+.54*mossNoise));
        rough=.29+.37*wear.g;
    }
    if(abs(i.type-2)<.1||abs(i.type-7)<.1){
        float verde=smoothstep(.46,.82,mossNoise*.89+packed.g*.27);
        pigment=lerp(pigment,float3(.117,.45,.352),verde*.63);
        rough=.22+.31*verde;
    }
    // Building materials share the island maps, but boards follow the saw
    // direction instead of the vertical bark projection used on living trees.
    UNITY_BRANCH if(i.type>11.5 && i.type<19.5){
        float3 an=abs(n);
        float2 plane=an.y>.65?i.p.xz:(an.x>an.z?i.p.zy:i.p.xy);
        float2 st=plane*.72;
        float endcut=0;
        if(i.type<14.5){
            float3 axis=i.type<12.5?float3(1,0,0):(i.type<13.5?float3(0,1,0):float3(0,0,1));
            float3 across=cross(n,axis);
            endcut=smoothstep(.85,.98,abs(dot(n,axis)));
            float transverse=dot(i.p,round(across));
            st=lerp(float2(transverse*.86,dot(axis,i.p)*.29),plane,endcut);
        }
        float2 cutUV=st+.021*float2(sin(st.y*6.1),cos(st.x*4.1));
        float3 pores=tex2D(_Rough,cutUV*1.43).rgb;
        float3 chips=tex2D(_Grain,cutUV*2.56).xyz*2-1;
        float grit=dot(pores,float3(.39,.32,.29))-.5;
        float bump=.16;
        if(i.type<14.5){
            float radial=length(frac(plane*float2(3,4))-.5);
            float rings=lerp(st.x*91+2.3*sin(st.y*5.4+st.x*9),radial*29,endcut);
            float streak=sin(rings+5*grit+.47*sin(2.73*rings));
            pigment*=.97+.39*grit+.11*streak*relief;
            rough=.67+.22*grit;
            bump=.075;
        }else if(i.type<15.5){
            pigment*=.92+.63*grit+.14*(pore-.32);
            pigment=lerp(pigment,pigment*float3(.66,.79,.38),.38*smoothstep(.46,.81,mossNoise));
            bump=.27;rough=.73;
        }else if(i.type<16.5){
            pigment*=.97+.21*grit+.064*(pore-.34);
            bump=.057;rough=.95;
        }else if(i.type<17.5){
            pigment*=.97+.29*grit;
            rough=.28+.16*grit;bump=.045;
        }else{
            pigment*=.97+.45*grit+.22*(pore-.32);
            rough=.91;bump=i.type<18.5?.14:.085;
        }
        n=normalize(n+bump*relief*chips.xzy);
    }
    float diffuse=saturate(dot(n,sun));
    float shadow=SHADOW_ATTENUATION(i);
    float room=0;
    UNITY_BRANCH if(_PaperLamp.w>.5){
        // A thin band at the walls and eaves keeps interior light off the
        // outer plaster. The timbers in a dry room read as rubbed oak.
        float edge=min(2.326-i.local.z,min(2.996-abs(i.local.x),i.local.z+2.046));
        room=saturate(edge*14.)*saturate((3.-i.local.y)*13.)*saturate((i.local.y+.061)*15.);
        if(i.type<.5)pigment=lerp(pigment,i.rgb*(.74+.55*pore),room*.91);
    }
    pigment=SilkLeaf(pigment);
    float3 c=pigment*(float3(.46,.51,.56)+.15*n.y+.77*diffuse*shadow*_IslandLight);
    float gloss=pow(saturate(dot(n,H)),lerp(132,6,rough));
    c+=gloss*(1-rough)*shadow*.259;
    UNITY_BRANCH if(abs(i.type-1)<.1){
        float2 paint=0;
        if(i.chart.z>1.5){
            float3 sprig=tex2D(_Sprigs,i.chart.xy).rgb;
            clip(sprig.b-.36);
            paint=sprig.rg/max(.36,sprig.b);
        }else{
            paint=OrchardLeaf(float4(i.local,1),d*.5);
        }
        float view=1-smoothstep(18,82,d);
        float veins=smoothstep(.61,.87,paint.g)*view;
        c*=lerp(1,.47+.85*paint.r+.26*(paint.g-.44),view);
        c+=float3(.051,.059,.014)*veins*shadow;
        c+=pigment*saturate(-dot(n,sun))*(.29+.21*paint.r)*shadow;
    }
    if(abs(i.type-5)<.1 || abs(i.type-11)<.1)c+=pigment*.34*saturate(-dot(n,sun));
    if(abs(i.type-7)<.1 || abs(i.type-2)<.1){
        float rim=pow(1-saturate(dot(n,v)),3);
        float stripe=pow(saturate(dot(normalize(float3(.34,.16,-.98)),reflect(-v,n))),17);
        c+=pigment*(.24+.61*stripe)+float3(.53,.48,.31)*rim;
    }
    // Translucent laminae show a warm edge against the shaded side.
    if(abs(i.type-1)<.1 || abs(i.type-5)<.1){
        float facing=pow(saturate(dot(-v,sun)),3);
        c+=pigment*(.16+.59*facing)*(.47+.53*shadow);
        if(pigment.r-pigment.g>.09 && pigment.b>.33 && _IslandNumber==3)
            c+=float3(.93,.424,.417)*(.302+.281*pore);
    }
    UNITY_BRANCH if(room>0){
        float3 lamp=RoomGlow(i.p,n,_Breeze);
        float bounce=.125+.065*saturate(i.local.y*.61);
        c+=room*((.11+1.03*pigment)*lamp+float3(1.,.749,.548)*pigment*bounce);
    }
    if(abs(i.type-9)<.1)c+=pigment*.47;
    if(abs(i.type-10)<.1)c=pigment*(1.46+.11*sin(_Breeze*1.52));
    if(abs(i.type-20)<.1){
        float rim=pow(1-saturate(dot(v,n)),3);
        c=pigment*(.53+.38*diffuse+.21*rim)+float3(.18,.091,.013)+.32*pow(saturate(dot(n,H)),12);
    }
    if(abs(i.type-3)<.1)c=pigment*(1.8+.068*sin(_Breeze*5.24));
    float aerial=(1-_IslandPresence)*smoothstep(9,29,_WorldSpaceCameraPos.y);
    if(abs(i.type-1)<.1){
        float soft=tex2D(_Rough,i.local.zx*.19+i.local.y*.137).b;
        c=lerp(c,c*(.84+.48*soft)+float3(.026,.088,.062),aerial);
    }
    c=FlightAir(c,i.p,d);
    // Warmth in the cracks and a glancing reflection on the still bell.
    if(_IslandPresence>.01 && _IslandNumber==0 && i.type<.5 && _Door>.5){
        float3 off=i.local-float3(0,.61,0);
        c+=float3(.52,.235,.052)*(.36+pigment)*exp(-dot(off,off)*.97)*_Door;
    }
    if(_IslandNumber==2 && abs(i.type-7)<.1)c+=pigment*.54;
    return float4(IslandAir(c*ShadeAtFeet(i.p),i.p,d),1);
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
        else if(i.branch.w>.5 && i.dist<68)OrchardLeaf(i.branch,i.dist*.5);
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG
 }
 }
}
