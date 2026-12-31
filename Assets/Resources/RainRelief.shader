Shader "Kongling/RainRelief" {
 SubShader {
    Tags { "Queue"="Geometry+16" "RenderType"="Opaque" }
    Cull Off
    CGINCLUDE
    #include "UnityCG.cginc"
    // dye, metal and emission live in the shared geometry. Only a small
    // per-instance block changes when a seeker strikes a seal.
    float4 _Bond;
    float3 _Lustre;
    struct vary {
        float4 pos:SV_POSITION;
        float3 p:TEXCOORD0;
        float3 n:TEXCOORD1;
        float3 q:TEXCOORD2;
        float4 dye:COLOR;
        float kind:TEXCOORD3;
    };
    vary vert(appdata_full v){
        vary o;
        o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
        o.n=UnityObjectToWorldNormal(v.normal);
        o.q=v.vertex.xyz;
        o.pos=UnityWorldToClipPos(o.p);
        o.dye=v.color;
        o.kind=v.texcoord.x;
        return o;
    }
    void visible(vary i){
        float d=distance(_WorldSpaceCameraPos,i.p);
        clip(d-.42);
        clip(_Bond.w-.02);
    }
    ENDCG
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        float4 frag(vary i,float facing:VFACE):SV_Target{
            visible(i);
            float3 v=_WorldSpaceCameraPos-i.p;
            float d=length(v);
            v/=max(.001,d);
            float3 n=normalize(i.n)*(facing<0?-1:1);
            if(dot(n,v)<0)n=-n;
            float3 l=normalize(float3(.43,.84,-.33));
            float3 r=reflect(-v,n);
            float rim=pow(1-saturate(dot(v,n)),3);
            float spec=pow(saturate(dot(r,l)),33);
            float band=pow(1-saturate(abs(r.y-.22)),10);
            float h=saturate(.4+.61*dot(n,l));
            float pulse=.54+.45*cos(3.8*_Bond.x+2.4*i.q.y);
            float3 color=i.dye.rgb*(.38+h*.78);
            color+=float3(1,.84,.44)*(.82*spec+.22*band)+.13*rim;
            if(i.kind>2.5){
                color=lerp(color,_Lustre*(1.27+.51*pulse)+rim+.32*h,.74+.24*_Bond.z);
                color+=float3(.5,.39,.15)*_Bond.y;
            }else if(i.kind>1.5){
                float etched=sin(i.q.x*36+sin(i.q.y*32-1.6*_Bond.x)+i.q.z*8);
                color=lerp(color,float3(.022,.015,.054),.38);
                color+=float3(.17,.035,.25)*(rim+.4*spec+.22*max(0,etched));
            }else{
                color+=rim*.12+_Lustre*_Bond.z*.34;
                color=lerp(color,float3(1,.63,.18)+rim,_Bond.y*.44);
            }
            float ocean=step(_Bond.z,-.5);
            float mist=lerp(1-exp(-max(d-34,0)*.00155),1-exp(-max(d-10,0)*.022),ocean);
            color=lerp(color,lerp(float3(.53,.71,.83),float3(.049,.28,.34),ocean),mist);
            return float4(color,1);
        }
        ENDCG
    }
    Pass {
        Tags { "LightMode"="ShadowCaster" }
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment depth
        #pragma target 3.0
        float4 depth(vary i):SV_Target {visible(i);return 0;}
        ENDCG
    }
 }
}
