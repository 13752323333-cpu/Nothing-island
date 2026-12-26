Shader "Kongling/SkyRivers" {
 SubShader { Tags { "Queue"="Transparent-15" "RenderType"="Transparent" }
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "IslandAir.cginc"
 float _Breeze,_WaterView;
 struct io { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 p:TEXCOORD1;float3 n:TEXCOORD2; };
 io vert(appdata_full v){
    io o;
    o.uv=v.texcoord.xy;
    float fall=smoothstep(.17,.62,o.uv.y);
    float t=_Breeze*1.3;
    float3 p=v.vertex.xyz;
    p.z+=fall*(.28*sin(p.x*1.16+t+p.y*.21)+.09*cos(t*2-p.x*2.3+p.y*.46));
    p.x+=fall*fall*.55*sin(t*.6+p.z*.7-p.y*.28);
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.p=mul(unity_ObjectToWorld,float4(p,1)).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);return o;
 }
 float seed(float2 p){
    float3 t=frac(p.xyx*float3(.143,.391,.193));
    t+=dot(t,t.yzx+27.4);
    return frac((t.x+t.y)*t.z);
 }
 float eddy(float2 p){
    float2 a=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(seed(a),seed(a+float2(1,0)),u.x),lerp(seed(a+float2(0,1)),seed(a+1),u.x),u.y);
 }
 float4 frag(io i):SV_Target{
    float x=i.uv.x,y=i.uv.y;
    float fall=smoothstep(.13,.33,y);
    float3 V=_WorldSpaceCameraPos-i.p;
    float d=length(V);V/=max(.01,d);
    float age=y*21-_Breeze*2.46;
    float u=x+.029*fall*sin(2.5*age+13*x)+.019*sin(_Breeze+16*y+i.p.x*.22);
    float rolls=eddy(float2(u*8,age*.58));
    float silk=eddy(float2(u*29+rolls,age*.93));
    float spray=eddy(float2(u*63-age*.25,age*3.5));
    float edge=smoothstep(.008,.135,min(x,1-x)+.064*(silk-.47));
    float ribbons=eddy(float2(107*u+2.8*rolls,age*2.1));
    float current=.37*rolls+.30*silk+.15*spray+.18*ribbons;
    float tips=smoothstep(.46,.81,current+.1*spray);
    float crest=1-smoothstep(.013,.113,abs(y-.185+.044*(rolls-.5)));
    float foam=saturate(tips*.57+crest*(.23+.63*spray)+.27*smoothstep(.48,.92,ribbons));
    float3 n=normalize(i.n+float3(silk-.5,rolls-.5,spray-.5)*.38);
    float f=pow(1-saturate(abs(dot(n,V))),3);
    float sun=pow(saturate(abs(dot(n,normalize(_IslandSun+V)))),42);
    float3 c=lerp(float3(.039,.317,.391),float3(.264,.766,.762),current+.21*fall);
    c=lerp(c,float3(.792,.968,.972),foam);
    c+=float3(.12,.246,.282)*f+_IslandLight*(.62*sun+.24*pow(foam,4));
    c=IslandAir(FlightAir(c,i.p,d),i.p,d);
    float disperse=smoothstep(.51,1.04,y);
    float mist=1-smoothstep(.62,.99,y+.18*(.5-current));
    float opacity=smoothstep(.095,.57,current-.24*disperse);
    float gaps=smoothstep(.045,.16,abs(x-.32+.04*rolls))*smoothstep(.01,.1,abs(x-.76-.052*rolls));
    float alpha=edge*smoothstep(0,.061,y)*mist*lerp(.86,(.11+.67*opacity)*(.49+.51*gaps),fall);
    // The cloud pass runs before transparent water. Retire distant
    // curtains and the valley falls hidden below the cloud deck.
    float high=smoothstep(76,139,_WorldSpaceCameraPos.y);
    float clear=1-high*(1-smoothstep(65,154,i.p.y));
    alpha*=clear*(1-smoothstep(166,329,d));
    return float4(c,alpha*(1-_WaterView));
 }
 ENDCG
 }
 } }
