#ifndef KONG_VELVET
#define KONG_VELVET
#include "DewFriends.cginc"

// Negative material IDs belong to the fawn. Both the forward and shadow
// pass transform local joints before animation of the ink surrounding it.
float3 VelvetPose(float3 p,float part,inout float3 n){
    float t=_WindTime;
    float side=p.x<0.?-1.:1.;
    if(part>9.5)p=PetPose(p,part,n);
    else if(part>3.5 && part<7.5){
        DewPaw(p,part>4.5 && part<6.5?1.:0.);
        float dy=part<4.5?_Floor.x:part<5.5?_Floor.y:part<6.5?_Floor.z:_Floor.w;
        p.y+=clamp(dy,-.39,.29)*(1.-smoothstep(.122,.76,p.y));
    }else if(abs(part-3.)<.1){
        p.x+=sin(6.12*t)*smoothstep(.54,.85,-p.z)*(.04+.093*_Ease);
    }else{
        if(part>1.5 && part<2.5){
            float tip=smoothstep(1.61,1.95,p.y);
            float flick=pow(saturate(sin(t*1.816+side*.692)),12.);
            p.z+=tip*(.107*flick-.118*(1.-_Ease));
            p.y+=tip*(.042*sin(3.44*t+side)-.129*flick-.16*(1.-_Ease));
        }else if(part>.5 && part<1.5){
            float blink=1.-smoothstep(.02,.142,abs(frac(.284*t)-.26)*3.52);
            p.y=lerp(p.y,1.555,.93*blink);
        }
        float breathe=sin(2.34*t+.81);
        p.x*=1.+.014*(1.-smoothstep(.0,.48,abs(p.y-.91)))*breathe;
        float bow=pow(saturate(.5+.5*sin(1.121*t)),4.);
        // Part 8 is the skull, 1 the lids and 2 the pinnae. All follow
        // the same rigid head frame. Only the neck bends gradually.
        float neck=part>.5?1.:smoothstep(1.01,1.51,p.y)*smoothstep(.068,.437,p.z);
        float lean=neck*(1.-.96*_Habit.y)*lerp(.397+.021*breathe,.207*bow+.022*breathe+.11*_DewStep.z,_Ease);
        float c=cos(lean),s=sin(lean);
        float2x2 turn=float2x2(c,-s,s,c);
        float2 pivot=float2(1.19,.361);
        p.yz=mul(turn,p.yz-pivot)+pivot;
        n.yz=mul(turn,n.yz);
    }
    return p;
}

float3 VelvetCoat(float3 ink,float3 albedo,float3 p,float3 n,float3 viewDir,float tag,
                  float2 uv,float lift,float rim,float light){
    float facing=saturate(dot(n,viewDir));
    float3 shade=ink;
    if(abs(tag+2.)<.4)
        shade=creatureEye(uv,albedo,facing,0.)*lerp(float3(.76,.71,.94),1.,lift);
    else if(tag<-9.5)shade=DewSkin(albedo,p,tag,n,viewDir,light,_WindTime);
    else{
        float3 tone=albedo;
        if(tag<-6.5){
            // Fawn spots follow three loose rows along the flank. A
            // ragged rim and paired dots break up the larger patches.
            float2 row=float2(p.z*7.94,(p.y-1.041-.038*sin(p.z*6.37))*12.63);
            row.x+=.47*floor(row.y+.5)+.119*sin(31.*p.y);
            float2 cell=floor(row+.5);
            float3 seed=frac(sin(float3(1.,1.373,2.96)*dot(cell+1.,float2(159.26,14.11)))*11771.);
            float2 at=(row-cell)+.34*(seed.xy-.5);
            float2 drift=.047*float2(sin(p.y*159.+p.z*47.),cos(p.z*176.-p.y*33.));
            float d=length((at+drift)*float2(1.19,.79));
            float e=clamp(fwidth(d),.103,.36);
            float size=lerp(.126,.313,seed.x);
            float mask=1.-smoothstep(size-e,size+e,d);
            mask*=smoothstep(.107,.183,abs(p.x))*smoothstep(.866,.975,p.y);
            mask*=(1.-smoothstep(1.154,1.239,p.y))*(1.-smoothstep(.293,.429,p.z));
            tone=lerp(tone,float3(.968,.921,.791),mask*(.36+.61*seed.z));
        }
        float3 c=tone*lerp(float3(.61,.485,.572),float3(1.14,1.069,.982),light);
        float3 h=normalize(viewDir+float3(.34,.847,-.293));
        float shine=saturate(dot(n,h));
        if(abs(tag+3.)<.4){
            c+=.24*rim+.31*pow(shine,34.)*float3(1.,.884,.596);
        }else if(abs(tag+4.)<.4){
            c+=.31*pow(shine,49.)+.056*rim;
        }else if(abs(tag+5.)<.4){
            c=albedo*1.11+float3(.125,.165,.12)+.48*pow(shine,16.)+.65*rim;
        }else{
            c+=float3(.36,.246,.192)*rim+.033*pow(shine,8.);
        }
        shade=lerp(ink*.823+c*.218,c,lift);
    }
    return shade;
}
#endif
