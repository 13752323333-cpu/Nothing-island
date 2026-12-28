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
 // A broad bank at the base of the high deck. Only sky pixels pay for
 // this projection. Its fixed height gives parallax between the islands.
 float _SkyClock,_OpenSky;
 float3 Overhead(float3 sky,float3 n,float weight){
    float2 wind=float2(1.32,.39)*_SkyClock;
    float2 hit=_WorldSpaceCameraPos.xz+n.xz*((109-_WorldSpaceCameraPos.y)/max(.054,n.y));
    float2 p=(hit+wind)/108;
    float2 bend=float2(CloudLayer(p*1.76),CloudLayer(p*1.76+21.31))-.5;
    p+=.44*bend;
    float2 axis=normalize(_IslandSun.xz+float2(.001,0));
    float base=CloudLayer(p);
    float top=CloudLayer(p*2.34+5.7);
    float billows=CloudLayer(p*5.3+.82*bend);
    float small=CloudLayer(p*12.9+top);
    float edge=CloudLayer(p*28.3+billows);
    float f=.51*base+.24*top+.147*billows+.068*small+.035*edge;
    float ahead=.51*CloudLayer(p+.13*axis)+.24*CloudLayer(p*2.34+5.7+.28*axis);
    float sun=saturate(dot(n,_IslandSun));
    float rim=saturate((.51*base+.24*top-ahead)*6+.2);
    float cover=smoothstep(.426,.566,f);
    float3 shade=lerp(float3(.583,.659,.705),float3(.653,.534,.596),_Dusk);
    float3 light=lerp(float3(.962,.911,.811),float3(.983,.756,.631),_Dusk);
    float3 cloud=lerp(shade,light,saturate(.35+rim*.61+.56*(billows-.5)+.33*(small-.5)-1.3*(f-.52)));
    cloud+=light*(.18+.71*pow(sun,12))*(1-cover)*(.46+rim);
    return lerp(sky,cloud,weight*cover*(.94-.42*pow(sun,160)));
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
   float3 pearl=lerp(_IslandMist,float3(1.04,1.06,.95),.67*(1-_Dusk)*(1-step(4.5,_IslandNumber)));
   float3 clear=lerp(pearl,_IslandSky,pow(saturate(n.y*1.83),.52));
   clear+=float3(1,.79,.43)*(.31*corona+.4*pow(sunlight,78)
        +.76*(1-smoothstep(.036,.043,disk)));
   ceiling=lerp(ceiling,clear,daylightField);
   sky=lerp(sky,ceiling,_IslandPresence);
   sky=lerp(sky,ClearAir(n),smoothstep(50,111,_WorldSpaceCameraPos.y)*(1-_IslandPresence));
   float above=smoothstep(.036,.17,n.y)*(1-smoothstep(25,76,_WorldSpaceCameraPos.y));
   above*=(1-.87*_IslandPresence+.82*daylightField)*(1-_WaterView);
   UNITY_BRANCH if(above>.001)sky=Overhead(sky,n,above);
   // Honey-coloured edges on the high clouds, stronger while facing the sun.
   float warm=daylightField*(.67+.6*_Dusk);
   sky+=warm*float3(1.,.67,.27)*(.28*pow(sunlight,18)+.45*pow(sunlight,135));
   sky+=daylightField*float3(.112,.105,.088)*smoothstep(.64,.95,sky.r);
   // Two atmospheric ridgelines beyond the playable archipelago. Sample
   // the view circle directly so the panorama has no longitudinal seam.
   UNITY_BRANCH if(_OpenSky>.001 && n.y<.26){
       float2 arc=n.xz*3.6+_WorldSpaceCameraPos.xz*.00045;
       float2 r=arc+float2(1.83,7.39);
       float crag=.51*CloudLayer(arc)+.25*CloudLayer(arc*2.21)+.14*CloudLayer(arc*6.4)+.1*CloudLayer(arc*18.1);
       float ridge=.57*CloudLayer(r*1.31)+.31*CloudLayer(r*4.3)+.12*CloudLayer(r*12.1);
       // Break up the skyline with dry-brush edges. Reduce contrast
       // down the slope where successive valleys fill with haze.
       float stroke=CloudLayer(arc*51.6+n.y*27.);
       float y=n.y+.0006*_WorldSpaceCameraPos.y+(stroke-.5)*.009;
       float farBand=smoothstep(-.003,.003,.257*crag-.049-y);
       float nearBand=smoothstep(-.002,.002,.167*ridge-.052-y);
       float amount=_OpenSky*smoothstep(-.12,.04,y)*(1-.54*corona);
       float3 ink=lerp(_IslandMist*float3(.61,.76,.89),_IslandSky,.31);
       float slope=CloudLayer(arc*9.+n.y*26.*float2(.93,-.66));
       float wash=saturate(.67+.17*slope+.13*stroke-.68*smoothstep(-.04,.097,y));
       float3 distant=lerp(ink,pearl,.39+.44*wash);
       float3 close=lerp(ink,pearl,.08+.47*wash);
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
       sky=lerp(sky,blue,_VillageLight.x*smoothstep(-.21,.038,n.y));
   }
   return sky;
 }
#endif
