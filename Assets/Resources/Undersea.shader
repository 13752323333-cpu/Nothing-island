Shader "Kongling/Undersea" {
 SubShader { Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 Pass { Cull Off
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #include "MarineWater.cginc"
    #include "SongWhale.cginc"
    #include "Kiln.cginc"
    #include "YieldingLeaves.cginc"
    #include "ReefStroke.cginc"
    #include "HarborStroke.cginc"
    #include "ReefTone.cginc"
    #include "SilkPaint.cginc"
    sampler2D _MarineDepth,_InkSheet,_Sediment;
    float4 _Mooring;
    float4 _AnimalPortrait;
    float _ClearSight;
    float4 _Mist,_Lamp,_Petal,_Echo,_SeaSun,_Atlas;
    float4 _Memory,_MemoryColor,_Fires[4],_RuinBeam,_CaveBeam;
    float4 _RainScar;
    float3 _Origin,_Diver,_Ruin,_Core;
    float4 _SwimPartner;
    float _T,_Lit,_Calf;
    float4 _Song;
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float kind:TEXCOORD2;float4 c:COLOR;float warm:TEXCOORD3;float3 skin:TEXCOORD4;float2 ink:TEXCOORD5;float3 reef:TEXCOORD6;};
    io vert(appdata_full v){
        io o;
        float k=v.texcoord.x;
        float3 a=v.vertex.xyz;o.skin=a;o.ink=v.texcoord1.xy;
        if(k>23.5 && k<25.5)a=SongWhaleStroke(a,_T*(1.+.33*_Calf)+1.61*_Calf);
        o.reef=0;
        if(v.texcoord.y<-31.5 && (abs(k-6)<.2 || (k>10.5 && k<12.5))){
            float tag=-v.texcoord.y-32;
            float family=floor(tag*.125);
            o.reef=float3(family+1,tag-8*family,_FinBeat.w);
            if(family>6.5)QuayStroke(a,v.normal,o.reef.x,k);
            else ReefStroke(a,v.normal,o.reef.x,k);
        }else{
            float swim=_T*2.61+unity_ObjectToWorld._m03*.71;
            if(abs(k-11)<.2)a.x+=.29*saturate(-a.y*.34)*sin(swim+a.y*1.56);
            if(abs(k-12)<.2)a.y+=.27*abs(a.x)*sin(swim-abs(a.x)*.92);
            if(abs(k-6)<.22||abs(k-11)<.2)a.x+=.18*max(0,-a.z)*sin(swim+a.z*1.17);
        }
        float3 p=mul(unity_ObjectToWorld,float4(a,1)).xyz;
        float3 q=p-_Origin;
        float wave=sin(_T*.91+q.x*.53+q.z*.37+q.y*.72);
        if(abs(k-3)<.2 && v.texcoord.y<-.5){
            float2 root=mul(unity_ObjectToWorld,float4(v.texcoord1.x,0,v.texcoord1.y,1)).xz;
            p=SwayFrond(p,root,-1-v.texcoord.y,float2(.13,.072)*wave);
        }
        if(abs(k-7)<.2)p+=float3(.31*wave,.47*sin(_T*.31+q.x+q.y*2),.26*cos(_T*.74+q.y));
        if(abs(k-9)<.2)p.y+=SeaWaves(q.xz,_T).x;
        if(abs(k-10)<.2)p.y+=.31*wave;
        o.p=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.n=UnityObjectToWorldNormal(v.normal);
        o.kind=k;o.c=v.color;
        // Static rock, metal and coral carry baked light in the second UV component.
        o.warm=(k<2.5 || abs(k-5)<.2 || abs(k-16)<.2 || abs(k-20)<.2 || abs(k-21)<.2 || abs(k-23)<.2)?v.texcoord.y*1.72:0;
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
    float3 HarborPaint(float3 col,float2 tag,float3 p,float2 uv,float d){
        // Pigment in the unbent animal's frame. The iris already has
        // corneal highlights, so it receives no spots or shell ridges.
        if(abs(tag.y-2.)<.21 || d>3.8)return col;
        float species=tag.x;
        float detail=1.-smoothstep(1.29,3.8,d);
        float3 c=col;
        float2 q=p.zy+float2(p.x*.41,abs(p.x)*.77);
        if(species<8.5){
            if(abs(tag.y-4.)<.21){
                float rings=cos(uv.x*941.+1.03*sin(uv.y*24.));
                float crest=sin(uv.y*226.+.6*cos(uv.x*51.));
                c*=.96+.105*rings+.068*crest;
            }else{
                float freckle=noise(q*67.)+.33*noise(q*28.);
                c*=.91+.25*noise(q*29.)-.45*smoothstep(.801,.993,freckle);
                c+=.178*smoothstep(.89,.99,noise(q*119.));
            }
        }else if(abs(species-10.)<.2){
            float spot=noise(q*26.)+.21*noise(q*41.);
            c*=.63+.63*noise(q*11.);
            c+=float3(.225,.124,.031)*smoothstep(.607,.818,spot)*smoothstep(-.21,.132,p.y);
        }else if(abs(species-12.)<.2 && tag.y<.2){
            // A flat projection stretches marks into streaks on the crown.
            // Intersect the curved skin with sparse pigment in three dimensions.
            float3 cell=p*9.1;
            float3 whole=floor(cell);
            float2 seed=ReefSeed(whole.xy+whole.z*float2(5.39,7.37));
            float radius=length(frac(cell)-.5-(seed.xyx-.5)*.47);
            float spots=(1.-smoothstep(.096,.164,radius))*smoothstep(.17,.29,seed.x);
            float bump=length(frac(p*69.)-.5);
            c*=.96+.186*(1.-smoothstep(.165,.42,bump));
            c=lerp(c,float3(.024,.014,.009),spots*.93);
        }else if(species>12.5){
            float fleck=noise(q*61.);
            c*=.88+.23*fleck;
            c+=.093*pow(fleck,6.);
        }
        return lerp(col,c,detail);
    }
    float3 Through(float path){
        // Separate extinction for red, green and blue. Work in linear light.
        float3 sigma=float3(.047,.014,.007)+float3(.014,.016,.017)*_SeaSun.w;
        return exp(-sigma*max(0,path)*lerp(1,.64,saturate(_ClearSight)));
    }
    float2 Projected(float3 q){
        return MarineProjection(q,_SeaSun.xyz,_Atlas.x);
    }
    float Shadow(float3 q){
        return MarineKey(_MarineDepth,q,_SeaSun.xyz,_Atlas.x,_Atlas.y);
    }
    float SkyAccess(float3 q){
        return MarineSky(_MarineDepth,q,_Atlas.x);
    }
    // Approximate forward scatter in the short, lit water column around
    // a pearl. Stop at the first opaque surface, including the near wall.
    float Halo(float3 lateral,float t){
        float d2=dot(lateral,lateral);
        float beam=saturate(1-d2/43);
        return beam*beam*exp2(-.043*t)*saturate(t*.42)/(.89+d2*.83);
    }
    // An analytic shaft in local water space, stopped at the visible
    // surface. Sampling the nearest approach avoids extra ray-march steps.
    float2 Ribbon(float3 eye,float3 ray,float path,float4 shape){
        float t=clamp(dot(-eye,ray),0,path);
        float3 p=eye+ray*t;
        float halo=Halo(p,t);
        float range2=dot(eye,eye);
        float2 glow=float2(halo,0);
        [branch] if(range2<1600){
            float side=p.x>=0?1:-1;
            float2 slope=float2(shape.x*(shape.y>0?side:1),.17);
            float2 a=eye.xz-slope*eye.y-float2(side*shape.y,0);
            float2 b=ray.xz-slope*ray.y;
            t=clamp(-dot(a,b)/max(.02,dot(b,b)),0,path);
            float2 impact=a+b*t;
            float height=eye.y+t*ray.y;
            float r=shape.z*clamp(1-.038*height,.59,1.5);
            float falloff=exp2(-1.87*dot(impact,impact)/(r*r));
            float cut=saturate((height+4.5)*.28)*saturate((13-height)*.22);
            float shaft=shape.w*falloff*cut*saturate((path-t)*.81)*saturate(t*.43)*exp2(-.047*t);
            glow.y=shaft*saturate((1600-range2)/700);
        }
        return glow;
    }
    // An analytic penumbra from the swimmer's capsule on nearby solid
    // surfaces. Broaden the footprint with depth below the swimmer.
    float2 SwimShade(float3 foot,float3 receiver,float3 light){
        float3 v=foot-receiver;
        float r2=dot(v,v);
        if(r2>=81.)return 0.;
        float contact=.32*exp2(-1.21*r2);
        v.y+=1.;
        float t=dot(v,light);
        float3 delta=v-t*light;
        float3 axis=float3(0,1,0)-light.y*light;
        delta-=axis*clamp(dot(axis,delta)/max(.06,dot(axis,axis)),-.55,.55);
        float width=.34+.13*max(0.,t);
        float projected=exp2(-1.5*dot(delta,delta)/(width*width));
        float fade=smoothstep(.1,.82,t)*(1.-smoothstep(1.3,7.8,t));
        return float2(contact,.73*projected*fade);
    }
    float3 WaterPath(float3 scene,float3 q,float3 dir,float distanceToEye){
        float3 eye=_WorldSpaceCameraPos-_Origin;
        float path=min(123,distanceToEye);
        float3 L=_SeaSun.xyz;
        float phase=pow(saturate(dot(dir,L)),7);
        float3 trans=Through(path);
        // World-space in-scattering. Sample at increasing distances, so
        // a diver under a ledge sees illuminated water past the opening.
        const int samples=4;
        float access=0;
        float shaft=0;
        float3 toPearl=_Core-_WorldSpaceCameraPos;
        // Inside the roof, a short submerged segment has neither open
        // sky nor direct sun. Fade the shortcut before the mouth.
        float covered=saturate((16-length(toPearl))*.34)*saturate((22-path)*.22);
        [branch] if(covered<1){
            // A long view across the basin crosses many sunlit bands per
            // sample. Blend unresolved bands into haze instead of stretching
            // four isolated highlights into bright walls behind the reefs.
            float2 span=(dir.xz-dir.y*L.xz/L.y)*(path/samples);
            float resolved=rsqrt(1+.058*dot(span,span));
            [unroll]for(int j=0;j<samples;j++){
                float t=(j+.5)/samples;
                float3 samplePos=eye+dir*(path*t*(.62+.38*t));
                float2 uv=Projected(samplePos);
                float top=tex2Dlod(_MarineDepth,float4(uv,0,0)).r;
                float lit=1-smoothstep(.19,1.21,top-samplePos.y);
                float vertical=SkyAccess(samplePos);
                float light=exp(.019*min(0,samplePos.y));
                // Use the diffuse sky term across unresolved shadow edges.
                // Direct lighting on the seabed still uses the full depth map.
                float sun=lerp(vertical,lit,resolved);
                access+=light*(.16+.37*vertical+.47*sun);
                float2 s=(uv-.5)/_Atlas.x;
                float2 a=s+float2(.27,-.22)*_T;
                float fronts=sin(dot(a,float2(.37,.28)))+sin(dot(a,float2(.76,-.22))+1.43);
                float crossSea=sin(dot(a,float2(-.82,1.096))+.52*_T+fronts);
                float ribbons=saturate(.39+.29*fronts+.21*crossSea);
                float bands=ribbons*ribbons;
                shaft+=sun*light*lerp(.075,bands*bands,resolved);
            }
        }
        access=lerp(access,.16*samples*exp(.019*(eye.y+dir.y*path*.47)),covered);
        shaft*=1-covered;
        float3 waterHue=lerp(_Mist.rgb*_Mist.rgb,float3(.008,.115,.292),.39);
        float3 radiance=waterHue*(_Atlas.z*(.70+.81*saturate(dir.y+.33)+.72*phase));
        radiance*=access/samples;
        radiance+=float3(.54,.86,.91)*(_Atlas.z*shaft/samples)*(.48+1.44*phase);
        float3 a=_WorldSpaceCameraPos;
        // Water carries a weak cool reflection around the recess.
        float backGlow=saturate(1-length(q-(_Core-_Origin))/17);
        float3 accent=_Lamp.rgb*_Lamp.rgb;
        float3 bounced=lerp(float3(.019,.048,.092),accent*.19,.43);
        radiance+=bounced*backGlow;
        float3 gate=_Ruin+float3(0,4,0);
        float2 litGate=Ribbon(a-gate,dir,path,_RuinBeam);
        float2 litCore=Ribbon(a-_Core,dir,path,_CaveBeam);
        float bloom=litCore.x+.77*litGate.x;
        float beams=litCore.y+litGate.y;
        float3 glint=lerp(_Lamp.rgb*_Lamp.rgb,float3(.53,.86,1),.23);
        float3 water=scene*trans+radiance*(1-trans)+glint*bloom*.32+accent*beams*.54;
        // Adapt once for the whole view near the brighter pearls, keeping
        // the narrow light shaft distinct from the surrounding stone.
        float close=1.-smoothstep(16.,225.,dot(toPearl,toPearl));
        float bright=smoothstep(.40,.86,dot(accent,float3(.24,.68,.08)));
        return water*(1.-.35*close*bright);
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
        if((k>3.5 && abs(k-5)>.2 && k<9.5)||(k>10.5 && k<12.5)){
            bool swimmer=abs(k-6)<.22||k>10.5;
            float fade=swimmer?smoothstep(1.67,2.83,d):smoothstep(.73,1.61,d);
            if(i.reef.x>.5){
                float nearPlane=clamp(.21+.18*i.reef.z,.27,.82);
                fade=i.reef.x>7.5?1.:smoothstep(nearPlane,nearPlane+.45,d);
            }
            if(_AnimalPortrait.w>0 && distance(i.p,_AnimalPortrait.xyz)<1.7*_AnimalPortrait.w)
                fade=1.;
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
        // Local silt beds follow the real outline of the buried parts.
        float2 bedUV=(q.xz-_Mooring.xz)*_Mooring.w;
        float apron=(1-smoothstep(.352,.435,max(abs(bedUV.x),abs(bedUV.y))))*nearDetail;
        float4 foot=tex2D(_Sediment,bedUV+.5);
        foot.rgb*=apron;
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
            float scour=foot.g*(.78+.63*grain);
            phase+=silt*(scour*2.1+foot.b*1.49);
            crests*=1-saturate(scour+.6*foot.b);
            float roll=sin(phase+.54*sin(phase));
            float aa=1-smoothstep(.45,2.9,fwidth(phase));
            float beds=q.y*2.92+noise(.19*q.xz)*4.3+q.x*.26+grain*2.1;
            float bed=sin(beds+1.84*sin(q.x*.48+q.z*.32)+.52*sin(q.z*1.23));
            float vein=smoothstep(.73,1,bed);
            float grains=noise(uv*58.6);
            float chips=1-smoothstep(.09,.41,length(fwidth(uv))*12);
            float textureValue=.74+.5*grain+(grains-.5)*.29*chips;
            albedo*=textureValue*lerp(.92+.13*vein,1+.103*roll*aa*crests,silt);
            float algae=smoothstep(.47,.73,grain+.12*noise(uv*.16))*saturate(.63+n.y);
            albedo=lerp(albedo,float3(.224,.319,.174),algae*(1-silt)*.63);
            n=normalize(n+float3(.928,0,.373)*cos(phase)*.21*aa*silt*crests);
            relief=(grain-.5)*.1*(1-.68*silt)+vein*.016*(1-silt);
            rough=lerp(.68,.91,silt);
            float deepSilt=saturate(.51*sqrt(foot.r)+.69*scour+.23*foot.b);
            float ridge=saturate((foot.b-foot.r)*1.31)*(.66+.34*grains);
            albedo*=lerp(float3(1,1,1),float3(.48,.57,.52),deepSilt*silt);
            albedo+=silt*ridge*float3(.129,.094,.063);
            relief+=silt*(.029*ridge-.016*deepSilt);
        }
        if(abs(k-5)<.2){
            float patina=smoothstep(.53,.76,grain);
            albedo=lerp(albedo,float3(.142,.342,.296),patina);
            rough=.27+.31*patina;
        }
        // Keep the weave in object space and filter at its pixel footprint.
        if(abs(k-20)<.2){
            float2 loom=i.skin.xy+float2(.23,.14)*i.skin.z;
            float2 yarn=loom*float2(168,141);
            float2 visibleThread=1-smoothstep(.72,2.9,fwidth(yarn));
            float2 threadWave=cos(yarn+.39*sin(.5*yarn.yx))*visibleThread;
            float fabric=dot(threadWave,float2(.61,.39))*nearDetail;
            albedo*=.94+.11*grain+.086*fabric;
            relief=.00136*fabric;
            rough=.84;
        }
        if(abs(k-21)<.2){
            float2 plank=float2(i.skin.x*.52,i.skin.z+i.skin.y*.38);
            float curl=noise(plank*float2(.48,2.82));
            float fibres=plank.y*81+curl*13+.6*sin(plank.x*3.7);
            float lines=sin(fibres+.77*sin(fibres))*(1-smoothstep(.33,2.8,fwidth(fibres)));
            float weather=smoothstep(.46,.74,grain+.11*curl);
            albedo*=.92+.21*curl+.073*lines;
            albedo=lerp(albedo,float3(.31,.43,.37),weather*.34);
            relief=.0027*lines+.011*curl;
            rough=.65+.21*weather;
        }
        if(abs(k-22)<.2)rough=.17;
        if((k<.5 || k>1.5) && k<23.5){
            float above=q.y-_Mooring.y-14*(foot.a-.5);
            float edge=apron*(1-smoothstep(.028,.21,abs(above)+.088*(grain-.51)));
            edge*=saturate(foot.r*2.2+foot.g);
            albedo=lerp(albedo,float3(.49,.478,.359)*(.74+.37*grain),.52*edge);
            rough=lerp(rough,.88,edge);
        }
        float3 dx=ddx(q),dy=ddy(q);
        float3 r1=cross(dy,n),r2=cross(n,dx);
        float det=dot(dx,r1);
        float3 slope=ddx(relief)*r1+ddy(relief)*r2;
        n=normalize(n-clamp(slope*sign(det)/max(1e-6,abs(det)),-.42,.42)*nearDetail);
        float shadow=Shadow(q+n*.12);
        float2 swimmer=SwimShade(_Diver,i.p,L);
        if(_SwimPartner.w>.5)swimmer=max(swimmer,SwimShade(_SwimPartner.xyz,i.p,L));
        shadow*=1.-swimmer.y;
        float open=SkyAccess(q+n*.16);
        // The broad skylight reaches into blue shadow. The narrow transmitted
        // lobe keeps some green at the shallow end of the descending path.
        float3 direct=Through(depth/L.y)*float3(1.28,1.04,.89)*_Atlas.z;
        float3 fill=float3(.045,.091,.109)+Through(depth*.65)*float3(.43,.63,.72);
        fill*=.20+.80*open;
        float3 coldBounce=float3(.062,.158,.258)*(1-open)*(.77+.23*n.y);
        fill+=coldBounce;
        // Project the same wave folds onto sand, masonry and passing fish.
        float2 hit=q.xz+depth*L.xz/L.y;
        float caustic=FocusedLight(hit,depth,_T);
        float nl=saturate(dot(n,L));
        float rim=pow(1-saturate(dot(v,n)),3);
        float3 key=direct*shadow*(1.48+9.4*caustic);
        float stripe=.5+.5*cos(dot(hit,float2(.23,-.35))+.49*_T+sin(hit.y*.34-_T*.26));
        key*=.76+.63*stripe;
        float3 diffuse=albedo*albedo;
        float3 c=diffuse*(fill*(.59+.31*n.y)*_Atlas.z+key*nl);
        float spec=pow(saturate(dot(normalize(L+v),n)),lerp(139,8,rough));
        c+=key*spec*(.032+.24*(1-rough))*(.61+rim);
        if(abs(k-3)<.2){
            float tissue=.73+.56*grain;
            c+=key*diffuse*.57*saturate(-dot(n,L))*tissue;
            c+=diffuse*(.074+.15*rim)*tissue;
        }
        if(abs(k-5)<.2){
            // Deep bronze takes a cool reflection along its turned edges.
            c+=diffuse*(.21+.28*rim)+float3(.024,.13,.157)*rim;
        }
        if(abs(k-20)<.2)c+=diffuse*(.21+.25*rim+.14*grain);
        if(abs(k-22)<.2){
            float lens=pow(saturate(dot(n,normalize(L+v))),52);
            c+=diffuse*.27+float3(.11,.19,.23)*rim*rim+key*lens*.4;
        }
        if(abs(k-23)<.2){
            float stria=sin(i.skin.y*15+grain*6);
            float3 pearl=.5+.5*cos(float3(.4,2.3,4.2)+rim*5+n.y*2.7+.36*stria);
            c+=diffuse*(.22+.23*rim+.12*grain)+pearl*(.038+.112*rim)*nearDetail;
        }
        if(abs(k-16)<.2){
            float calyx=.7+.38*grain;
            c+=diffuse*calyx*(.27+.25*rim+.089*n.y);
            c+=float3(.14,.18,.16)*rim*rim;
        }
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
            if(abs(k-11)<.2 && i.reef.x<7.5){
                float veins=pow(abs(cos(8*atan2(i.skin.x,i.skin.z+.00001))),16);
                c+=float3(.055,.18,.17)*(.12+rim+.33*veins);
                c+=fill*.18*pow(saturate(-dot(v,L)),2);
            }
        }
        if(k>23.5 && k<25.5){
            float2 uvHide=i.skin.zy*float2(3.4,8)+i.skin.x*float2(1.87,-.94);
            float freckle=noise(uvHide)+.45*noise(uvHide*5.7);
            float shimmer=.5+.5*sin(_T*1.94-i.skin.z*3.15);
            c+=diffuse*(.36+.19*freckle)+float3(.006,.063,.124)*rim*(.44+freckle);
            float travel=saturate((1.77-i.skin.z)/3.15);
            float front=1.-smoothstep(.024,.39,abs(_Song.x-1.15*travel));
            float ringing=lerp(.27,.66,_Song.y);
            float reply=_Song.z;
            float call=front*ringing+reply*(.68+.21*shimmer);
            float3 tide=lerp(float3(.14,.74,.95),float3(1.,.557,.114),reply);
            c+=tide*call*.21*pow(saturate(1.-abs(i.skin.y-.297)),8.);
            c+=_Calf*(float3(.036,.18,.27)+.39*rim*float3(.42,.91,1.));
            if(k>24.5)c+=tide*(.28+.34*shimmer+1.43*call+.42*_Song.w);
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
        UNITY_BRANCH if(k>25.5){
            bool paperInk=abs(k-38.)<.2;
            float3 art=Kiln(paperInk?32.:k,albedo,i.skin,n,v,L,float3(.65,.88,1.),_T,_Memory.w,d);
            if(paperInk){
                float bleed=tex2Dlod(_InkSheet,float4(i.ink,0,0)).a;
                art=lerp(art,float3(.169,.083,.078),smoothstep(.05,.69,bleed));
            }
            c=art*art*(.78+.22*shadow)+caustic*shadow*albedo*.19;
        }
        if(_Memory.w>0)c+=_MemoryColor.rgb*exp(-distance(i.p,_Memory.xyz)*.55)*_Memory.w*(k>25.5?.23:.64);
        if(abs(k-4)<.2)c+=diffuse*.56*(.93+.07*sin(.81*_T+q.y));
        if(abs(k-17)<.2){
            float glass=pow(saturate(dot(v,n)),2);
            float side=pow(1-abs(n.y),2);
            float3 lamp=lerp(diffuse,_Lamp.rgb*_Lamp.rgb,.68);
            float3 glaze=Kiln(28.,albedo,i.skin,n,v,L,float3(.62,.854,.852),_T,.58,d);
            float grainInPaper=.86+.26*KilnNoise(i.skin*float3(31.,89.,34.));
            c=lamp*grainInPaper*(.21+glass*.52+side*.19)+_Lamp.rgb*glass*.31;
            c+=glaze*glaze*(.26+.17*rim)*(.69+.31*shadow);
        }
        if(abs(k-18)<.2){
            // Porcelain ribs, parchment and the edges of the lotus.
            float3 porcelain=Kiln(28.,albedo,i.skin,n,v,L,float3(.67,.881,.948),_T,.67,d);
            c=lerp(c,porcelain*porcelain*(.67+.33*shadow),.61);
            c+=diffuse*(.13+.23*rim+.14*grain+.13*nl)+rim*.031;
        }
        if(abs(k-19)<.2){
            float fresnel=pow(1-saturate(dot(v,n)),2);
            float3 dispersion=.5+.5*cos(float3(2.1,0,4.2)+dot(n,v)*7+q.y*.54);
            float seam=smoothstep(.79,.98,cos(q.y*1.26+q.x*1.75+grain*.77));
            c+=diffuse*(.14+.28*seam+fresnel)+dispersion*(.064+.24*fresnel);
            c+=float3(.12,.49,.71)*pow(saturate(dot(reflect(-v,n),L)),17);
        }
        if(abs(k-10)<.2){
            float shine=pow(saturate(dot(n,normalize(v+float3(-.37,.58,.28)))),22);
            c=diffuse*(.27+.68*nl)+rim*float3(.28,.64,.86)+shine*1.5;
        }
        if(abs(k-7)<.2)c+=float3(.22,.28,.26)*(.061+.5*shadow*open)*_Atlas.z;
        float shrine=distance(i.p,_Ruin+float3(0,4,0));
        float core=distance(i.p,_Core);
        float3 toCore=_Core-i.p;
        float3 toRuin=_Ruin+float3(0,4,0)-i.p;
        float coreN=saturate(dot(n,toCore)/max(.02,core));
        float gateN=saturate(dot(n,toRuin)/max(.02,shrine));
        float power=(18+17*fmod(_Lit,2))*(.28+.89*gateN)/(2+shrine*shrine)
                   +(28+23*step(2,_Lit))*(.26+.93*coreN)/(2+core*core);
        // Faint blue water bounce in the grotto, never a second sun.
        c+=float3(.053,.28,.49)*diffuse*(.6+rim)*saturate(1-core/21);
        float t=max(0,_T-_Echo.w);
        float3 lumen=_Lamp.rgb*_Lamp.rgb;
        float warmLight=saturate((lumen.r-lumen.b)*1.86);
        float3 spill=lerp(lumen,float3(1,.49,.19),.21*warmLight);
        float beacon=1-step(.21,abs(k-10));
        c+=spill*(diffuse+.029)*power*(1-.92*beacon);
        if(t<12){
            float radius=distance(i.p,_Echo.xyz)-t*17;
            c+=lumen*.32*exp(-radius*radius*.34-t*.59);
        }
        c+=spill*(diffuse+.042)*i.warm*(1-.92*step(16.5,k)*(1-step(19.5,k)));
        float3 torch=_Diver-i.p;
        c+=float3(.39,.512,.56)*diffuse*(k>12.5?.28:1)*(.1+.9*saturate(dot(normalize(torch+.0001),n)))/(1+dot(torch,torch)*.24);
        c*=1.-swimmer.x*(1.-beacon);
        // Local, reversible ink in the actual water column. Leave the light
        // path, cave exits and the rest of the sea visible in both states.
        [branch] if(i.reef.x>.5){
            // Only the animal carries pigment. Apply before scattering,
            // in the linear space used by the undersea lighting model.
            c=ReefTone(c,i.reef,i.skin,i.ink,albedo,n,v,d);
            if(i.reef.x>7.5)c=HarborPaint(c,i.reef.xy,i.skin,i.ink,d);
            c=SilkCoat(sqrt(max(c,0.)));
            c*=c;
        }
        float radiusToStory=distance(i.p,_RainScar.xyz);
        if(radiusToStory<19 && abs(_RainScar.w)>.5){
            float area=1-smoothstep(3,19,radiusToStory);
            if(_RainScar.w<0){
                float stain=.5+.5*sin(i.p.y*1.9+sin(i.p.z*1.77)+i.p.x*1.57-_T*.71);
                float gray=dot(c,float3(.26,.62,.12));
                c=lerp(c,gray*float3(.56,.36,.82),area*(.36+.29*stain)*(k>23.5?.39:1.));
            }else{
                float front=radiusToStory-(2-_RainScar.w)*18;
                c+=lumen*area*(.068+exp(-front*front*.28)*.82*saturate((_RainScar.w-1)*5));
            }
        }
        float3 result=WaterPath(c*1.29,q,-v,d);
        // Short-range light restores warm pigments on the approach to a
        // fixture, while distant surfaces still fall away into the water.
        float fade=exp(-.043*d);
        result+=float3(.72,.18,.025)*fade*(i.warm*(diffuse+.032)*.96+power*diffuse*.29)
                *warmLight*(1-beacon);
        if(abs(k-17)<.2 || abs(k-16)<.2 || abs(k-18)<.2 || abs(k-4)<.2 || abs(k-20)<.2 || abs(k-23)<.2)
            result+=c*float3(.29,.055,.012)*fade;
        if(k>25.5)result=lerp(result,c*float3(.92,.85,.83),(1-smoothstep(4,18,d))*.63);
        return float4(sqrt(max(0,result)),1);
    }
    ENDCG
 }
 } }
