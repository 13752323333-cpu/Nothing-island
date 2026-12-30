Shader "Kongling/Stream" {
 Properties { _Kind ("Water",Float)=10 _WriteDepth ("Depth",Float)=1 }
 SubShader { Tags {"RenderType"="Opaque"}
 Pass { Cull Off Blend SrcAlpha OneMinusSrcAlpha ZWrite [_WriteDepth]
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "CloudWater.cginc"
 #include "GroveLight.cginc"
 #include "MarineWater.cginc"
 #include "ImpactRadiance.cginc"
 #include "IslandAir.cginc"
 sampler2D _Mirror;
 float _Silver,_PondStrength;
 float4 _PondWindow;
 float4x4 _PondView;
 float _Breeze,_Kind,_WaterView,_HighView,_HasRipples,_GroveCalm;
 float4 _Ripples[16]; // room for both swimmers over the full ripple lifetime
 // Height and both horizontal components of the radial wave slope.
 float3 Wake(float2 q){
    float3 waves=0;
    UNITY_BRANCH if(_HasRipples>.5){
    [unroll] for(int j=0;j<16;j++){
        float4 drop=_Ripples[j];
        float age=_Breeze-drop.z;
        float2 delta=q-drop.xy;
        float radius=length(delta);
        float rim=radius-.065-1.48*age;
        float strength=drop.w*smoothstep(0,.09,age)*(1-smoothstep(.14,1.12,age));
        float envelope=strength*exp2(-42*rim*rim);
        float s,c;
        sincos(25*rim,s,c);
        waves+=envelope*float3(c,delta*((s+2.33*rim*c)/max(.01,radius)));
    }
    }
    return clamp(waves,-1,1);
 }
 struct io {float4 p:SV_POSITION;float3 q:TEXCOORD0;float3 c:TEXCOORD1;float2 bed:TEXCOORD2;float4 screen:TEXCOORD3;};
 float hash(float2 a){return frac(sin(dot(a,float2(127.1,311.7)))*43758.5453);}
 float grain(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 io vert(appdata_full v) {
    io o;float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.bed=v.texcoord.xy;
    if(_Kind==10 && _Silver<.01){
        float h=SeaWaves(p.xz*2.83,_Breeze*.71).x;
        p.y+=h*.098*smoothstep(.045,.6,o.bed.x)*(1-.71*_GroveCalm);
    }
    o.p=mul(UNITY_MATRIX_VP,float4(p,1));o.screen=ComputeScreenPos(o.p);o.q=p;o.c=v.color.rgb;return o;
 }
 float4 frag(io i):SV_Target{
    float3 p=i.q;float t=_Breeze;
    if(_Kind==11){
        float2 v=float2((p.x-.56*p.z)*19,(p.y+p.z)*1.71+3.85*t);
        float ripple=grain(v)*.7+grain(v*1.71)*.35;
        float3 c=lerp(float3(.048,.416,.487),float3(.9,1,.943),ripple);
        c=lerp(c*i.c*.46+c*.81,lerp(float3(.21,.30,.297),float3(.915,.928,.91),ripple),_GroveMix);
        return float4(lerp(c,MistLayer(c,p,distance(p,_WorldSpaceCameraPos)),_GroveMix),1);
    }
    float depth=i.bed.x;
    clip(depth);
    float2 q=p.xz;
    float3 V=normalize(_WorldSpaceCameraPos-p);
    float d=distance(p,_WorldSpaceCameraPos);
    float shallow=1-smoothstep(.08,2.8,depth);
    float2 drift=float2(q.x*.84-q.y*.54,q.x*.54+q.y*.84);
    float sw=sin(drift.x*2+sin(drift.y*3-t)+t*.72);
    float a=grain(drift*float2(2.8,20)+float2(.4*t,1.4*t+sw));
    float b=grain(drift*float2(8,43)-float2(t,.75*t+sw));
    float fine=1-smoothstep(10,46,d);
    float3 ripple=Wake(q);
    float rim=ripple.x;
    float wind=1-.71*_GroveCalm;
    a=lerp(.5,a,wind);b=lerp(.5,b,wind);sw*=wind;
    float blur=saturate(fwidth(drift.y)*22);
    float small=1-_GroveMix*(.45+.47*blur);
    float4 gravity=SeaWaves(p.xz*2.83,t*.71);
    float2 capillary=Capillary(p.xz*2.83,t*.71);
    float2 slope=(gravity.yz*.28+capillary*.63*fine)*wind;
    slope+=float2((a-.5)*.092,(b-.5)*.092)*small;
    slope-=.16*ripple.yz;
    float3 N=normalize(float3(-slope.x,1,-slope.y));
    float mu=saturate(abs(dot(N,V)));
    float fresnel=WaterFresnel(mu);
    float3 sky=lerp(float3(.28,.62,.68),float3(.76,.91,1),_HighView);
    float3 c=lerp(float3(.016,.191,.249),i.c*1.13,shallow);
    float sparkle=smoothstep(.69,.91,a*.65+b*.35)*fine;
    float path=exp(-abs(dot(q,float2(.82,.38))+6.79+.41*sw)*.52);
    c=lerp(c,sky,fresnel)+float3(.15,.22,.19)*sw*.25;
    c+=sparkle*(float3(.26,.69,.69)+path*float3(1.1,.88,.32));
    float foam=(1-smoothstep(.01,.23,depth))*(.45+.55*a);
    c+=float3(.52,.88,.79)*(foam+.83*saturate(rim));
    c*=1+.19*min(0,rim);
    if(_GroveMix>.001){
        // Shade the actual depth mesh. View-dependent reflection breaks
        // across the normals but leaves the shallow riverbed visible.
        float opening=tex2D(_LeafCookie,q*.073+N.xz*.117).a;
        float3 bed=lerp(float3(.088,.172,.157),float3(.345,.306,.214),shallow);
        float3 reflection=lerp(float3(.132,.202,.136),float3(.684,.779,.822),opening);
        float3 wet=lerp(bed*(.85+.21*b+.08*sw),reflection,saturate(.175+.67*fresnel+.062*sw));
        wet+=float3(.27,.243,.19)*sparkle*opening*small+float3(.47,.51,.48)*(.29*foam+.79*saturate(rim));
        c=lerp(c,wet*(1+.21*min(0,rim)),_GroveMix);
    }
    if(_IslandNumber>0 && _IslandPresence>.001){
        float3 surface=lerp(float3(.029,.141,.19),_IslandMist*.66+.039,shallow);
        float openings=IslandShadow(p);
        float3 reflection=lerp(_IslandSky,_IslandMist,openings);
        float3 lake=lerp(surface,reflection,.12+fresnel*.77);
        lake+=_IslandLight*(.024*sw+.21*sparkle*openings);
        lake+=float3(.29,.46,.49)*(.31*foam+.64*saturate(rim));
        c=lerp(c,lake,_IslandPresence);
    }
    sparkle*=lerp(1,.51,_GroveMix);
    float alpha=saturate(.23+.39*(1-shallow)+fresnel*.52+foam*.35+sparkle*.37+abs(rim)*.27);
    alpha=lerp(alpha,max(.48,alpha),_IslandPresence);
    float pathLength=depth/max(.42,sqrt(saturate(1-(1-mu*mu)/1.777)));
    float3 trans=exp(-float3(.21,.081,.058)*pathLength);
    float3 body=lerp(float3(.061,.214,.253),_IslandMist*.47,.37*_IslandPresence);
    c=sqrt(max(0,c*c*trans+body*body*(1-trans)));
    if(_WaterView>0 && V.y<0){
        float window=smoothstep(-.018,.047,1-1.777*(1-mu*mu));
        float3 air=lerp(float3(.49,.72,.816),_IslandSky,_IslandPresence*.66);
        c=lerp(c,lerp(body,air,window)+.08*gravity.w,_WaterView);
        alpha=lerp(alpha,lerp(.94,.36,window),_WaterView);
    }
    c=lerp(c,float3(.62,.81,.88),smoothstep(65,390,d)*.79);
    c=IslandAir(c,i.q,d);
    UNITY_BRANCH if(_PondStrength>.001 && V.y>0){
        // Project wave slopes onto the camera basis. A walk around the pool
        // rotates the highlights and the warped reflection together.
        float4 projected=mul(_PondView,float4(p,1));
        float2 baseUV=(projected.xy/max(.01,projected.w))*.5+.5;
        float3 undulation=float3(slope.x,0,slope.y);
        float2 offset=mul((float3x3)UNITY_MATRIX_V,undulation).xy;
        offset*=float2(.064,.126)*lerp(.62,1.,fine);
        offset.y+=.0041*sw+.006*rim;
        offset+=.012*mul((float3x3)UNITY_MATRIX_V,float3(ripple.y,0,ripple.z)).xy;
        float2 pad=min(baseUV,1.-baseUV);
        float edge=smoothstep(.0,.042,min(pad.x,pad.y));
        float2 uv=(baseUV+edge*offset*smoothstep(.013,.18,depth)-_PondWindow.xy)*_PondWindow.zw;
        float2 margin=min(uv,1.-uv);
        float coverage=smoothstep(0,.024,min(margin.x,margin.y));
        float3 mirrored=tex2D(_Mirror,saturate(uv)).rgb;
        // Short paths keep their visible bed. At grazing incidence the
        // environment replaces it. Ripples, foam and glints stay above both.
        float reflectance=lerp(.26+.18*(1.-shallow),.96,sqrt(fresnel));
        float blend=coverage*_PondStrength*smoothstep(.002,.131,depth)*(1.-.83*foam);
        float3 reflected=mirrored*float3(.927,.986,.995);
        float influence=saturate(blend*reflectance);
        c=sqrt(max(0.,lerp(c*c,reflected*reflected,influence)));
        alpha=lerp(alpha,max(alpha,.91),influence);
    }
    if(_Silver>.01){
        float2 uv=i.screen.xy/i.screen.w;
        uv+=float2(a-.5,b-.5)*.0026+float2(sw,rim)*.0016+ripple.yz*.009;
        float3 mirrored=tex2D(_Mirror,saturate(uv)).rgb;
        float glow=saturate(.22+fresnel*.28+rim*.2);
        c=lerp(c,mirrored,(_Silver*.79+.13)*smoothstep(.001,.059,depth));
        c+=float3(.073,.145,.171)*glow;
        alpha=lerp(.39,.94,smoothstep(.002,.087,depth));
    }
    // Broken specular path across ripples toward the local sun or moon.
    float3 source=normalize(_IslandSun+float3(.0001,0,0));
    float3 R=reflect(-V,N);
    float ribbon=pow(saturate(dot(normalize(R.xz+.0001),normalize(source.xz))),17);
    float spangle=pow(saturate(dot(R,source)),128)*.42+.14*ribbon*smoothstep(.63,.95,a);
    float moon=step(4.5,_IslandNumber);
    float edgeLight=smoothstep(.7,.94,b)*ribbon*(.12+.42*moon);
    float glint=(spangle*.94+edgeLight)*(.18+.82*fine)*(1-.84*blur);
    c+=_IslandLight*_IslandPresence*glint*(1-_WaterView);
    c+=float3(.047,.121,.131)*moon*_IslandPresence*fresnel;
    // Disturb the reflection too, even when the moon pool is mirror smooth.
    float crest=saturate(rim)*(.47+.53*abs(dot(ripple.yz,source.xz)));
    c+=float3(.27,.56,.62)*crest*(.46+.54*_Silver);
    c*=1+.21*min(0,rim);
    c=InkLit(c,p,N);
    return float4(c,alpha*WaterThroughCloud(i.p.xy,p));
 }
 ENDCG
 } } }
