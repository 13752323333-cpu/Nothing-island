Shader "Kongling/Haven" {
 SubShader {Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 float _T;
 float4 _Call;
 float3 glide(appdata_full v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(abs(v.texcoord.x-2)<.3)p.x+=.076*sin(p.x*.45+p.z*.23+_T*1.6);
    return p;
 }
 void visible(float3 p,float4 screen){
    float d=distance(p,_WorldSpaceCameraPos);
    clip(1-smoothstep(250,354,d)-.0001-frac(52.982*frac(dot(floor(screen.xy),float2(.06711,.00584)))));
 }
 ENDCG
 Pass {Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UpperSky.cginc"
    struct io {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 c:COLOR;float kind:TEXCOORD1;float3 n:TEXCOORD2;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
        o.c=v.color;o.kind=v.texcoord.x;o.n=UnityObjectToWorldNormal(v.normal);return o;
    }
    float fleck(float2 p){
        float3 q=frac(p.xyx*.1031);
        q+=dot(q,q.yzx+33.33);
        return frac((q.x+q.y)*q.z);
    }
    float grain(float2 p){
        float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
        return lerp(lerp(fleck(a),fleck(a+float2(1,0)),b.x),
                    lerp(fleck(a+float2(0,1)),fleck(a+1),b.x),b.y);
    }
    float4 frag(io i):SV_Target{
        visible(i.p,i.pos);
        float3 ray=i.p-_WorldSpaceCameraPos;
        float d=length(ray);
        ray/=max(d,.01);
        float3 n=normalize(i.n+.00001);
        if(dot(ray,n)>0)n=-n;
        float wrap=saturate(dot(n,Morning)*.57+.43);
        float2 q=i.p.xz+i.p.y*float2(.45,.8);
        float shade=grain(q*.33)*.61+grain(q*2.8)*.24+grain(q*11)*.15;
        float3 c=i.c.rgb*lerp(float3(.41,.49,.73),float3(1.19,1.09,.94),wrap);
        if(i.kind<.5){
            float patch=smoothstep(.29,.71,shade);
            c*=lerp(float3(.41,.68,.77),float3(1.29,1.18,.79),patch);
            c+=float3(.14,.11,.024)*smoothstep(.68,.76,shade);
        }else c*=.85+.31*shade;
        c+=pow(1-saturate(-dot(ray,n)),4)*float3(.12,.12,.09);
        if(i.kind>2.5)c=i.c.rgb*(1.22+.19*sin(_T*2+i.p.y))+.045;
        if(i.kind>3.5){
            float falls=grain(float2((q.x+q.y-i.p.y*1.25)*6,i.p.y*.83+_T*6));
            c=lerp(float3(.14,.68,.86),float3(.97,1,1),smoothstep(.29,.76,falls));
        }
        float2 r=i.p.xz-_Call.xz;r-=768*round(r/768);
        float age=max(0,_T-_Call.w);
        float ring=length(r)-age*9;
        if(_Call.y>0)c+=float3(.56,.42,.13)*exp(-ring*ring*.73-age*.45);
        return float4(lerp(c,ClearAir(ray),smoothstep(68,348,d)*.92),1);
    }
    ENDCG
 }
 Pass {Tags {"LightMode"="ShadowCaster"} Cull Off ZWrite On
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));return o;
    }
    float4 frag(io i):SV_Target{visible(i.p,i.pos);return 0;}
    ENDCG
 }
 } }
