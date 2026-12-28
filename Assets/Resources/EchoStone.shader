Shader "Kongling/EchoStone" {
 Properties {
     _Fringe ("Near bank",Float)=0
     _Charge ("Charge",Float)=0
     _Listen ("Listen",Float)=0
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "VistaFade.cginc"
   float _Fringe;
   float4 _Cavern,_Glider,_ShoreGlow;
   float _EchoClock,_RiverHead,_Charge,_Listen;
   struct io {
       float4 pos:SV_POSITION;
       float3 world:TEXCOORD0;
       float3 n:TEXCOORD1;
       float4 paint:COLOR;
       float kind:TEXCOORD2;
   };
   io vert(appdata_full v){
       io o;
       float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
       if(abs(v.texcoord.x-7)<.1)w.y+=.069*sin(_EchoClock*1.55+w.z);
       o.pos=mul(UNITY_MATRIX_VP,float4(w,1));
       o.world=w;
       o.n=UnityObjectToWorldNormal(v.normal);
       o.paint=v.color;
       o.kind=v.texcoord.x;
       return o;
   }
   float hash(float2 p){
       float3 a=frac(float3(p.xyx)*.1031);
       a+=dot(a,a.yzx+33.33);
       return frac((a.x+a.y)*a.z);
   }
   float noise(float2 p){
       float2 i=floor(p),t=frac(p);t=t*t*(3.-2.*t);
       return lerp(lerp(hash(i),hash(i+float2(1,0)),t.x),
                   lerp(hash(i+float2(0,1)),hash(i+1.),t.x),t.y);
   }
   float4 frag(io i):SV_Target{
       float3 q=i.world-float3(_Cavern.x,0,_Cavern.y);
       float3 ray=_WorldSpaceCameraPos-i.world;
       float d=max(.01,length(ray));
       if(_Fringe>.5 && d<7.){
           // Non-structural banks can enter the space between the follow
           // camera and the glider. Keep the floor and outer shell opaque.
           float3 sight=_Glider.xyz+float3(0,1.13,0)-(_WorldSpaceCameraPos-float3(_Cavern.x,0,_Cavern.y));
           float at=dot(-ray,sight)/max(.001,dot(sight,sight));
           float gap=length(ray+saturate(at)*sight);
           float clear=smoothstep(.86,1.68,gap);
           clear=lerp(clear,1.,smoothstep(.94,1.16,at));
           float coverage=min(clear,smoothstep(1.25,2.57,d));
           clip(coverage-VistaNoise(i.pos.xy)-.00001);
       }
       float3 eye=ray/d;
       float3 n=normalize(i.n);
       if(dot(n,eye)<0)n=-n;
       float phase=.86*_Cavern.z;
       float violet=_Cavern.w;
       float center=(6.5*sin(.049*q.z+phase)+2.75*sin(.098*q.z-phase))*(1-2*violet);
       float lateral=q.x-center;
       float h=q.y-1.85*sin(q.z*.049+.78*_Cavern.z)-.68*cos(q.z*.087)-q.z*.021;
       float delta=abs(q.z-27-round((q.z-27)/42)*42);
       float opening=1-smoothstep(1,20,delta);
       float3 shaft=lerp(float3(.44,.93,.87),float3(.56,.69,1.),violet);
       float3 fog=lerp(float3(.086,.233,.269),float3(.152,.184,.336),violet);
       shaft=lerp(shaft,_ShoreGlow.rgb,.34);
       fog=lerp(fog,_ShoreGlow.rgb*.265,.3);
       float3 paint=i.paint.rgb;
       float2 uv=float2(q.x+.54*q.z,q.y-.71*q.z);
       float grain=noise(uv*.69);
       float fine=noise(uv*5.3);
       float r=noise(float2(q.y+.11*q.x+.5*grain,q.z*.03+grain*.1)*4.1);
       float warm=saturate(dot(n,normalize(float3(.45,.79,-.45))));
       float rim=pow(saturate(1-dot(n,eye)),3.);
       float band=abs(frac((q.y+.032*q.z+.13*grain+.027*fine)*1.16)-.5);
       float occlusion=saturate(.38+h*.285);
       float rough=.855+.115*r+.134*fine+.112*grain-.156*(1-smoothstep(.006,.037,band));
       float along=abs(lateral);
       float canopy=(1-smoothstep(.02,13,along))*opening;
       float3 col;
       if(i.kind<.5){
           col=paint*rough*(.33+.42*warm+.19*occlusion+.41*opening);
           col+=shaft*(.17*rim+.14*canopy+.071*occlusion*grain);
           float strata=.5+.5*cos(2.81*q.y+.75*noise(uv*.31)+q.x*.55+q.z*.16);
           col*=.83+.17*strata;
           col=lerp(col,col*shaft+.17*shaft,.3*smoothstep(.96,1.,strata)*smoothstep(.39,.7,grain));
           col*=.69+.31*smoothstep(-.61,.9,h);
           col+=.045*shaft*smoothstep(14,24,h);
       }else if(i.kind<1.5){
           float path=1-smoothstep(1.+.42*r,3.3+1.23*grain,along);
           float3 soil=lerp(paint*.56,float3(.41,.415,.436),path*.7);
           float glint=.5+.5*sin(3*q.x+4*noise(q.xz*.318)+.9*_EchoClock+1.1*q.z);
           float glimmer=pow(glint,9.)*smoothstep(2,7,along);
           col=soil*(.78+.32*warm+.28*opening)*(.72+.33*grain+.19*fine);
           // Water reflections climb the damp, broken edges of the path.
           float2 stone=q.xz*float2(.59,1.21);
           float atlas=noise(stone+.54*grain);
           float seam=1.-smoothstep(.009,.04+fwidth(atlas),abs(atlas-.55));
           float sheen=saturate(.25+.72*grain-.82*warm+.56*rim);
           col*=1.-.22*seam*smoothstep(1,4,along);
           col+=shaft*(.11*glimmer+.09*canopy+.22*sheen*atlas);
           col+=_ShoreGlow.rgb*.11*pow(atlas,5)*opening;
           col*=.85+.15*smoothstep(-.25,0,h);
           // Inlay the thread into the bed. It follows every triangle at a
           // grazing angle, without a floating ribbon or a line of dark posts.
           float stage=clamp(round((q.z-27.)/42.),0.,3.);
           float zed=q.z-(stage==3.?151.:27.+stage*42.);
           float zSide=zed+3.,zCenter=zed-6.;
           float sideX=6.9+.55*fmod(_Cavern.z,3.);
           float dist=stage==3.?length(float2(lateral,zed))*.68:
                min(length(float2(along-sideX,zSide)),length(float2(lateral,zCenter)));
           float pool=1.-smoothstep(.9,4.7,dist);
           float vein=.25*sin(.68*q.z)+.15*sin(1.33*q.z);
           float edge=abs(abs(lateral-vein)-(.19+.11*cos(1.47*q.z)));
           float ink=1.-smoothstep(.003,.069+fwidth(edge),edge);
           float route=smoothstep(-1.,.5,q.z)*(1.-smoothstep(-1.,2.,q.z-_RiverHead));
           float pulse=.5+.5*cos(q.z*1.47-3.8*_EchoClock);
           col+=shaft*route*ink*(.2+.41*pulse);
           col+=shaft*(.07+.14*pulse)*exp(-abs(lateral))*route;
           col+=float3(1.,.59,.22)*.225*pool;
           col*=1.-.66*(1.-smoothstep(.61,2.,dist));
           float2 feet=(q.xz-_Glider.xz)*float2(1.1,1.48);
           float lift=saturate((_Glider.y-q.y)*.337);
           col*=1.-.64*exp(-dot(feet,feet)*(2.6-1.4*lift))*(1.-lift);
       }else if(i.kind<2.5){
           float2 wave=q.xz*float2(.9,2.73);
           float ripple=noise(wave+float2(0,.73*_EchoClock))+.45*noise(wave*1.97-float2(0,.83*_EchoClock));
           float foam=smoothstep(.91,1.11,ripple);
           col=paint*(.55+.3*opening)+shaft*(.53*foam+.19*ripple+.2*rim);
           col+=.095*pow(saturate(.5+.5*sin(1.5*q.z+.7*_EchoClock+6*ripple)),11.);
       }else if(i.kind<3.5){
           col=paint*rough*(.72+.42*warm+.27*opening)+rim*shaft*.11;
       }else if(i.kind<4.5){
           float gem=.49+.43*warm+.29*rim+.094*sin(q.y*3.+q.z+.97*_EchoClock);
           col=paint*gem+.113*shaft*(grain+.93*rim)+.14*pow(rim,6.);
           col+=.26*pow(saturate(dot(normalize(float3(.13,.76,-.63)),n)),12.);
       }else if(i.kind<5.5){
           col=paint*(.28+.36*_Listen+.65*_Charge)+.39*_Charge;
       }else if(i.kind<6.5){
           col=paint*(.51+.34*warm+.25*rim+.15*_Listen)+.45*pow(warm,20.);
       }else{
           col=lerp(paint,float3(.41,1,.92),_Charge)*(.47+.59*_Listen+.67*_Charge)+.17*rim;
       }
       float falloff=1-exp(-d*(.014+.000197*min(80.,d)));
       float3 deep=fog+opening*.12*shaft+.055*shaft*(1-smoothstep(0.,9.,abs(h)));
       return float4(lerp(col,deep,saturate(falloff)),1.);
   }
   ENDCG
  }
 }
}
