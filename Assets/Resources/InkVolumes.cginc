#ifndef KONGLING_INK_VOLUMES
#define KONGLING_INK_VOLUMES
// Local phase is driven by the combat clock. Tilting/expanding the enclosing
// fins and baffles in world space gives each plume a moving silhouette.
float3 inkFlow(float2 uv,float age,float seed){
    float2 p=uv*2.-1.;
    float h=seed*14.92;
    float2x2 turn=float2x2(1.63,-1.17,1.17,1.63);
    float2 q=p*1.72+float2(h,seed*2.-age*2.12);
    float2 shear=float2(noise(q+float2(.0,age)),noise(q.yx+float2(.3,5.64)));
    q+=1.28*(shear-.5);
    float f=noise(q);
    float2 b=mul(turn,q)+float2(9.,-age*1.52);
    float g=noise(b);
    float2 d=mul(turn,b)+float2(.43*age,31.7);
    float grain=noise(d+1.74*f);
    float v=.51*f+.28*g+.15*grain+.06*noise(mul(turn,d));
    float rim=dot(p,p);
    float body=1.-rim+1.45*(v-.57);
    float optical=smoothstep(.01,.82,body)*(1.-smoothstep(.76,1.,rim));
    return float3(v,optical,grain);
}
// Ordered like InkPainter.Finish. Inputs are mesh tangents and gradients,
// so a fragment on the bright side still faces the sun after it tumbles.
void inkFluid(float kind,float2 uv,float phase,float seed,float light,float edge,float glint,
              inout float3 dye,out float alpha,out float rim){
    float x=uv.x,y=uv.y;
    float2 p=uv*2.-1.;
    rim=0.;
    if(kind<12.5){
        float3 flow=inkFlow(uv,phase,seed);
        float v=flow.x;
        float w=flow.y;
        float seam=1.-smoothstep(.014,.143,abs(v-.57));
        float side=saturate(.36+.66*y-.26*p.x+.28*(flow.z-.5));
        if(kind<10.5){
            // Rolling flame, then separate hot and cool boundary layers.
            float rise=1.-abs(p.x+.18*sin(y*6.-phase*7.+seed));
            float hot=(1.-y)*.57+.64*rise+1.38*(v-.53)-.16*phase;
            float fuel=smoothstep(.005,.44,hot);
            alpha=w*fuel;
            dye=lerp(float3(.28,.025,.035),float3(1.29,.115,.016),smoothstep(.17,.48,hot));
            dye=lerp(dye,float3(1.6,.65,.049),smoothstep(.51,.78,hot));
            dye+=float3(.15,.74,.8)*smoothstep(.79,1.12,hot);
            rim=.146*seam*fuel;
        }else if(kind<11.5){
            // Off-white edges scatter light. Deep cores keep their shadow.
            float illuminated=.32+.61*side+.34*(1.-w);
            dye=dye*(illuminated+.32*v+.13*flow.z);
            alpha=w*(.64+.36*flow.z);
            rim=.108*side*seam+.073*side*side;
        }else{
            // Water underneath shows between the foam cells. Reserve white
            // for grazing highlights so layers of spray do not bleach out.
            float pits=noise(uv*16.+seed+v*4.);
            float lace=1.-smoothstep(.016,.11,abs(pits-.55));
            float froth=smoothstep(.53,.84,v+.26*flow.z);
            float crest=saturate(froth*.67+lace*.23+.14*seam);
            dye=lerp(dye*float3(.39,.64,.8),float3(.79,.95,1.0),crest);
            rim=(.044+.16*seam+.18*lace*lace)*side;
            alpha=w*(.23+.24*seam+.32*froth+.27*lace);
        }
    }else if(kind<13.5){
        // Fractured basalt. The cut plane stays warm while the outside cools.
        float2 st=uv*float2(2.64,3.17)+seed;
        float lode=silk(st);
        float vein=1.-smoothstep(.011,.046,abs(lode-.47));
        dye*=.39+.66*light+.18*lode+.13*noise(st*9.);
        dye+=float3(1.,.35,.058)*vein*(.28+.53*light);
        alpha=.98;
        rim=.36*pow(glint,27.)+.11*edge*edge;
    }else if(kind<14.5){
        // Sheared air from a blade, with a thin compressed leading edge and
        // an intermittent turbulent wake. UV.x runs along the actual cut.
        float2 q=float2(6.*x-3.*phase,3.7*y+seed);
        float f=silk(q+noise(q*1.8)*.66);
        float rib=1.-smoothstep(.021,.174,abs(y+.052*(f-.5)-.874));
        float veil=smoothstep(.11,.89,y+.54*(f-.65));
        float tail=smoothstep(.0,.23,x)*(1.-smoothstep(.93,1.,x));
        dye=dye*(.43+.67*f)+dye*1.21*rib;
        alpha=tail*(.92*rib+.86*veil+.13*f)*smoothstep(.0,.29,y);
        rim=.39*rib+.16*veil;
    }else if(kind<15.5){
        float r2=dot(p,p);
        dye*=1.08+.4*exp2(-6.*r2);
        alpha=(exp2(-5.2*r2)+.61*exp2(-23.*r2))*(1.-smoothstep(.67,1.,r2));
        rim=.68*exp2(-9.*r2);
    }else if(kind<16.5){
        float ink=silk(uv*float2(3.,4.)+float2(seed,-1.86*phase));
        dye*=.49+.58*light+.37*ink;
        dye+=float3(.33,.17,.53)*smoothstep(.66,.74,ink);
        rim=.28*edge*edge+.76*pow(glint,33.);
        alpha=.94;
    }else if(kind<17.5){
        // Each shard has UVs from root to cap. The inclusion pattern stays
        // fixed to the face while the glint follows the view direction.
        float2 st=float2(x+seed*3.29,5.63*y+.52*x);
        float vein=silk(st*1.31);
        float fracture=1.-smoothstep(.004,.029,abs(vein-.54));
        float bubbles=noise(st*9.3);
        float rough=smoothstep(.68,.92,bubbles);
        float frost=smoothstep(.7,.93,y+.16*vein)+.39*rough;
        float side=abs(2.*x-1.);
        float bevel=smoothstep(.91,1.,side);
        float shaft=.5+.5*cos((x+seed)*6.28+vein*1.3);
        float glimmer=smoothstep(.81,.95,sin(_WindTime*4.1+seed*.72+y*3.1));
        dye*=.45+.56*light+.24*vein+.073*bubbles;
        dye+=float3(.03,.13,.16)*shaft;
        dye=lerp(dye,float3(.72,.97,1.),saturate(.53*frost+.26*fracture+.34*bevel));
        rim=.13*fracture+.09*edge+.12*bevel+.53*pow(glint,33.)
            +.17*glimmer*shaft*(.42+bevel)+.06*rough;
        alpha=.85+.10*bevel+.04*frost;
    }else if(kind<18.5){
        // Rime spreads through damp cracks between the individual pillars.
        float r=length(p);
        float2 q=p*6.4;
        float h=silk(q*1.9);
        float cracks=silk(q+float2(h,.8*h));
        float vein=1.-smoothstep(.003,.032,abs(cracks-.47));
        float shard=smoothstep(.42,.77,h+.09*cracks);
        float border=1.-smoothstep(.42,.96,r+.33*(h-.5));
        dye=lerp(dye*float3(.41,.57,.76),float3(.47,.95,1.),.47*shard+.44*vein);
        rim=.31*vein+.18*shard;
        alpha=border*(.43+.24*shard+.45*vein)*smoothstep(.04,.46,r);
    }else{
        // Veins fan out from the hinge. Fine scales shift from cranberry
        // to cyan with viewing angle while the dark wing margin stays put.
        float across=abs(2.*x-1.);
        float rib=1.-smoothstep(.0,.043,abs(frac(y*5.+.37*across+.021*sin(x*17.))-.5));
        float dust=noise(uv*float2(47.,64.));
        float flash=smoothstep(.44,.94,edge+.25*sin(seed+.5*y));
        float dotmark=smoothstep(.72,.81,across)*(1.-smoothstep(.85,.94,across));
        float border=smoothstep(.82,1.,across+.09*sin(23.*y));
        dye*=.62+.32*light+.16*dust;
        dye=lerp(dye,float3(.21,.72,.94),flash*.59);
        dye=lerp(dye,float3(.105,.053,.24),saturate(.83*border+.62*rib));
        rim=.11*edge+.13*pow(glint,8.)+.21*dotmark*smoothstep(.53,.73,dust);
        alpha=.91+.09*border;
    }
}
#endif
