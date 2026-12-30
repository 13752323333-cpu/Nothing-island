Shader "Kongling/Painted" {
 Properties { _Kind ("Surface", Float)=0 }
 SubShader { Tags { "RenderType"="Opaque" }
 CGINCLUDE
 #include "UnityCG.cginc"
 float _Kind, _Breeze, _GroveCalm, _ForestUV;
 float _Finish;
 float4 _LandOrigin;
 float4 _MailLight,_MailDye,_MailTrail; // shared with the harbour workshops
 #include "LeafPaint.cginc"
 #include "ImpactRadiance.cginc"
 // The smaller orchard trees retain their blossom and autumn colours.
 float4 OrchardCoord(float3 p,float3 c){
    float leaf=0;
    if(_Kind==2)leaf=smoothstep(5.5,6.6,p.y)*smoothstep(.012,.07,c.g-c.r);
    if(_Finish==3)leaf=smoothstep(2.27,2.57,p.y)*smoothstep(.39,.50,max(c.r,c.g));
    return float4(p,leaf);
 }
 #include "BranchWake.cginc"
 float3 AnimatedPosition(float3 pos,float2 bend,float leaf) {
    float3 p=mul(unity_ObjectToWorld,float4(pos,1)).xyz;
    UNITY_BRANCH if(bend.x>0 && bend.y>0){
        float3 push=PlantContact(p);
        float wind=sin(_Breeze*2.4+p.x*1.2+p.z*.39)*(1-.91*_GroveCalm);
        float reach=bend.x*bend.y;
        if(_Kind==1 || _Kind==14)p.y-=(1.18*bend.y+.071)*TrampledGrass(p);
        bool pad=(_Kind==16||_Kind==12) && pos.y<-.4;
        p.xz+=reach*(push.xy+float2(.13,.047)*wind);
        p.y+=pad?.019*wind:-(reach*push.z*push.z*((_Kind==7||_Kind==18)?.18:.64));
        if(!pad)p=OpenLeaves(p,unity_ObjectToWorld._m03_m23,saturate(reach),reach);
    }
    if(_Kind==2)p.x+=.115*smoothstep(4,11,pos.y)*sin(_Breeze*1.3+p.z*.58);
    if(leaf>0)p=lerp(p,PartLeaves(p),leaf);
    return p;
 }
 ENDCG
 Pass { Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma multi_compile_local __ GROVE_STUDY
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "AutoLight.cginc"
 #include "GroveLight.cginc"
 #include "IslandAir.cginc"
 #include "Handwork.cginc"
 #include "WindTrack.cginc"
 #include "Loam.cginc"
 #include "SunGrass.cginc"
 float _Dusk, _Woods, _HasPaint, _WaterView, _HighView;
 sampler2D _TrunkColor, _TrunkNormal, _TrunkMask;
 sampler2D _BarkPaint,_ForestLitter,_ForestOcclusion;
// Break up the sun pools twice, at branch and leaf scale. The openings are
// projected on the same reference plane as WoodLife.Shafts, never on the screen.
float3 GroundLight(float3 c,float3 p,float d,float shadow,float ao){
    float3 local=p-_IslandOrigin;
    float2 q=local.xz-local.y*_IslandSun.xz/max(.27,_IslandSun.y);
    float2 cell=floor((q-float2(.9,0))*.125+.5);
    float2 offset=float2(sin(dot(cell,float2(1.71,4.23))),cos(dot(cell,float2(3.42,1.23))));
    float2 v=q-cell*8-1.6*offset-float2(.9,0);
    float phase=dot(cell,float2(1.71,4.23))*2.8-dot(cell,float2(3.42,1.23))*1.3;
    float beam=(1-smoothstep(.47,2.34,length(v)))*(.59+.41*cos(phase));
    float2 drift=.013*float2(sin(_Breeze*.72+q.x*.46),cos(_Breeze*.63+q.y*.71));
    float gap=tex2D(_WoodlandGaps,q*.086+drift*.34).a;
    float canopy=tex2D(_WoodlandGaps,q*.27+drift).a;
    float fleck=smoothstep(.35,.87,canopy*.79+gap*.36);
    // Sample the coverage channel of the actual crown at a softened mip.
    // Cuts through it open small patches nested within the broad light.
    float cover=tex2Dlod(_OrchardCanopy,float4(q*.207+drift*.51,0,2.45+.058*d)).b;
    float leaves=1-smoothstep(.11,.83,cover);
    float open=(.12+.52*gap+1.06*beam)*(.13+.55*fleck+.61*leaves);
    // Small pinholes between leaves, feathered and culled before subpixel size.
    float2 uv=q*2.12+drift*4;
    float2 k=floor(uv);
    float3 h=frac(sin(dot(k,float2(47.34,15.21))+float3(0,12.4,18.65))*4562.61);
    float2 delta=frac(uv)-.5-(h.xy-.5)*.42;
    float spot=1-smoothstep(.026,.083+.203*h.z,length(delta));
    float sparkle=spot*smoothstep(.46,.89,gap*.42+canopy*.48+leaves*.38+beam*.43);
    open+=sparkle*(1-smoothstep(8,19,d))*1.12;
    float amount=(1-smoothstep(16,42,d))*_IslandPresence;
    float sun=open*lerp(.36,1,shadow)*(1-.88*ao);
    float3 bounce=c*float3(.29,.235,.175)+float3(.019,.018,.014)*(1-ao);
    float3 direct=(_IslandLight+float3(.29,.147,.025))*(.149+1.27*c);
    return WindTrackLight(c+amount*(bounce+sun*direct),p,canopy);
}
 float noise2(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
    float4 h=frac(sin(dot(a,float2(51.741,19.07))+float4(0,51.741,19.07,70.811))*18527.57);
    return lerp(lerp(h.x,h.y,b.x),lerp(h.z,h.w,b.x),b.y);
 }
 struct v2f { float4 pos:SV_POSITION; float3 col:TEXCOORD0; float3 world:TEXCOORD1; SHADOW_COORDS(2) float2 bed:TEXCOORD3; float4 branch:TEXCOORD4; float3 normal:TEXCOORD5; float meadow:TEXCOORD6; };
 v2f vert(appdata_full v) {
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;
    o.branch=OrchardCoord(v.vertex.xyz,v.color.rgb);
    float3 p=AnimatedPosition(v.vertex.xyz,v.texcoord.xy,o.branch.w);
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.world=p;o.bed=v.texcoord1.xy;
    o.normal=UnityObjectToWorldNormal(v.normal);o.meadow=1-v.color.a;
    o.col=SilkLeaf(v.color.rgb);TRANSFER_SHADOW(o);return o;
 }
 // Paint the large shapes before close soil detail. The same blend
 // survives at ground level, across the valley and during a glide.
 float3 Grassland(float3 soil,float3 p,float3 n,float field,float shadow,float ao,float d){
    float2 q=p.xz;
    float mottled=tex2D(_Loam,q*.023).b;
    float mottledFine=tex2D(_Loam,float2(q.x*.086,q.y*.193+q.x*.046)).b;
    float wave=GrassWave(q,_Breeze);
    float patch=.57+.28*sin(q.x*.103+sin(q.y*.079)*1.37)+.17*sin(q.y*.27-q.x*.117);
    float dry=smoothstep(.47,.66,patch+.68*(mottled-.5)+.48*(mottledFine-.5));
    float3 green=lerp(float3(.154,.506,.321),float3(.52,.76,.315),dry);
    // Keep these regions anchored to world coordinates so a gliding
    // camera can still read the seed heads, flower drifts and salt flats.
    if(_LandOrigin.w==1){
        float sweep=sin(q.x*.17+2.1*sin(q.y*.082)+q.y*.061);
        float oats=smoothstep(.23,.76,patch+.22*sweep+.42*(mottled-.5));
        green=lerp(float3(.66,.412,.132),float3(1.02,.801,.319),oats);
    }else if(_LandOrigin.w==3){
        float windrow=sin(q.y*.24+q.x*.11+1.39*sin(q.x*.13));
        float petals=smoothstep(.57,.85,patch+.27*windrow+.73*(mottledFine-.5));
        green=lerp(float3(.32,.455,.387),float3(.69,.767,.494),dry);
        green=lerp(green,float3(.94,.55,.711),petals*.87);
    }else if(_LandOrigin.w==5){
        float salt=abs(sin(q.y*.22+1.38*sin(q.x*.09)+1.16*mottled));
        green=lerp(float3(.139,.22,.41),float3(.33,.63,.67),dry);
        green+=float3(.102,.22,.226)*(1-smoothstep(.048,.27,salt));
    }
    float ndl=saturate(dot(n,_IslandSun));
    float plane=smoothstep(.47,.56,ndl+.14*(mottled-.5));
    float3 key=lerp(float3(.57,.72,.82),float3(.96,.98,.89),plane)*(.81+.22*ndl);
    float3 light=lerp(float3(.55,.69,.79),key,shadow);
    green*=light*(.94+.29*(mottledFine-.43))*(1-.6*ao);
    float glint=smoothstep(.56,.95,wave+(mottled-.5)*1.27);
    green+=float3(.119,.103,.04)*glint*shadow*(1-smoothstep(80,155,d));
    float3 sunward=green*float3(1.12,1.18,1.085)+float3(.019,.036,.024);
    return lerp(soil,sunward,field*smoothstep(.55,.89,n.y));
 }
 #ifdef GROVE_STUDY
 #include "GroveSpace.cginc"
 #include "TreeStudy.cginc"
 #endif
 float3 LeafDetail(float3 c,float2 uv,float3 p,float d){
    float mid=abs(uv.x-.5);
    // Filter the fine veins as soon as a leaflet spans only a few pixels.
    float width=fwidth(uv.x);
    float near=(1-smoothstep(1.5,7,d))*(1-smoothstep(.06,.32,width));
    float vein=1-smoothstep(.009,.056+width*.4,mid);
    float ribs=_Kind==19?cos((uv.y-.37*mid)*88):cos(uv.x*39);
    float rim=smoothstep(.34,.5,mid);
    float back=pow(saturate(dot(normalize(p-_WorldSpaceCameraPos),_IslandSun)),4);
    c*=1+near*(.18*vein+.12*rim+.047*ribs);
    c+=near*float3(.071,.087,.018)*back*(.4+uv.y);
    return c*ShadeAtFeet(p);
 }
 float4 frag(v2f i):SV_Target {
    float d=distance(i.world,_WorldSpaceCameraPos);
    if(_Kind==2)clip(d-1.12);
    UNITY_BRANCH if(_AnimalPortrait.w>0 && (_Kind==1 || _Kind==14 || _Kind==19))
        ClearPortrait(i.world-_WorldSpaceCameraPos,i.pos.xy);
    #ifdef GROVE_STUDY
    float3 islandColor=GroveFloor(i.world,i.col,d,SHADOW_ATTENUATION(i),i.normal,i.bed,i.meadow);
    // Reserve the riverbed caustics and extra grit for the shaped terrain.
    if(_Kind>=14){
        if(_Kind==14 || _Kind==19)islandColor=LeafDetail(islandColor,i.bed,i.world,d);
        islandColor=InkLit(islandColor,i.world,normalize(i.normal+.00001));
        float underwater=_WaterView*(1-exp(-max(0,d-1)*.133));
        return float4(lerp(islandColor,float3(.083,.235,.218),underwater),1);
    }
    #endif
    float fog=1-exp(-pow(d*lerp(.0075,.0029,_HighView),1.56));
    float3 mist=lerp(float3(.71,.884,.975),float3(.827,.624,.798),_Dusk);
    float3 c=i.col*lerp(float3(1.055,1.015,1.01),float3(1.06,.768,.854),_Dusk);
    float2 x=i.world.xz-i.world.y*float2(.51,.21);
    float f=sin(x.x*1.3+x.y*.74+sin(x.y*2.5))+.57*cos(x.y*3.52-x.x+.47*sin(_Breeze*.92))+.31*sin(6*x.x+x.y*4);
    float lit=smoothstep(.59,1.75,f);
    float3 shade=i.col*(float3(.19,.48,.67)+float3(.36,.42,.21)*lit)+float3(.004,.025,.06);
    if(_Kind==2)shade*=.79;
    if(_Kind==0||_Kind==2||_Kind==9||_Kind==12) {
        float2 pore=i.world.xz+float2(.16,.47)*i.world.y;
        if(_Kind==2)pore=i.world.xz*float2(2.2,2.7)+i.world.y*.14;
        float pigment=noise2(pore*8.2)*.49+noise2(pore*23.2)*.33+noise2(pore*53.3)*.18;
        shade*=.85+.30*pigment;
        if(_Kind==9||_Kind==12){
            float sun=smoothstep(.57,1.13,i.world.y)*saturate(1.15-abs(i.world.x+2.14)*.285);
            shade=i.col*lerp(float3(.58,.81,.79),float3(1.38,1.34,1.14),sun)*(.62+.84*pigment);
            float2 coord=float2(.50+i.world.x*.056,.272+(i.world.y-1.09)*.128+.018*sin(i.world.x*1.9));
            float4 brush=tex2D(_BarkPaint,coord);
            shade=lerp(shade,brush.rgb,saturate(_HasPaint*brush.a*.72)*(1-smoothstep(.72,1.08,i.world.y)));
            shade+=sun*float3(.31,.33,.077)*smoothstep(.36,.74,pigment);
        }
    }
    // Colour comes from the mesh. Reserve the root brush for the bridge and banks.
    if(_Kind==2){
        float height=mul(unity_WorldToObject,float4(i.world,1)).y;
        float leaves=smoothstep(4.2,7.7,height);
        float3 bark=lerp(float3(.105,.095,.099),float3(.322,.211,.147),saturate(i.col.g*1.8+.25*lit));
        float3 crown=i.col*float3(.74,1.03,.88);
        float3 coat=lerp(bark,crown,leaves)*(.78+.32*lit);
        shade=lerp(shade,coat,.78);
    }
    if(_Kind==8)shade=i.col*float3(.94,.99,.96);
    if(_Kind==7)shade=i.col*1.07+float3(.02,.026,.064);
    float3 grove=0;
    UNITY_BRANCH if(_GroveMix>0)
        grove=GroveSurface(i.world,i.col,shade,_Kind,SHADOW_ATTENUATION(i));
    float3 deepMist=lerp(float3(.09,.31,.37),float3(.147,.474,.51),smoothstep(17,45,d));
    shade=lerp(shade,deepMist,ForestFogAmount(d));
    c=lerp(lerp(c,mist,min(.97,fog)),shade,_Woods);
    if(_Kind!=4 && _Kind!=5)c=lerp(c,grove,_GroveMix);
    if(_Kind==4)c=i.col+float3(.31,.22,.087);
    if(_Kind==5||_Kind==6)c=lerp(i.col,i.col*1.057+float3(.072,.06,.044),smoothstep(.23,.6,i.col.g));
    if(_Kind==5)c=lerp(c,grove,_GroveMix);
    #ifdef GROVE_STUDY
    c=islandColor;
    #endif
    // World-space detail remains locked to the surface while the eye moves.
    float detail=1-smoothstep(11,34,d);
    float3 geo=cross(ddy(i.world),ddx(i.world));
    geo*=rsqrt(max(1e-18,dot(geo,geo)));
    float3 V=normalize(_WorldSpaceCameraPos-i.world);
    if(dot(geo,V)<0)geo=-geo;
    float3 sun=_IslandSun;
    float3 halfVec=normalize(V+sun);
    float2 q=i.world.xz+i.world.y*float2(.39,.63);
    float wetDepth=_Finish==1?i.bed.x:0;
    float damp=smoothstep(0,.24,wetDepth);
    UNITY_BRANCH if((_Finish>1 || _Kind==9 || _Kind==12) && detail>0){
        float stone=step(1.5,_Finish);
        float scale=lerp(13,6,stone);
        float a=noise2(q*scale);
        float b=noise2(q*47+3*a);
        float g=noise2(130*q+2*b);
        float grain=.47*a+.33*b+.2*g;
        float grit=(grain-.5)*.46;
        float3 normal=normalize(geo+float3(a-b,0,b-g)*lerp(.25,.47,stone));
        float rough=lerp(.84,.26,damp);
        float spec=pow(saturate(dot(normal,halfVec)),lerp(13,92,1-rough))*(.056+.39*damp);
        float diffuse=dot(normal,sun)-dot(geo,sun);
        c*=1+detail*(grit+diffuse*.37-damp*.13);
        c+=float3(1,.93,.81)*spec*detail;
    }
    UNITY_BRANCH if((_Kind==2 || _Finish==3) && detail>0){
        float3 obj=mul(unity_WorldToObject,float4(i.world,1)).xyz;
        float2 barkUV=float2(atan2(obj.z,obj.x)*.477465,obj.y*.31);
        float3 albedo=tex2Dlod(_TrunkColor,float4(barkUV,0,0)).rgb;
        float3 relief=tex2Dlod(_TrunkNormal,float4(barkUV,0,0)).rgb*2-1;
        float3 mask=tex2Dlod(_TrunkMask,float4(barkUV,0,0)).rgb;
        float3 tangent=normalize(float3(-geo.z,.001,geo.x));
        float3 norm=normalize(geo+relief.x*tangent+relief.y*cross(geo,tangent));
        float value=(.58+.46*saturate(dot(sun,norm)))*(.62+.38*mask.r);
        float3 wood=albedo*value*float3(.82,.91,.97)+c*.34;
        wood+=pow(saturate(dot(halfVec,norm)),26)*.095*(1-mask.g);
        float trunk=1-smoothstep(_Kind==2?4.1:1.8,_Kind==2?6.5:2.52,obj.y);
        c=lerp(c,wood,detail*.72*trunk);
    }
    UNITY_BRANCH if(i.branch.w>0 && d<34){
        float2 leaf=OrchardLeaf(i.branch,d);
        float3 pigment=c*(.48+.87*leaf.x+.23*(leaf.y-.45));
        float warm=saturate(dot(-V,sun))*smoothstep(.43,.89,leaf.x);
        pigment+=warm*float3(.095,.085,.021)+smoothstep(.63,.88,leaf.y)*float3(.054,.061,.027);
        c=lerp(c,pigment,i.branch.w*detail);
    }
    if(wetDepth>.02 && _IslandNumber==0){
        float2 r=q*2.35+float2(sin(q.y*3+_Breeze),cos(q.x*2-_Breeze))*.47;
        float bands=abs(sin(r.x+.78*_Breeze)+cos(1.7*r.y-.61*_Breeze)+sin(r.x+r.y*1.23+_Breeze*.32));
        float rays=1-smoothstep(.02,.24,bands);
        rays*=lerp(1,.15*noise2(q*3.2+_Breeze*.17),_GroveMix);
        c=lerp(c,c*lerp(float3(.47,1.15,1.23),float3(.5,.86,.89),_GroveMix)+lerp(float3(.035,.124,.141),float3(.018,.05,.054),_GroveMix),damp);
        c+=float3(.26,.45,.33)*rays*damp*detail*(1-.57*_GroveMix);
    }
    // GroveFloor already applied the current island's extinction. Do not
    // overwrite the entire far hillside with the old 102 m canopy fog.
    #ifndef GROVE_STUDY
    if(_Finish!=1 && _Kind!=4 && _Kind!=5 && _Kind!=6 && _Kind!=8)
        c=lerp(c,_GroveFog*float3(.94,1.02,1.04),_GroveMix*smoothstep(62,102,d));
    #endif
    // A shared litter relief, tinted by the local biome. Root occlusion is
    // evaluated in a per-island atlas, including the trees by the story sites.
    UNITY_BRANCH if(_Finish==1 && _LandOrigin.w>0){
        float2 local=i.world.xz-_LandOrigin.xz;
        float2 tile=float2(fmod(_LandOrigin.w-1,3),floor((_LandOrigin.w-1)/3));
        float2 st=(tile+clamp(local*_ForestUV+.5,.001,.999))/float2(3,2);
        float ao=tex2D(_ForestOcclusion,st).r;
        float3 litter=tex2D(_ForestLitter,i.world.xz*.201).rgb;
        float grit=tex2D(_ForestLitter,i.world.zx*.614).r;
        float dampness=tex2D(_TrunkMask,i.world.xz*.061).b;
        float tone=saturate(.48+1.4*(dampness-.5)+.62*(grit-.5));
        float3 mud=float3(.26,.19,.135),cover=float3(.59,.44,.205),fleck=float3(.89,.60,.22);
        if(_LandOrigin.w==2){mud=float3(.116,.14,.135);cover=float3(.107,.42,.257);fleck=float3(.55,.71,.177);}
        if(_LandOrigin.w==3){mud=float3(.245,.198,.22);cover=float3(.43,.366,.337);fleck=float3(.88,.62,.64);}
        if(_LandOrigin.w==4){mud=float3(.26,.10,.08);cover=float3(.55,.224,.117);fleck=float3(.86,.39,.109);}
        if(_LandOrigin.w==5){mud=float3(.098,.128,.18);cover=float3(.29,.31,.35);fleck=float3(.47,.55,.58);}
        float3 pigment=lerp(mud,cover,tone);
        pigment=lerp(pigment,fleck,litter.g*(.29+.62*litter.b));
        pigment*=.43+.65*litter.r+.51*grit;
        float3 turf=normalize(-i.normal);
        float nl=saturate(dot(turf,_IslandSun));
        float3 light=float3(.63,.72,.82)+_IslandLight*nl*SHADOW_ATTENUATION(i)*.59;
        float3 soil=pigment*light*(1-.72*ao);
        if(_IslandNumber==_LandOrigin.w)soil=GroundLight(soil,i.world,d,SHADOW_ATTENUATION(i),ao);
        UNITY_BRANCH if(i.meadow>=.002)
            soil=Grassland(soil,i.world,turf,i.meadow,SHADOW_ATTENUATION(i),ao,d);
        soil=SoilFinish(soil,i.world,turf,_IslandSun,SHADOW_ATTENUATION(i),i.bed,d,
            lerp(float3(.33,.196,.101),float3(.18,.21,.24),step(4.5,_LandOrigin.w)));
        float wet=smoothstep(.001,.18,wetDepth);
        soil=lerp(soil,soil*float3(.36,.61,.76)+float3(.012,.046,.069),wet);
        c=FlightAir(soil,i.world,d);
    }
    if(_IslandNumber>0 && (_Kind==1 || _Kind==7 || _Kind==19)){
        float h=saturate(i.col.g);
        float3 herb=lerp(float3(.054,.13,.115),float3(.31,.54,.244),h);
        if(_IslandNumber==1)herb*=float3(1.61,.94,.69);
        if(_IslandNumber==3)herb*=float3(1.21,.8,1.2);
        if(_IslandNumber==5)herb*=float3(.57,.77,1.56);
        if(_Kind==7){
            float top=smoothstep(.12,.5,abs(i.col.r-i.col.b));
            herb=lerp(float3(.56,.48,.34),i.col.r>i.col.b?float3(.78,.37,.12):float3(.18,.52,.51),top);
        }
        c=lerp(c,herb*(.62+.48*saturate(dot(geo,_IslandSun))*SHADOW_ATTENUATION(i)),_IslandPresence);
    }
    if(_Kind==1 || _Kind==19)c=LeafDetail(c,i.bed,i.world,d);
    #ifndef GROVE_STUDY
    if(_Finish==1 && _LandOrigin.w<.5){
        // The small islands have individual turf colours and a worn path
        // to the outer post. v.uv2.y uses the same metre scale at every stop.
        float3 litter=tex2D(_ForestLitter,i.world.xz*.24).rgb;
        float moss=tex2D(_TrunkMask,i.world.xz*.071).b;
        float trail=smoothstep(.06,.88,i.bed.y+(litter.r-.48)*.47);
        float3 cover=i.col*(.68+.55*moss);
        float3 dirt=_MailLight.w>.5?_MailTrail.rgb:float3(.444,.306,.181);
        float edge=1.-smoothstep(.0,.182,abs(trail-.541));
        cover=lerp(cover,dirt*(.748+.646*litter.g),trail*.879);
        cover*=1.-.079*edge;
        float3 land=cover*(.58+.78*litter.r)*(.72+.56*saturate(dot(geo,sun))*_IslandLight);
        land=SoilFinish(land,i.world,normalize(-i.normal),sun,SHADOW_ATTENUATION(i),float2(0,trail),d,float3(.32,.23,.14));
        land*=1.-.54*i.bed.x;
        UNITY_BRANCH if(_MailLight.w>.5){
            float3 gap=(i.world-_MailLight.xyz)/max(.2,_MailDye.w);
            float2 shadow=gap.xz-sun.xz*min(0.,gap.y)/max(.39,sun.y);
            float shelter=saturate(1.-abs(gap.y)*.07)*exp2(-.263*dot(shadow,shadow));
            land*=1.-.206*shelter;
            float range2=dot(gap.xz,gap.xz);
            float wash=exp2(-.159*range2);
            float serial=_MailLight.w-1.;
            float family=fmod(serial,6.);
            if(family<.5){
                // Follow the same angular speed and phase as the lighthouse lens.
                float a=(_Breeze+serial*1.85)*.63;
                float2 ray=float2(cos(a),sin(a));
                float along=dot(ray,gap.xz);
                float across=dot(float2(-ray.y,ray.x),gap.xz);
                float r=across/max(.47,.31*along);
                wash+=.72*exp2(-r*r)*smoothstep(.6,4.,along)*(1.-smoothstep(8.,16.,along));
            }
            land+=_MailDye.rgb*(.196+cover*.173)*wash*(.56+.66*_Dusk);
        }
        c=FlightAir(land,i.world,d);
    }
    if(_Finish==2){
        float3 face=abs(geo);
        float2 plane=(face.y>max(face.x,face.z))?i.world.xz:
            (face.x>face.z?i.world.zy:i.world.xy);
        float wear=tex2D(_TrunkMask,plane*.072).b;
        float grain=tex2D(_ForestLitter,plane*.29).r;
        float planeLight=saturate(dot(geo,sun))*SHADOW_ATTENUATION(i);
        float3 cliff=i.col*(float3(.44,.53,.64)+.79*_IslandLight*planeLight);
        cliff*=.71+.47*wear+.28*grain;
        float wetRock=smoothstep(.45,.84,wear)*smoothstep(.06,.72,geo.y);
        cliff=lerp(cliff,float3(.135,.303,.159)*(.68+.89*planeLight),.52*wetRock);
        if(_MailLight.w>.5){
            float edge=saturate(.39+.61*planeLight);
            cliff=lerp(cliff,i.col*(.627+.451*edge),.346);
            float terrace=smoothstep(.9,.99,cos(i.world.y*4.41+wear*1.49));
            cliff*=1.-.06*terrace;
        }
        c=lerp(FlightAir(cliff,i.world,d),c,LocalMist(i.world));
    }
    if(_Kind!=4 && _Kind!=5 && _IslandNumber!=0)c=IslandAir(c,i.world,d);
    #endif
    UNITY_BRANCH if(_Handwork>.5 && _Finish==2 && detail>0){
        float3 normal=geo;
        float2 mark=StoneRelief(normal,i.world*1.26);
        float3 albedo=i.col*(1.+(mark.x-.5)*.68-.12*mark.y);
        float3 mineral=IslandBRDF(albedo,normal,V,sun,_IslandLight,SHADOW_ATTENUATION(i),
            1.-.29*mark.y,.72+.12*mark.y,0.);
        c=lerp(c,mineral,.64*detail);
    }
    c=InkLit(c,i.world,normalize(i.normal+.00001));
    float waterFog=_WaterView*(1-exp(-max(0,d-1)*.133));
    c=lerp(c,lerp(float3(.037,.34,.4),float3(.083,.235,.218),_GroveMix),waterFog);
    return float4(c,1);
 }
 ENDCG
 }
 Pass {
    Name "SHADOWCASTER"
    Tags { "LightMode"="ShadowCaster" }
    Cull Off ZWrite On ZTest LEqual
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex caster
    #pragma fragment depth
    #pragma multi_compile_shadowcaster
    #pragma multi_compile_instancing
    struct shadowVarying { V2F_SHADOW_CASTER; float4 branch:TEXCOORD1; float dist:TEXCOORD2; };
    shadowVarying caster(appdata_full v){
        UNITY_SETUP_INSTANCE_ID(v);
        shadowVarying o;
        o.branch=OrchardCoord(v.vertex.xyz,v.color.rgb);
        float3 world=AnimatedPosition(v.vertex.xyz,v.texcoord.xy,o.branch.w);
        o.dist=distance(world,_WorldSpaceCameraPos);
        o.pos=UnityApplyLinearShadowBias(mul(UNITY_MATRIX_VP,float4(world,1)));
        #if defined(SHADOWS_CUBE) && !defined(SHADOWS_CUBE_IN_DEPTH_TEX)
            o.vec=world-_LightPositionRange.xyz;
        #endif
        return o;
    }
    float4 depth(shadowVarying i):SV_Target{
        UNITY_BRANCH if(i.branch.w>0 && i.dist<34)OrchardLeaf(i.branch,i.dist);
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG
 }
 } }
