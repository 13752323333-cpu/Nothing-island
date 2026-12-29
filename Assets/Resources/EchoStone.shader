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
   float4 _Cavern,_Glider,_ShoreGlow,_Vault,_Amber,_Resonance;
   float4x4 _LampX;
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
   float stroke(float gap,float halfWidth){
       return 1.-smoothstep(halfWidth,halfWidth+max(.003,fwidth(gap)*.72),abs(gap));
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
       float hall=clamp(floor((q.z-6.)/42.),0.,3.);
       float zed=q.z-(hall==3.?151.:27.+hall*42.);
       float opening=1.-smoothstep(5.,21.,abs(zed));
       float4 panel=saturate(1.-abs(hall-float4(0,1,2,3)));
       float answered=dot(panel,_Resonance)*opening;
       // First spring, canopy of fireflies, returning swell, then the flower.
       // With the same break in the ceiling the air and the floor agree on
       // which side of a column catches the light.
       float3 shaft=lerp(_ShoreGlow.rgb,_Amber.rgb,.16+.59*panel.y+.16*panel.w);
       float3 fog=lerp(_Vault.rgb*.83,_ShoreGlow.rgb,.085);
       float3 bounce=lerp(float3(.33,.75,1.),float3(1.,.65,.31),saturate(1.65*(shaft.b-shaft.r)+.45));
       float sunSide=1.-2.*(panel.y+panel.w);
       float2 cast=float2(lateral+sunSide*(h*.31-3.1),zed+.12*h-1.4);
       float2 source=cast*float2(.191,.144);
       float poolLight=opening*exp(-dot(source,source));
       float halo=opening*(1.-smoothstep(5.,17.,abs(lateral)))*smoothstep(3.,14.,h);
       float3 paint=i.paint.rgb;
       float2 uv=float2(q.x+.54*q.z,q.y-.71*q.z);
       float grain=noise(uv*.69);
       float fine=noise(uv*5.3);
       float r=noise(float2(q.y+.11*q.x+.5*grain,q.z*.03+grain*.1)*4.1);
       float warm=saturate(dot(n,float3(-.525*sunSide,.76,-.38)));
       float rim=pow(saturate(1-dot(n,eye)),3.);
       float band=abs(frac((q.y+.032*q.z+.13*grain+.027*fine)*1.16)-.5);
       float occlusion=saturate(.38+h*.285);
       float rough=.855+.115*r+.134*fine+.112*grain-.156*(1-smoothstep(.006,.037,band));
       float along=abs(lateral);
       float canopy=(1-smoothstep(.02,13,along))*opening;
       float3 col;
       if(i.kind<.5){
           float strata=.5+.5*cos(2.81*q.y+.75*noise(uv*.31)+q.x*.55+q.z*.16);
           float strataEdge=smoothstep(.91,1.,strata)*smoothstep(.49,.74,grain);
           float guide=.49+.19*occlusion+.42*warm;
           col=paint*rough*guide*(.72+.28*strata+.32*opening);
           float fall=abs(zed-1.)*.36;
           float reflected=exp(-fall)*smoothstep(6.,12.,along);
           col+=shaft*(.066*rim+.059*occlusion*grain+.105*halo+.115*strataEdge+.32*reflected);
           col+=shaft*poolLight*(.12+.15*warm)+_Amber.rgb*.068*answered;
           col+=bounce*(.039+.108*opening)*(1.-warm)*(.5+grain*.5);
           col*=.62+.38*smoothstep(-.61,.9,h);
       }else if(i.kind<1.5){
           float path=1.-smoothstep(1.3+.42*r,3.3+1.23*grain,along);
           float3 soil=lerp(paint*.72,lerp(paint,float3(.62,.575,.49),.36),path);
           float glint=.5+.5*sin(3.*q.x+4.*noise(q.xz*.318)+.9*_EchoClock+1.1*q.z);
           float glimmer=glint*glint*glint*glint*smoothstep(2.,7.,along);
           col=soil*(.44+.37*warm+.12*opening)*(.68+.3*grain+.22*fine);
           // Rows of hand-cut flagstones worn smooth down the middle.
           float2 block=float2(lateral,q.z)*float2(.61,.92)+.084*grain+.032*fine;
           block.x+=.5*floor(block.y);
           float cell=hash(floor(block));
           float2 joint=abs(frac(block)-.5);
           float lip=max(joint.x,joint.y);
           float seam=smoothstep(.457,.49,lip)*(1.-smoothstep(8.,19.,d));
           float paving=path*(1.-.74*opening);
           col*=1.+paving*(.29*(cell-.45)-.39*seam);
           col+=shaft*(.135*glimmer+.15*poolLight+.091*rim*grain);
           col+=_Amber.rgb*poolLight*(.093+.1*answered);
           col*=.75+.25*smoothstep(-.25,0,h);
           // The routes, wet pools and inlaid circular mosaics lie directly
           // in the bed. Anchor each inlay to its own survey point.
           float4 dx=q.x-mul(_LampX,panel);
           float2 terrace=float2(min(abs(dx.x),abs(dx.z)),zed+3.);
           float2 mid=float2(dx.y,zed-6.);
           float radius=length(float2(dx.w,zed));
           float dist=hall==3.?radius*.68:min(length(terrace),length(mid));
           float pool=1.-smoothstep(.9,4.7,dist);
           float ring=stroke(dist-1.49,.044)+stroke(dist-2.36,.022);
           float circle=stroke(radius-3.11,.026)+stroke(radius-3.23,.013);
           circle*=smoothstep(2.46,3.1,dist)*(1.-panel.w);
           float erosion=smoothstep(.16,.38,grain+.21*fine);
           col+=lerp(float3(.87,.57,.23),shaft,answered)*erosion*(.45*ring+.37*circle);
           // A chisel-cut rosette becomes luminous as the heart opens.
           float v=dx.w/max(.01,radius);
           float petal=v*(4.*v*v-3.);
           float rosette=stroke(radius-4.1-1.74*petal*petal,.044);
           col+=shaft*panel.w*rosette*(.13+.48*answered);
           float vein=.25*sin(.68*q.z)+.15*sin(1.33*q.z);
           float edge=abs(abs(lateral-vein)-(.19+.11*cos(1.47*q.z)));
           float ink=stroke(edge,.025);
           float route=smoothstep(-1.,.5,q.z)*(1.-smoothstep(-1.,2.,q.z-_RiverHead));
           float pulse=.5+.5*cos(q.z*1.47-3.8*_EchoClock);
           col+=shaft*route*ink*(.2+.41*pulse);
           col+=shaft*(.07+.14*pulse)*exp(-abs(lateral))*route;
           col+=lerp(float3(1.,.58,.16),shaft,answered)*(.23+.08*answered)*pool;
           col+=bounce*(.051+.148*glimmer)*opening*grain;
           col+=shaft*opening*answered*(.16*glimmer+.07*grain);
           col+=shaft*.093*panel.z*opening*smoothstep(.7,.89,glimmer);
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
           col=paint*rough*(.55+.42*warm+.16*opening)+rim*shaft*.17+poolLight*paint*.34;
       }else if(i.kind<4.5){
           float gem=.55+.47*warm+.25*rim+.095*sin(q.y*3.+q.z+.97*_EchoClock)+.15*answered;
           col=paint*gem+.108*shaft*(grain+rim)+.22*pow(rim,6.);
           col+=.26*pow(saturate(dot(normalize(float3(.13,.76,-.63)),n)),12.);
       }else if(i.kind<5.5){
           col=paint*(.28+.36*_Listen+.65*_Charge)+.39*_Charge;
       }else if(i.kind<6.5){
           col=paint*(.61+.37*warm+.25*rim+.15*_Listen)+.45*pow(warm,20.);
       }else if(i.kind<7.5){
           col=lerp(paint,float3(.41,1,.92),_Charge)*(.41+.73*_Listen+.67*_Charge)+.23*rim;
       }else if(i.kind<8.5){
           // Diffuse pearl and carved luminous reliefs, lit by the echo.
           float pulse=.5+.5*sin(1.7*_EchoClock-.62*h+q.z*.25);
           col=paint*(.87+.22*pulse+.28*answered+.17*warm)+.15*rim;
       }else{
           float sheen=pow(saturate(dot(reflect(-eye,n),float3(.21,.72,-.65))),8.);
           col=paint*(.63+.31*warm)+rim*.07*shaft;
           col+=shaft*(.048*grain+.16*sheen+.074*_Charge);

       }
       float falloff=1.-exp(-d*(.007+.00036*min(80.,d)));
       float3 deep=fog+opening*(.085+.07*answered)*shaft+.052*shaft*(1.-smoothstep(0.,9.,abs(h)));
       return float4(lerp(col,deep,saturate(falloff)),1.);
   }
   ENDCG
  }
 }
}
