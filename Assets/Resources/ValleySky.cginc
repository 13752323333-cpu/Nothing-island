#ifndef KONGLING_VALLEY_SKY
#define KONGLING_VALLEY_SKY
 #include "UpperSky.cginc"
 float _Dusk,_Woods,_GroveMix,_WaterView;
 float4 _VillageLight;
 float3 _GroveFog;
 float SkyHash(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 float CloudLayer(float2 v){
    float2 p=floor(v),f=frac(v);
    f=f*f*(3-2*f);
    return lerp(lerp(SkyHash(p),SkyHash(p+float2(1,0)),f.x),
                lerp(SkyHash(p+float2(0,1)),SkyHash(p+1),f.x),f.y);
 }
 // Below the continuous upper cloud deck, two strata drift at different
 // speeds. Intersect a fixed world height so the banks have real parallax.
 float3 Valley(float3 n){
    float3 eye=_WorldSpaceCameraPos;
    float2 slope=n.xz/max(.08,-n.y);
    float2 nearBank=(eye.xz+slope*max(0,eye.y+43))*.010+_Time.y*float2(.004,.001);
    float2 deep=(eye.xz+slope*max(0,eye.y+124))*.006+_Time.y*float2(.0015,-.0009);
    float vapor=.55*CloudLayer(deep)+.27*CloudLayer(deep*2.35)+.18*CloudLayer(deep*5.2);
    float2 curl=nearBank+float2(.55,.39)*CloudLayer(nearBank*1.7);
    float shelf=.52*CloudLayer(curl)+.25*CloudLayer(curl*2.13)+.15*CloudLayer(curl*5.12)+.08*CloudLayer(curl*11.37);
    float edge=saturate((shelf-CloudLayer(curl+_IslandSun.xz*.17))*3+.16);
    float3 blue=lerp(float3(.074,.238,.33),float3(.35,.611,.689),smoothstep(.21,.84,vapor));
    float3 bank=lerp(float3(.236,.495,.59),float3(.67,.822,.828),smoothstep(.48,.86,shelf));
    bank+=edge*_IslandLight*.24;
    return lerp(blue,bank,smoothstep(.39,.68,shelf)) + float3(.068,.008,.028)*_Dusk;
 }
 // Intersect a curved cloud shell. Unlike a plane, this has finite
 // horizontal reach even when the camera points along the horizon.
 float _SkyClock,_OpenSky,_RainOvercast;
 float2 CloudFoot(float3 n,float height){
    float h=max(2.,height-_WorldSpaceCameraPos.y);
    float b=650.*n.y;
    float wh=h*(1300.+h);
    float reach=wh/(sqrt(b*b+wh)+b);
    return _WorldSpaceCameraPos.xz+n.xz*reach;
 }
 sampler3D _LowSkyDensity;
 float _HasLowSkyDensity;
 // Approximate the curved rain deck as a short chord through two shells.
 // The broad/fine channels are the 3D weather volume used above the islands.
 // Return accumulated opacity and sunlit energy (already premultiplied).
 float2 LowCloudBody(float3 n,float storm){
    float2 drift=_SkyClock*float2(.55,.18);
    float2x2 rot=float2x2(.8,-.6,.6,.8);
    float2 lo=mul(rot,CloudFoot(n,83.)+drift);
    float2 hi=mul(rot,CloudFoot(n,129.)+drift);
    float3 start=float3(lo.x,73.,lo.y)/334.;
    float3 stride=float3(hi.x-lo.x,46.,hi.y-lo.y)/334.;
    float2 sun=mul(rot,_IslandSun.xz);
    float3 lamp=float3(sun.x,_IslandSun.y,sun.y)*.043;
    float scale=lerp(1.24,.91,saturate(n.y));
    // One layer of wind-sheared fringe, sampled at the mid surface. Its
    // slower drift breaks up the edges without a fourth fetch at every step.
    float3 fine=(start+.51*stride)*8.35+float3(.26,_SkyClock*.0011,.82);
    float2 grain=tex3Dlod(_LowSkyDensity,float4(fine,.15)).rg;
    float erosion=dot(grain-.5,float2(.078,.04));
    float2 accum=0;
    [loop] for(int i=0;i<8;i++){
        float t=(i+.5)*.125;
        float3 at=start+t*stride;
        float2 cloud=tex3Dlod(_LowSkyDensity,float4(at,0)).rg;
        float2 edge=tex3Dlod(_LowSkyDensity,float4(at.zxy*3.673+float3(.4,.1,.34),0)).rg;
        float shape=dot(cloud,float2(.627,.191))+dot(edge,float2(.122,.06))+erosion;
        float profile=(t-.44)*(t-.44)*.67;
        float density=saturate((shape-.527+.109*storm-profile)*8.92);
        float2 lit=tex3Dlod(_LowSkyDensity,float4(at+lamp,0)).rg;
        float shadow=dot(lit,float2(.80,.20));
        float glow=saturate(.71+.22*t-1.97*(shadow-.42)+.78*(shape-shadow)
                            +.37*(edge.r-.5)+1.23*erosion-.155*density);
        float alpha=(1.-accum.x)*density*scale*.69;
        accum+=alpha*float2(1.,glow);
        if(accum.x>.99)break;
    }
    return accum;
 }
 // Stereographic projection keeps billows round even on the horizon.
 // This branch also works before the 3D weather texture is available.
 float2 ThinCloudBody(float3 n,float storm){
    float2 axis=normalize(_IslandSun.xz+float2(.001,0));
    float2x2 turn=float2x2(.8,-.6,.6,.8);
    float2 p=n.xz*(6.48/(1.+max(0.,n.y)))+_WorldSpaceCameraPos.xz*.013;
    p+=_SkyClock*float2(.008,.0027);
    float2 bend=float2(CloudLayer(p*1.17),CloudLayer(p*1.17+29.75))-.5;
    p+=.43*bend;
    float2 q=mul(turn,p)*2.25+5.7;
    float2 r=mul(turn,q)*2.13+.64*bend;
    float2 s=mul(turn,r)*2.17;
    float broad=CloudLayer(p),billow=CloudLayer(q),tuft=CloudLayer(r);
    float lace=CloudLayer(s+tuft*.57);
    float grain=CloudLayer(mul(turn,s)*2.36+_SkyClock*.013);
    float f=.394*broad+.252*billow+.169*tuft+.111*lace+.074*grain;
    float cover=smoothstep(.443-.083*storm,.593-.061*storm,f);
    float ahead=.394*CloudLayer(p+.185*axis)+.252*CloudLayer(q+.41*mul(turn,axis));
    float face=saturate(.61+1.9*(.394*broad+.252*billow-ahead)+.42*(tuft-.5)
                        +.26*(lace-.5)+.14*(grain-.5)-1.34*(f-.473));
    return float2(cover,face*cover);
 }
 float3 Overhead(float3 sky,float3 n,float weight,out float2 body){
    float storm=_RainOvercast;
    float sun=saturate(dot(n,_IslandSun));
    UNITY_BRANCH if(_HasLowSkyDensity>.5)body=LowCloudBody(n,storm);
    else body=ThinCloudBody(n,storm);
    float face=smoothstep(.015,.966,body.y/max(.001,body.x));
    float silver=pow(sun,8)*(1.-body.x);
    float3 shade=lerp(float3(.576,.665,.76),float3(.483,.511,.629),_Dusk);
    float3 light=lerp(float3(1.,.976,.918),float3(1.,.79,.61),_Dusk);
    float birch=saturate(1.-abs(_IslandNumber-1.))*_IslandPresence;
    light=lerp(light,float3(1.,.87,.707),birch*.45);
    if(_IslandNumber==3)light=lerp(light,float3(1.,.833,.862),_IslandPresence*.55);
    if(_IslandNumber==6)shade=lerp(shade,float3(.52,.78,.83),_IslandPresence*.78);
    shade=lerp(shade,float3(.302,.418,.536),storm*.88);
    light=lerp(light,float3(.878,.928,.952)+_VillageLight.y*float3(.175,-.033,-.189),storm);
    float3 cloud=lerp(shade,light,face);
    cloud+=_IslandLight*(.075*face+.33*silver);
    cloud+=float3(.115,.105,.074)*(1.-body.x)*smoothstep(.42,.86,face);
    // Wind at the top of the deck moves the fine veil separately.
    float2 high=(CloudFoot(n,173.)+_SkyClock*float2(.27,.48))*.0083;
    float vapor=.67*CloudLayer(high)+.33*CloudLayer(float2(high.x+high.y,high.x-high.y)*1.62);
    float haze=smoothstep(.30,.77,vapor);
    float3 veil=lerp(sky,lerp(shade,light,.69),haze*(.30+storm*.31)*weight);
    cloud=lerp(cloud,_IslandMist+.081*_IslandLight,.57*(1.-smoothstep(.05,.474,n.y)));
    body*=weight;
    return lerp(veil,cloud,saturate(body.x*(.99-.25*pow(sun,145))));
 }
 float3 ValleySky(float3 n){
   float t=saturate(n.y*1.66);
   float3 col=lerp(lerp(float3(.854,.803,.692),float3(.296,.533,.637),pow(t,.6)),
      lerp(float3(1,.73,.54),float3(.333,.359,.729),pow(t,.75)),_Dusk);
   col=lerp(col,float3(.475,.625,.66),saturate(-n.y*2));
   float s=distance(n,_IslandSun);
   col+=float3(1,.814,.427)*(.66*(1-smoothstep(.046,.051,s))+.24*exp(-s*4.6)+.22*exp(-s*14));
   // Sun and horizon are direction-only.
   float3 horizon=lerp(float3(.16,.42,.48),_GroveFog*float3(.94,1.02,1.04),_GroveMix);
   float3 forestSky=lerp(horizon,float3(.20,.60,.61),smoothstep(.0,.72,n.y));
   float sunlight=saturate(dot(n,_IslandSun));
   forestSky+=float3(.60,.49,.24)*pow(sunlight,9);
   float3 daylight=lerp(float3(.85,.875,.86),float3(.42,.65,.84),pow(saturate(n.y),.54));
   daylight+=float3(.44,.35,.25)*pow(sunlight,22);
   float3 sky=lerp(col,lerp(forestSky,daylight,_GroveMix),_Woods);
   float weight=(1-smoothstep(-.42,-.045,n.y))*(1-_IslandPresence)*smoothstep(-17,11,_WorldSpaceCameraPos.y);
   if(weight>.0001)sky=lerp(sky,Valley(n),weight);
   float3 ceiling=lerp(_IslandMist,_IslandSky,smoothstep(-.03,.62,n.y));
   float disk=distance(n,_IslandSun);
   float horizonBand=pow(1-saturate(abs(n.y)),6);
   ceiling+=_IslandLight*exp(-4.8*disk)*.154+float3(.012,.019,.021)*horizonBand;
   if(_IslandNumber==5){
       float stars=frac(sin(dot(floor(n.xz*307),float2(17.17,73.19)))*12471.424);
       ceiling+=float3(.78,.88,1)*(.78*(1-smoothstep(.059,.061,disk))+.27*exp(-disk*7));
       ceiling+=smoothstep(.9981,1,stars)*smoothstep(.24,.8,n.y)*.32;
   }else if(_IslandNumber==1||_IslandNumber==4){
       ceiling+=_IslandLight*(.61*(1-smoothstep(.044,.047,disk))+.24*exp(-disk*4.5));
   }
   // Fade to a luminous, cooler horizon above the downs. The sun,
   // cloud relief and shadow bands share the island's key direction.
   float daylightField=_OpenSky*(1-step(4.5,_IslandNumber));
   float corona=pow(sunlight,10);
   float3 pearl=lerp(_IslandMist,float3(1.04,1.06,.95),.55*(1-_Dusk)*(1-step(4.5,_IslandNumber)));
   if(_IslandNumber==1)pearl=lerp(float3(.924,.84,.68),float3(.96,.63,.406),_Dusk);
   if(_IslandNumber==3)pearl=float3(1.04,.76,.87)-_Dusk*float3(.06,.17,.1);
   pearl=lerp(pearl,_IslandMist+_IslandLight*.085,_RainOvercast*.95);
   float3 clear=lerp(pearl,_IslandSky,pow(saturate(n.y*1.83),.52));
   clear+=float3(1,.79,.43)*(1.-.68*_RainOvercast)*(.31*corona+.4*pow(sunlight,78)
        +.76*(1-smoothstep(.036,.043,disk)));
   ceiling=lerp(ceiling,clear,daylightField);
   if(_IslandNumber==6)
       ceiling=lerp(float3(.79,1.04,.97),_IslandSky,pow(saturate(n.y*1.63),.61))
           +float3(.96,.97,.73)*(.7*(1-smoothstep(.05,.054,disk))+.38*corona);
   sky=lerp(sky,ceiling,_IslandPresence);
   sky=lerp(sky,ClearAir(n),smoothstep(50,111,_WorldSpaceCameraPos.y)*(1-_IslandPresence));
   float above=smoothstep(.018,.25,n.y)*(1-smoothstep(25,76,_WorldSpaceCameraPos.y));
   above*=saturate(1-.87*_IslandPresence+.82*daylightField+.78*(_IslandNumber==6?_IslandPresence:0)+.54*_RainOvercast)*(1-_WaterView);
   float2 cloudBody=0;
   UNITY_BRANCH if(above>.001)sky=Overhead(sky,n,above,cloudBody);
   // Honey-coloured edges on the high clouds, stronger while facing the sun.
   float warm=daylightField*(.67+.6*_Dusk)*(1.-.78*_RainOvercast);
   sky+=warm*float3(1.,.67,.27)*(.28*pow(sunlight,18)+.45*pow(sunlight,135));
   sky+=daylightField*float3(.112,.105,.088)*smoothstep(.64,.95,sky.r);
   // Two atmospheric ridgelines beyond the playable archipelago. Sample
   // the view circle directly so the panorama has no longitudinal seam.
   UNITY_BRANCH if(_OpenSky>.001 && n.y<.35){
       float2 arc=n.xz*3.6+_WorldSpaceCameraPos.xz*.00045;
       float2 r=arc+float2(1.83,7.39);
       float crag=.51*CloudLayer(arc)+.25*CloudLayer(arc*2.21)+.14*CloudLayer(arc*6.4)+.1*CloudLayer(arc*18.1);
       float ridge=.57*CloudLayer(r*1.31)+.31*CloudLayer(r*4.3)+.12*CloudLayer(r*12.1);
       // Break up the skyline with dry-brush edges. Reduce contrast
       // down the slope where successive valleys fill with haze.
       float stroke=CloudLayer(arc*51.6+n.y*27.);
       float y=n.y+.0006*_WorldSpaceCameraPos.y+(stroke-.5)*.009;
       float farTop=.257*crag-.049;
       float nearTop=.167*ridge-.052;
       // The same view circle takes on a different cross section at
       // each coast. These ridges never replace navigable terrain.
       if(_IslandNumber==0){
           farTop=.386*crag-.05;
           nearTop=.19*ridge-.03;
       }else if(_IslandNumber==1){
           farTop=.028+.058*smoothstep(.22,.41,crag)+.081*smoothstep(.5,.61,crag);
           nearTop=.097*ridge-.016;
       }else if(_IslandNumber==3){
           farTop=.017+.186*smoothstep(.18,.8,CloudLayer(arc*.82))+.017*ridge;
           nearTop=.108*smoothstep(.19,.81,CloudLayer(r))+.019*crag-.01;
       }else if(_IslandNumber==5){
           farTop=.011+.231*pow(crag,2.6);
           nearTop=.088*ridge-.024;
       }
       float farBand=smoothstep(-.003,.003,farTop-y);
       float nearBand=smoothstep(-.002,.002,nearTop-y);
       float amount=_OpenSky*smoothstep(-.12,.04,y)*(1-.54*corona);
       float3 ink=lerp(_IslandMist*float3(.61,.76,.89),_IslandSky,.31);
       float slope=CloudLayer(arc*9.+n.y*26.*float2(.93,-.66));
       float wash=saturate(.67+.17*slope+.13*stroke-.68*smoothstep(-.04,.097,y));
       float3 distant=lerp(ink,pearl,.39+.44*wash);
       float3 close=lerp(ink,pearl,.08+.47*wash);
       if(_IslandNumber==0){
           float rock=CloudLayer(arc*4.+y*float2(15.,-6.));
           float ledge=.51*rock+.31*slope+.18*stroke;
           float snow=smoothstep(.171,.191,y+.112*(ledge-.39)+.008*stroke);
           float3 cap=lerp(float3(.54,.713,.82),float3(.925,.979,1.),smoothstep(.43,.57,ledge));
           distant=lerp(distant,cap,snow*.92);
       }
       if(_IslandNumber==1)close=lerp(close,float3(.55,.403,.298),.31*(1.-_RainOvercast));
       if(_IslandNumber==3)close=lerp(close,float3(.421,.29,.617),.52);
       sky=lerp(sky,distant,amount*farBand);
       sky=lerp(sky,close,amount*nearBand);
   }
   UNITY_BRANCH if(_VillageLight.x>.001){
       float2 uv=n.xz/(1.08+max(0.,n.y))*122.;
       float star=SkyHash(floor(uv));
       float spark=smoothstep(.971,.998,star)*(1.-smoothstep(.012,.136,length(frac(uv)-.5)));
       spark*=smoothstep(.05,.38,n.y)*(.77+.23*sin(_Time.y*1.8+star*1562.));
       float t=_VillageLight.w;
       float3 moon=normalize(float3(sin(t),.69-.42*abs(t),cos(t)));
       float r=distance(n,moon);
       float3 blue=lerp(float3(.13,.23,.34),float3(.034,.062,.157),smoothstep(-.1,.68,n.y));
       blue+=float3(.72,.87,1.)*(.68*spark+.32*exp(-9.*r));
       blue+=float3(1.,.92,.74)*(1.-smoothstep(.041,.044,r));
       // Keep the same silhouettes through dusk. Stars and the moon show
       // through gaps, with a cool rim where moonlight crosses thin vapour.
       float3 darkCloud=float3(.071,.128,.192)*cloudBody.x+float3(.12,.156,.197)*cloudBody.y;
       darkCloud+=float3(.28,.37,.49)*cloudBody.x*(1.-.71*cloudBody.x)*exp(-5.*r);
       blue=blue*(1.-cloudBody.x)+darkCloud;
       sky=lerp(sky,blue,_VillageLight.x*smoothstep(-.21,.038,n.y));
   }
   // Two soft curtains ripple across the sky of the moonlit island.
   // This pass samples only the visible sky above the horizon.
   UNITY_BRANCH if(_IslandNumber==5 && n.y>.03 && _WaterView<.99){
       float2 q=n.xz/max(.1,length(n.xz));
       float sweep=CloudLayer(q*2.2+_SkyClock*.009);
       float fold=CloudLayer(q*7.6-_SkyClock*.018);
       float ribbon=n.y-.093-.206*sweep-.082*fold;
       float stripe=CloudLayer(q*68.+_SkyClock*.029);
       float lower=smoothstep(-.02,.012,ribbon)*exp(-max(0.,ribbon)*13.);
       float upper=smoothstep(.08,.14,ribbon)*exp(-max(0.,ribbon-.12)*8.);
       float3 veil=lower*float3(.025,.56,.57)+upper*float3(.275,.146,.49);
       sky+=veil*(.38+.45*fold+.39*stripe)*_IslandPresence*(1-_WaterView)*smoothstep(.03,.11,n.y);
   }
   return sky;
 }
#endif
