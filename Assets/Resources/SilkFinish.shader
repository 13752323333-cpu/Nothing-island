Shader "Hidden/Kongling/Silk Finish" {
    Properties { [HideInInspector] _MainTex ("Camera",2D)="black" {} }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Print
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _VillageLight;

            // Camera colours in this project are already gamma encoded.
            // Retain the blue in deep water and leave moonlit blacks open.
            float Luma(float3 c){return dot(c,float3(.264,.642,.094));}
            float4 Print(v2f_img i):SV_Target{
                float4 src=tex2D(_MainTex,i.uv);
                float3 c=max(src.rgb,0.);
                float y=Luma(c);
                // Draw only on the dark side of a strong transition. Limit
                // the line at the horizon and around thin blades of grass.
                float2 d=abs(_MainTex_TexelSize.xy)*float2(.79,.93);
                float3 sides=tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb
                    +tex2D(_MainTex,i.uv+float2(d.x,-d.y)).rgb+tex2D(_MainTex,i.uv-float2(d.x,-d.y)).rgb;
                float wash=saturate((.25*Luma(sides)-y-.036)*4.)*smoothstep(.055,.26,y);
                c*=1.-wash*float3(.084,.089,.078);
                float3 ecru=float3(1.,.958,.881);
                float peak=max(c.r,max(c.g,c.b));
                float gray=min(c.r,min(c.g,c.b));
                float chroma=peak-gray;
                float sun=smoothstep(.105,.81,y);
                float emerald=max(0.,c.g-c.r);
                float cyan=min(emerald,max(0.,c.b-c.r));
                c+=float3(.154*emerald+.068*cyan,-.039*emerald,-.081*emerald);
                c=lerp(c,y.xxx,.042+.111*smoothstep(.269,.749,chroma));
                c*=lerp(float3(.99,1.006,1.014),float3(1.035,1.002,.947),sun);
                c+=float3(.017,.014,.016)*(1.-smoothstep(.055,.366,y));
                // A hue-preserving shoulder prevents stacked sparks, white
                // feathers and cloud rims from clipping to a white disk.
                peak=max(c.r,max(c.g,c.b));
                float excess=max(0.,peak-.66);
                float paper=min(.66,peak)+.286*(1.-exp(-excess/.286));
                float3 pigment=c/max(.0001,peak);
                pigment=lerp(pigment,ecru,smoothstep(.717,1.41,peak)*.284);
                c=pigment*paper;
                // Leave candle flames, fireflies and warm windows luminous.
                // This grade runs before the journal and text are composited.
                half warm=smoothstep(.46,.84,c.r)*smoothstep(.04,.27,c.r-c.b);
                half light=max(warm,smoothstep(.77,.93,max(c.r,max(c.g,c.b))));
                c*=1.+_VillageLight.y*half3(.065,-.031,-.094);
                half moon=_VillageLight.x*(1.-.69*light)*(1.-.48*_VillageLight.z);
                c=lerp(c,c*half3(.41,.56,.79)+half3(.012,.032,.065),moon);
                return float4(c,src.a);
            }
            ENDCG
        }
    }
}
