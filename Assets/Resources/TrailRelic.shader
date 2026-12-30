Shader "Kongling/TrailRelic" {
 SubShader {
 Tags {"Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True"}
 CGINCLUDE
 #include "UnityCG.cginc"
 float _T;
 float4 _Center, _Enamel;
 struct InputVertex {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float4 tint:COLOR;
    float4 details:TEXCOORD0;
    float4 hinge:TEXCOORD1;
 };
 float reaction(){
    float age=max(_T-_Center.w,0);
    return (1-exp(-age*5.3))*exp(-age*.535);
 }
 float3 swivel(float3 v,float3 axis,float s,float c){
    return v*c+cross(axis,v)*s+axis*dot(v,axis)*(1-c);
 }
 // The panels, wire ribs, and their shadows all turn about the same hinge.
 void movePart(inout InputVertex v){
    float k=v.hinge.w;
    if(k==0)return;
    float3 root=v.hinge.xyz;
    float3 axis=normalize(float3(root.z,0,-root.x)+float3(.000001,0,0));
    float phase=dot(root,float3(11.731,3.33,5.237));
    float time=max(0,_T-_Center.w);
    float angle=k>0?k*(.08+.062*sin(1.25*_T+phase)+1.66*reaction()):
        k*(.019*sin(_T*1.38+phase)+.215*reaction()*sin(time*4.7+phase*.33));
    // The chimes swing chiefly out of the plane of the hoop, so their
    // flared mouths can pass one another without crossing adjacent cords.
    if(k<0)axis=normalize(float3(1,0,k< -1.2?.047*cos(phase):.24*cos(phase)));
    float s,c;sincos(angle,s,c);
    v.vertex.xyz=root+swivel(v.vertex.xyz-root,axis,s,c);
    v.normal=swivel(v.normal,axis,s,c);
 }
 ENDCG
 Pass { Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "AutoLight.cginc"
 #include "IslandAir.cginc"
 #include "Handwork.cginc"
 struct Vary {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float4 tint:COLOR;
    float4 details:TEXCOORD2;
    float3 local:TEXCOORD3;
    SHADOW_COORDS(4)
 };
 Vary vert(InputVertex v){
    Vary o;
    o.local=v.vertex.xyz;
    movePart(v);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);o.tint=v.tint;o.details=v.details;
    TRANSFER_SHADOW(o)
    return o;
 }
 float hashRelic(float3 q){
    q=frac(q*.1031);
    q+=dot(q,q.zyx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 float grit(float3 q){
    float3 p=floor(q),w=frac(q);w=w*w*(3-2*w);
    float4 a=float4(hashRelic(p),hashRelic(p+float3(1,0,0)),hashRelic(p+float3(0,1,0)),hashRelic(p+float3(1,1,0)));
    p.z+=1;
    float4 b=float4(hashRelic(p),hashRelic(p+float3(1,0,0)),hashRelic(p+float3(0,1,0)),hashRelic(p+1));
    a=lerp(a,b,w.z);
    return lerp(lerp(a.x,a.y,w.x),lerp(a.z,a.w,w.x),w.y);
 }
 float lobe(float3 n,float3 v,float3 l,float rough){
    float3 h=normalize(v+l+.00001);
    float a=rough*rough;
    float d=saturate(dot(n,h));
    float denom=1-d*d*(1-a);
    return .163*a/max(.00001,denom*denom)*saturate(dot(n,l));
 }
 float4 frag(Vary i):SV_Target {
    float3 v=_WorldSpaceCameraPos-i.world;float dist=max(.001,length(v));v/=dist;
    float3 n=normalize(i.normal+.000001);if(dot(n,v)<0)n=-n;
    float3 l=normalize(lerp(float3(.47,.76,.47),_IslandSun,saturate(_IslandPresence))+.0001);
    float3 p=i.local;
    float3 delta=_Center.xyz-i.world;
    float r2=dot(delta,delta);
    float3 toward=delta*rsqrt(max(.001,r2));
    float wake=reaction();
    float fire=.28+.035*sin(2.63*_T)+1.05*wake;
    float shade=SHADOW_ATTENUATION(i);
    float3 lamp=lerp(float3(1,.528,.15),_Enamel.rgb,.24)*fire;
    float k=i.details.x;float2 uv=i.details.yz;
    float u=uv.x,t=uv.y;
    float3 paint=i.tint.rgb;
    float rough=.43,metal=.04,ao=i.details.w;
    float3 glow=0;
    float detail=1-smoothstep(7,27,dist);
    float broad=grit(p*3.7);
    float pits=grit(p*27);
    float dust=lerp(.5,grit(p*139),detail);
    float age=.54*broad+.28*pits+.18*dust;
    float bump=.032;
    if(k<2.5){
        float green=smoothstep(.551,.747,age+.086*(1-ao));
        float brass=1-step(.43,abs(k-1));
        green*=1-.85*brass;
        float scrape=smoothstep(.68,.84,pits*.59+dust*.41)*detail;
        paint*=.75+.30*age+.18*dust;
        if(k<1.5){
            paint=lerp(paint,float3(.10,.286,.247),green*.87);
            paint+=scrape*float3(.112,.071,.027);
            rough=lerp(.245,.465,green)+dust*.085-.088*brass;
            metal=.94-.46*green;
        }else{
            paint=lerp(paint,float3(.085,.253,.23),.45*green);
            paint*=.86+.25*broad;rough=.24+.19*age;metal=.49;
        }
        bump=.053-.024*brass;
    }else if(k<3.5){
        float moss=smoothstep(.50,.698,age+.135*(.35-p.y))*(1-smoothstep(.24,.56,p.y));
        float vein=abs(sin(p.y*68+9*broad+pits*2+3*p.x));
        paint=lerp(paint*(.56+.45*age+.31*dust+.08*vein),float3(.19,.252,.127)*(.72+.63*pits),moss);
        ao*=lerp(.43,1,smoothstep(-.06,.38,p.y));rough=.87;bump=.172;
    }else if(k<4.5){
        float tree=grit(float3(p.xz*45,p.y*2.1));
        float streaks=sin(264*u+7*tree+2*pits);
        paint*=.65+.44*tree+.31*dust+.085*streaks;rough=.63;bump=.093;
    }else if(k<5.5){
        // Thin alabaster at the petal edges. The thicker foot has less
        // transmission and a band of tinted glass above its bronze seat.
        float mid=abs(2*u-1);
        float vein=abs(sin((mid+.083*sin(3.14*t)*mid)*26+1.9*t+1.55*broad+.83*pits));
        float rim=smoothstep(.82,1,mid);
        float light=saturate(.13+.86*t+.21*mid);
        float fleck=.69+.24*broad+.14*pits+.088*dust;
        float3 pigment=lerp(_Enamel.rgb,float3(1,.943,.816),.13+.70*t);
        paint=lerp(paint,pigment,.81)*fleck;
        paint*=.54+.36*light+.093*vein;
        paint=lerp(paint,float3(.98,.72,.38),.37*rim);
        float wall=(.07+.49*sin(3.14159265*pow(saturate(t),.82))+.12*mid+.086*vein)*fleck;
        glow=lamp*wall*(.52+.61*abs(dot(n,toward)))+.108*paint*pow(saturate(-dot(n,l)),2);
        rough=.22;ao*=.43+.57*smoothstep(0,.68,t);bump=.057;
    }else if(k<6.5){
        float front=saturate(dot(n,v));
        float3 tint=lerp(paint,_Enamel.rgb,.21);
        glow=tint*(.48+.49*fire)*(.42+.52*front)*(.86+.24*age)+float3(.43,.29,.124)*pow(front,4);
        glow+=float3(.46,.378,.281)*pow(saturate(dot(n,normalize(v+float3(.35,.46,0)))),36);
        paint*=.14;rough=.139;bump=.015;
    }else if(k<7.5){
        float hem=min(min(u,1-u),min(t,1-t));
        float weave=sin(u*231)*sin(t*384)*detail;
        paint*=lerp(float3(1,1,1),_Enamel.rgb,.29)*(.84+.16*age+.046*weave);
        paint=lerp(float3(.384,.21,.105),paint,smoothstep(.016,.028,hem));
        float seam=abs(hem-.047);
        paint=lerp(paint,float3(.965,.728,.372),1-smoothstep(.004,.009,seam));
        glow=paint*.113*saturate(-dot(n,l));rough=.75;
    }else{
        paint=lerp(float3(.14,.36,.37),_Enamel.rgb,.55+.29*broad);
        rough=.14;metal=.22;
    }
    float3 variation=float3(pits-.5,dust-.5,age-.5);
    n=normalize(n+bump*variation);
    float nv=saturate(dot(n,v));
    float3 reflection=reflect(-v,n);
    float3 sky=lerp(float3(.116,.069,.034),float3(.54,.713,.854),smoothstep(-.28,.91,reflection.y));
    sky+=float3(.526,.401,.265)*exp(-abs(reflection.y-.03)*9);
    float3 ambient=lerp(float3(.226,.181,.148),float3(.53,.586,.66),.5+.5*n.y);
    float3 light=ambient+float3(1,.844,.659)*(.11+.79*saturate(dot(n,l))*lerp(.26,1,shade));
    float3 fresnel=lerp(float3(.046,.046,.046),paint,metal);
    fresnel=lerp(fresnel,1,pow(1-nv,4)*.74);
    float3 pin=lamp*(1.27/(.43+r2));
    float3 sunSpec=float3(1,.879,.705)*lobe(n,v,l,rough)*shade;
    float3 c=paint*(light+pin*(.13+.82*saturate(dot(n,toward))))*(1-.56*metal);
    c+=fresnel*(sky*(.91-.49*rough)+sunSpec+pin*lobe(n,v,toward,rough+.08));
    UNITY_BRANCH if(_Handwork>.5 && detail>0 && k<4.5){
        float3 normal=n;
        float tile=k<2.5?0.:k<3.5?1.:3.;
        float2 mark=CutRelief(normal,p*(k<2.5?2.39:.86),tile,k<2.5?.54:.89);
        float3 base=paint*(1.+(mark.x-.5)*.51);
        float3 key=IslandBRDF(base,normal,v,l,_IslandLight,shade,1.,
            rough+.19*mark.y,metal*(1.-.34*mark.y));
        float3 local=pin*(base*(.13+.82*saturate(dot(normal,toward)))*(1.-.56*metal)
            +fresnel*lobe(normal,v,toward,rough+.08));
        c=lerp(c,key+local,detail*.85);
    }
    c*=ao*lerp(.83,1,shade);
    c=IslandAir(c,i.world,dist);
    c+=glow*(1-smoothstep(22,106,dist));
    return float4(FlightAir(c,i.world,dist),1);
 }
 ENDCG
 }
 Pass {Tags {"LightMode"="ShadowCaster"} Cull Off ZWrite On
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_shadowcaster
 #pragma vertex vert
 #pragma fragment frag
 struct ShadowOut {V2F_SHADOW_CASTER;};
 ShadowOut vert(InputVertex v){
    ShadowOut o;movePart(v);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 frag(ShadowOut i):SV_Target {SHADOW_CASTER_FRAGMENT(i)}
 ENDCG
 }
 }
}
