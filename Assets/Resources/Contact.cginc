#ifndef KONGLING_CONTACT
#define KONGLING_CONTACT
// Position at the boots, then three fixed ages of the same swept path.
// The two trails are interchangeable. Wind, movement and plant flexibility
// are applied separately so that a pause does not pull a root off the ground.
float _WakeActors;
float4 _BrushNow,_BrushNear,_BrushFar,_BrushEnd;
float4 _BrushGuest,_BrushTail,_GuestFar,_GuestEnd;
float4 _SoleL,_SoleR,_GuestL,_GuestR;
float4 _ToesL,_ToesR,_OtherToesL,_OtherToesR;

float3 SweepPlant(float3 p,float4 head,float4 tail,float2 decay){
    float3 path=tail.xyz-head.xyz;
    float3 v=p-head.xyz;
    v.y-=clamp(v.y,.16,1.48);
    float t=saturate(dot(v,path)/max(.0001,dot(path,path)));
    float3 d=p-head.xyz-path*t;
    d.y-=clamp(d.y,.12,1.54);
    float r2=dot(d,d);
    float force=lerp(head.w,tail.w,t);
    float weight=lerp(decay.x,decay.y,t);
    float reach=.68+.49*force;
    float contact=weight*(1-smoothstep(.016,reach*reach,r2));
    float2 away=d.xz*rsqrt(.007+dot(d.xz,d.xz));
    float2 drag=-path.xz*rsqrt(.036+dot(path.xz,path.xz));
    return float3((away*(.88+.22*force)+drag*(force*.52))*contact,contact);
}
float3 Visitor(float3 p,float4 now,float4 nearStep,float4 farStep,float4 endStep){
    float3 v=p-now.xyz;
    float3 result=0;
    UNITY_BRANCH if(dot(v,v)<169){
        float3 a=SweepPlant(p,now,nearStep,float2(1,.83));
        float3 b=SweepPlant(p,nearStep,farStep,float2(.83,.47))*nearStep.w;
        float3 c=SweepPlant(p,farStep,endStep,float2(.47,0))*farStep.w;
        // A bend at a turn must not produce a double impulse at either joint.
        float total=max(.001,a.z+b.z+c.z);
        float weight=max(a.z,max(b.z,c.z));
        result=float3((a.xy+b.xy+c.xy)*weight/total,weight);
    }
    return result;
}
float3 PlantContact(float3 p){
    float3 touch=0;
    if(_WakeActors>.5)touch=Visitor(p,_BrushNow,_BrushNear,_BrushFar,_BrushEnd);
    UNITY_BRANCH if(_WakeActors>1.5)touch+=Visitor(p,_BrushGuest,_BrushTail,_GuestFar,_GuestEnd);
    touch.xy*=rsqrt(max(1,dot(touch.xy,touch.xy)));
    touch.z=saturate(touch.z);
    return touch;
}
// Loose litter needs motion, while a rooted blade stays under a resting boot.
float GustFrom(float3 p,float4 samplePoint){
    float3 delta=p-samplePoint.xyz;
    return samplePoint.w*(1-smoothstep(.05,1.6,dot(delta,delta)));
}
float LeafGust(float3 p){
    float gust=max(GustFrom(p,_BrushNow),GustFrom(p,_BrushNear));
    if(_WakeActors>1.5)gust=max(gust,max(GustFrom(p,_BrushGuest),GustFrom(p,_BrushTail)));
    return gust;
}
// Track the real heel-to-toe segment. Both ends contribute during
// loading, only the toe during push-off. The high part casts a soft penumbra.
float BootAO(float3 p,float4 heel,float4 span){
    float3 q=p-heel.xyz;
    float t=saturate(dot(q,span.xyz)*heel.w);
    float3 d=q-t*span.xyz;
    float lateral=dot(d.xz,d.xz);
    float height=d.y*d.y;
    float tight=exp2(-326*lateral-484*height);
    float soft=exp2(-50*lateral-39*height);
    return (.42*tight+.25*soft)*span.w;
}
float ContactAO(float3 p,float4 base,float4 left,float4 right,float4 endsL,float4 endsR){
    float3 q=p-base.xyz;
    float occlusion=0;
    UNITY_BRANCH if(dot(q,q)<1.6){
        float foot=max(BootAO(p,left,endsL),BootAO(p,right,endsR));
        occlusion=foot+.23*exp2(-4*dot(q.xz,q.xz)-6*q.y*q.y);
    }
    return occlusion;
}
// Inset contact for the nearest witness, shared by soil and the plants
// rooted in it. This also catches the two thin feet of a stand on a slope.
float4 _LaidStones[4];
float TrampledAt(float3 p,float4 oval){
    float3 d=p-oval.xyz;
    float r=dot(d.xz,d.xz)*oval.w;
    return (oval.w>0. && abs(d.y)<2.6)?1.-smoothstep(.82,1.83,r):0.;
}
// Only the nearest cache is within the grass draw distance. _CacheAxis
// points from the plinth to the opening, y is the rise per metre.
float4 _CacheFoot,_CacheAxis;
float CacheShadow(float3 p){
    float3 v=p-_CacheFoot.xyz;
    float shade=0.;
    UNITY_BRANCH if(_CacheFoot.w>0. && dot(v,v)<121.){
        float r=dot(v.xz,v.xz);
        float ground=1.-smoothstep(.04,.44,v.y);
        shade=ground*.57*exp2(-1.52*r);
        UNITY_BRANCH if(_CacheAxis.w>0.){
            float z=dot(v.xz,_CacheAxis.xz);
            float x=dot(v.xz,_CacheAxis.zx*float2(1,-1));
            float roof=smoothstep(-4.,-1.54,z)*(1.-smoothstep(_CacheAxis.w-3.4,_CacheAxis.w+.76,z));
            float sides=1.-smoothstep(2.,3.51,abs(x));
            float floorLight=1.-smoothstep(.17,2.12,abs(v.y-_CacheAxis.y*z));
            shade=max(shade,.39*roof*sides*floorLight);
        }
    }
    return shade*_CacheFoot.w;
}
float4 _HomeGround,_HomeFrame,_HomePads;
// The table, nest and paired stands are under the same light as their
// witness. Resolve both contacts, even when one object is behind the other.
float2 HomeContact(float3 p){
    float2 contact=0.;
    float3 d=p-_HomeGround.xyz;
    UNITY_BRANCH if(_HomeGround.w>0. && dot(d,d)<4.84){
        float2 q=float2(dot(d.xz,_HomeFrame.yx*float2(1,-1)),dot(d.xz,_HomeFrame.xy));
        float2 v=q*_HomeFrame.zw;
        float2 offset=abs(q)-_HomePads.xy;
        float r=dot(v,v),foot=dot(offset,offset);
        float falloff=1.-smoothstep(.06,.49,abs(d.y)-.47*length(q));
        float close=exp2(-35*foot);
        float cover=exp2(-1.43*r);
        // Retain small tufts between the two umbrella sockets.
        float wear=max((1.-smoothstep(.55,1.21,r))*_HomePads.z,1.-smoothstep(.019,.096,foot));
        contact=float2(wear,(.365*_HomePads.z*cover+.45*lerp(close,cover,_HomePads.w))*falloff);
    }
    return contact;
}
float4 _VillageSoles,_VillageAxis,_VillageWork,_VillageLeft,_VillageRight;
float4 _SprigA,_SprigB;
float SprigContact(float3 p,float4 root){
    float3 d=p-root.xyz;
    float r=dot(d.xz,d.xz)+.54*d.y*d.y;
    float spread=root.w*root.w;
    return root.w*saturate(1.-r/(.017+.219*spread));
}
float TrampledGrass(float3 p){
    float3 v=p-_CacheFoot.xyz;
    float bed=(1.-smoothstep(.99,2.12,dot(v.xz,v.xz)))*(1.-smoothstep(1.56,2.41,abs(v.y)));
    UNITY_BRANCH if(_CacheFoot.w>0. && _CacheAxis.w>0. && dot(v,v)<144.){
        float z=dot(v.xz,_CacheAxis.xz);
        float across=abs(dot(v.xz,_CacheAxis.zx*float2(1,-1)));
        float worn=smoothstep(-1.86,-.74,z)*(1.-smoothstep(_CacheAxis.w+.35,_CacheAxis.w+2.,z));
        float floor=1.-smoothstep(1.57,2.46,abs(v.y-z*_CacheAxis.y));
        bed=max(bed,worn*floor*(1.-smoothstep(.99,1.74,across)));
    }
    float wear=max(max(_CacheFoot.w*bed,max(TrampledAt(p,_LaidStones[0]),TrampledAt(p,_LaidStones[1]))),
                   max(TrampledAt(p,_LaidStones[2]),TrampledAt(p,_LaidStones[3])));
    float3 boot=p-_VillageSoles.xyz;
    float step=max(TrampledAt(p,_VillageWork),_VillageSoles.w*(1.-smoothstep(.16,.72,dot(boot,boot))));
    float roots=max(SprigContact(p,_SprigA),SprigContact(p,_SprigB));
    return max(roots,max(step,max(wear,HomeContact(p).x)));
}
float4 _WitnessGround,_WitnessFrame,_WitnessFeet;
float WitnessShade(float3 p){
    float shade=0.;
    float3 d=p-_WitnessGround.xyz;
    UNITY_BRANCH if(_WitnessGround.w>0. && dot(d,d)<6.25){
        float2 q=float2(dot(d.xz,_WitnessFrame.yx*float2(1,-1)),dot(d.xz,_WitnessFrame.xy));
        float2 v=q*_WitnessFrame.zw;
        float2 offset=abs(q)-_WitnessFeet.xy;
        float close=exp2(-39*dot(offset,offset));
        float broad=exp2(-1.82*dot(v,v));
        float falloff=saturate(abs(d.y)-.64*length(q));
        shade=_WitnessGround.w*(.31*broad+lerp(.31,.43,_WitnessFeet.z)*close)*(1.-smoothstep(.04,.56,falloff));
    }
    return shade;
}
float4 _FriendGround,_FriendStride,_FriendPads;
float FriendShade(float3 p){
    float3 d=p-_FriendGround.xyz;
    float amount=0.;
    UNITY_BRANCH if(_FriendGround.w>0. && dot(d,d)<1.96){
        float2 q=float2(dot(d.xz,_FriendStride.yx*float2(1,-1)),dot(d.xz,_FriendStride.xy));
        float diagonal=sign(q.x*q.y);
        float2 v=float2(abs(q.x),abs(q.y-_FriendPads.z-_FriendStride.z*diagonal))-_FriendPads.xy;
        float paw=exp2(-131.*dot(v,v))*(1.-.81*max(0.,_FriendStride.w*diagonal));
        float belly=exp2(-13.*q.x*q.x-3.87*q.y*q.y);
        float h=max(0.,abs(d.y)-.55*length(d.xz));
        amount=_FriendGround.w*(.31*belly+.54*_FriendPads.w*paw)*(1.-smoothstep(.025,.193,h));
    }
    return amount;
}
// World anchors are planted by the leg rig. Lighten the contact patch
// as the heel lifts, without rotating the planted shoe around the body.
float SoleShade(float3 p,float4 foot){
    float3 d=p-foot.xyz;
    float2 shoe=float2(dot(d.xz,_VillageAxis.yx*float2(1,-1)),dot(d.xz,_VillageAxis.xy));
    shoe*=float2(6.58,4.49);
    return exp2(-1.65*dot(shoe,shoe))*foot.w*(1.-smoothstep(.09,.25,abs(d.y)));
}
float VillageShade(float3 p){
    float3 work=p-_VillageWork.xyz;
    float3 d=p-_VillageSoles.xyz;
    float amount=0;
    UNITY_BRANCH if(_VillageWork.w>0. && dot(work,work)<1.96)
        amount=.43*exp2(-dot(work,work)*_VillageWork.w*1.86);
    UNITY_BRANCH if(_VillageSoles.w>.5 && dot(d,d)<1.44){
        float2 h=float2(dot(d.xz,_VillageAxis.yx*float2(1,-1)),dot(d.xz,_VillageAxis.xy));
        float contact=max(SoleShade(p,_VillageLeft),SoleShade(p,_VillageRight));
        float wide=exp2(-4.93*dot(h,h));
        amount=max(amount,(.31*wide+.56*contact)*(1-smoothstep(.078,.28,abs(d.y))));
    }
    return amount;
}
float ShadeAtFeet(float3 p){
    float root=max(SprigContact(p,_SprigA),SprigContact(p,_SprigB));
    float a=max(CacheShadow(p),.42*root*root);
    if(_WakeActors>.5)a=max(a,ContactAO(p,_BrushNow,_SoleL,_SoleR,_ToesL,_ToesR));
    if(_WakeActors>1.5)a=max(a,ContactAO(p,_BrushGuest,_GuestL,_GuestR,_OtherToesL,_OtherToesR));
    return 1-max(max(max(a,VillageShade(p)),HomeContact(p).y),max(WitnessShade(p),FriendShade(p)));
}
#endif
