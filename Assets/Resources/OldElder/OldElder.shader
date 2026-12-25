Shader "Kongling/OldElder" {
 Properties {
    _Canopy ("Canopy pigment / fold / coverage",2D)="white"{}
    _Sprigs ("Leaf sprays",2D)="white"{}
    _BarkColor ("Bark albedo",2D)="white"{}
    _BarkNormal ("Tangent normals (RGB, linear)",2D)="bump"{}
    _BarkMask ("Occlusion, roughness, moss",2D)="white"{}
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 UNITY_INSTANCING_BUFFER_START(Elders)
   UNITY_DEFINE_INSTANCED_PROP(float4, _Form)
   UNITY_DEFINE_INSTANCED_PROP(float4, _Seed)
 UNITY_INSTANCING_BUFFER_END(Elders)
 sampler2D _Terrain;
 float _Breeze,_GroveCalm;
 float4 _BrushNow;
 sampler2D _Canopy, _Sprigs;
 // Sample in the undeformed branch frame. Wind moves the cutouts and
 // their shadows without letting the texture slide across the crown.
 float3 LeafMap(float3 p, float3 n, float2 uv) {
    float3 result=0;
    if(uv.x>1.5){
        result=tex2D(_Sprigs,uv-float2(2,0)).rgb;
    }else{
        float3 w=n*n;
        w*=w;w*=w;w/=max(.0001,w.x+w.y+w.z);
        p*=.254;
        result=w.x*tex2D(_Canopy,p.zy).rgb+w.y*tex2D(_Canopy,p.xz).rgb+
               w.z*tex2D(_Canopy,p.xy).rgb;
    }
    return result;
 }
 float4 LeafCoord(appdata_full v,float phase) {
    float3 p=v.vertex.xyz;
    // Below the canopy the same material ID denotes intact ferns and ivy.
    float kind=abs(v.color.a*255-1)<.1?(v.texcoord.x>1.5?2:smoothstep(2.8,3.5,p.y)):0;
    return float4(p+float3(.31,.67,.42)*phase,kind);
 }
 void LeafCut(float coverage,float kind,float distanceToEye) {
    // Preserve fine gaps at grazing angles. Close distant subpixel holes.
    float threshold=kind>1.5?.37:(.43-.26*smoothstep(24,65,distanceToEye))*saturate(kind);
    clip(coverage-threshold);
 }
 float3 GrovePosition(appdata_full v,float4 form,float4 seed) {
    float3 q=v.vertex.xyz;
    float h=q.y;
    // Stretch the radial footprint, then bend the upper bole. Keep the
    // centre of the collision cylinder and the foot of the tree in place.
    if(seed.w>0){
        float angle=atan2(q.z,q.x+1.e-6);
        float radial=1+seed.z*sin(angle*3+seed.x)*(1-smoothstep(.5,2.45,h));
        q.xz*=form.xy*radial;
        q.xz+=form.zw*(.97*smoothstep(1.27,7.7,h)+.216*sin(h*1.45+seed.x)*smoothstep(.86,3.4,h));
    }
    float3 p=mul(unity_ObjectToWorld,float4(q,1)).xyz;
    if(seed.w>0 && h<2.42){
        float delta=tex2Dlod(_Terrain,float4(p.xz/160+.5,0,0)).r-unity_ObjectToWorld._m13;
        p.y+=delta*(1-smoothstep(.72,2.42,h));
    }
    if(abs(v.color.a*255-1)<.1 && h>1.5)
    {
        float phase=_Breeze*1.13+p.z*.84+seed.x;
        float reach=(1-.88*_GroveCalm)*smoothstep(1.5,7,h);
        p.x+=.081*sin(phase)*reach;
        if(v.texcoord.x<1.5){
            float irregular=.16*sin(q.x*3.18+q.z*4.38)+.094*sin(q.z*6.1+q.y*5.7);
            p+=UnityObjectToWorldNormal(v.normal)*irregular*smoothstep(4,8,h);
        }
        if(v.texcoord.x>1.5){
            p.y+=.076*sin(phase*1.71+q.x*1.35)*reach;
            p.z+=.058*sin(phase*1.32+q.y*1.6)*reach;
        }
    }
    else if(abs(v.color.a*255-1)<.1){
        float3 toward=_BrushNow.xyz-p;
        float bend=smoothstep(.04,.41,h)*(1-smoothstep(.72,1.26,h));
        float response=(1-smoothstep(1,2.95,length(toward)))*smoothstep(.28,.83,length(toward.xz));
        p.xz+=bend*response*toward.xz*rsqrt(.035+dot(toward.xz,toward.xz))*.088;
    }
    return p;
 }
 ENDCG
 Pass {
    Tags {"LightMode"="ForwardBase"}
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_instancing
    #pragma target 3.5
    #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
    #include "UnityCG.cginc"
    #include "AutoLight.cginc"
    #include "../GroveLight.cginc"
    sampler2D _BarkColor, _BarkNormal, _BarkMask;
    struct Outputs {
        float4 pos:SV_POSITION;
        float3 world:TEXCOORD0;
        float3 n:TEXCOORD1;
        float4 t:TEXCOORD2;
        float4 uv:TEXCOORD3;
        float4 color:COLOR0;
        SHADOW_COORDS(4)
        float4 local:TEXCOORD5;
        float4 leaf:TEXCOORD6;
        float2 st:TEXCOORD7;
    };
    Outputs vert(appdata_full v){
        Outputs o;
        UNITY_SETUP_INSTANCE_ID(v);
        float4 form=UNITY_ACCESS_INSTANCED_PROP(Elders,_Form);
        float4 seed=UNITY_ACCESS_INSTANCED_PROP(Elders,_Seed);
        o.leaf=LeafCoord(v,seed.x);o.st=v.texcoord.xy;
        o.world=GrovePosition(v,form,seed);
        o.pos=mul(UNITY_MATRIX_VP,float4(o.world,1));
        o.local=float4(o.world-unity_ObjectToWorld._m03_m13_m23,seed.y);
        float3 n=v.normal;
        n.xz/=max(form.xy,.5);
        o.n=UnityObjectToWorldNormal(n);
        o.t=float4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
        float2 uvScale=seed.w>0?float2((form.x+form.y)*.5,1)*seed.w/1.27884:float2(1,1);
        o.uv=float4(v.texcoord.xy,v.texcoord1.xy)*uvScale.xyxy/2.4+seed.x*.71;
        o.color=v.color;
        if(v.color.a>.001)o.color.rgb*=1+float3(.105,.061,-.063)*sin(seed.x*1.54);
        TRANSFER_SHADOW(o);
        return o;
    }
    // GGX distribution, Schlick Fresnel and Smith visibility for nonmetals.
    float3 directBRDF(float3 albedo,float rough,float3 N,float3 L,float3 V){
        float3 H=normalize(L+V);
        float nl=saturate(dot(N,L)),nv=max(.015,saturate(dot(N,V)));
        float nh=saturate(dot(N,H)),vh=saturate(dot(V,H));
        float a2=rough*rough*rough*rough;
        float den=nh*nh*(a2-1)+1;
        float dist=a2/(UNITY_PI*den*den);
        float vis=.5/max(.001,nl*sqrt(nv*nv*(1-a2)+a2)+nv*sqrt(nl*nl*(1-a2)+a2));
        float f=.032+.968*pow(1-vh,5);
        return ((1-f)*albedo/UNITY_PI+dist*vis*f)*nl;
    }
    float4 frag(Outputs i):SV_Target {
        float3 V=_WorldSpaceCameraPos-i.world;
        float d=length(V); clip(d-1.12);V/=d;
        int type=(int)round(i.color.a*255);
        float3 N=normalize(i.n);
        float3 L=normalize(lerp(float3(.74,.61,.32),_GroveDir,_GroveMix));
        float3 p=i.local.xyz;
        float shadow=SHADOW_ATTENUATION(i);
        float cookie=tex2D(_LeafCookie,mul(_ToCanopy,float4(i.world,1)).xy+.5).a;
        float3 tint=i.color.rgb;
        float3 key=lerp(float3(1.018,1.15,.75),_GroveLight,_GroveMix);
        float sun=lerp(.73,1.33,cookie)*lerp(.48,1,shadow);
        float3 c,coarse=0;
        if(type==0){
            float3 boards=tex2D(_BarkColor,i.uv.xy).rgb;
            float humid=tex2D(_BarkMask,i.world.xz*.29+i.world.y*.16).b;
            float3 dry=boards*lerp(float3(.47,.62,.75),float3(1.16,1.17,.94),saturate(dot(N,L)*sun));
            float growth=.55*(1-smoothstep(.22,1.35,p.y))+.38*N.y+i.local.w+.92*(humid-.5);
            coarse=lerp(dry,float3(.222,.286,.11)*(.63+.83*humid),smoothstep(.18,.74,growth));
        }
        UNITY_BRANCH if(type==0 && d<22){
            float3 mask=tex2D(_BarkMask,i.uv.xy).rgb;
            float3 detail=tex2D(_BarkNormal,i.uv.xy).xyz*2-1;
            float3 T=normalize(i.t.xyz-N*dot(N,i.t.xyz));
            float3 B=cross(N,T)*i.t.w;
            float3 sampleAlbedo=tex2D(_BarkColor,i.uv.xy).rgb;
            // Cross-fade only on the secondary charts spanning each UV cut.
            float band=smoothstep(0,1,i.color.r);
            mask=lerp(mask,tex2D(_BarkMask,i.uv.zw).rgb,band);
            detail=lerp(detail,tex2D(_BarkNormal,i.uv.zw).xyz*2-1,band);
            sampleAlbedo=lerp(sampleAlbedo,tex2D(_BarkColor,i.uv.zw).rgb,band);
            // Moisture follows true height, up-facing normals and shade. World
            // projection across chart seams keeps moss patches continuous.
            float3 wet=p+(i.world-p)*.331;
            float3 w=N*N; w*=w;w/=max(.001,w.x+w.y+w.z);
            float grain=dot(w,float3(tex2D(_BarkMask,wet.yz*.48).b,
                tex2D(_BarkMask,wet.xz*.48).b,tex2D(_BarkMask,wet.xy*.48).b));
            float up=saturate(N.y);
            float shade=saturate(.24-dot(N,L));
            float low=1-smoothstep(.24,1.9,p.y);
            float damp=i.local.w+.235*low+.30*up+.157*shade+.68*(grain-.5)+.21*(mask.b-.5);
            float moss=smoothstep(.231,.478,damp);
            float3 green=lerp(float3(.11,.186,.079),float3(.436,.488,.192),
                saturate((grain-.24)*1.58+1.02*(mask.b-.5)+.24*up));
            sampleAlbedo=lerp(sampleAlbedo*.915,green,moss);
            float rough=lerp(mask.g,.94,moss);
            float ao=lerp(mask.r,.91,moss*.74)*lerp(.55,1,smoothstep(-.2,.72,p.y));
            N=normalize(N*detail.z+(.86-.48*moss)*(T*detail.x+B*detail.y));
            float3 albedo=pow(max(.001,sampleAlbedo),2.2);
            float3 sky=float3(.41,.516,.63)+float3(.32,.35,.37)*saturate(N.y);
            sky+=float3(.023,.096,.16)*saturate(-N.x);
            float3 rgb=sky*albedo*ao;
            rgb+=directBRDF(albedo,rough,N,L,V)*key*float3(4.18,3.79,3.12)*sun*lerp(1,ao,.53);
            c=pow(max(.0001,rgb),1/2.2);
            c+=float3(.035,.048,.058)*pow(1-saturate(dot(N,V)),3);
            float gradient=smoothstep(15,22,d);
            c=lerp(c,coarse,gradient);
        }else if(type==0){
            c=coarse;
        }else{
            if(dot(V,N)<0)N=-N;
            float nl=saturate(dot(N,L));
            float bounce=saturate(dot(-N,L));
            if(type==1 || type==5)tint=lerp(tint,float3(.765,.87,.388)*tint.g,.76*saturate(4*(tint.g-tint.r)));
            c=tint*(float3(.59,.66,.71)+saturate(N.y)*.12+key*nl*sun*.59);
            if(type==1)c+=tint*float3(.57,.39,.12)*bounce*sun;
            // Keep leaf silhouettes in the middle distance, including from above.
            UNITY_BRANCH if(type==1 && i.leaf.w>.001 && (i.leaf.w>1.5||d<64)){
                float3 sampleLeaf=LeafMap(i.leaf.xyz,N,i.st.xy);
                LeafCut(sampleLeaf.b,i.leaf.w,d);
                float2 paint=sampleLeaf.rg/max(.37,sampleLeaf.b);
                float nearDetail=1-smoothstep(12,55,d);
                float tilt=(paint.g-.46)*nearDetail;
                // The folded halves pick up different amounts of skylight.
                float3 blade=normalize(N+float3(tilt*.38,tilt*.83,-tilt*.62));
                float facing=dot(blade,L);
                float sky=saturate(.54+.46*blade.y);
                float back=saturate(-facing)*(.32+.68*pow(saturate(dot(-V,L)),3));
                float leafLight=lerp(.75,saturate(paint.r),.63+.37*nearDetail);
                float3 pigment=tint*lerp(float3(.47,.61,.79),float3(1.3,1.24,.91),leafLight);
                float veins=smoothstep(.62,.90,paint.g)*nearDetail;
                float edge=smoothstep(.69,.96,paint.r);
                c=pigment*(float3(.59,.668,.694)+sky*.16+key*(.65*saturate(facing))*sun);
                c+=float3(.19,.24,.069)*back*sun*(.4+.6*leafLight);
                c+=(float3(.066,.089,.029)*veins+float3(.086,.091,.019)*edge)*(.4+.6*sky)*sun;
                c+=float3(.034,.054,.042)*sun*pow(saturate(dot(reflect(-L,blade),V)),12);
            }
            if(type==2)c=lerp(c,c.ggg,.79)*.88;
            if(type==3)c=float3(.469,.273,.139)*(.51+.67*tint.g)*(.61+.69*nl*sun);
            if(type==4)c=float3(.613,.543,.435)*(.68+.41*nl*sun);
        }
        if(type==1 && i.leaf.w>.01){
            // Soft sky fill and cloud shadows unify near and distant leaf clumps.
            float aerial=1-_GroveMix;
            float open=tex2D(_LeafCookie,i.world.xz*.069+.002*_Breeze).a;
            float height=smoothstep(5,16,p.y);
            float3 shade=float3(.21,.44,.49)+float3(.38,.36,.19)*height;
            float3 crown=c*lerp(shade,float3(.78,.89,.67),.64*open);
            crown+=float3(.025,.061,.079)+float3(.17,.149,.049)*height*open*open;
            c=lerp(c,crown,aerial);
        }
        float altitude=smoothstep(9,28,_WorldSpaceCameraPos.y)*(1-_GroveMix);
        float mist=1-exp(-pow(max(0,d-12)*.013,1.32));
        c=lerp(c,float3(.42,.67,.75),mist*.85*altitude);
        // From a different island these crowns are distant silhouettes.
        if(_IslandNumber>.5)c=lerp(c,_IslandMist*.88,_IslandPresence*smoothstep(42,110,d));
        return float4(lerp(c,MistLayer(c,i.world,d),_GroveMix),1);
    }
    ENDCG
 }
 Pass{
    Tags {"LightMode"="ShadowCaster"}
    Cull Off ZWrite On
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex shadowVertex
    #pragma fragment shadowPixel
    #pragma multi_compile_shadowcaster
    #pragma multi_compile_instancing
    struct ShadowVaryings {
        V2F_SHADOW_CASTER;
        float4 leaf:TEXCOORD1;
        float3 n:TEXCOORD2;
        float3 st:TEXCOORD3;
    };
    ShadowVaryings shadowVertex(appdata_full v){
        UNITY_SETUP_INSTANCE_ID(v);
        ShadowVaryings o;
        float4 form=UNITY_ACCESS_INSTANCED_PROP(Elders,_Form);
        float4 seed=UNITY_ACCESS_INSTANCED_PROP(Elders,_Seed);
        float3 p=GrovePosition(v,form,seed);
        o.leaf=LeafCoord(v,seed.x);
        float3 n=v.normal;
        n.xz/=max(form.xy,.5);
        o.n=UnityObjectToWorldNormal(n);
        o.st=float3(v.texcoord.xy,distance(p,_WorldSpaceCameraPos));
        o.pos=UnityApplyLinearShadowBias(mul(UNITY_MATRIX_VP,float4(p,1)));
        #if defined(SHADOWS_CUBE) && !defined(SHADOWS_CUBE_IN_DEPTH_TEX)
            o.vec=p-_LightPositionRange.xyz;
        #endif
        return o;
    }
    float4 shadowPixel(ShadowVaryings i):SV_Target{
        UNITY_BRANCH if(i.leaf.w>1.5 || (i.leaf.w>.001 && i.st.z<40)){
            float alpha=LeafMap(i.leaf.xyz,normalize(i.n),i.st.xy).b;
            LeafCut(alpha,i.leaf.w,i.st.z);
        }
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG
 }
 }
}
