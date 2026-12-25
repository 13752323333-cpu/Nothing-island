Shader "Kongling/TideLens" {
 Properties { _MainTex ("Scene",2D)="black" {} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert_img
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize,_Tint,_Deep;
    float3 _Look,_Right,_Up;
    float _T,_Wet;
    float4 frag(v2f_img i):SV_Target{
        float2 uv=i.uv;
        float2 q=2*uv-1;
        float4 original=tex2D(_MainTex,uv);
        #if UNITY_UV_STARTS_AT_TOP
        if(_MainTex_TexelSize.y<0)q.y=-q.y;
        #endif
        float3 r=normalize(_Look+q.x*_Right+q.y*_Up);
        float3 c=original.rgb;
        float2 broad=_MainTex_TexelSize.xy*4.3;
        float3 glow=tex2D(_MainTex,uv+broad).rgb+tex2D(_MainTex,uv-broad).rgb+
            tex2D(_MainTex,uv+float2(broad.x,-broad.y)).rgb+tex2D(_MainTex,uv+float2(-broad.x,broad.y)).rgb;
        float mask=1-smoothstep(.37,.93,max(c.r,max(c.g,c.b)));
        float light=dot(c,float3(.24,.59,.17));
        c=lerp(c,c*.62+_Deep.rgb*(.55+light*.41)+_Tint.rgb*light*.118,mask);
        float2 v=float2(r.x-.41*r.y,r.z-.12*r.y);
        float phase=atan2(v.x,v.y);
        float f=phase*17+sin(phase*6+_T*.22)+sin(_T*.47+phase*11)*.38;
        float rays=pow(.5+.5*cos(f),5)*.12+pow(.5+.5*sin(f*3.11+_T*.38),10)*.046;
        float g=saturate(.52+r.y);
        c+=lerp(_Tint.rgb,1,.39)*((g*g*.10+rays*g)*(.34+.66*mask));
        c+=max(0,glow*.25-.49)*.21;
        c*=1-.132*dot(q,q);
        return float4(lerp(original.rgb,c,_Wet),original.a);
    }
    ENDCG
 }
 } }
