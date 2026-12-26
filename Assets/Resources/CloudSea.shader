Shader "Kongling/CloudSea" {
 Properties { _MainTex ("View", 2D)="white" {} }
 SubShader { Cull Off ZTest Always ZWrite Off
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "UpperSky.cginc"
 sampler2D _MainTex,_Mist;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 sampler3D _Density;
 float4 _MainTex_TexelSize;
 float3 _East,_North,_Zenith,_Eye;
 float _Weight,_CloudClock;
 // x twilight, y open cloud deck, z dawn, w travelling edge (world metres)
 float4 _RainSky;
 float shoreRadius(float3 p){
    float2 a=p.xz-float2(-18,42);
    return length(a)+12*sin(.022*a.x+.017*a.y)+8*sin(.038*a.y-.011*a.x);
 }
 float2 viewUV(float2 uv){
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
    #endif
    return uv;
 }
 float3 direction(float2 uv){return _North+(2*uv.x-1)*_East+(2*uv.y-1)*_Zenith;}
 float density(float3 p,float lod){
    float3 q=(p+float3(_CloudClock*1.32,0,_CloudClock*.39))*float3(1./768,1./469,1./768);
    float2 n=tex3Dlod(_Density,float4(q,lod)).rg;
    float2 curls=tex3Dlod(_Density,float4(q.zxy*3.0+float3(.17,.11,_CloudClock*.0019),lod)).rg;
    float u=(p.y-118)*.018;
    float profile=1-abs(u)*lerp(1.62,.99,step(0,u));
    float cloud=profile+(n.r-.5)*2.81+(n.g-.5)*.79+(curls.x-.5)*.76+(curls.y-.5)*.46;
    float fringe=tex3Dlod(_Density,float4(q*9+float3(.23,.52,.37),lod+.43)).g;
    cloud+=(fringe-.5)*.36;
    // A denser rolling deck, isolated sunlit turrets, and a detached
    // ribbon layer drifting across the space between the flying islands.
    float tower=smoothstep(.51,.84,n.r+.16*(curls.y-.5));
    cloud+=tower*smoothstep(144,201,p.y)*.46;
    float deck=saturate((cloud-.413)*1.96)*smoothstep(70,96,p.y)*(1-smoothstep(181,240,p.y));
    float wisps=saturate((curls.x+.5*n.g+.29*fringe-1.005)*3.7);
    float shelf=1-smoothstep(1,14,abs(p.y-184-27*(n.g-.5)));
    float opacity=max(deck,wisps*shelf*.26);
    UNITY_BRANCH if(_RainSky.y>0){
        float gap=1-smoothstep(_RainSky.w-80,_RainSky.w+29,shoreRadius(p));
        opacity*=1-.994*_RainSky.y*gap;
    }
    return opacity;
 }
 float4 strata(v2f_img i):SV_Target{
    float2 uv=viewUV(i.uv);
    float3 ray=direction(uv);
    float endDepth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv))*length(ray);
    ray=normalize(ray);
    float y=abs(ray.y)<.0001?.0001:ray.y;
    float2 section=(float2(70,240)-_Eye.y)/y;
    float start=max(3,min(section.x,section.y));
    float end=min(min(825,endDepth),max(section.x,section.y));
    if(end<=start)return 0;
    float3 color=0;
    float remain=1;
    float stepSize=max(2.4,(end-start)*.0228);
    float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584))));
    float d=start+stepSize*(.33+.32*jitter);
    float gleam=pow(saturate(dot(ray,Morning)),9);
    float3 horizon=ClearAir(ray);
    [loop] for(int k=0;k<45;k++){
        if(d>end || remain<.012)break;
        float3 p=_Eye+d*ray;
        float lod=saturate((d-80)*.0019);
        float body=density(p,lod);
        if(body>.002){
            float thin=density(p+Morning*11,lod);
            float thick=density(p+Morning*32,lod+.33);
            float sun=exp(-1.72*thin-1.64*thick);
            float high=smoothstep(83,163,p.y);
            float3 shade=lerp(float3(.109,.204,.46),float3(.396,.559,.825),.29+.71*high);
            float silver=saturate(.34+(body-thin)*.9);
            float3 lit=lerp(shade,float3(1.02,.975,.917),saturate(sun*.89+silver*.21));
            lit+=float3(.11,.058,.019)*silver*high*(1-body);
            lit+=float3(1,.61,.29)*gleam*(.04+.213*sun);
            lit=lerp(lit,horizon,smoothstep(137,795,d)*.84);
            UNITY_BRANCH if(_RainSky.y>0){
                float rim=1-smoothstep(0,68,abs(shoreRadius(p)-_RainSky.w));
                lit+=float3(.78,.53,.24)*rim*_RainSky.y*(.52+.48*silver);
            }
            float opacity=1-exp(-body*stepSize*.104*smoothstep(4,22,d));
            color+=lit*opacity*remain;
            remain*=1-opacity;
        }
        d+=stepSize;
    }
    return float4(color,1-remain);
 }
 float4 compose(v2f_img i):SV_Target{
    float2 uv=viewUV(i.uv);
    float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
    float4 base=tex2D(_MainTex,i.uv),fog=tex2D(_Mist,i.uv);
    float3 ray=normalize(direction(uv));
    // Let the valley renderer own the sky and terrain below cloud base.
    // Earlier double extinction erased the next island on a climb.
    float high=smoothstep(65,122,_Eye.y);
    float3 c=lerp(base.rgb,ClearAir(ray),high*smoothstep(254,726,z)*(1-.97*_RainSky.y));
    // At the high cut the ordinary distance fog hides most of the shores.
    // Recover the land silhouette from the actual depth buffer, never a decal.
    UNITY_BRANCH if(_RainSky.y>0 && _Eye.y>450){
        float3 world=_Eye+z*direction(uv);
        float visible=(1-smoothstep(48,104,world.y))*smoothstep(-102,-32,world.y);
        float2 x=world.xz;
        float v=sin(x.x*.076+x.y*.057)+.62*cos(x.y*.143-x.x*.03);
        float3 grove=lerp(float3(.044,.178,.204),float3(.28,.54,.427),saturate((world.y+2*v+4)*.047));
        float edge=1-smoothstep(0,6,abs(world.y+3+v));
        c=lerp(c,grove+.28*edge*float3(.41,.91,1),.75*visible*_RainSky.y);
    }
    float2 az=ray.xz/max(.01,length(ray.xz));
    float haze=pow(saturate(dot(ray,Morning)),8);
    float shaft=dot(az,float2(.914,-.408))/(.46+abs(ray.y-.233));
    float lines=.5+.27*sin(shaft*61)+.12*sin(shaft*156)+.09*cos(shaft*239);
    c=c*(1-fog.a)+fog.rgb;
    c+=float3(1,.82,.47)*haze*lines*.044*smoothstep(50,162,z)*(1-.48*fog.a);
    float curtain=smoothstep(3,24,z);
    float day=_RainSky.z;
    float3 blueHour=c*float3(.14,.235,.46)+float3(.012,.035,.102);
    c=lerp(c,blueHour,_RainSky.x*lerp(.12,.94,curtain));
    c=lerp(c,c*float3(1.05,.91,.82)+float3(.16,.081,.037),day*curtain);
    float gate=lerp(smoothstep(4,15,z),1,saturate(day+_RainSky.x));
    return float4(lerp(base.rgb,c,_Weight*gate),base.a);
 }
 ENDCG
 Pass {
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert_img
    #pragma fragment strata
    ENDCG
 }
 Pass {
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert_img
    #pragma fragment compose
    ENDCG
 }
 } }
