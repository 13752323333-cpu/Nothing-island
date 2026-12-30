// First-island materials share the same moss and leaf-light scale as the bark.
// The root atlas covers the whole island, so the floor needs one texture lookup.
sampler2D _RootContact,_BarkMask,_BarkColor,_Litter;
float3 GroveFloor(float3 p,float3 tint,float d,float shadow,float3 smoothNormal,float2 bed,float meadow){
    float3 n=cross(ddy(p),ddx(p));
    n*=rsqrt(max(1.e-16,dot(n,n)));
    if(dot(n,_WorldSpaceCameraPos-p)<0)n=-n;
    if(_Kind==0)n=normalize(-smoothNormal);
    float3 L=_IslandSun;
    float nl=saturate(dot(n,L));
    float sunHole=tex2D(_LeafCookie,mul(_ToCanopy,float4(p,1)).xy+.5).a;
    float sun=lerp(.30,1,shadow)*(.13+.87*sunHole)*(.16+.84*nl);
    float3 key=lerp(_IslandLight,float3(1.17,1.065,.84),_GroveMix)*sun;
    float3 fill=float3(.52,.614,.68)+.22*saturate(n.y);
    float3 c;
    if(_Kind==0){
        float ao=tex2D(_RootContact,GroveUV(p.xz)).r;
        float broad=tex2D(_BarkMask,p.xz/22).b;
        float grain=tex2D(_BarkMask,p.xz/4.7).b;
        float damp=saturate(.42+1.02*(broad-.5)+.29*(grain-.5)+.052*p.y);
        float trail=bed.y;
        float3 soil=tex2D(_Litter,p.xz*.228).rgb;
        float3 micro=tex2D(_Litter,p.zx*.673).rgb;
        float grit=lerp(soil.r,micro.r,.28);
        float green=smoothstep(.33,.77,damp+.29*(soil.r-.5))*(1-trail);
        float3 pigment=lerp(float3(.245,.201,.159),float3(.34,.364,.174),green);
        pigment=lerp(pigment,float3(.461,.359,.257)*(.86+.39*broad),trail);
        float3 speck=lerp(float3(.395,.367,.32),float3(.51,.302,.105),smoothstep(.09,.86,soil.b));
        pigment=lerp(pigment,speck,soil.g*(.61+.34*green));
        pigment*=.41+1.19*grit+.27*(grain-.46);
        c=pigment*(fill+key*.83);
        c*=1-.74*ao;
        c+=float3(.009,.011,.014);
        c=GroundLight(c,p,d,shadow,ao);
        c=Grassland(c,p,n,meadow,shadow,ao,d);
        c=SoilFinish(c,p,n,L,shadow,bed,d,float3(.32,.221,.14));
    }else if(_Kind==15){
        float2 uv=(p.xz+float2(.37,.58)*p.y)*.37;
        float speck=tex2D(_BarkMask,uv).b;
        float moss=smoothstep(.29,.78,n.y*.64+1.52*(speck-.46)+.19*saturate(-dot(n,L)));
        float3 slate=lerp(float3(.165,.159,.16),float3(.451,.443,.421),speck);
        c=lerp(slate,float3(.287,.344,.158)*(.64+.72*speck),moss)*(fill+key*.86)*(.72+.56*tex2D(_Litter,uv*1.7).r);
        UNITY_BRANCH if(_Handwork>.5 && d<24.){
            float3 mineral=n;
            float2 mark=StoneRelief(mineral,p*1.19);
            float3 color=lerp(slate,float3(.287,.344,.158)*(.64+.72*speck),moss);
            color*=1.+.65*(mark.x-.5)-.135*mark.y;
            float3 response=IslandBRDF(color,mineral,normalize(_WorldSpaceCameraPos-p),
                L,_IslandLight,shadow*(.23+.77*sunHole),1.-.18*mark.y,.72+.12*moss+.08*mark.y,0.);
            c=lerp(c,response,(.74-.16*moss)*(1.-smoothstep(9.,24.,d)));
        }
    }else if(_Kind==17){
        // The crossing follows X. Follow its arch so the fibres run lengthwise.
        float y=p.y-(1.16+.087*cos(p.x*1.1)-.019*p.x*p.x);
        float2 uv=float2((p.z+13)*.31-y*.64,p.x*.36);
        float3 wood=tex2D(_BarkColor,uv).rgb;
        float scuff=tex2D(_BarkMask,p.xz*.45+p.y*.21).b;
        float moss=smoothstep(.13,.68,.54*n.y+.82*(scuff-.5)+.5*smoothstep(-.37,-.04,y));
        float3 lime=lerp(float3(.165,.225,.096),float3(.492,.518,.219),smoothstep(.17,.81,scuff));
        float leaf=smoothstep(.075,.24,tint.g-tint.b);
        float3 pigment=lerp(wood, lime,moss);
        pigment=lerp(pigment,tint,leaf*.21);
        c=pigment*(fill+key*.85)*(.77+.49*tex2D(_Litter,p.xz*.47).r);
        c=lerp(c,GroundLight(c,p,d,shadow,.06),smoothstep(.23,.86,n.y));
        float grain=tex2D(_BarkMask,float2((p.z+13)*1.52,p.x*.26)).r;
        c*=.73+.34*grain;
    }else if(_Kind==20){
        float bud=step(tint.r,tint.g);
        float relief=tex2D(_Litter,(p.xz+float2(.12,.68)*p.y)*1.66).r;
        float3 bark=tex2D(_BarkColor,float2((p.z+p.y)*2.82,p.x*.97)).rgb;
        tint=lerp(tint,.54*tint+.62*bark,1-bud);
        c=tint*(fill+key*.71+bud*float3(.133,.138,.055))*lerp(.51+.98*relief,.79+.42*relief,bud);
    }else if(_Kind==18){
        float cap=smoothstep(.20,.46,max(abs(tint.r-tint.b),tint.g-tint.r));
        float3 color=lerp(float3(.665,.591,.46),lerp(float3(.434,.334,.247),float3(.527,.255,.113),step(tint.b,tint.r)),cap);
        c=color*(fill+key*.61)*(.65+.34*saturate(tint.g+.4*n.y));
    }else{
        float value=saturate(tint.g*.93+tint.r*.19);
        float3 foliage=lerp(float3(.061,.116,.046),float3(.532,.681,.249),value);
        if(_Kind==14)foliage=lerp(foliage,float3(.71,.64,.46),smoothstep(.49,.78,tint.r));
        c=foliage*(fill+key*.69+float3(.19,.145,.047)*saturate(-dot(n,L)));
    }
    if(_Kind==17 || _Kind==15)c*=ShadeAtFeet(p);
    c=SilkLeaf(c);
    float3 farColor=FlightAir(c,p,d);
    return lerp(farColor,MistLayer(c,p,d),_GroveMix);
}
