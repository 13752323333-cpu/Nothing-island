#ifndef KONG_WILD_COAT
#define KONG_WILD_COAT
// Motion tags 46-56 belong only to living rabbits. The legs hinge about
// their roots while the entire muzzle, eyelids and both ears share a nape.
float3 HarePose(float3 p,float tag,inout float3 n){
    float t=_WindTime;
    float rest=_Habit.x,graze=_Habit.y;
    float walk=_DewStep.y;
    float stride=_DewStep.x;
    float snuggle=rest+.26*_Habit.w;
    if(tag<50.5 || tag>55.5){
        if(abs(tag-47.)<.3){
            float blink=1.-smoothstep(.018,.116,abs(frac(.241*t+.176)-.3)*4.16);
            p.y=lerp(p.y,.552,max(blink,rest)*.935);
        }
        if(abs(tag-56.)<.3)p.y+=.0022*sin(t*22.)+.0024*cos(t*15.);
        if(tag>47.5 && tag<49.5){
            float tip=smoothstep(.589,.71,p.y);
            float twitch=pow(saturate(sin(t*1.87+tag*2.16)),18.);
            float2x2 swivel=FriendRotation(tip*(.045*sin(t*1.36+tag)+.192*twitch-.77*snuggle-.23*walk));
            const float2 earRoot=float2(.589,.221);
            p.yz=earRoot+mul(swivel,p.yz-earRoot);n.yz=mul(swivel,n.yz);
        }
        float lift=sin(t*2.61)*.034+.012*sin(t*5.73);
        // Bend the last few ribs into the neck. Downward motion is
        // shared by the whiskers and nose, with clearance for the chin.
        float head=tag<46.5?smoothstep(.27,.54,p.y)*smoothstep(-.08,.18,p.z):1.;
        float2x2 turn=FriendRotation(head*(.132*sin(t*1.371)*(1.-rest)+.032*sin(t*28.)*_Habit.w));
        float2 pivot=float2(0,.149);
        p.xz=pivot+mul(turn,p.xz-pivot);n.xz=mul(turn,n.xz);
        float2x2 tilt=FriendRotation((lift+.981*graze+.48*rest+.17*_Habit.z)*head);
        float2 neck=float2(.298,.139);
        p.yz=neck+mul(tilt,p.yz-neck);n.yz=mul(tilt,n.yz);
        p.y-=head*(.039*graze+.043*rest);
        p.y=max(0.,p.y);
        if(tag<46.5)p.x*=1.+.014*sin(3.29*t);
    }else if(tag>50.5 && tag<54.5){
        float front=1.-step(52.5,tag);
        float stepWeight=walk*(1.-smoothstep(.059,.226,p.y));
        float cycle=stride*1.6+front*2.87;
        p.z+=stepWeight*(.094*sin(cycle)+.029*front);
        p.y+=stepWeight*.051*max(cos(cycle),0.);
    }else if(abs(tag-55.)<.1){
        p.x+=.022*sin(6.72*t)*smoothstep(.42,.57,-p.z);
    }
    p.y*=1.-.196*snuggle;
    p.y+=smoothstep(.05,.31,p.y)*.005*sin(t*3.33);
    return p;
}

float3 BirdPose(float3 p,float part,inout float3 n){
    bool owl=part<29.;
    float joint=owl?part-20.:part-60.;
    float t=_WindTime;
    float flutter=owl?7.8:14.7;
    float fly=saturate(max(_DewStep.w,_Lift))*(1.-_Habit.x)*(1.-.88*_Habit.y);
    if(abs(joint-3.)<.1){
        float side=p.x<0.?-1.:1.;
        float span=owl?1.297:1.887;
        float3 hinge=owl?float3(side*.233,.495,.143):float3(side*.237,.724,.126);
        float u=saturate(abs(p.x-hinge.x)/span);
        // Bend the raised fan over the breast. Spread and chord are
        // independent along the back and flank, so the vanes overlap
        // from shoulder to rump instead of flattening into a single edge.
        float chord=(hinge.z-p.z)/(owl?.737:.891);
        float loft=p.y-hinge.y;
        float rear=owl?.663*u+.155*chord:1.34*u+.416*chord;
        float sweep=owl?.393*u+.482*chord:.236*u+.353*chord;
        float down=owl?(.647-sweep-.194*u*u):(.842-sweep+.046*sin(5.*u));
        float spread=owl?.426:.348;
        float width=spread*(1.-(owl?.71:.83)*smoothstep(.27,1.42,rear/(owl?.66:1.)));
        float curve=1.-.21*pow(abs(chord-.49)*1.52,2.);
        float3 folded=float3(side*(width*curve+.37*loft-(owl?.043:.025)), down+.036*loft,
            hinge.z-rear);
        float beat=sin(t*flutter-1.46*u+1.11*chord);
        float angle=(.11+.69*beat-.26*u)*side;
        float2x2 flap=FriendRotation(angle);
        p.xy=hinge.xy+mul(flap,p.xy-hinge.xy);
        n.xy=mul(flap,n.xy);
        p=lerp(folded,p,fly);
        n=normalize(lerp(float3(side*.83,.77-1.46*chord,.39-.61*u)+.22*n,n,fly)+.0001);
    }else if(abs(joint-4.)<.1){
        p.y+=.089*sin(t*3.65+p.z*1.7)*smoothstep(.71,1.68,-p.z);
    }else if(joint<.5){
        // Draw the toes back under the abdomen as the bird takes off.
        float tuck=fly*(1.-smoothstep(owl?-.21:.046,owl?.064:.257,p.y));
        float2 anchor=owl?float2(.03,.045):float2(.26,.049);
        float2x2 swing=FriendRotation(1.38*tuck);
        p.yz=anchor+mul(swing,p.yz-anchor);
        n.yz=mul(swing,n.yz);
    }else if(joint<6.5){
        if(abs(joint-2.)<.1){
            float blink=1.-smoothstep(.018,.107,abs(frac(t*.277)-.43)*3.67);
            p.y=lerp(p.y,owl?.777:.976,.93*max(blink,_Habit.x));
        }
        if(joint>4.5)p.y+=(joint<5.5?-.052:.023)*_Sing*smoothstep(.58,.838,p.z);
        float2x2 glance=FriendRotation((owl?.52:.284)*sin(t*1.41)+.081*sin(t*5.33));
        float2 pivot=float2(0,owl?.149:.293);
        p.xz=pivot+mul(glance,p.xz-pivot);n.xz=mul(glance,n.xz);
        float2x2 peck=FriendRotation(.074*sin(t*3.17)+.74*_Habit.y+.24*_Habit.x);
        float2 chest=owl?float2(.486,.123):float2(.652,.156);
        p.yz=chest+mul(peck,p.yz-chest);n.yz=mul(peck,n.yz);
        p.y-=.096*_Habit.y;
    }
    if(owl)p.y+=.291;
    p.y*=1.-.121*_Habit.x;
    p.y+=.008*sin(t*4.19)*smoothstep(.134,.568,p.y);
    return p;
}
float CoatCell(float2 u){
    float3 z=frac(float3(u.xyx)*float3(.1031,.11369,.13787));
    z+=dot(z,z.yzx+19.19);
    return frac((z.x+z.y)*z.z);
}
float VelvetNoise(float2 uv){
    float2 cell=floor(uv),w=frac(uv);
    w=w*w*(3.-2.*w);
    return lerp(lerp(CoatCell(cell),CoatCell(cell+float2(1,0)),w.x),
                lerp(CoatCell(cell+float2(0,1)),CoatCell(cell+1.),w.x),w.y);
}
float Noise3(float3 uv){
    float3 block=floor(uv),w=frac(uv);
    w=w*w*(3.-2.*w);
    float2 cell=block.xy+float2(37.,109.)*block.z;
    return lerp(VelvetNoise(cell+w.xy),VelvetNoise(cell+w.xy+float2(37.,109.)),w.z);
}
// Each strand has a short, dark root and a lighter outer tip. Sample in
// rest space in all three axes, so a flank and a cheek have equal density.
float Fibre(float3 root){
    float3 q=root*float3(286.,253.,104.);
    float3 direction=float3(.43*q.z-.18*q.y,-.39*q.z,.23*q.y);
    float fine=1.-smoothstep(.91,2.51,length(fwidth(q.xy))*.81);
    float tuft=Noise3(q*.23);
    float strand=Noise3(q+direction+.47*sin(q.yzx*.76));
    return 1.+.166*(tuft-.5)+fine*(.456*(strand-.5)+.136*(CoatCell(floor(q.xy*1.96)+floor(q.z)*107.)-.5));
}
float3 HareFur(float3 albedo,float3 root,float3 n,float3 eye,float tag,float light,float lift,float rim){
    float3 tint=albedo*lerp(float3(.55,.514,.544),float3(1.086,1.023,.97),light);
    if(abs(tag+17.)<.3){
        tint*=Fibre(root);
        tint+=rim*float3(.27,.21,.143);
    }else if(abs(tag+18.)<.3){
        float3 h=normalize(eye+float3(.349,.87,-.325));
        tint+=.11*pow(saturate(dot(n,h)),36.)+.067*rim;
    }else tint=albedo*(.71+.31*light);
    return tint*lerp(float3(.69,.77,.79),1.,lift);
}
#endif
