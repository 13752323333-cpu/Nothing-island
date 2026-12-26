Shader "Kongling/Undersea" {
 SubShader { Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 Pass { Cull Off
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #include "MarineWater.cginc"
    sampler2D _MarineDepth;
    float4 _Mist,_Lamp,_Petal,_Echo,_SeaSun,_Atlas;
    float4 _Memory,_MemoryColor,_Fires[4];
    float3 _Origin,_Diver,_Ruin,_Core;
    float _T,_Lit;
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float kind:TEXCOORD2;float4 c:COLOR;float warm:TEXCOORD3;float3 skin:TEXCOORD4;};
    io vert(appdata_full v){
        io o;
        float k=v.texcoord.x;
        float3 a=v.vertex.xyz;o.skin=a;
        float swim=_T*2.61+unity_ObjectToWorld._m03*.71;
        if(abs(k-11)<.2)a.x+=.29*saturate(-a.y*.34)*sin(swim+a.y*1.56);
        if(abs(k-12)<.2)a.y+=.27*abs(a.x)*sin(swim-abs(a.x)*.92);
        if(abs(k-6)<.22||abs(k-11)<.2)a.x+=.18*max(0,-a.z)*sin(swim+a.z*1.17);
        float3 p=mul(unity_ObjectToWorld,float4(a,1)).xyz;
        float3 q=p-_Origin;
        float wave=sin(_T*.91+q.x*.53+q.z*.37+q.y*.72);
        if(abs(k-3)<.2)p.xz+=float2(.13,.072)*wave*saturate(v.texcoord.y);
        if(abs(k-7)<.2)p+=float3(.31*wave,.47*sin(_T*.31+q.x+q.y*2),.26*cos(_T*.74+q.y));
        if(abs(k-9)<.2)p.y+=SeaWaves(q.xz,_T).x;
        if(abs(k-10)<.2)p.y+=.31*wave;
        o.p=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.n=UnityObjectToWorldNormal(v.normal);
        o.kind=k;o.c=v.color;
        o.warm=0;
        [unroll]for(int j=0;j<4;j++){
            float3 delta=_Fires[j].xyz-q;
            float r2=dot(delta,delta);
            float a=abs(dot(o.n,delta))*rsqrt(max(.01,r2));
            o.warm+=_Fires[j].w*(.19+.81*a)/(1+r2)*saturate(1-r2/169);
        }
        return o;
    }
    float hash(float2 p){
        float3 q=frac(p.xyx*.1031);
        q+=dot(q,q.yzx+33.33);
        return frac((q.x+q.y)*q.z);
    }
    float noise(float2 p){
        float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
        return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
    }
    float3 Through(float path){
        // Separate extinction for red, green and blue. Work in linear light.
        float3 sigma=float3(.071,.016,.008)+float3(.015,.016,.018)*_SeaSun.w;
        return exp(-sigma*max(0,path));
    }
    float2 Projected(float3 q){
        return .5+(q.xz-(q.y+40)*_SeaSun.xz/_SeaSun.y)*_Atlas.x;
    }
    float Shadow(float3 q){
        float2 uv=Projected(q);
        float2 off=float2(.71,.42)*_Atlas.y;
        float4 h=float4(tex2Dlod(_MarineDepth,float4(uv+off,0,0)).r,
                        tex2Dlod(_MarineDepth,float4(uv-off,0,0)).r,
                        tex2Dlod(_MarineDepth,float4(uv+float2(-off.y,off.x),0,0)).r,
                        tex2Dlod(_MarineDepth,float4(uv+float2(off.y,-off.x),0,0)).r);
        return dot(1-smoothstep(.16,.83,h-q.y),float4(.25,.25,.25,.25));
    }
    float SkyAccess(float3 q){
        float roof=tex2Dlod(_MarineDepth,float4(.5+q.xz*_Atlas.x,0,0)).g;
        return 1-smoothstep(.35,2.1,roof-q.y);
    }
    float3 WaterPath(float3 scene,float3 q,float3 dir,float distanceToEye){
        float3 eye=_WorldSpaceCameraPos-_Origin;
        float path=min(123,distanceToEye);
        float3 L=_SeaSun.xyz;
        float phase=pow(saturate(dot(dir,L)),7);
        float3 trans=Through(path);
        // World-space in-scattering. Sample at increasing distances, so
        // a diver under a ledge sees illuminated water past the opening.
        float access=0;
        float shaft=0;
        [unroll]for(int j=0;j<6;j++){
            float t=(j+.5)/6;
            float3 samplePos=eye+dir*(path*t*(.62+.38*t));
            float2 uv=Projected(samplePos);
            float top=tex2Dlod(_MarineDepth,float4(uv,0,0)).r;
            float lit=1-smoothstep(.19,1.21,top-samplePos.y);
            float vertical=SkyAccess(samplePos);
            float light=exp(.022*min(0,samplePos.y));
            access+=light*(.087+.46*vertical+.45*lit);
            float2 s=(uv-.5)/_Atlas.x;
            float2 a=s+float2(.54,-.47)*_T;
            float fronts=sin(dot(a,float2(.37,.28)))+sin(dot(a,float2(.76,-.22))+1.43);
            float crossSea=sin(dot(a,float2(-.82,1.096))+.52*_T+fronts);
            shaft+=lit*light*pow(saturate(.39+.28*fronts+.23*crossSea),4);
        }
        float3 radiance=_Mist.rgb*_Mist.rgb*(_Atlas.z*(.71+.56*saturate(dir.y+.25)+.62*phase));
        radiance*=access/6;
        radiance+=float3(.36,.61,.67)*(_Atlas.z*shaft/6)*(.21+1.51*phase);
        return scene*trans+radiance*(1-trans);
    }
    float3 Ceiling(float3 q,float3 ray){
        float4 swell=SeaWaves(q.xz,_T);
        float2 slope=swell.yz+Capillary(q.xz,_T);
        float3 n=normalize(float3(-slope.x,1,-slope.y));
        float mu=saturate(dot(n,ray));
        // The refracted sky is confined to Snell's window. Outside its
        // critical angle the underside reflects light back into the water.
        float critical=1-1.333*1.333*(1-mu*mu);
        float3 air=normalize(1.333*(ray-mu*n)+n*sqrt(max(.0001,critical)));
        float3 sun=normalize(float3(_SeaSun.x*1.333,_Atlas.w,_SeaSun.z*1.333));
        float disk=saturate(dot(air,sun));
        float3 sky=lerp(float3(.52,.744,.804),float3(.138,.467,.713),saturate(air.y));
        sky+=float3(1,.91,.71)*(.5*pow(disk,18)+6*pow(disk,740));
        float3 internalLight=_Mist.rgb*_Mist.rgb*(.24+.46*mu+.43*swell.w);
        float scatter=pow(saturate(dot(reflect(ray,n),-_SeaSun.xyz)),48);
        internalLight+=float3(.29,.62,.69)*scatter*scatter;
        float transmission=smoothstep(-.011,.023,critical)*(1-WaterFresnel(sqrt(saturate(critical))));
        return _Atlas.z*lerp(internalLight,sky,transmission);
    }
    float4 frag(io i):SV_Target{
        float3 q=i.p-_Origin;
        float3 v=_WorldSpaceCameraPos-i.p;
        float d=length(v);v/=max(.01,d);
        float k=i.kind,depth=max(0,-q.y);
        if(k>7.5 && k<9.5){
            float3 sky=k>8.5?Ceiling(q,-v):float3(.001,.009,.016);
            return float4(sqrt(max(0,WaterPath(sky,q,-v,d))),1);
        }
        if((k>2.5 && abs(k-5)>.2 && k<9.5)||(k>10.5 && k<12.5)){
            bool swimmer=abs(k-6)<.22||k>10.5;
            float fade=swimmer?smoothstep(1.67,2.83,d):smoothstep(.73,1.61,d);
            clip(fade-.0001-frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584)))));
        }
        float3 n=normalize(i.n+.00001);
        if(dot(v,n)<0)n=-n;
        float3 L=_SeaSun.xyz;
        float3 albedo=i.c.rgb;
        float3 an=abs(n);
        float2 uv=an.y>max(an.x,an.z)?q.xz:(an.x>an.z?q.zy:q.xy);
        float grain=.49*noise(uv*.69)+.31*noise(uv*3.37)+.2*noise(uv*12.2);
        float nearDetail=1-smoothstep(7,39,d);
        float rough=.79;
        float relief=0;
        if(k<2.5){
            // Folded sediment, sand crests and pore-scale weathering. Mask
            // fine frequencies by projected footprint to avoid sparkling.
            float silt=step(.5,k)*(1-step(1.5,k))*smoothstep(.55,.93,n.y);
            float2 ripple=float2(.928,.373);
            float current=noise(q.xz*.069);
            float phase=dot(q.xz,ripple)*9.6+10.5*current+2.4*sin(.69*q.z+noise(q.xz*.39)*3.6)+noise(q.xz*.91);
            float crests=smoothstep(.18,.78,current+.27*(noise(q.xz*.47)-.5));
            float roll=sin(phase+.54*sin(phase));
            float aa=1-smoothstep(.45,2.9,fwidth(phase));
            float bed=sin(3.74*q.y+noise(.21*q.xz)*3.3+q.x*.29+grain*2.1);
            float vein=smoothstep(.73,1,bed);
            float grains=noise(uv*58.6);
            float chips=1-smoothstep(.09,.41,length(fwidth(uv))*12);
            float textureValue=.67+.63*grain+(grains-.5)*.47*chips;
            albedo*=textureValue*lerp(.88+.19*vein,1+.059*roll*aa*crests,silt);
            float algae=smoothstep(.47,.73,grain+.12*noise(uv*.16))*saturate(.63+n.y);
            albedo=lerp(albedo,float3(.224,.319,.174),algae*(1-silt)*.63);
            n=normalize(n+float3(.928,0,.373)*cos(phase)*.14*aa*silt*crests);
            relief=(grain-.5)*.1*(1-.68*silt)+vein*.016*(1-silt);
            rough=lerp(.68,.91,silt);
        }
        if(abs(k-5)<.2){
            float patina=smoothstep(.43,.68,grain);
            albedo=lerp(albedo,float3(.142,.342,.296),patina);
            rough=.27+.31*patina;
        }
        float3 dx=ddx(q),dy=ddy(q);
        float3 r1=cross(dy,n),r2=cross(n,dx);
        float det=dot(dx,r1);
        float3 slope=ddx(relief)*r1+ddy(relief)*r2;
        n=normalize(n-clamp(slope*sign(det)/max(1e-6,abs(det)),-.42,.42)*nearDetail);
        float shadow=Shadow(q+n*.12);
        float open=SkyAccess(q+n*.16);
        float3 direct=Through(depth/L.y)*float3(1,.987,.913)*_Atlas.z;
        float3 fill=float3(.045,.091,.109)+Through(depth*.65)*float3(.43,.63,.72);
        fill*=.17+.83*open;
        float2 hit=q.xz+depth*L.xz/L.y;
        float caustic=FocusedLight(hit,depth,_T);
        float nl=saturate(dot(n,L));
        float rim=pow(1-saturate(dot(v,n)),3);
        float3 key=direct*shadow*(1.73+5.2*caustic);
        float3 diffuse=albedo*albedo;
        float3 c=diffuse*(fill*(.59+.31*n.y)*_Atlas.z+key*nl);
        float spec=pow(saturate(dot(normalize(L+v),n)),lerp(139,8,rough));
        c+=key*spec*(.032+.24*(1-rough))*(.61+rim);
        if(abs(k-3)<.2)c+=key*diffuse*.41*saturate(-dot(n,L))*(.7+grain);
        if(abs(k-6)<.22 || (k>10.5&&k<12.5)){
            // Pigmentation follows the animal, even when it turns.
            float2 skin=i.skin.zy+i.skin.x*float2(.43,-.77);
            float mottling=noise(skin*8.7);
            float scales=.54+.46*noise(skin*42.8);
            float dorsal=smoothstep(-.3,.21,i.skin.y+.19*(mottling-.5));
            c*=lerp(1.21,.71,dorsal)*(.82+.38*mottling);
            c+=key*(.008+.021*scales)*(1-dorsal);
            float glint=pow(saturate(dot(n,normalize(L+v))),33);
            c+=direct*shadow*(rim*.29+.34*glint)*scales+diffuse*fill*.59;
            if(abs(k-11)<.2){
                float veins=pow(abs(cos(8*atan2(i.skin.x,i.skin.z+.00001))),16);
                c+=float3(.055,.18,.17)*(.12+rim+.33*veins);
                c+=fill*.18*pow(saturate(-dot(v,L)),2);
            }
        }
        // Story glass, the shell lining and the revealed pearl keep their
        // own response, followed by the same optical path as the seabed.
        if(abs(k-13)<.25){
            float coverage=.12+.98*rim;
            clip(coverage-frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584)))));
            c=diffuse*(.36+rim*.87)+.13;
        }
        if(abs(k-14)<.25)c=diffuse*(.34+.34*nl*shadow)+rim*.16+caustic*shadow*.07;
        if(abs(k-15)<.25){
            float sheen=pow(saturate(dot(n,normalize(v+L))),46);
            float3 nacre=.5+.5*cos(float3(0,2.1,4.2)+rim*7+n.y*4);
            c=diffuse*(.11+.16*nl*shadow+1.09*_Memory.w)+rim*.26+caustic*shadow*.06;
            c+=direct*shadow*sheen*.59+nacre*(.074+.14*rim);
        }
        c+=_MemoryColor.rgb*exp(-distance(i.p,_Memory.xyz)*.55)*_Memory.w*.64;
        if(abs(k-4)<.2||abs(k-10)<.2){
            float beacon=step(9.5,k);
            c+=diffuse*(.51+.78*beacon)*(.91+.09*sin(.81*_T+q.y));
        }
        if(abs(k-7)<.2)c+=float3(.22,.28,.26)*(.061+.5*shadow*open)*_Atlas.z;
        float shrine=distance(i.p,_Ruin+float3(0,4,0));
        float core=distance(i.p,_Core);
        float power=(7+14*fmod(_Lit,2))/(2+shrine*shrine)+(17+18*step(2,_Lit))/(2+core*core);
        float t=max(0,_T-_Echo.w);
        float radius=distance(i.p,_Echo.xyz)-t*17;
        c+=_Lamp.rgb*_Lamp.rgb*((diffuse+.027)*power+.32*exp(-radius*radius*.34-t*.59));
        c+=_Lamp.rgb*_Lamp.rgb*(diffuse+.019)*i.warm;
        float3 torch=_Diver-i.p;
        c+=float3(.39,.512,.56)*diffuse*(k>12.5?.28:1)*(.1+.9*saturate(dot(normalize(torch+.0001),n)))/(1+dot(torch,torch)*.24);
        return float4(sqrt(max(0,WaterPath(c*1.32,q,-v,d))),1);
    }
    ENDCG
 }
 } }
