Shader "Kongling/Undersea" {
 SubShader { Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 Pass { Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    float4 _Mist,_Lamp,_Petal,_Echo;
    float3 _Origin,_Diver,_Ruin,_Core;
    float _T,_Lit;
    float4 _Memory,_MemoryColor;
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float kind:TEXCOORD2;float4 c:COLOR;};
    io vert(appdata_full v){
        io o;
        float k=v.texcoord.x;
        float3 a=v.vertex.xyz;
        float swim=_T*2.61+unity_ObjectToWorld._m03*.71;
        if((k>10.5 && k<12.5))a.x+=.29*saturate(-a.y*.34)*sin(swim+a.y*1.56);
        if(k>11.5 && k<12.5)a.y+=.29*abs(a.x)*sin(swim-abs(a.x)*.92);
        if(abs(k-6)<.15 || (k>10.5 && k<12.5))a.x+=.18*max(0,-a.z)*sin(swim+a.z*1.17);
        float3 p=mul(unity_ObjectToWorld,float4(a,1)).xyz;
        float3 q=p-_Origin;
        float wave=sin(_T*1.14+q.x*.53+q.z*.37+q.y*1.12);
        if(abs(k-3)<.2)p.xz+=float2(.135,.072)*wave;
        if(abs(k-7)<.2)p+=float3(.31*wave,.81*sin(_T*.61+q.x+q.y*2),.26*cos(_T+q.y));
        if(abs(k-10)<.2)p.y+=.38*wave;
        o.p=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.n=UnityObjectToWorldNormal(v.normal);
        o.kind=k;o.c=v.color;return o;
    }
    float hash(float2 p){
        float3 q=frac(p.xyx*.1031);
        q+=dot(q,q.yzx+33.33);
        return frac((q.x+q.y)*q.z);
    }
    float noise(float2 p){
        float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
        return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
    }
    float shimmer(float2 uv){
        float2 p=uv*.72;
        p+=.82*sin(p.yx*1.13+float2(.3,.64)*_T);
        float f=abs(sin(p.x+.71*cos(p.y+_T*.44))+cos(p.y+sin(p.x-.54*_T)));
        return pow(saturate(1-f*.86),8);
    }
    float4 frag(io i):SV_Target{
        float3 q=i.p-_Origin;
        float3 v=_WorldSpaceCameraPos-i.p;
        float d=length(v);v/=max(.01,d);
        float k=i.kind;
        float up=saturate(.48-v.y*.66);
        float level=saturate(1+q.y*.012);
        float3 fog=_Mist.rgb*(.54+.42*level+.36*up)+float3(.025,.162,.186)*up*up;
        if(k>7.5 && k<9.5){
            float2 uv=q.xz+float2(_T*.46,0);
            float mirror=noise(uv*.052)+noise(uv*float2(.17,.44))*.43;
            float sun=pow(saturate(-dot(v,normalize(float3(.42,1,.46)))),11);
            float3 c=fog+float3(.39,.67,.72)*up*(.16+.52*sun+.32*mirror+.21*shimmer(uv));
            c+=_Lamp.rgb*sun*.25;
            return float4(lerp(c,fog,smoothstep(52,161,d)),1);
        }
        if(k>2.5 && abs(k-5)>.2 && k<9.5){
            clip(smoothstep(1.23,3.24,d)-.0001-frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584)))));
        }
        float3 n=normalize(i.n+.00001);
        if(dot(v,n)<0)n=-n;
        float rim=pow(1-saturate(dot(v,n)),3);
        float2 uv=q.xz+q.y*float2(.7,.44);
        float grain=noise(uv*.71)*.55+noise(uv*4)*.29+noise(uv*22)*.16;
        float caustic=shimmer(uv);
        float sun=saturate(.51+.49*dot(n,float3(.46,.77,-.44)));
        float3 albedo=i.c.rgb;
        float cave=smoothstep(16,25,q.z)*(1-smoothstep(65,74,q.z))*(1-smoothstep(9,21,abs(q.x)));
        if(k<2.5){
            albedo*=.55+.72*grain;
            float strata=sin(4*q.y+grain*4+q.x*.35);
            albedo*=.93+.082*strata;
            float moss=smoothstep(.41,.7,grain+.092*sin(q.y))*saturate(.29+n.y);
            albedo=lerp(albedo,_Petal.rgb*.31,moss*.38);
        }
        float3 c=albedo*(.22+.73*sun+.51*caustic)*(.53+.58*level)*(1-.32*cave)+_Mist.rgb*.112;
        c+=_Petal.rgb*rim*(k>2.5?.16:.057);
        if(abs(k-4)<.22||abs(k-7)<.22||abs(k-10)<.22)
            c=albedo*(1.24+.23*sin(q.z*1.74+_T*2))+.072;
        if(abs(k-6)<.22||(k>10.5 && k<12.5))c+=albedo*.265+rim*.17;
        // Thin glass uses screen-door coverage so the rolled page can be
        // seen inside one opaque draw. The curved silhouette stays bright.
        if(abs(k-13)<.25){
            float coverage=.12+.98*rim;
            clip(coverage-frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584)))));
            c=albedo*(.61+rim*.87)+.13;
        }
        if(abs(k-14)<.25)c=albedo*(.49+.34*sun)+rim*.16+caustic*.07;
        if(abs(k-15)<.25){
            float sheen=pow(saturate(dot(n,normalize(v+float3(-.65,.69,-.14)))),46);
            float3 nacre=.5+.5*cos(float3(0,2.1,4.2)+rim*7+n.y*4);
            c=albedo*(.11+.16*sun+1.09*_Memory.w)+rim*.26+caustic*.06;
            c+=sheen*.59+nacre*(.074+.14*rim);
        }
        c+=_MemoryColor.rgb*exp(-distance(i.p,_Memory.xyz)*.55)*_Memory.w*.64;
        float shrine=distance(i.p,_Ruin+float3(0,4,0));
        float core=distance(i.p,_Core);
        float power=exp(-shrine*.165)*(.21+.55*fmod(_Lit,2))+exp(-core*.23)*(.39+.79*step(2,_Lit));
        float t=max(0,_T-_Echo.w);
        float radius=distance(i.p,_Echo.xyz)-t*17;
        c+=_Lamp.rgb*(power+.72*exp(-radius*radius*.34-t*.48));
        c+=float3(.16,.25,.25)*exp(-distance(i.p,_Diver)*.42)*(k>12.5?.28:1);
        float depthFade=1-exp(-max(0,d-4)*lerp(.024,.035,cave));
        if(abs(k-4)<.22 || abs(k-10)<.22)depthFade*=.64+.36*smoothstep(44,94,d);
        c=lerp(c,fog,depthFade);
        return float4(c,1);
    }
    ENDCG
 }
 } }
