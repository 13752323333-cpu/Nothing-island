Shader "Kongling/LowCloud" {
 SubShader {
    Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "IgnoreProjector"="True" }
    Pass {
        Cull Back ZWrite Off Blend One OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        float _Breeze,_Dusk,_WaterView;
        float3 _IslandSun;
        struct Varying {
            float4 pos:SV_POSITION;
            float4 normal:TEXCOORD0;
            float4 location:TEXCOORD1;
            float2 grain:TEXCOORD2;
        };
        Varying vert(appdata_base v){
            UNITY_SETUP_INSTANCE_ID(v);
            Varying o;
            float3 place=unity_ObjectToWorld._m03_m13_m23;
            float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
            float3 gap=_WorldSpaceCameraPos-place;
            float phase=.14*place.x+.17*place.z+_Breeze*.073;
            float sway=sin(phase+v.vertex.x*.721+v.vertex.z*.364);
            p.y+=(.21+.43*v.texcoord.y)*sway;
            float fade=(1.-smoothstep(51.,85.,_WorldSpaceCameraPos.y))*(1.-_WaterView);
            fade*=1.-smoothstep(352.,570.,length(gap));
            o.normal=float4(UnityObjectToWorldNormal(v.normal),v.texcoord.y);
            o.location=float4(p,fade);
            o.grain=(v.vertex.xz+float2(.51,-.73)*v.vertex.y)*.312
                +place.xz*.053+float2(-.021,.008)*_Breeze;
            o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
            if(fade<=.001)o.pos=float4(2,2,2,1);
            return o;
        }
        // Two scales of value noise in the drifting frame, stable under
        // camera motion. No extra depth texture, render target or light.
        float CloudWash(float2 uv){
            float2 cell=floor(uv);
            float2 s=frac(uv);s=s*s*(3.-2.*s);
            float4 v=frac(dot(cell,float2(.1031,.1199))+float4(0,.1031,.1199,.223));
            v*=v*78.61+33.33;v=frac(v*(v+.131));
            return lerp(lerp(v.x,v.y,s.x),lerp(v.z,v.w,s.x),s.y);
        }
        float4 frag(Varying i):SV_Target{
            float3 ray=_WorldSpaceCameraPos-i.location.xyz;
            float d=length(ray);
            ray/=max(.01,d);
            float3 n=normalize(i.normal.xyz);
            float paper=.68*CloudWash(i.grain*2.7)+.32*CloudWash(i.grain.yx*7.);
            float facing=saturate(dot(n,ray));
            float edge=smoothstep(.067,.933,facing+(paper-.53)*.435);
            float sunward=saturate(.53+.45*dot(n,_IslandSun));
            float side=saturate(sunward*.51+i.normal.w*.37+.419*(paper-.5));
            float3 shade=lerp(float3(.474,.641,.735),float3(.394,.383,.562),_Dusk);
            float3 light=lerp(float3(1.,.97,.855),float3(1.,.724,.529),_Dusk);
            float3 c=lerp(shade,light,smoothstep(.22,.893,side));
            c+=float3(.206,.164,.106)*(1.-facing)*sunward*sunward;
            float alpha=i.location.w*(.126+.636*edge)*smoothstep(0.,.77,facing)*smoothstep(2.6,14.,d);
            alpha*=1.-.57*smoothstep(98.,386.,d);
            return float4(c*alpha,alpha);
        }
        ENDCG
    }
 }
}
