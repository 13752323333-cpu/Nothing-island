Shader "Kongling/DewWood" {
    // One batched mesh for the shelter. Use the same pigment on small
    // objects, with the grain following the long axis of the boards.
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Contact.cginc"
            sampler2D _Memories;
            float _Album;
            struct Vary {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 at:TEXCOORD1;
                float3 n:TEXCOORD2;
                float3 pigment:COLOR;
                float kind:TEXCOORD3;
            };
            Vary vert(appdata_full v){
                Vary o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.p=v.vertex.xyz;
                o.at=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.pigment=v.color.rgb;
                o.kind=v.texcoord.x;
                return o;
            }
            float hash(float2 p){
                float3 a=frac(float3(p.xyx)*float3(.109,.137,.123));
                a+=dot(a,a.yzx+17.13);
                return frac((a.x+a.y)*a.z);
            }
            float wash(float2 p){
                float2 f=frac(p),k=floor(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
                    lerp(hash(k+float2(0,1)),hash(k+1.),f.x),f.y);
            }
            #include "VistaFade.cginc"
            float4 frag(Vary i):SV_Target{
                VistaClip(i.pos.xy);
                float3 n=normalize(i.n+.00001);
                float3 v=normalize(_WorldSpaceCameraPos-i.at);
                float3 p=i.p;
                float direct=dot(n,normalize(float3(-.47,.85,-.54)));
                float rim=pow(1.-saturate(abs(dot(n,v))),3.);
                float3 tint=i.pigment;
                bool wood=tint.r>tint.g*1.16 && tint.g>tint.b*1.1;
                if(wood){
                    float2 q=abs(n.y)>.55?p.xz:float2(p.y,p.z+p.x);
                    float curl=wash(q*float2(.84,6.7))+.41*sin(q.x*1.28+q.y*3.);
                    float board=wash(q*float2(1.26,38.)+curl*.82);
                    float grain=cos(q.y*108.+curl*8.);
                    tint*=.942+.14*board+.055*grain*saturate(1.-fwidth(q.y)*23.);
                }else{
                    tint*=.924+.119*wash(p.xz*3.6+p.y);
                }
                float3 c=tint*lerp(float3(.52,.53,.65),float3(1.14,1.06,.97),saturate(.47+direct*.57));
                if(i.kind>9.5){
                    float id=round(i.kind)-10.;
                    float2 cell=float2(fmod(id,3.),floor(id/3.));
                    float2 center=float2((cell.x-1.)*.52,.878+.76*cell.y);
                    float2 uv=clamp((p.xy-center)/float2(.628,.35)+.5,.005,.995);
                    if(fmod(floor(_Album/exp2(id)),2.)>.5)return tex2D(_Memories,(cell+uv)/float2(3,2));
                }
                float shade=smoothstep(1.,4.65,p.z)*(1.-smoothstep(2.7,4.1,abs(p.x)))*(1.-smoothstep(1.,3.,p.y));
                c*=lerp(1.,float3(.68,.72,.81),shade);
                c+=float3(.17,.094,.037)*saturate(1.-length(p-float3(0,1.87,5.56))*.28);
                c+=rim*float3(.111,.122,.106);
                if(abs(i.kind-3.)<.1)c=lerp(tint*1.07,float3(1.,.931,.663),.21+.3*rim);
                c=lerp(c,float3(.51,.74,.81),smoothstep(42.,126.,distance(i.at,_WorldSpaceCameraPos)));
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return float4(c*ShadeAtFeet(i.at),1.);
            }
            ENDCG
        }
    }
}
