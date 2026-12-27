Shader "Kongling/CloudSea" {
 Properties { _MainTex ("View", 2D)="white" {} }
 SubShader { Cull Off ZTest Always ZWrite Off
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "UpperSky.cginc"
 sampler2D _MainTex,_Mist;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 sampler3D _Density;
 float4 _MainTex_TexelSize,_Mist_TexelSize;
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
 // A broken cloud sea below the keel of every island. This volume has
 // its own depth interval; low islands, vessels and falling water occlude it.
 float lowerBank(float3 p,float lod){
    float3 w=(p+float3(.98,0,.36)*_CloudClock)/float3(768,435,768);
    float2 n=tex3Dlod(_Density,float4(w,lod)).rg;
    float2 wisp=tex3Dlod(_Density,float4(w.zxy*3.+float3(.14,.37,.02),.19+lod)).rg;
    float rag=tex3Dlod(_Density,float4(w*8.0+float3(.21,.32,.44),.53+lod)).g;
    float top=-117+153*(n.x-.41)+56*(n.y-.44)+28*(wisp.x-.35)+24*(wisp.y-.43)+16*(rag-.48);
    return smoothstep(-203,-136,p.y)*(1-smoothstep(-15,8,p.y-min(-46.,top)));
 }
 float4 strata(v2f_img i):SV_Target{
    float2 uv=viewUV(i.uv);
    float3 ray=direction(uv);
    float endDepth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv))*length(ray);
    ray=normalize(ray);
    float y=abs(ray.y)<.0001?.0001:ray.y;
    float2 section=(float2(70,240)-_Eye.y)/y;
    float start=max(3,min(section.x,section.y));
    bool skyShot=_RainSky.y>0 && _Eye.y>650;
    // Use the distant deck only when the camera cuts to the seven shores.
    // A ceiling of 825 m left the entire bank closer to sea level invisible.
    float end=min(min(skyShot?2360.:825.,endDepth),max(section.x,section.y));
    if(end<=start && (ray.y>=-.065 || _Eye.y>=204))return 0;
    float3 color=0;
    float remain=1;
    float stepSize=max(2.4,(end-start)*.0228);
    float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584))));
    // At a grazing angle a uniform step can skip the bright crest
    // entirely. Redistribute the same samples towards the near face,
    // keeping the last step and the ending's reveal distance intact.
    float curve=.71*smoothstep(106.,187.,_Eye.y)*smoothstep(182.,623.,end-start)*(1.-_RainSky.y);
    float cursor=.17+.66*jitter;
    float gleam=pow(saturate(dot(ray,Morning)),9);
    float3 horizon=ClearAir(ray);
    // Travellers fly between the lower strands and the opaque overhead
    // bank. Keep a long sight line below that bank without flattening the
    // volume seen on the high circuit or opening the ending prematurely.
    float passage=smoothstep(37,71,_Eye.y)*(1-smoothstep(118,152,_Eye.y))*(1-_RainSky.y);
    [loop] for(int k=0;k<45;k++){
        float s=k+cursor;
        float d=start+stepSize*s*(1.-curve+curve*s/45.);
        if(d>end || remain<.012)break;
        float interval=stepSize*(1.-curve+curve*(2.*s/45.));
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
            lit=lerp(lit,horizon,smoothstep(137,795,d)*(skyShot?.262:.84));
            UNITY_BRANCH if(_RainSky.y>0){
                float rim=1-smoothstep(0,68,abs(shoreRadius(p)-_RainSky.w));
                lit+=float3(.78,.53,.24)*rim*_RainSky.y*(.52+.48*silver);
            }
            float low=1-smoothstep(116,148,p.y);
            float farHaze=smoothstep(105,426,d);
            float opening=passage*low;
            lit=lerp(lit,.84*horizon+float3(.12,.113,.108),opening*.58);
            float absorption=lerp(.104,.0011+.0072*farHaze,opening);
            float opacity=1-exp(-body*interval*absorption*smoothstep(4,22,d));
            color+=lit*opacity*remain;
            remain*=1-opacity;
        }

    }
    UNITY_BRANCH if(ray.y<-.065 && !skyShot && _Eye.y<204 && remain>.075){
        float from=max(0.,(-37-_Eye.y)/y);
        float until=min(min(1180.,endDepth),(-207-_Eye.y)/y);
        if(from<until){
            float stride=max(7.3,(until-from)/19.);
            float r=from+stride*(.32+.36*jitter);
            float opacity=smoothstep(.065,.285,-ray.y)*(1-smoothstep(161,204,_Eye.y))*(1-_RainSky.y);
            float3 layer=0.;
            float through=1.;
            [loop] for(int s=0;s<19;s++){
                if(r>until || through<.018)break;
                float3 sampleAt=_Eye+ray*r;
                float detail=saturate((r-302)*.0016);
                float densityHere=lowerBank(sampleAt,detail);
                if(densityHere>.001){
                    float lightPath=lowerBank(sampleAt+Morning*18+float3(0,6,0),detail+.19);
                    float light=exp(-1.43*lightPath-.86*densityHere);
                    float rim=saturate(.37+.62*(densityHere-lightPath));
                    float h=smoothstep(-147,-67,sampleAt.y);
                    float3 dark=lerp(float3(.032,.158,.347),float3(.172,.445,.683),h);
                    float3 lit=lerp(dark,float3(1.,.967,.878),saturate(.07+.84*light+.28*rim));
                    lit=lerp(lit,horizon,.20+.69*smoothstep(381,1129,r));
                    float a=1-exp(-.067*stride*densityHere);
                    layer+=through*a*lit;
                    through*=1-a;
                }
                r+=stride;
            }
            color+=remain*layer*opacity;
            remain*=1-(1-through)*opacity;
        }
    }
    return float4(color,1-remain);
 }
 float4 compose(v2f_img i):SV_Target{
    float2 uv=viewUV(i.uv);
    float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
    float4 base=tex2D(_MainTex,i.uv),fog=tex2D(_Mist,i.uv);
    // A compact tent in the half-size cloud buffer breaks up the
    // stipple without filtering the depth-tested silhouettes.
    float2 tap=_Mist_TexelSize.xy*.704;
    float4 haze4=tex2D(_Mist,i.uv-tap)+tex2D(_Mist,i.uv+tap)
                +tex2D(_Mist,i.uv-float2(tap.x,-tap.y))+tex2D(_Mist,i.uv+float2(tap.x,-tap.y));
    fog=lerp(fog,.25*haze4,.76*smoothstep(.014,.19,fog.a)*smoothstep(32.,107.,z));
    float3 ray=normalize(direction(uv));
    // Let the valley renderer own the sky and terrain below cloud base.
    // Earlier double extinction erased the next island on a climb.
    float high=smoothstep(65,122,_Eye.y);
    float3 c=lerp(base.rgb,ClearAir(ray),high*smoothstep(319,786,z)*(1-.97*_RainSky.y));
    // At the high cut the ordinary distance fog hides most of the shores.
    // Recover the land silhouette from the actual depth buffer, never a decal.
    UNITY_BRANCH if(_RainSky.y>0 && _Eye.y>450){
        float3 world=_Eye+z*direction(uv);
        float visible=(1-smoothstep(48,104,world.y))*smoothstep(-102,-32,world.y);
        float2 x=world.xz;
        float v=sin(x.x*.076+x.y*.057)+.62*cos(x.y*.143-x.x*.03);
        float2 grain=tex3Dlod(_Density,float4(world.xzz*float3(.003,.005,.001),0)).rg;
        float3 grove=lerp(float3(.026,.141,.184),float3(.174,.531,.387),saturate((world.y+3*v+6)*.038));
        grove+=float3(.073,.109,.083)*(grain.y-.52);
        float edge=1-smoothstep(0,7,abs(world.y+3+v));
        // Look into a second, much lower bank through openings in the high
        // cloud. It moves in world space and cannot paint over island depth.
        float3 bank=_Eye+ray*((-133-_Eye.y)/min(-.004,ray.y));
        float3 drift=(bank+float3(2.4,0,.72)*_CloudClock)/1267;
        float2 tuft=tex3Dlod(_Density,float4(drift,.7)).rg;
        float2 veil=tex3Dlod(_Density,float4(drift.zyx*2.39,.5)).rg;
        float lo=tuft.x+.41*tuft.y+.29*veil.x+.12*veil.y;
        float sun=tex3Dlod(_Density,float4(drift+Morning*.024,.4)).r;
        float3 blue=lerp(float3(.018,.092,.211),float3(.099,.29,.493),saturate(lo*.83-.263));
        float3 white=lerp(float3(.248,.465,.656),float3(.942,.797,.614),saturate(.39+3.7*(tuft.x-sun)));
        float3 low=lerp(blue,white,smoothstep(.761,1.199,lo));
        float behind=1-smoothstep(-153,-73,world.y);
        c=lerp(c,low,behind);
        c=lerp(c,grove+.24*edge*float3(.41,.91,1),.87*visible*_RainSky.y);
    }
    float2 az=ray.xz/max(.01,length(ray.xz));
    float haze=pow(saturate(dot(ray,Morning)),8);
    float shaft=dot(az,float2(.914,-.408))/(.46+abs(ray.y-.233));
    float lines=.5+.27*sin(shaft*61)+.12*sin(shaft*156)+.09*cos(shaft*239);
    c=c*(1-fog.a)+fog.rgb;
    c+=float3(1,.82,.47)*haze*lines*.044*smoothstep(50,162,z)*(1-.48*fog.a);
    // A cooler ink wash in the shade and a peach half-light over
    // the horizon let pale travellers stand clear of the cloud bank.
    float paper=smoothstep(36.,92.,_Eye.y)*(1.-saturate(_RainSky.x+_RainSky.y+_RainSky.z));
    float amount=paper*smoothstep(36.,302.,z);
    float3 glaze=lerp(float3(.711,.775,.81),float3(.985,.853,.721),haze);
    float luma=dot(c,float3(.25,.66,.09));
    float3 cloud=lerp(c,c*glaze,.65)+float3(.022,.028,.028);
    float seaBand=1.-smoothstep(.03,.38,abs(ray.y+.024));
    float3 inner=lerp(float3(.449,.524,.548),float3(.741,.492,.339),haze);
    cloud=lerp(cloud,inner,seaBand*(.39-.216*fog.a)*smoothstep(.283,.662,luma));
    cloud=lerp(cloud,cloud*float3(1.006,.988,.967)+float3(.097,.018,.016),fog.a*smoothstep(.619,.966,luma));
    // Thin distant strata continue beyond the march cutoff. Anchor
    // them in the view direction, drift with the same world wind, and
    // fade before either an island silhouette or the upper sun.
    float stream=seaBand*(1.-fog.a)*smoothstep(441.,756.,z)*paper;
    UNITY_BRANCH if(stream>.001){
        float3 bank=ray.xzy*float3(.54,.57,2.88)+_Eye.xzy*float3(.000152,.000152,.00119);
        bank+=float3(.000276,.000103,0.)*_CloudClock;
        float2 wide=tex3Dlod(_Density,float4(bank,.45)).rg;
        float2 thin=tex3Dlod(_Density,float4(bank*float3(2.35,2.35,3.2),.83)).rg;
        float path=.74*wide.r+.34*wide.g+.29*thin.r+.063*thin.g;
        float silk=smoothstep(.61,.92,path);
        float edge=smoothstep(.65,.83,path)*(1.-smoothstep(.86,1.04,path));
        float3 ivory=lerp(float3(.855,.718,.573),float3(1.,.764,.625),haze);
        cloud=lerp(cloud,lerp(ivory,inner,.38*edge),stream*(silk*.484+edge*.154));
    }
    c=lerp(c,cloud,amount);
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
