Shader "Kongling/Footprint" {
 SubShader { Tags {"Queue"="Geometry+32" "RenderType"="Transparent"}
 Pass { ZWrite Off Cull Off Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Now;
 struct io {float4 pos:SV_POSITION;float4 data:TEXCOORD0;};
 io vert(appdata_full v){
    io o;o.pos=UnityObjectToClipPos(v.vertex);
    float age=(_Now-v.texcoord.x)/max(.01,v.texcoord.y);
    o.data=float4(v.color.xy*2-1,v.color.z,v.color.w*(1-smoothstep(.16,1,age)));
    return o;
 }
 float oval(float2 p,float2 c,float2 extent){return length((p-c)/extent);}
 float imprint(float2 p){
    float heel=oval(p,float2(-.05,-.51),float2(.54,.37));
    float ball=oval(p,float2(.016,.28),float2(.74,.324));
    float sole=oval(p,float2(-.22,-.1),float2(.40,.59));
    float d=min(min(heel,sole),ball);
    [unroll]for(int j=0;j<5;j++){
        float f=j/4.;
        d=min(d,oval(p,float2(.57-1.21*f,.765-.187*f*f),float2(.18-.084*f,.126-.053*f)));
    }
    return 1-smoothstep(.68,1.12,d);
 }
 float4 frag(io i):SV_Target{
    float2 p=i.data.xy;
    float body=imprint(p);
    float rim=saturate(imprint(p+float2(.039,.077))-body);
    float3 tint=lerp(float3(.076,.054,.035),float3(.012,.106,.108),i.data.z);
    float3 wet=tint+i.data.z*.17*exp(-55*pow(abs(p.y+.46+p.x*.23),2));
    return float4(lerp(wet,float3(.82,.81,.58),rim),i.data.w*saturate(body+rim*.63));
 }
 ENDCG
 } } }
