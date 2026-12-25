Shader "Kongling/Dawn" {
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "IslandAir.cginc"
 #include "UpperSky.cginc"
 float _Dusk,_Woods,_GroveMix,_WaterView,_HighView;
 float3 _GroveFog;
 struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 float4 frag(v2f i):SV_Target {
   float3 n=normalize(i.dir);float t=saturate(n.y*1.66);
   float3 col=lerp(lerp(float3(.98,.946,.835),float3(.176,.643,.866),pow(t,.6)),
      lerp(float3(1,.73,.54),float3(.333,.359,.729),pow(t,.75)),_Dusk);
   col=lerp(col,float3(.67,.839,.95),saturate(-n.y*2));
   float s=distance(n,normalize(float3(.42,.272,1)));
   col+=float3(1,.814,.427)*(.66*(1-smoothstep(.046,.051,s))+.24*exp(-s*4.6)+.22*exp(-s*14));
   // A direction-only sky. Translation must never drag scenery across the view.
   float3 horizon=lerp(float3(.16,.42,.48),_GroveFog*float3(.94,1.02,1.04),_GroveMix);
   float3 forestSky=lerp(horizon,float3(.20,.60,.61),smoothstep(.0,.72,n.y));
   float sunlight=saturate(dot(n,normalize(float3(.63,.72,.34))));
   forestSky+=float3(.60,.49,.24)*pow(sunlight,9);
   float3 daylight=lerp(float3(.85,.875,.86),float3(.42,.65,.84),pow(saturate(n.y),.54));
   daylight+=float3(.44,.35,.25)*pow(sunlight,22);
   float3 sky=lerp(col,lerp(forestSky,daylight,_GroveMix),_Woods);
   float3 sea=float3(.67,.84,.93)+float3(.11,.03,-.052)*_Dusk;
   sky=lerp(sky,sea,_HighView*(1-smoothstep(-.48,.12,n.y)));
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
   sky=lerp(sky,ceiling,_IslandPresence);
   sky=lerp(sky,ClearAir(n),smoothstep(50,111,_WorldSpaceCameraPos.y)*(1-_IslandPresence));
   return float4(lerp(sky,lerp(float3(.17,.65,.73),float3(.19,.373,.359),_GroveMix),_WaterView),1);
 }
 ENDCG
 } } }
