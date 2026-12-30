Shader "Kongling/IslandLens" {
 Properties { _MainTex("Frame",2D)="white" {} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _MainTex_TexelSize;
  UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  float3 _LensOrigin,_RaySide,_RayRise,_RayAhead;
  float3 _IslandSun,_IslandLight,_IslandOrigin;
  float _SunPath;
  float4 _PortraitLens; // focus depth, circle radius at infinity (px), sharp band (m), height
  float3 ViewRay(float2 uv){
      float2 q=2*uv-1;
      return _RayAhead+q.x*_RaySide+q.y*_RayRise;
  }
  float DepthAt(float2 uv){
      return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
  }
  float2 DepthUV(float2 uv){
      #if UNITY_UV_STARTS_AT_TOP
      if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
      #endif
      return uv;
  }
  ENDCG
  // Integrate along the actual sightline. In sun space a column of
  // participating air has one leaf aperture but may cross a branch or roof.
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment medium
   UNITY_DECLARE_SHADOWMAP(_LightAtlas);
   sampler2D _WoodlandGaps;
   float4 _March;
   float Cast(float3 p,float z){
       float4 inside;
       if(_March.w>.5){
           float3 a=p-unity_ShadowSplitSpheres[0].xyz;
           float3 b=p-unity_ShadowSplitSpheres[1].xyz;
           float3 c=p-unity_ShadowSplitSpheres[2].xyz;
           float3 d=p-unity_ShadowSplitSpheres[3].xyz;
           inside=float4(dot(a,a),dot(b,b),dot(c,c),dot(d,d))<unity_ShadowSplitSqRadii;
           inside.yzw=saturate(inside.yzw-inside.xyz);
       }else inside=(z>=_LightSplitsNear)*(z<_LightSplitsFar);
       float4 w=_March.z==1?float4(1,0,0,0):inside;
       float4 u=float4(p,1);
       float3 uvz=mul(unity_WorldToShadow[0],u).xyz*w.x+
                  mul(unity_WorldToShadow[1],u).xyz*w.y+
                  mul(unity_WorldToShadow[2],u).xyz*w.z+
                  mul(unity_WorldToShadow[3],u).xyz*w.w;
       return UNITY_SAMPLE_SHADOW(_LightAtlas,uvz)*saturate(dot(w,1.0));
   }
   float4 medium(v2f_img i):SV_Target{
       float3 ray=ViewRay(i.uv);
       float len=length(ray);
       float z=DepthAt(i.uv);
       float end=min(z*len,_March.y);
       if(end<.32)return float4(0,z,0,1);
       float stepSize=(end-.32)/_March.x;
       float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
       float along=.32+stepSize*jitter;
       float visibility=0;
       float3 v=ray/len;
       float2 slope=_IslandSun.xz/max(.27,_IslandSun.y);
       float extinction=exp2(-.095*along);
       float falloff=exp2(-.095*stepSize);
       [loop] for(int j=0;j<(int)_March.x;j++){
           float3 p=_LensOrigin+along*v;
           float2 gapUV=(p.xz-p.y*slope)*.053;
           float leaf=tex2Dlod(_WoodlandGaps,float4(gapUV,0,1.6)).a;
           float mist=1-smoothstep(4,16,p.y-_IslandOrigin.y);
           float window=smoothstep(.42,.98,leaf);
           float scatter=smoothstep(.32,2.7,along)*(.026+1.13*window*window);
           visibility+=Cast(p,along/len)*mist*scatter*extinction;
           along+=stepSize;
           extinction*=falloff;
       }
       return float4(visibility*stepSize,z,0,1);
   }
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment composite
   sampler2D _Scattered;
   float4 _Scattered_TexelSize;
   float3 Scatter(float2 uv,float z,float3 color){
       float2 cell=uv*_Scattered_TexelSize.zw-.5;
       // Reconstruct using a quadratic B-spline, rejecting taps across an edge.
       float2 center=floor(cell+.5);
       float2 f=cell-center;
       float2 corner=(center+.5)*_Scattered_TexelSize.xy;
       float sum=0,light=0;
       [unroll] for(int k=0;k<9;k++){
           float2 delta=float2(k%3-1,k/3-1);
           float2 offset=.5+delta*f;
           float2 prob=lerp(.75-f*f,.5*offset*offset,abs(delta));
           float2 field=tex2D(_Scattered,corner+delta*_Scattered_TexelSize.xy).rg;
           float edge=abs(min(field.y,36)-min(z,36))/(.24+.073*z);
           float w=prob.x*prob.y/(1+edge*edge);
           light+=field.x*w;sum+=w;
       }
       float mu=saturate(dot(normalize(ViewRay(uv)),_IslandSun));
       // Forward-scattering mist: preserve deep side-lit shadows while
       // opening a soft, bright fan near the solar disc.
       float phase=.036+.034*mu+.172*pow(mu,6);
       float optical=light/max(sum,.048);
       float beam=phase*_SunPath*optical*(.56+.72*smoothstep(1.,3.9,optical));
       float3 sun=_IslandLight*lerp(float3(1,.97,.89),1,mu);
       return color+sun*(1-exp2(-1.44*beam))*(1-.78*saturate(color));
   }
   float4 composite(v2f_img i):SV_Target{
       float4 scene=tex2D(_MainTex,i.uv);
       float2 uv=DepthUV(i.uv);
       float z=DepthAt(uv);
       UNITY_BRANCH if(_SunPath>.001)scene.rgb=Scatter(uv,z,scene.rgb);
       // Signed thin-lens circle of confusion. The small plane of acceptable
       // sharpness spans the eyes even in a three-quarter profile.
       if(_PortraitLens.y>0.){
           float delta=z-_PortraitLens.x;
           float coc=max(0.,abs(delta)-_PortraitLens.z)/max(z,.035);
           scene.a=sign(delta)*saturate(coc)*_PortraitLens.y;
       }
       return scene;
   }
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment reduce
   float4 reduce(v2f_img i):SV_Target{
       float2 d=abs(_MainTex_TexelSize.xy)*.5;
       float4 a=tex2D(_MainTex,i.uv-d);
       float4 b=tex2D(_MainTex,i.uv+d);
       float4 c=tex2D(_MainTex,i.uv+float2(d.x,-d.y));
       float4 e=tex2D(_MainTex,i.uv+float2(-d.x,d.y));
       float4 radii=float4(a.a,b.a,c.a,e.a);
       float nearest=min(min(a.a,b.a),min(c.a,e.a));
       // At a silhouette, keep the near subject out of the far blur.
       float4 w=saturate(1.-.64*abs(radii-nearest));
       w/=max(.001,dot(w,1.));
       float3 color=a.rgb*w.x+b.rgb*w.y+c.rgb*w.z+e.rgb*w.w;
       return float4(color,nearest);
   }
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment aperture
   // Vogel spiral over a circular aperture, integrated in linear light.
   // Separate near coverage accounts for spreading foreground highlights.
   float4 aperture(v2f_img i):SV_Target{
       float4 middle=tex2D(_MainTex,i.uv);
       float extent=max(1.,_PortraitLens.y);
       float2 scale=abs(_MainTex_TexelSize.xy)*.5;
       float2 axis=float2(1.,0.);
       float4 nearLayer=0.;
       float4 farLayer=float4(middle.rgb*middle.rgb,1.);
       const int count=36;
       [loop] for(int k=0;k<count;k++){
           float radius=sqrt((k+.5)/count)*extent;
           float4 s=tex2Dlod(_MainTex,float4(i.uv+scale*axis*radius,0.,0.));
           axis=mul(float2x2(-.7373689,-.6754903,.6754903,-.7373689),axis);
           float4 color=float4(s.rgb*s.rgb,1.);
           float back=saturate(.57+.55*(min(middle.a,s.a)-radius));
           float foreground=saturate(.57+.55*(-s.a-radius))*smoothstep(.31,1.83,-s.a);
           float normalization=extent/max(2.,abs(s.a));
           nearLayer+=color*(foreground*min(8.,normalization*normalization));
           farLayer+=color*back;
       }
       float coverage=saturate(nearLayer.a/count);
       float3 back=farLayer.rgb/max(.0001,farLayer.a);
       float3 front=nearLayer.rgb/max(.0001,nearLayer.a);
       // Fully defocused near objects must not retain a sharp core.
       float blend=max(coverage,smoothstep(.5,2.6,-middle.a)*step(.01,nearLayer.a));
       return float4(lerp(back,front,blend),coverage);
   }
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert_img
   #pragma fragment portrait
   sampler2D _Bokeh;
   float4 portrait(v2f_img i):SV_Target{
       float4 sharp=tex2D(_MainTex,i.uv);
       float2 d=abs(_MainTex_TexelSize.xy)*1.14;
       float4 b=tex2D(_Bokeh,i.uv+float2(d.x,0))+tex2D(_Bokeh,i.uv-float2(d.x,0))
               +tex2D(_Bokeh,i.uv+float2(0,d.y))+tex2D(_Bokeh,i.uv-float2(0,d.y));
       b*=.25;
       float blend=max(smoothstep(.46,2.51,abs(sharp.a)),smoothstep(.08,.96,b.a));
       return float4(lerp(sharp.rgb,sqrt(max(0.,b.rgb)),blend),1.);
   }
   ENDCG
  }
 }
 Fallback Off
}
