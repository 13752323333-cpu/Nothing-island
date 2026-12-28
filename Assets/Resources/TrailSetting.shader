Shader "Kongling/TrailSetting" {
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry+2"}
 Cull Off
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Contact.cginc"
 float _Breeze,_GroveCalm;
 float3 Bend(appdata_full v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(v.texcoord.x>2.5){
        float3 touch=PlantContact(p);
        float wave=sin(dot(p.xz,float2(.75,.36))-_Breeze*1.46+.82*sin(.63*_Breeze+p.z*.84));
        float t=abs(v.texcoord.y)-1.;
        if(v.texcoord.x>5.5){
            // Loose petals ride the same bow wave as the forest litter.
            float gust=LeafGust(p);
            p.xz+=touch.xy*(.19*gust);
            p.y+=saturate(touch.z*(1.3+.31*wave))*gust*(.025+.082*v.texcoord1.y);
        }else{
            p.xz+=t*(float2(.079,.042)*wave*(1-.89*_GroveCalm)+touch.xy*.39);
            p.y-=t*.29*touch.z*touch.z;
        }
    }
    return p;
 }
 ENDCG
 Pass {
 Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma vertex vert
 #pragma fragment frag
 #include "AutoLight.cginc"
 #include "IslandAir.cginc"
 sampler2D _Loam;
 struct io {
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float3 shape:TEXCOORD2;
    float3 tint:COLOR;
    SHADOW_COORDS(3)
 };
 io vert(appdata_full v){
    io o;
    o.p=Bend(v);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
    o.shape=float3(v.texcoord1.xy,v.texcoord.x);
    o.tint=v.color.rgb;
    TRANSFER_SHADOW(o);return o;
 }
 #include "VistaFade.cginc"
        float4 frag(io i):SV_Target{
            VistaClip(i.pos.xy);
    float3 eye=_WorldSpaceCameraPos-i.p;
    float d=length(eye);eye/=max(d,.001);
    float3 n=normalize(i.n);
    float3 L=_IslandSun;
    float shadow=SHADOW_ATTENUATION(i);
    float k=i.shape.z;
    float3 tint=i.tint;
    float3 c;
    float worn=smoothstep(.56,1.,i.shape.y)*saturate(i.shape.x);
    if(k<2.5){
        float2 uv=i.p.xz+float2(.34,.77)*i.p.y;
        float4 a=tex2D(_Loam,uv*.85);
        float4 b=tex2D(_Loam,uv.yx*2.65);
        float coarse=a.b-.48;
        float fine=b.b-.47;
        float spec=.053;
        float close=1.-smoothstep(3.,21.,d);
        n=normalize(n+float3(a.r+b.g-.99,0,a.g+b.r-1.01)*close*.37);
        if(k<.5){
            float seam=abs(frac(dot(uv,float2(.83,1.24))+coarse*.36+.092*fine)-.5);
            float moss=smoothstep(.58,.84,a.b*.83+b.b*.37+.14*(1.-n.y));
            float nick=1.-smoothstep(.006,.047,abs(seam-.017+.063*fine));
            float lichen=smoothstep(.61,.873,.46*a.b+.25*b.b+.55*worn+.07*a.r);
            tint*=1.+coarse*.92+fine*.812-.219*close*nick;
            tint*=1.-worn*.36;
            tint=lerp(tint,tint*float3(.637,.832,.467),lichen*.87);
            tint=lerp(tint,tint*float3(.55,.818,.45),moss*.77);
            if(i.shape.x<-.5){
                float3 planes=abs(n);
                float2 wall=float2(planes.x>planes.z?i.p.z:i.p.x,i.p.y);
                float4 field=tex2D(_Loam,wall*float2(.73,1.823));
                float strata=abs(frac(i.p.y*3.07+coarse*.29+field.g*.09+uv.y*.16)-.5);
                float fracture=(1.-smoothstep(.009,.072,strata))*close;
                float cover=smoothstep(.51,.859,.47*a.b+.38*field.b+.19*n.y+.087*b.r);
                float foot=smoothstep(.24,.714,i.shape.y);
                tint*=.71+.29*foot+.37*(field.b-.5)-.214*fracture;
                tint=lerp(tint,tint*float3(.614,.792,.41),cover);
                n=normalize(n+float3(field.g-.5,field.b-.5,field.r-.5)*.59*close);
            }
        }else if(k<1.5){
            float fibre=dot(uv,float2(39.,11.))+a.b*4.7;
            tint*=.98+.48*coarse+.26*fine+.107*sin(fibre)*close;
        }else{
            tint=lerp(tint,float3(.167,.342,.31),smoothstep(.67,.93,a.b*.7+b.b*.61));
            spec=.34;
        }
        float lambert=saturate(dot(n,L));
        c=tint*(float3(.51,.59,.642)+_IslandLight*(.25+.66*lambert)*shadow);
        if(k>1.5)c=lerp(c,float3(.7,.508,.192),.41);
        c+=_IslandLight*spec*pow(saturate(dot(n,normalize(L+eye))),25.)*shadow;
    }else{
        float margin=abs(i.shape.x-.5);
        float stem=1.-smoothstep(.014,.066,margin);
        float ridges=cos((i.shape.y-.27*margin)*68.);
        float pattern=(.15*stem+.057*ridges)*(1.-smoothstep(1.,6.,d));
        float lit=.41+.58*abs(dot(n,L));
        float trans=pow(saturate(dot(-eye,L)),4.);
        c=tint*(float3(.49,.631,.696)+_IslandLight*(lit+.57*trans)*shadow);
        if(k<4.5)c*=.89+pattern+.14*smoothstep(.31,.5,margin);
    }
    c*=ShadeAtFeet(i.p);
    float3 air=IslandAir(FlightAir(c,i.p,d),i.p,d);
    if(k<2.5)air=lerp(air,c*(.679+.16*shadow),k<1.5?.182:.55);
    return float4(air,1);
 }
 ENDCG
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_shadowcaster
 #pragma vertex vert
 #pragma fragment frag
 struct io {V2F_SHADOW_CASTER;};
 io vert(appdata_full v){
    io o;
    v.vertex=mul(unity_WorldToObject,float4(Bend(v),1));
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 frag(io i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
 ENDCG
 }
 }
}
