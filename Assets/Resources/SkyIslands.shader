Shader "Kongling/SkyIslands" {
 SubShader {Tags {"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "IslandAir.cginc"
 #include "Contact.cginc"
 #include "ImpactRadiance.cginc"
 float _Breeze;
 float _GardenID,_Radius;
 // The far side of a repeating cell is outside the visible cloud route.
 // Keep depth and colour coverage identical as the mesh changes cells.
 void GardenVisibility(float3 world,float2 pixel){
    UNITY_BRANCH if(_GardenID>0){
        float fade=smoothstep(244,338,distance(world,_WorldSpaceCameraPos));
        float noise=frac(52.982*frac(dot(floor(pixel),float2(.06711,.00584))));
        clip(1-fade-noise-.00001);
    }
 }
 // Only the distant ridge descends behind the upper cloud deck.
 float4 Terrace(appdata_full v){
    float4 p=v.vertex;
    if(abs(v.texcoord.x-3)<.1)p.y-=387*smoothstep(66,151,_Traveller.y);
    if(abs(v.texcoord.x-16.)<.1){
        float phase=-v.texcoord.y;
        float u=frac(phase+_Breeze*1.26);
        p.y-=_Radius*(.233*u*u);
        p.xz+=u*_Radius*.013*float2(cos(phase*73.),sin(phase*73.));
    }else if(v.texcoord.x>12.5 && v.texcoord.y>0){
        float swing=1.23*_Breeze+v.vertex.z*.64+v.texcoord.y*2.4;
        float flex=v.texcoord.y*(v.texcoord.x>14.5?1.:.28);
        p.xyz+=flex*float3(.51+.47*sin(swing),.18*sin(swing*1.06),.14*cos(swing));
    }else if(v.texcoord.y>0){
        float3 world=mul(unity_ObjectToWorld,p).xyz;
        float3 push=PlantContact(world);
        float wind=sin(dot(world.xz,float2(.68,.31))-_Breeze*1.53);
        float3 delta=float3(.093*wind+.49*push.x,-.18*push.z,.041*wind+.49*push.y);
        p.xyz+=mul((float3x3)unity_WorldToObject,delta)*v.texcoord.y;
    }
    return p;
 }
 ENDCG
 Pass { Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "AutoLight.cginc"
 #include "ValleySky.cginc"
 #include "Loam.cginc"
 sampler2D _TrunkMask,_TrunkNormal,_ForestLitter;
 float4 _Pillars[6],_GardenChime;
 float3 _BloomTint;
 // Above the cloud deck the forest shadow camera has been released.
 // A signed footprint describes a post or an overhead feature.
 // Unused slots have zero radius and do not shade the landing point.
 float GardenShadow(float2 groundXZ,float3 sun){
    float2 direction=-sun.xz/max(.15,sun.y);
    float inv=rcp(max(.01,dot(direction,direction)));
    float shade=0;
    [unroll] for(int j=0;j<6;j++){
        float4 pillar=_Pillars[j];
        float2 q=groundXZ-pillar.xy;
        float floating=step(pillar.w,-.0001);
        float broad=abs(pillar.w);
        float t=clamp(dot(q,direction)*inv,floating*.74*pillar.z,pillar.z);
        float width=broad*lerp(.85-.27*t/max(.01,pillar.z),.94,floating);
        float softness=.24+.071*t;
        float cast=1-smoothstep(width-softness,width+softness,length(q-direction*t));
        float foot=(1.-floating)*(1-smoothstep(.78,1.56,length(q)/max(.01,broad)));
        shade=max(shade,step(.01,broad)*max(foot,.79*cast));
    }
    return 1-shade;
 }
 struct io {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 c:COLOR;
    float kind:TEXCOORD2;
    SHADOW_COORDS(3)
 };
 io vert(appdata_full v){
    io o;
    v.vertex=Terrace(v);
    o.pos=UnityObjectToClipPos(v.vertex);
    // Painted horizon only. An extended island can now lie beyond either
    // ridge. Reserve the last depth values before sky for the two ranges.
    if(abs(v.texcoord.x-3)<.1){
        float z=lerp(.00000048,.00000019,step(.5,v.color.r));
        #if defined(UNITY_REVERSED_Z)
        o.pos.z=z*o.pos.w;
        #else
        o.pos.z=(1-2*z)*o.pos.w;
        #endif
    }
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);o.c=v.color;o.kind=v.texcoord.x;
    TRANSFER_SHADOW(o);
    return o;
 }
 float4 frag(io i):SV_Target{
    float3 p=i.world,V=_WorldSpaceCameraPos-p;
    GardenVisibility(p,i.pos.xy);
    float3 local=p-float3(unity_ObjectToWorld._m03,unity_ObjectToWorld._m13,unity_ObjectToWorld._m23);
    float d=length(V);V/=max(.01,d);
    float3 n=normalize(i.n);
    if(dot(n,V)<0)n=-n;
    float3 L=_IslandSun,H=normalize(L+V);
    float shadow=SHADOW_ATTENUATION(i);
    float k=i.kind;
    float echo=0;
    UNITY_BRANCH if(_GardenID>0 && abs(_GardenChime.y-_GardenID)<.5){
        float age=max(0,_Breeze-_GardenChime.w);
        float wave=length(local.xz-_GardenChime.xz)+max(0,local.y)*.44-10*age;
        echo=exp2(-wave*wave*.72-age*.32);
    }
    // Project along the dominant face to avoid streaks on upright masonry.
    float3 an=abs(n);
    float2 q=an.y>max(an.x,an.z)?p.xz:(an.z>an.x?p.xy:p.zy);
    float3 m=tex2D(_TrunkMask,q*.102).rgb;
    float3 grain=tex2D(_ForestLitter,q*.317).rgb;
    float weather=saturate(.45+1.32*(m.b-.5)+.66*(grain.r-.5));
    float3 pigment=i.c.rgb;
    float polish=.035;
    float gloss=19;
    float3 mirror=float3(.74,.84,.88);
    if(abs(k-1)<.1){
        if(_GardenID>0)pigment=_BloomTint;
        float rim=pow(1-saturate(dot(V,n)),3);
        float gleam=pow(saturate(dot(n,H)),74);
        float3 ray=refract(-V,n,.67);
        float phase=.95*p.y+.57*p.z+.46*p.x+ray.x*3+ray.y*5;
        float lattice=pow(saturate(.5+.5*sin(phase+.57*sin(phase*.56+_Breeze*.62))),8);
        float pulse=.5+.5*sin(.98*_Breeze+p.y*.57);
        float3 tint=lerp(float3(.028,.203,.288),pigment,saturate(.36+.56*dot(n,L)+ray.z*.28));
        float caustic=pow(saturate(.5+.5*sin(phase*1.85+6*ray.x+1.7*ray.y)),6);
        float3 c=tint*(.79+.21*shadow)+float3(.077,.47,.43)*(.18+.36*pulse+.51*lattice);
        c+=float3(.175,.343,.355)*caustic*(.27+.38*pulse);
        c+=float3(.31,.55,.49)*saturate(ray.y+.28)*(.5+.5*lattice);
        c+=float3(.5,1,.95)*rim*.79+_IslandLight*gleam*1.62;
        c+=pow(saturate(1-abs(n.y)),8)*float3(.15,.4,.34);
        if(_GardenID>0)c=c*lerp(.57,1.24,_BloomTint)+echo*_BloomTint*1.5;
        return float4(IslandAir(FlightAir(c,p,d),p,d),1);
    }
    if(abs(k-3)<.1){
        // At the base both mountain ranges dissolve into the actual sky
        // behind them. No bottom edge against the clouds on a steep dive.
        float distant=step(.5,i.c.r);
        float snow=smoothstep(126,177,p.y+9*sin(p.x*.117+p.z*.15)-25*(1-n.y));
        float3 rock=lerp(float3(.127,.274,.357),float3(.33,.48,.563),distant);
        float3 mountain=lerp(rock,float3(.71,.843,.883),snow);
        float nl=saturate(dot(n,L));
        float stoneBand=tex2D(_TrunkMask,q*.012).b;
        float folds=tex2D(_ForestLitter,q*.024).r;
        float relief=.72+.38*stoneBand+.22*folds;
        mountain*=lerp(relief,1,snow)*(.79+.43*nl*_IslandLight);
        float valley=smoothstep(13,147,p.y);
        mountain+=float3(.078,.12,.14)*(1-valley);
        float opacity=smoothstep(-36,82,p.y)*lerp(.68,.49,distant);
        opacity*=(1-_IslandPresence)*(1-smoothstep(53,109,_WorldSpaceCameraPos.y));
        opacity*=smoothstep(58,196,d)*(1-_WaterView);
        clip(opacity-.0005);
        return float4(lerp(ValleySky(-V),mountain,opacity),1);
    }
    if(abs(k-4)<.1 || abs(k-7)<.1){
        float veins=1-smoothstep(.018,.11,abs(sin(q.x*2.48+q.y*.55+weather*4.1+m.g)));
        float lichen=smoothstep(.53,.92,weather+.084*n.y);
        pigment*=.73+.42*weather+.19*grain.b;
        pigment+=float3(.15,.137,.082)*veins*(1-smoothstep(5,28,d));
        pigment=lerp(pigment,float3(.16,.32,.223),lichen*.57);
        if(k>6)pigment*=float3(.66,.78,.86);
    }
    if(abs(k-5)<.1){
        // Broken brushed highlights with cool oxidised patches.
        float oxide=smoothstep(.71,.99,weather);
        pigment=lerp(pigment*float3(1,.86,.69),float3(.13,.35,.31),oxide*.75);
        polish=.84;gloss=56;mirror=float3(1,.801,.41);
    }
    if(abs(k-6)<.1){
        float tufts=smoothstep(.19,.79,weather+.26*grain.g);
        pigment*=lerp(float3(.39,.54,.62),float3(.91,1.,.74),tufts);
        pigment*=.81+.26*grain.r+.17*m.g;
    }
    if(abs(k-8)<.1){
        pigment*=.57+.67*weather;
        polish=.39;gloss=108;
    }
    if(abs(k-11)<.1){
        pigment*=.82+.28*weather;
        polish=.47;gloss=53;
        mirror=float3(1,.86,.6);
    }
    if(abs(k-14)<.1){
        float strata=p.y*.51+weather*.36+q.x*.044+q.y*.021;
        float edge=smoothstep(.933,.998,.5+.5*cos(strata*6.28318));
        pigment*=.76+.3*weather+.24*edge;
        pigment+=float3(.059,.093,.127)*(1.-max(0.,n.y));
    }
    float2 relief=tex2D(_TrunkNormal,q*.38).rg*2-1;
    float3 tangent=normalize(cross(n,an.y>.9?float3(1,0,0):float3(0,1,0)));
    float strength=lerp(.37,.032,step(.2,polish))*(1-smoothstep(12,68,d));
    n=normalize(n+strength*(relief.x*tangent+relief.y*cross(n,tangent)));
    float nl=saturate(dot(n,L));
    float3 ambient=lerp(float3(.23,.308,.41),float3(.61,.722,.78),n.y*.5+.5);
    UNITY_BRANCH if(_GardenID>0 && abs(local.y)<.12 && abs(n.y)>.75 && d<108){
        float occlusion=lerp(1,GardenShadow(local.xz,L),1-smoothstep(70,108,d));
        shadow*=occlusion;
        ambient*=lerp(float3(.59,.69,.8),1,occlusion);
    }
    float3 c=pigment*(ambient+_IslandLight*nl*shadow*.75);
    float3 r=reflect(-V,n);
    float fresnel=pow(1-saturate(dot(V,n)),4);
    float shine=pow(saturate(dot(n,H)),gloss)*shadow;
    c+=polish*mirror*(shine*1.64+.26*fresnel+smoothstep(-.08,.28,r.y)*.28);
    if(abs(k-9)<.1)c+=pigment*_IslandLight*.37*saturate(-dot(n,L));
    if(abs(k-10)<.1)c=pigment*(.82+.5*abs(dot(n,L)))+.072*_BloomTint;
    if(abs(k-6)<.1)c=SoilFinish(c,p,n,L,shadow,0,d,float3(.27,.21,.136));
    else c*=ShadeAtFeet(p);
    if(abs(k-11)<.1)c+=pigment*(.19+.26*fresnel);
    if(abs(k-12)<.1){
        float pulse=.56+.39*sin(_Breeze*2.14+i.world.y*.91+local.x*.26);
        c=i.c.rgb*(.76+.23*nl+.16*pulse)+.15*_IslandLight+.31*fresnel;
    }
    if(abs(k-16)<.1)c=i.c.rgb*(1.26+.35*fresnel)+float3(.24,.14,.049);
    if(abs(k-17)<.1){
        float flow=local.y*1.2+_Breeze*1.37;
        float dune=.5+.5*sin(flow*5.+sin(local.x*3.1)+sin(local.z*3.32));
        float glint=smoothstep(.82,.97,frac(sin(floor(q.x*41.)+floor(flow*31.)*14.)*342.2));
        c=i.c.rgb*(.72+.24*nl+.16*dune)+.13*_IslandLight*glint;
        c+=float3(1.,.84,.51)*(.29*fresnel+.18*shine);
    }
    if(abs(k-13)<.1 || abs(k-15)<.1){
        float light=saturate(dot(n,L)*.51+.49);
        float glow=pow(saturate(dot(-V,L)),2);
        c=i.c.rgb*(.63+.29*smoothstep(.43,.54,light)+.21*light+.14*weather);
        c+=float3(1.,.71,.33)*(.22*fresnel+.17*glow);
    }
    if(abs(k-14)<.1)c+=.071*pigment+float3(.14,.19,.21)*fresnel;
    if(_GardenID>0){
        // Soft bounce below the sculpture and a grazing edge in its own hue.
        float wash=1.-smoothstep(1.,_Radius*.44,length(local.xz-float2(0.,_Radius*.439)));
        float gleam=1.-smoothstep(0.,4.,abs(local.y));
        c+=_BloomTint*(.12*wash*gleam+.084*fresnel+.024);
    }
    c=InkLit(c,p,n);
    c+=echo*_BloomTint*(.64+.42*c);
    c=IslandAir(FlightAir(c,p,d),p,d);
    return float4(lerp(c,float3(.037,.34,.4),_WaterView*smoothstep(0,18,d)),1);
 }
 ENDCG
 }
 Pass { Tags {"LightMode"="ShadowCaster"} Cull Off
 CGPROGRAM
 #pragma vertex depthVert
 #pragma fragment depthFrag
 #pragma target 3.0
 #pragma multi_compile_shadowcaster
 struct caster {V2F_SHADOW_CASTER; float kind:TEXCOORD1; float3 world:TEXCOORD2;};
 caster depthVert(appdata_full v){
    caster o;o.kind=v.texcoord.x;
    v.vertex=Terrace(v);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 depthFrag(caster i):SV_Target{
    clip(abs(i.kind-3)-.1);
    GardenVisibility(i.world,i.pos.xy);
    SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 } }
