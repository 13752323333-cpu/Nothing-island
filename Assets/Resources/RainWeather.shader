Shader "Kongling/RainWeather" {
    Properties { _Fleck ("Condensation", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent+23" "RenderType"="Transparent" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Shape
            #pragma fragment Paint
            #include "UnityCG.cginc"
            // Modes share a single static quad buffer per field, including
            // all different pitches of the metal chimes and falling petals.
            float4 _RainSpan; // seconds, intensity, mode, seconds since release
            float4 _Petal;
            sampler2D _Fleck;
            struct Vary {
                float4 clip:SV_POSITION;
                float4 tip:TEXCOORD0;
                float4 parm:TEXCOORD1;
                float3 lane:TEXCOORD2;
            };
            Vary Shape(appdata_full v){
                Vary o;
                float2 uv=v.texcoord.xy;
                float2 size=v.texcoord1.xy;
                float seed=v.color.r*14.33+v.color.g*6.49;
                float t=_RainSpan.x,w=_RainSpan.w,mode=_RainSpan.z;
                float sun=_RainSpan.y;
                float3 root=unity_ObjectToWorld._m03_m13_m23;
                float3 q=v.vertex.xyz;
                float opacity=1,light=v.color.b;
                float angle=seed;
                if(mode<.5){
                    // Stable world-space rain cells. The camera can turn
                    // freely without dragging the shower across the frame.
                    float3 box=float3(33,21,33);
                    float3 breeze=float3(1.8,-12.5-5*light,-1.9);
                    breeze+=float3(13,-3,-8)*w;
                    q=frac((q+breeze*t-root)/box+.5)*box-box*.5;
                    float3 nearEdge=abs(q/box);
                    opacity=(1-smoothstep(.38,.49,max(max(nearEdge.x,nearEdge.y),nearEdge.z)))*(.32+.59*light);
                    float3 tip=mul((float3x3)UNITY_MATRIX_V,breeze);
                    angle=atan2(-tip.x,tip.y);
                    size.y*=.7+.8*w;
                }else if(mode<1.5){
                    // Billowing clouds frame the corridor. Their centres
                    // are displaced in depth as well as across the screen.
                    float a=t*.32+seed;
                    q+=float3(cos(a)*2.57,1.8*sin(a*.84),3*sin(a*.92));
                    angle=seed+.05*t;
                    opacity=.9;
                }else if(mode<2.5){
                    // Outward petals slow against the air before turning
                    // upwards. w is event time, not a repeating particle loop.
                    float u=saturate((w-.54*v.color.r)*.21);
                    float a=seed+u*(1.2+light*3.9);
                    float r=1.5+q.x*(1-pow(1-u,4));
                    q=float3(cos(a)*r,q.y*u+sin(u*3.14)*q.z,sin(a)*r);
                    angle=seed+5*u+sin(t*3.72+seed);
                    size*=.92+.37*sin(u*6.283+seed);
                    if(light>=.24)size.x*=.24+.76*abs(cos(seed+u*17));
                    opacity=smoothstep(0,.074,u)*(1-smoothstep(.66,1,u));
                }else{
                    float a=seed+t*(.48+light*.58);
                    float y=frac(v.color.g+t*(.23+v.color.b*.213));
                    q=float3(cos(a)*q.x,q.y*(y-.25),sin(a)*q.x);
                    opacity=.93*sin(3.14*y);angle+=.76*t;
                    if(v.color.a<.1){q=0;opacity=.41+.17*sin(t*3.3);angle=.2*t;}
                }
                float d=length(root+q-_WorldSpaceCameraPos.xyz);
                if(mode<.5)opacity*=smoothstep(1.56,3.93,d);
                else if(mode<1.5)opacity*=smoothstep(10,20,d);
                else opacity*=smoothstep(.38,1.81,d);
                float s,c;sincos(angle,s,c);
                float2 span=uv*size;
                float2 delta=float2(span.x*c-span.y*s,span.y*c+span.x*s);
                float4 eye=mul(UNITY_MATRIX_V,float4(root+q,1));
                eye.xy+=delta;
                o.clip=mul(UNITY_MATRIX_P,eye);
                o.lane=q+mul((float3x3)UNITY_MATRIX_I_V,float3(delta,0));
                o.tip=float4(uv,opacity*sun,seed);
                o.parm=float4(light,v.color.a,mode,d);
                return o;
            }
            half4 Paint(Vary i):SV_Target{
                half2 uv=i.tip.xy;
                half a=i.tip.z;
                half l=i.parm.x,mode=i.parm.z;
                half r=dot(uv,uv);
                float t=_RainSpan.x;
                half3 rgb;
                if(mode<.5){
                    rgb=lerp(half3(.165,.206,.36),half3(.71,.82,1),l);
                    a*=saturate(1-r)*.57;
                }else if(mode<1.5){
                    float2 q=uv*.36+float2(i.tip.w*.33,t*.011);
                    half n=tex2D(_Fleck,q).r;
                    half f=tex2D(_Fleck,q*2.3+float2(t*.023,0)+n*.11).g;
                    half mass=saturate((.82-r+.97*(n-.51)+.53*(f-.46))*3.1);
                    half rim=saturate((r+.26*n+.32*f)*.76);
                    half spark=pow(saturate(cos(2.43*t+i.tip.w*.4)),24)*smoothstep(.51,.9,n);
                    rgb=lerp(half3(.011,.012,.044),half3(.13,.077,.24),rim*.77+.41*f);
                    rgb+=lerp(half3(.27,.58,.79),half3(.62,.33,.78),l)*spark*.94;
                    rgb+=half3(.28,.24,.36)*saturate((f+.78*n-.93)*1.7)*rim;
                    // Always see the next ring, even if a nearby turbulent
                    // wisp covers the front of the camera on a bank.
                    float2 band=i.lane.xy-float2(1,clamp(i.lane.z*.087,-10,0));
                    float radius=length(band);
                    half trail=1-smoothstep(13,27,radius);
                    half wave=sin(.23*i.lane.z+2.38*t+.3*i.lane.y+n*5);
                    rgb+=half3(.14,.09,.32)*saturate((n-.2)*2.2)*(.76+.44*wave);
                    rgb+=half3(.34,.62,.97)*trail*(.27+f+spark);
                    rgb+=half3(.39,.16,.28)*max(0,wave)*rim*f;
                    half border=smoothstep(12.5,23,radius+3.6*(n-.5)+f);
                    a*=mass*lerp(border,1,smoothstep(10,28,i.lane.z));
                }else if(mode<2.5){
                    half k=saturate(1-r);
                    half ridge=abs(uv.x-.26*sin(uv.y*2.7));
                    half petal=saturate((.70-ridge-uv.y*uv.y*.73)*9.0);
                    half rim=saturate((ridge+.66*uv.y*uv.y)*1.58);
                    rgb=lerp(half3(1.38,.66,.15),half3(2.5,2.21,1.32),.5*l+.42*rim);
                    if(l<.24){
                        half spark=saturate(1-abs(uv.x*uv.y)*23);
                        a*=k*k*(.16+.73*spark*spark);
                    }else a*=petal;
                }else{
                    half k=saturate(1-r);
                    rgb=_Petal.rgb*(1.12+1.46*k);
                    half glint=saturate(1-abs(uv.x*uv.y)*19);
                    a*=i.parm.y<.1?k*k*.98:k*glint+.19*k;
                }
                return half4(rgb,saturate(a));
            }
            ENDCG
        }
    }
}
