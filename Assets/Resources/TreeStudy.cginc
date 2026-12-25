// First-island materials share the same moss and leaf-light scale as the bark.
// The root atlas covers the whole island, so the floor needs one texture lookup.
sampler2D _RootContact,_BarkMask,_BarkColor;
float3 GroveFloor(float3 p,float3 tint,float d,float shadow){
    float3 n=cross(ddy(p),ddx(p));
    n*=rsqrt(max(1.e-16,dot(n,n)));
    if(dot(n,_WorldSpaceCameraPos-p)<0)n=-n;
    float3 L=normalize(lerp(float3(.74,.61,.32),_GroveDir,_GroveMix));
    float nl=saturate(dot(n,L));
    float sunHole=tex2D(_LeafCookie,mul(_ToCanopy,float4(p,1)).xy+.5).a;
    float sun=lerp(.30,1,shadow)*(.13+.87*sunHole)*(.16+.84*nl);
    float3 key=float3(1.12,1.24,.72)*sun;
    float3 fill=float3(.5,.78,.87)+.19*saturate(n.y);
    float3 c;
    if(_Kind==0){
        float ao=tex2D(_RootContact,p.xz/160+.5).r;
        float broad=tex2D(_BarkMask,p.xz/22).b;
        float grain=tex2D(_BarkMask,p.xz/4.7).b;
        float damp=saturate(.42+1.02*(broad-.5)+.29*(grain-.5)+.052*p.y);
        float path=abs(p.x-1.47*sin(p.z*.32));
        float edge=smoothstep(.59,1.85,path+(.5-grain)*.72);
        float trail=(1-edge)*(1-smoothstep(62,72,abs(p.z)))*smoothstep(7.3,11.2,abs(p.z+13));
        float3 floorColor=lerp(float3(.026,.138,.16),float3(.088,.31,.239),damp);
        floorColor=lerp(floorColor,float3(.143,.345,.296)*(.83+.30*broad),trail);
        float pool=exp(-.041*dot(p.xz-float2(1,11),p.xz-float2(1,11)));
        c=floorColor*(fill+key*.72)+key*(.066+pool*.065);
        c*=1-.76*ao;
        c+=float3(.006,.014,.022);
    }else if(_Kind==15){
        float2 uv=(p.xz+float2(.37,.58)*p.y)*.37;
        float speck=tex2D(_BarkMask,uv).b;
        float moss=smoothstep(.29,.78,n.y*.64+1.52*(speck-.46)+.19*saturate(-dot(n,L)));
        float3 slate=lerp(float3(.093,.186,.213),float3(.275,.365,.36),speck);
        c=lerp(slate,float3(.24,.425,.176)*(.64+.72*speck),moss)*(fill+key*.94);
    }else if(_Kind==17){
        // The crossing follows X. Follow its arch so the fibres run lengthwise.
        float y=p.y-(1.16+.087*cos(p.x*1.1)-.019*p.x*p.x);
        float2 uv=float2((p.z+13)*.31-y*.64,p.x*.36);
        float3 wood=tex2D(_BarkColor,uv).rgb;
        float scuff=tex2D(_BarkMask,p.xz*.45+p.y*.21).b;
        float moss=smoothstep(.13,.68,.54*n.y+.82*(scuff-.5)+.5*smoothstep(-.37,-.04,y));
        float3 lime=lerp(float3(.082,.282,.135),float3(.466,.638,.19),smoothstep(.17,.81,scuff));
        float leaf=smoothstep(.075,.24,tint.g-tint.b);
        float3 pigment=lerp(wood, lime,moss);
        pigment=lerp(pigment,tint,leaf*.52);
        float halo=exp(-.15*(p.x+2.23)*(p.x+2.23));
        c=pigment*(fill+key*.83+float3(.30,.235,.068)*halo);
        c+=key*halo*.095;
    }else if(_Kind==18){
        float orange=saturate((tint.r-tint.b)*3.5);
        float blue=saturate((tint.g-tint.r)*3.3);
        c=tint*(.69+.27*fill+.38*key);
        c+=orange*float3(.342,.132,.022)+blue*float3(.01,.21,.29);
    }else{
        float3 foliage=tint*float3(.82,1.02,.87);
        if(_Kind==14)foliage=lerp(float3(.036,.205,.161),foliage,.68);
        c=foliage*(fill+key*.71+float3(.28,.195,.047)*saturate(-dot(n,L)));
    }
    c+=Amber(p)*(.112+tint*.26)*_GroveMix;
    float3 farColor=lerp(c,float3(.28,.57,.63),.75*ForestFogAmount(d));
    return lerp(farColor,MistLayer(c,p,d),_GroveMix);
}
