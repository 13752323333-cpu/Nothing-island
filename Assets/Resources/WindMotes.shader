Shader "Kongling/WindMotes" {
    SubShader {
        Tags {"Queue"="Transparent+62" "RenderType"="Transparent" "DisableBatching"="True"}
        Pass {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _WindTime;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 uv:TEXCOORD0;
                float4 c:COLOR;
                float seed:TEXCOORD1;
            };
            v2f vert(appdata_full v){
                v2f o;
                float3 p=UnityObjectToViewPos(v.vertex);
                float2 corner=v.texcoord.xy;
                float2 shape=corner;
                if(v.texcoord1.y>1.5)shape.x=corner.x*.044-corner.y*.038;
                p.xy+=shape*v.texcoord1.x;
                o.pos=mul(UNITY_MATRIX_P,float4(p,1));
                o.uv=float3(corner,v.texcoord1.y);
                o.c=v.color;float mistType=o.uv.z>1.5?0:o.uv.z;
                o.c.a*=smoothstep(.43+mistType,1.1+mistType*2,-p.z);
                o.seed=dot(v.vertex.xz,float2(.131,.197));
                return o;
            }
            float hash(float2 p){
                float3 q=frac(p.xyx*float3(.109,.193,.128));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.z)*q.y);
            }
            float mist(float2 p){
                float2 a=floor(p),u=frac(p);u=u*u*(3-2*u);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),u.x),lerp(hash(a+float2(0,1)),hash(a+1),u.x),u.y);
            }
            float4 frag(v2f i):SV_Target{
                float2 p=i.uv.xy;
                float r=dot(p,p);
                clip(1-r);
                if(i.uv.z>1.5)return float4(i.c.rgb,i.c.a*(1-r));
                if(i.uv.z>.5){
                    float2 q=p*1.68+float2(i.seed,-_WindTime*.31);
                    float n=mist(q)*.57+mist(q*2.4+.14*_WindTime)*.3+mist(q*5.6)*.13;
                    float plume=smoothstep(.08,.78,n-.51*r)*(1-r);
                    return float4(i.c.rgb*(.7+n*.6),i.c.a*plume);
                }
                float core=exp2(-41*r);
                float aura=exp2(-5.3*r);
                return float4(i.c.rgb*(1.16+core*.54),i.c.a*saturate(core*1.42+aura*.49)*(1-r));
            }
            ENDCG
        }
    }
}
