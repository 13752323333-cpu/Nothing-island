Shader "Kongling/Haven" {
 SubShader {Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "BranchWake.cginc"
 float _T;
 float4 _Call;
 float3 glide(appdata_full v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(abs(v.texcoord.x-2)<.3 || abs(v.texcoord.y)>.5){
        float flex=abs(v.texcoord.y)>.5?saturate(abs(v.texcoord.y)-1):1;
        float3 brush=PlantContact(p);
        float wave=sin(p.x*.45+p.z*.23+_T*1.6);
        p.xz+=flex*(float2(.076,.031)*wave+brush.xy*.41);
        p.y-=flex*.22*brush.z;
        p=OpenLeaves(p,BranchRoot(v.texcoord2.xyz),flex,1.22);
    }
    return p;
 }
 #include "VistaFade.cginc"
 void visible(float3 p,float4 screen){
    float d=distance(p,_WorldSpaceCameraPos);
    // Reveal the upper gardens gradually as the camera climbs through
    // the cloud deck. The later depth pass still integrates the real cloud.
    float cover=smoothstep(63,108,_WorldSpaceCameraPos.y)*(1-smoothstep(250,354,d));
    if(VistaNoise(screen.xy)>=cover)discard;
 }
 ENDCG
 Pass {Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UpperSky.cginc"
    #include "Loam.cginc"
    sampler2D _ForestLitter,_TrunkColor,_TrunkMask;
    struct io {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 c:COLOR;float kind:TEXCOORD1;float3 n:TEXCOORD2;float3 detail:TEXCOORD3;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
        o.detail=float3(v.texcoord1.xy,v.texcoord.y);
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
        if(abs(i.kind-2)<.3)ClearCanopy(i.p,i.pos.xy);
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
        if(abs(i.kind-3)<.25){
            if(abs(i.detail.z)<.5)c=i.c.rgb*(1.22+.19*sin(_T*2+i.p.y))+.045;
            else c=i.c.rgb*(.73+.33*wrap+.14*shade)+float3(.081,.053,.019);
        }
        if(i.kind<.5){
            float3 litter=tex2D(_ForestLitter,i.p.xz*.23).rgb;
            c*=.52+.78*litter.r;
            c=SoilFinish(c,i.p,n,Morning,1,i.detail.xy,d,float3(.31,.24,.17));
        }else if(i.kind<1.5){
            float2 plane=abs(n.y)>.62?i.p.xz:(abs(n.x)>abs(n.z)?i.p.zy:i.p.xy);
            float stain=tex2D(_TrunkMask,plane*.15).b;
            float4 grit=tex2D(_Loam,plane*.55);
            float wear=saturate(grit.b*.64+stain*.81);
            float3 slate=lerp(c*float3(.58,.69,.71),c*1.1,wear);
            c=slate*(.93+.27*grit.a+.17*dot(grit.rg-.5,Morning.xz))*ShadeAtFeet(i.p);
        }
        if(i.detail.z<-.5){
            float u=abs(i.detail.x-.5);
            float rib=1-smoothstep(.02,.072,u);
            c*=.78+.29*i.detail.y+.14*rib*(1-smoothstep(1,6,d));
            c+=i.c.rgb*.21*pow(saturate(dot(ray,Morning)),3);
        }
        if(abs(i.kind-5)<.25){
            float3 barkX=tex2D(_TrunkColor,i.p.zy*float2(.38,.19)).rgb;
            float3 barkZ=tex2D(_TrunkColor,i.p.xy*float2(.38,.19)).rgb;
            float3 bark=lerp(barkZ,barkX,smoothstep(.35,.79,abs(n.x)));
            float foot=1-smoothstep(.24,1.87,i.p.y-unity_ObjectToWorld._m13);
            c=lerp(c,bark*float3(.84,.59,.66)*(.62+.68*wrap),.66);
            c=lerp(c,c*float3(.58,.98,.71),foot*shade);
        }
        if(abs(i.kind-4)<.25){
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
