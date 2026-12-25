Shader "Kongling/Stream" {
 Properties { _Kind ("Water",Float)=10 }
 SubShader { Tags {"RenderType"="Opaque"}
 Pass { Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "GroveLight.cginc"
 float _Breeze,_Kind;
 float4 _Ripples[8]; // fixed world x,z, birth time and impulse
 float Wake(float2 q){
    float waves=0;
    [unroll] for(int j=0;j<8;j++){
        float4 drop=_Ripples[j];
        float age=_Breeze-drop.z;
        float radius=distance(q,drop.xy);
        float rim=radius-.065-1.48*age;
        float strength=drop.w*smoothstep(0,.09,age)*(1-smoothstep(.14,1.12,age));
        waves+=strength*cos(25*rim)*exp2(-42*rim*rim);
    }
    return clamp(waves,-1,1);
 }
 struct io {float4 p:SV_POSITION;float3 q:TEXCOORD0;float3 c:TEXCOORD1;};
 float hash(float2 a){return frac(sin(dot(a,float2(127.1,311.7)))*43758.5453);}
 float grain(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 io vert(appdata_full v) {
    io o;float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(_Kind==10)p.y+=.012*sin(p.x*3+p.z*8+_Breeze*2.2)+.011*cos(p.z*4-_Breeze*2)+.022*Wake(p.xz);
    o.p=mul(UNITY_MATRIX_VP,float4(p,1));o.q=p;o.c=v.color.rgb;return o;
 }
 float4 frag(io i):SV_Target{
    float3 p=i.q;float t=_Breeze;
    if(_Kind==11){
        float2 v=float2((p.x-.56*p.z)*19,(p.y+p.z)*1.71+3.85*t);
        float ripple=grain(v)*.7+grain(v*1.71)*.35;
        float3 c=lerp(float3(.048,.416,.487),float3(.9,1,.943),ripple);
        c=c*i.c*.46+c*.81;
        return float4(lerp(c,MistLayer(c,p,distance(p,_WorldSpaceCameraPos)),_GroveMix),1);
    }
    float2 q=p.xz;
    float a=grain(float2(q.x*3,q.y*24+t*1.1)+sin(q.y*4+t*.69))*.6+grain(float2(q.x*9+t*.33,q.y*49-t*1.8))*.4;
    float3 v=normalize(p-_WorldSpaceCameraPos);
    // Sky glints follow the waves, with no reflected panorama rotating under the player.
    float grazing=pow(1-saturate(abs(v.y)),3);
    float3 c=lerp(float3(.012,.138,.18),float3(.052,.431,.43),saturate(a*.51+v.y*.36));
    float3 sky=lerp(float3(.16,.42,.48),float3(.26,.61,.57),a);
    c=lerp(c,sky,.12+.40*grazing);
    float stripe=exp(-pow(abs(p.x+2.32+.23*sin(p.z*12+t))*.95,2));
    c+=float3(.97,.83,.37)*smoothstep(.57,.86,a)*stripe*1.4;
    c+=float3(.35,.86,.86)*smoothstep(.739,.94,a);
    float radius=length((q-float2(5.77,-13.48))*float2(.72,1.2));
    float foam=smoothstep(.33,.81,a)*saturate(1.6-radius)+.18*pow(saturate(sin(17*radius-t*4)),8)*saturate(2-radius);
    c+=foam*float3(.66,.92,.9);
    float ripples=Wake(q);
    c*=1+.14*min(0,ripples);
    c+=saturate(ripples)*float3(.39,.74,.71);
    float3 wet=c*float3(.79,.82,.91)+Amber(p)*.13;
    return float4(lerp(c,MistLayer(wet,p,distance(p,_WorldSpaceCameraPos)),_GroveMix),1);
 }
 ENDCG
 } } }
