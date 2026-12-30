#ifndef KONGLING_TRAVEL_SILK
#define KONGLING_TRAVEL_SILK

// The three artist's swatches are authored in the traveler's display space.
// Only the two garment renderers receive this property block.
float4 _SilkCut,_SilkGround,_SilkPanel,_SilkThread;

float SilkLine(float d,float width,float aa){
    return 1.-smoothstep(width-aa,width+aa,abs(d));
}
float SilkStar(float2 p,float aa){
    float2 q=abs(p);
    return 1.-smoothstep(.012-aa,.012+aa,max(q.x,q.y)+3.7*min(q.x,q.y));
}
float3 WeaveSilk(float3 p,float3 relief,float key,float bounce,float rim,float gloss){
    float id=_SilkCut.x;
    float boy=_SilkCut.y;
    float h=p.y-.018*boy;
    float a=atan2(p.x,p.z+.00001);
    float turn=a*.15915494;
    float aa=clamp(length(fwidth(p))*.46,.0007,.011);
    float belt=h-.888+.025*cos(a);
    float hem=h-.568+.011*boy;
    float edge=.026*cos(8.*a+1.7*h);
    float seam=0.,printDye=0.,embroidery=0.;
    float3 dark=_SilkGround.rgb,bright=_SilkPanel.rgb,thread=_SilkThread.rgb;
    float3 dye;
    // Each print follows the same panel across atlas seams and lap folds.
    // Motifs wrap a whole number of times around the body.
    if(id<1.5){
        // Overlapping pointed leaves, each with a pale stem and a dew bead.
        float leaf=cos(8.*a+5.*h);
        float x=frac(8.*turn+.796*h+.5)-.5;
        float blade=h-.735-.086*leaf;
        float bud=h-.966+.083*cos(6.*a);
        printDye=.27+.62*(1.-smoothstep(-.008,.012,blade))+.11*leaf;
        printDye=lerp(printDye,.78+.19*cos(a*6.),smoothstep(-.012,.016,bud));
        embroidery=max(SilkLine(blade,.003,aa),SilkLine(bud,.002,aa));
        embroidery=max(embroidery,SilkLine(x*.114,.00145,aa)*smoothstep(.0,.02,.79-h));
        float2 bead=float2(x*.135,h-.796);
        embroidery=max(embroidery,1.-smoothstep(.005-aa,.005+aa,length(bead)));
    }else if(id<2.5){
        // The overlap and narrow double border of a folded letter.
        float fold=.092*abs(sin(3.*a+.64));
        float flap=h-.683-fold;
        float lapel=h-.953-.095*abs(sin(a-.29));
        printDye=.07+.20*smoothstep(.062,.083,fold)+.66*smoothstep(-.008,.008,flap);
        printDye=lerp(printDye,.16,smoothstep(-.009,.009,lapel));
        embroidery=max(SilkLine(flap,.004,aa),SilkLine(flap+.018,.0018,aa));
        embroidery=max(embroidery,SilkLine(lapel,.005,aa));
        float stamp=abs(frac(6.*turn+.704)-.5)*.13+abs(h-.818);
        embroidery=max(embroidery,SilkLine(stamp-.014,.0025,aa));
    }else if(id<3.5){
        // Two wave crests, a foam line and a sailor's collar.
        float w=h-.707-.027*sin(a*5.+1.6)-.014*sin(a*9.-.35);
        float wave=h-.635+.021*cos(a*6.);
        printDye=.08+.53*(1.-smoothstep(-.01,.012,w))+.31*(1.-smoothstep(-.01,.008,wave));
        printDye+=.55*smoothstep(.929,1.066,h);
        embroidery=max(SilkLine(w,.004,aa),max(SilkLine(wave,.0045,aa),SilkLine(wave-.018,.00185,aa)));
        embroidery=max(embroidery,SilkLine(belt+.045,.004,aa));
    }else if(id<4.5){
        // Five-lobed flowers on staggered rows above a scalloped hem.
        float petals=h-.667-.049*cos(a*7.+h*4.);
        float row=floor(h/.087);
        float2 q=frac(float2(turn*8.+row*.5+h*1.3,h/.087))-.5;
        q*=float2(.112,.087);
        float l=length(q);
        float flower=l-.016-.005*cos(5.*atan2(q.y,q.x+.00001)+row);
        printDye=.1+.7*smoothstep(-.04,.05,petals)+.14*sin(a*3.+h*12.);
        printDye=lerp(printDye,.21,1.-smoothstep(-aa,aa,flower));
        embroidery=max(SilkLine(petals,.0027,aa),SilkLine(flower,.0017,aa));
        embroidery=max(embroidery,1.-smoothstep(.003,.005+aa,l));
    }else if(id<5.5){
        // Ember-red scales bound with gold and a dark sash.
        float tip=abs(frac(turn*10.+.5)-.5);
        float flame=h-.764+tip*.23;
        printDye=.13+.68*smoothstep(-.008,.008,flame)+.16*cos(10.*a);
        embroidery=max(SilkLine(flame,.004,aa),SilkLine(flame+.023,.0022,aa));
        embroidery=max(embroidery,SilkLine(belt+.061+tip*.052,.003,aa));
        float studs=length(float2((tip-.22)*.14,h-.802));
        embroidery=max(embroidery,1.-smoothstep(.003,.006+aa,studs));
    }else if(id<6.5){
        // A stream of stars curves through the twilight gradient.
        float orbit=h-.722-.05*sin(3.*a+.2);
        float row=floor(h/.093);
        float2 q=frac(float2(turn*9.+row*.39,h/.093))-.5;
        float2 star=q*float2(.092,.093);
        float scintilla=SilkStar(star,aa);
        printDye=.14+.72*(1.-smoothstep(.564,.847,h))+.13*cos(a*5.-13.*h);
        embroidery=max(.68*SilkLine(orbit,.0018,aa),SilkLine(orbit+.026,.0015,aa));
        embroidery=max(embroidery,scintilla);
        embroidery+=.38*(1.-smoothstep(.002,.021,length(star)));
    }else{
        // Offset bamboo weave and two crossing lapels.
        float x=frac(10.*turn+h*7.)-.5;
        float y=frac(10.*turn-h*7.)-.5;
        float inlay=h-.663+.048*cos(4.*a-.41);
        printDye=.14+.55*smoothstep(-.01,.012,inlay)+.17*step(y,x);
        embroidery=max(SilkLine(inlay,.0035,aa),SilkLine(inlay-.021,.002,aa));
        float lattice=max(SilkLine(x*.075,.0018,aa),SilkLine(y*.075,.0018,aa));
        embroidery=max(embroidery,lattice*(1.-smoothstep(.708,.85,h))*.71);
    }
    // A bound waist and lined cuffs connect the two different cuts.
    float sash=SilkLine(belt,.019,aa);
    seam=max(SilkLine(abs(belt)-.018,.0026,aa),SilkLine(hem+.005+.23*edge,.003,aa));
    dye=lerp(dark,bright,saturate(printDye));
    dye=lerp(dye,dark*.76,sash);
    float gold=saturate(max(seam,embroidery*(1.-sash)));
    dye=lerp(dye,thread,gold);
    // Reuse the painted folds and key light. The shorts have a darker
    // sage underpainting than the rest of the suit.
    float ao=dot(relief,float3(.25,.61,.14))+.18*boy*(1.-smoothstep(.72,.86,h));
    float value=clamp(.34+.79*ao+.13*key,.50,1.18);
    return saturate(dye*value+(.021+.12*gold)*pow(saturate(gloss),9.)+.067*rim+.016*bounce);
}
#endif
