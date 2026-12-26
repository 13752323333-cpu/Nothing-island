Shader "Kongling/RainLetter" {
 SubShader {
    Tags {"Queue"="Geometry+16" "RenderType"="Opaque"}
    Cull Off
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"

        float _InkAge,_PageClock,_Knock;
        float4 _Pen;
        struct io{
            float4 pos:SV_POSITION;
            float2 page:TEXCOORD0;
            float2 tag:TEXCOORD1;
            float3 color:COLOR;
        };
        io vert(appdata_full v){
            io o;
            o.page=v.vertex.xy;
            o.tag=v.texcoord.xy;
            o.color=v.color.rgb;
            float2 p=v.vertex.xy;
            v.vertex.z+=.126*p.x*p.x+.031*sin(4.3*p.x+1.16*_PageClock)*p.y;
            v.vertex.z+=.012*sin(p.y*10+_PageClock*1.41)*smoothstep(.22,.46,abs(p.x));
            o.pos=UnityObjectToClipPos(v.vertex);
            return o;
        }
        float grain(float2 p){
            float3 a=frac(p.xyx*float3(.1031,.103,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        float noise(float2 p){
            float2 i=floor(p);
            float2 u=frac(p);
            u=u*u*(3-2*u);
            return lerp(lerp(grain(i),grain(i+float2(1,0)),u.x),
                lerp(grain(i+float2(0,1)),grain(i+1),u.x),u.y);
        }
        float4 frag(io i):SV_Target{
            float2 p=i.page;
            float rough=noise(p*float2(192,710))*.56+noise(p*float2(580,213))*.44;
            float tint=noise(p*9);
            float3 c=i.color;
            if(i.tag.x<.5){
                float d=min(.475-abs(p.x),.281-abs(p.y));
                float edge=1-smoothstep(0,.065,d+.024*(tint-.6));
                float crease=abs(abs(p.x)-.162);
                float shadow=.11*(1-smoothstep(0,.016,crease));
                c=lerp(float3(1,.885,.676),float3(.676,.355,.194),.59*edge+.25*tint+shadow);
                c+=float3(1,.91,.68)*(.136*rough+.038*sin(22*p.x+2*p.y));
                c+=float3(.09,.108,.121)*(1-smoothstep(.001,.005,crease));
                // Three washes of distant islands along the foot of the paper.
                for(int j=0;j<3;j++){
                    float y=-.144-.039*j+noise(float2(14*p.x,j+.21))*.072
                       +.017*noise(float2(p.x*62,j))-.108*(1-smoothstep(.09,.48,abs(p.x)));
                    c=lerp(c,float3(.163,.343,.375),.19*(1-smoothstep(y-.004,y+.005,p.y)));
                }
                c+=float3(.19,.163,.083)*_Knock;
                c+=float3(.04,.029,.01)*smoothstep(0,1.2,_InkAge);
                float2 pen=p-_Pen.xy;
                float along=clamp(dot(pen,float2(.5,.866)),0,.316);
                float soft=length(pen-float2(.5,.866)*along);
                float shadowWidth=.005+.19*along;
                c*=1-.22*_Pen.z*(1-smoothstep(.0,shadowWidth,soft))*(1-along*2.9);
                float wet=1-smoothstep(.0,.059,length(pen));
                c+=float3(.32,.122,.02)*wet*_Pen.z*(.82+.18*sin(6.3*_PageClock));
            }else if(i.tag.x<1.5){
                float front=_InkAge*1.014-i.tag.y;
                // A light wash shows the empty stroke until the nib passes.
                if(front<0 && i.tag.y>=.92307 && _Pen.z>.005)
                    return float4(lerp(float3(1,.89,.702),float3(.761,.549,.314),_Pen.z),1);
                clip(front);
                float ink=saturate(front*8);
                c=lerp(float3(1,.65,.168),float3(.118,.12,.136),ink);
                c+=(rough-.5)*.13;
            }else c*=.91+.16*rough;
            return float4(c,1);
        }
        ENDCG
    }
 }
}
