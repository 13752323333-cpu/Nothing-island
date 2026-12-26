Shader "Kongling/SpringMist" {
 Properties { _MainTex ("Scene",2D)="black" {} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert_img
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float _Crossing,_Clock;
    float beads(float2 p,float t){
        float row=floor(p.x);
        float seed=frac(sin(row*47.7+1.71)*1374.1);
        p.y-=t*(.7+seed*.94)+seed*7;
        float2 q=frac(p)-.5;
        q.x+=.26*sin(t*1.86+row+floor(p.y)*13);
        float r=length(q);
        float size=.04+.095*seed;
        float rim=1-smoothstep(.005,.036,abs(r-size));
        return rim*saturate(.37+q.y*4)*seed;
    }
    float3 crossing(float3 scene,float2 uv){
        float2 p=uv-.5;
        p.x*=_MainTex_TexelSize.z/_MainTex_TexelSize.w;
        #if UNITY_UV_STARTS_AT_TOP
        if(_MainTex_TexelSize.y<0)p.y=-p.y;
        #endif
        float t=_Clock;
        float glow=saturate(.48+p.y-.32*p.x*p.x);
        float ripple=sin(17*p.x+2*sin(p.y*5+t)+t*.73);
        float shafts=pow(saturate(.53+.47*ripple),4);
        float3 water=lerp(float3(.012,.076,.113),float3(.092,.408,.46),glow*glow);
        water+=float3(.098,.16,.132)*glow*shafts*.34;
        water+=float3(.25,.53,.57)*(beads(p*13,t)+.48*beads(p*23+7,t*1.31));
        float edge=dot(p,p);
        float alpha=saturate(_Crossing+_Crossing*(1-_Crossing)*(edge-.22)*1.26);
        return lerp(scene,water,alpha);
    }
    float4 frag(v2f_img i):SV_Target{
        float4 scene=tex2D(_MainTex,i.uv);
        return float4(crossing(scene.rgb,i.uv),scene.a);
    }
    ENDCG
 }
 } }
