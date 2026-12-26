#ifndef KONG_VELVET
#define KONG_VELVET
#include "DewFriends.cginc"

// Negative material IDs belong to the fawn. Both the forward and shadow
// pass transform local joints before animation of the ink surrounding it.
float3 VelvetPose(float3 p,float part,inout float3 n){
    float t=_WindTime;
    float side=p.x<0.?-1.:1.;
    if(part>9.5)p=PetPose(p,part,n);
    else if(part>3.5){
        DewPaw(p,part>4.5 && part<6.5?1.:0.);
        float dy=part<4.5?_Floor.x:part<5.5?_Floor.y:part<6.5?_Floor.z:_Floor.w;
        p.y+=clamp(dy,-.39,.29)*(1.-smoothstep(.122,.76,p.y));
    }else if(part>2.5){
        p.x+=sin(6.12*t)*smoothstep(.54,.85,-p.z)*(.04+.093*_Ease);
    }else{
        if(part>1.5){
            float tip=smoothstep(.23,.68,abs(p.x));
            float flick=pow(saturate(sin(t*1.816+side*.692)),12.);
            p.z+=tip*(.107*flick-.118*(1.-_Ease));
            p.y+=tip*(.042*sin(3.44*t+side)-.129*flick-.16*(1.-_Ease));
        }else if(part>.5){
            float blink=1.-smoothstep(.02,.142,abs(frac(.284*t)-.26)*3.52);
            p.y=lerp(p.y,1.555,.93*blink);
        }
        float breathe=sin(2.34*t+.81);
        p.x*=1.+.014*(1.-smoothstep(.0,.48,abs(p.y-.91)))*breathe;
        float bow=pow(saturate(.5+.5*sin(1.121*t)),4.);
        float neck=smoothstep(.88,1.28,p.y)*smoothstep(-.08,.235,p.z);
        float lean=neck*lerp(.397+.021*breathe,.207*bow+.022*breathe+.11*_DewStep.z,_Ease);
        float c=cos(lean),s=sin(lean);
        float2x2 turn=float2x2(c,-s,s,c);
        float2 pivot=float2(1.031,.347);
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
            // Two staggered rows and small irregular single spots. Mirror only
            // across the spine, avoiding a seam over the hidden underside.
            float2 row=float2(p.z*6.13,(p.y-.935-.047*sin(p.z*6.37))*10.4);
            row.x+=.47*floor(row.y+.5);
            float2 cell=floor(row+.5);
            float noise=frac(sin(dot(cell,float2(159.26,14.11)))*11771.);
            float2 spot=(row-cell)*float2(1.27,.84)+float2(.09,-.15)*(noise-.5);
            float size=lerp(.165,.275,noise);
            float d=length(spot);
            float e=clamp(fwidth(d),.042,.29);
            float mask=1.-smoothstep(size-e,size+e,d);
            mask*=smoothstep(.167,.24,abs(p.x))*smoothstep(.86,.94,p.y)*(1.-smoothstep(1.15,1.22,p.y));
            tone=lerp(tone,float3(1.,.947,.741),mask*.932);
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
