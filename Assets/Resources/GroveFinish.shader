Shader "Hidden/Kongling/Grove Finish" {
 Properties {
  [HideInInspector] _MainTex ("Camera",2D)="black" {}
  [HideInInspector] _Glow ("Bloom",2D)="black" {}
  [HideInInspector] _Wide ("Diffusion",2D)="black" {}
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Glow, _Wide;
  float4 _MainTex_TexelSize;
  float _Threshold, _Intensity, _Vignette, _Mix;
  float3 Bright(float2 uv){
      float3 c=tex2D(_MainTex,uv).rgb;
      float peak=max(c.r,max(c.g,c.b));
      float knee=clamp(peak-_Threshold+.18,0,.36);
      return c*max(knee*knee/.72,peak-_Threshold)/max(.001,peak);
  }
  float4 Prefilter(v2f_img i):SV_Target{
      float2 d=_MainTex_TexelSize.xy*.5;
      return float4((Bright(i.uv-d)+Bright(i.uv+d)+Bright(i.uv+float2(d.x,-d.y))+Bright(i.uv+float2(-d.x,d.y)))*.25,1);
  }
  float4 Blur(v2f_img i):SV_Target{
      float2 d=_MainTex_TexelSize.xy*1.36;
      float3 color=tex2D(_MainTex,i.uv).rgb*4;
      color+=(tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb);
      color+=(tex2D(_MainTex,i.uv+float2(d.x,-d.y)).rgb+tex2D(_MainTex,i.uv+float2(-d.x,d.y)).rgb);
      color+=2*(tex2D(_MainTex,i.uv+float2(d.x,0)).rgb+tex2D(_MainTex,i.uv-float2(d.x,0)).rgb+
                tex2D(_MainTex,i.uv+float2(0,d.y)).rgb+tex2D(_MainTex,i.uv-float2(0,d.y)).rgb);
      return float4(color/16,1);
  }
  // Unity Neutral curve, white level 5.3, white clip 1. Gamma project.
  float3 Curve(float3 x){
      return (x*(.2*x+.24*.29)+.272*.02)/(x*(.2*x+.29)+.272*.3)-.02/.3;
  }
  float4 Grade(v2f_img i):SV_Target{
      float3 src=tex2D(_MainTex,i.uv).rgb;
      float3 c=src+_Intensity*lerp(tex2D(_Glow,i.uv).rgb,tex2D(_Wide,i.uv).rgb,.62);
      float white=1/Curve(float3(5.3,5.3,5.3)).x;
      float3 sceneLinear=pow(max(0,c),2.2)*1.36;
      c=pow(max(0,Curve(sceneLinear*white)*white),1/2.2);
      float y=dot(c,float3(.2126,.7152,.0722));
      c=lerp(y.xxx,c,1.045);
      c+=float3(-.009,.009,.019)*(1-smoothstep(.11,.48,y));
      c+=float3(.021,.017,-.013)*smoothstep(.53,.94,y);
      float2 r=(i.uv-.5)*2;
      c*=1-_Vignette*smoothstep(.24,1.94,dot(r,r));
      return float4(lerp(src,c,_Mix),1);
  }
  ENDCG
  Pass{
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment Prefilter
   ENDCG
  }
  Pass{
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment Blur
   ENDCG
  }
  Pass{
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment Grade
   ENDCG
  }
 }
}
