Shader "Kongling/RainKeeper" {
 SubShader {
    Tags {"Queue"="Geometry+18" "RenderType"="Opaque"}
    Cull Off
    CGINCLUDE
        #include "UnityCG.cginc"
        float _RainTime,_RainMask,_Down,_Strike,_LaneClock,_BellWave,_Knocker,_Near;
        float3 _Dew;
        float4 _Visitor,_VisitorB;
        float _Paired;
        float2 divert(float3 center,float3 actor){
            float3 d=center-actor;
            float edge=length(d.xz);
            return (d.xz+float2(.0001,0))/max(.0001,edge)*
                max(0,1.16-edge)*(1-smoothstep(.99,1.88,abs(d.y)));
        }
        struct io{
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 local:TEXCOORD2;
            float2 type:TEXCOORD3;
            float3 ink:COLOR;
        };
        io vert(appdata_full v){
            io o;
            float3 p=v.vertex.xyz;
            float k=v.texcoord.x;
            float restored=0;
            float3 center=p;
            if(k>3.5 && k<10.5)
                restored=fmod(floor(_RainMask/exp2(k-4)),2);
            if(k>10.5 && k<12.5){
                float scale=k<11.5?27:7;
                float rate=(k<11.5?.26:.31)*(1-2*_Down);
                // Translate each droplet as a unit. Only its vertical lane wraps.
                float phase=frac(k<11.5?_LaneClock*.26:_RainTime*rate);
                float lane=v.texcoord1.x;
                float laneShift=(phase-step(scale,lane+(k<11.5?14:0)+phase*scale))*scale;
                center=float3(v.texcoord.y,lane+laneShift,v.texcoord1.y);
                p.y+=laneShift;
                float2 drift=float2(.29*sin(_RainTime*1.5+center.y*.76+center.z),
                                    .23*cos(_RainTime+lane+center.x));
                center.xz+=drift;
                p.xz+=drift;
                if(k>11.5){
                    // These drops share one mesh and one wrapped lane. Taper at
                    // both ends, and clear the lens before the near depth cut.
                    float3 drop=mul(unity_ObjectToWorld,float4(center,1)).xyz;
                    float lip=smoothstep(.03,.82,min(center.y,7.-center.y));
                    float soften=smoothstep(1.84,5.4,distance(drop,_WorldSpaceCameraPos))*lip;
                    p=center+(p-center)*float3(.49,.65,.49)*soften;
                }

            }else if(k>12.5){
                float u=_RainTime*.48;
                p.xz=mul(float2x2(cos(u),-sin(u),sin(u),cos(u)),p.xz);
                p.y+=.26*sin(_RainTime+p.z);
                center=p;
            }
            o.local=p;o.p=mul(unity_ObjectToWorld,float4(p,1)).xyz;
            if(k>11.5){
                float3 w=mul(unity_ObjectToWorld,float4(center,1)).xyz;
                float2 delta=divert(w,_Visitor.xyz);
                w.xz+=delta;
                if(_Paired>.5)delta+=divert(w,_VisitorB.xyz);
                o.p.xz+=delta;
            }
            o.n=UnityObjectToWorldNormal(v.normal);
            o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
            o.type=float2(k,restored);o.ink=v.color.rgb;
            return o;
        }
        void visibility(io i,float d){
            if(i.type.x>12.5)clip(.48-_Down);
            if(i.type.x>10.5){
                clip(d-1.48);
                if(i.type.x>11.5){
                    float3 v=_Visitor.xyz-_WorldSpaceCameraPos;
                    float3 w=i.p-_WorldSpaceCameraPos;
                    float along=saturate(dot(w,v)/max(.01,dot(v,v)));
                    clip(length(w-along*v)-(.18+.84*along));
                }
            }
            if(i.type.x>11.5 && _Near>.01){
                // Open the screen-facing half as the swimmer comes close.
                // The same cut belongs in the camera depth pass.
                float2 visitor=_WorldSpaceCameraPos.xz-unity_ObjectToWorld._m03_m23;
                float facing=dot(i.local.xz,normalize(visitor+1e-5));
                float mask=lerp(5.6,i.type.x>12.5?-.42:.16,_Near);
                clip(mask-facing+.08*sin(i.local.y*4+_RainTime));
            }
        }
    ENDCG
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        // World-space light, object-space casting marks. No sliding highlights
        // baked into the metal as the lens moves under the lip.
        float hash(float3 p){
            p=frac(p*.1031);
            p+=dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z);
        }
        float pits(float3 p){
            float3 q=floor(p),f=frac(p); f=f*f*(3-2*f);
            float2 ab=float2(0,1);
            float base=lerp(lerp(hash(q),hash(q+ab.yxx),f.x),
                            lerp(hash(q+ab.xyx),hash(q+ab.yyx),f.x),f.y);
            float top=lerp(lerp(hash(q+ab.xxy),hash(q+ab.yxy),f.x),
                           lerp(hash(q+ab.xyy),hash(q+1),f.x),f.y);
            return lerp(base,top,f.z);
        }
        float3 copper(io i,float3 v,float3 n,float d){
            float3 p=i.local;
            float fine=1-smoothstep(9,41,d);
            float3 pattern=p*lerp(1,14,_Knocker);
            float age=.55*pits(pattern*2.1)+.31*pits(pattern*8.7)+.14*pits(pattern*36);
            float dents=(pits(pattern*21)-.5)*fine;
            float gilt=step(.5,i.type.x);
            float sky=saturate(n.y*.53+.48);
            float r=length(p.xz);
            float facing=dot(n.xz,p.xz/max(.01,r));
            float inside=smoothstep(.06,.84,-facing)*(1-smoothstep(7.6,10,p.y))*(1-_Knocker);
            float a=atan2(p.x,-p.z+.0001);
            float flank=smoothstep(2.9,3.25,r)*(1-gilt)*saturate(facing);
            // Water curls under the shoulder and a second, scalloped border
            // below. The antialiasing width follows the actual projected size.
            float wave=abs(frac(a*(42/6.2831853)+.5)-.5)*2;
            float y=p.y+.39*cos(7*a);
            float mark=min(abs(abs(p.y-8.961)-(.071+.269*wave)),abs(y-2.951-.096*cos(56*a)));
            float softness=max(.006,min(.067,fwidth(mark)));
            float engraving=(1-smoothstep(.017,.017+softness,mark))*flank;
            float patina=smoothstep(.53,.76,age+dents*.2);
            float3 alloy=lerp(i.ink,float3(.098,.39,.375),patina*lerp(.91,.59,gilt));
            alloy=lerp(alloy,float3(.99,.745,.369),engraving*.84);
            float3 l=normalize(float3(.64,.71,-.32));
            float key=saturate(.16+.84*dot(n,l));
            float3 refl=reflect(-v,n);
            float3 sun=normalize(float3(.402,.233,.885));
            float kick=saturate(dot(n,sun));
            float rim=pow(1-saturate(dot(n,v)),3);
            float glint=pow(saturate(dot(refl,l)),lerp(58,18,patina));
            float dawn=pow(saturate(dot(refl,sun)),36);
            float cloud=smoothstep(.02,.22,refl.y)*(1-smoothstep(.22,.51,refl.y));
            float occlusion=.75+.34*age+.24*dents;
            float3 shade=lerp(float3(.173,.206,.214),float3(.59,.686,.718),sky);
            float3 col=alloy*(shade+key*float3(.76,.63,.418)+kick*float3(.56,.38,.16));
            col*=occlusion*(1-.58*inside);
            col+=float3(.99,.82,.54)*(glint*.394+dawn*.714+rim*.19)*(1-.68*patina);
            col+=lerp(float3(.27,.53,.62),float3(.92,.63,.32),gilt)*cloud*(.23+rim*.45);
            float waveFront=1-smoothstep(.05,1.23,abs(p.y-(_BellWave*6.75-1.6)));
            float halo=inside*(.22+_Strike*.39)+waveFront*smoothstep(0,.33,_BellWave);
            col+=float3(1,.66,.27)*(halo*(.39+.46*gilt+engraving)+_Strike*rim*.19);
            return col;
        }
        float4 frag(io i):SV_Target{
            float k=i.type.x;
            float3 delta=_WorldSpaceCameraPos-i.p;
            float d=length(delta);
            float3 v=delta/max(.001,d);
            float3 n=normalize(i.n+.0001);
            if(dot(n,v)<0)n=-n;
            float rim=pow(1-saturate(dot(v,n)),3);
            float3 l=normalize(float3(.56,.75,-.41));
            float lit=saturate(dot(n,l)*.63+.41);
            float3 c=0;
            UNITY_BRANCH if(k<1.5)c=copper(i,v,n,d);
            else if(k<2.5)c=i.ink*(.86+lit*.27+_Strike*.55)+rim*.3;
            else if(k<3.5){
                float silk=pow(saturate(dot(reflect(-v,n),l)),14);
                c=i.ink*(.51+.61*lit+.08*sin(_RainTime*3));
                c+=float3(.99,.52,.24)*(.18*rim+.27*silk+_Strike*.17);
            }else if(k<10.5){
                float pulse=sin(_RainTime*2.3+k);
                float3 bruise=float3(.057,.124,.149)+float3(.123,.269,.238)*(rim+.13*pulse);
                float chime=1-smoothstep(.06,.54,abs(_BellWave-.29-(k-4)*.38));
                chime*=smoothstep(0,.24,_BellWave);
                float3 reflection=reflect(-v,n);
                float spec=pow(saturate(dot(reflection,l)),57);
                float band=pow(saturate(1-abs(reflection.y-.21)),14);
                float3 core=i.ink*(.62+.19*lit+.062*pulse+.23*max(0,-n.y));
                float3 glass=core+(.39*rim+_Strike*.2+chime)*float3(.93,.96,1);
                c=lerp(bruise,glass,i.type.y)+(.24*band+spec*.83)*float3(1,.93,.78);
            }else{
                float3 fresh=k<11.5?i.ink:_Dew;
                float3 dark=float3(.05,.116,.127)+float3(.127,.223,.202)*rim;
                if(k>11.5){
                    float edge=pow(saturate(.5+.5*sin(i.local.y*5.2-_RainTime*2.1)),8);
                    dark+=_Dew*(.05+.14*_Near+edge*.34);
                }
                c=lerp(dark,fresh*(1.34+_Strike)+rim*.2,_Down);
            }
            visibility(i,d);
            float fog=1-exp(-max(0,d-26)*.0047);
            c=lerp(c,float3(.55,.78,.89),fog);
            if(k>11.5)c=lerp(c,float3(.085,.31,.4),smoothstep(14,62,d));
            return float4(c,1);
        }
        ENDCG
    }
    // CloudSea reconstructs the foreground from the built-in camera depth
    // texture. Use the same deformation and cutouts, including reversed rain.
    Pass {
        Tags {"LightMode"="ShadowCaster"}
        ZWrite On
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment depth
        float4 depth(io i):SV_Target{
            visibility(i,length(_WorldSpaceCameraPos-i.p));
            return 0;
        }
        ENDCG
    }
 }
}
