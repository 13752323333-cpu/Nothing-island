#ifndef KONG_REEF_TONE
#define KONG_REEF_TONE
// Local skin space keeps fine markings fixed during steering and flexion.
float2 ReefSeed(float2 u){
    float3 q=frac(float3(u.x,u.y,u.x)*float3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.xx+q.yz)*q.zy);
}
float TurtleMosaic(float2 uv){
    float2 cell=floor(uv);
    float2 v=frac(uv)-.5;
    float first=3,second=4;
    [unroll] for(int y=-1;y<=1;y++)[unroll] for(int x=-1;x<=1;x++){
        float2 ofs=float2(x,y);
        float2 axis=ofs+(ReefSeed(cell+ofs)-.5)*.63-v;
        float d=dot(axis,axis);
        second=min(second,max(first,d));
        first=min(first,d);
    }
    float w=second-first-.046*first;
    return smoothstep(.016,.194,w);
}
float3 ReefTone(float3 col,float3 tag,float3 p,float2 ink,float3 dye,float3 n,float3 view,float d){
    float species=tag.x,zone=tag.y;
    float rim=1-saturate(dot(n,view));
    float detail=1-smoothstep(4.,13.,d);
    float shine=pow(saturate(dot(n,normalize(view+float3(.37,.82,.33)))),31);
    float3 result=col;
    if(abs(zone-2.)<.22){
        float2 eye=ink;
        float r=length(eye);
        float theta=atan2(eye.y,eye.x+.0001);
        float fibre=cos(43*theta+sin(16*r)+.8*sin(12*theta)+cos(25*theta));
        float pupil=length(eye*float2(1.,1.+.079*step(3.5,species)));
        float iris=smoothstep(.523,.593,pupil)*(1-smoothstep(.764,.956,r));
        float3 ball=lerp(float3(.003,.007,.014),dye*dye*(.39+.139*fibre+.56*saturate(-eye.y)),iris);
        ball+=dye*dye*.173*(1-smoothstep(.008,.05,abs(pupil-.62)));
        ball*=1-.62*smoothstep(.23,.89,eye.y);
        ball+=float3(.056,.128,.17)*rim*rim;
        ball+=float3(.061,.113,.19)*smoothstep(.051,.65,eye.y);
        ball+=detail*((1-smoothstep(.095,.187,length(eye-float2(-.219,.315))))*.82+
            (1-smoothstep(.037,.085,length(eye-float2(.19,.178))))*.91);
        if(abs(species-5)<.2){
            float lid=1-smoothstep(.012,.042,abs(cos(.25*_FinBeat.x+.486)));
            ball=lerp(ball,float3(.056,.167,.076),smoothstep(.92,1.,eye.y+lid*1.88));
        }
        result=ball+.31*shine;
    }else{
        float3 tint=dye*dye;
        col=col*.75+tint*(.146+.112*rim);
        col*=1.+float3(.142,.054,-.117)*sin(36.87*_FinBeat.z);
        if(species<1.5){
            col*=.72;
            col+=tint*(.25+.29*rim)+float3(.038,.08,.156)*(.42+rim);
        }
        if(abs(zone-3.)<.22){
            result=col+tint*(.57+.27*sin(_FinBeat.x+9*p.z))+.11*rim;
        }else{
            if(abs(zone-4.)<.22 && abs(species-5)<.2 && p.y>-.021){
                float2 q=float2(p.x/.987,(p.z+.029)/1.306);
                float edge=length(q);
                // Interleaved central and costal scutes. Their growth rings taper
                // and bend toward the tail. The underside stays a single plastron.
                float x=abs(q.x)/max(.36,sqrt(saturate(1.-.89*q.y*q.y)));
                float row=(q.y+.087)*2.54;
                float seam=.288-.196*abs(frac(row)-.5);
                float side=step(seam,x);
                float across=abs(frac(row+.5*side+.029*sin(9*x))-.5);
                float wall=abs(x-seam);
                float gap=min(wall,min((.5-across)*.56,abs(edge-.91)));
                float rings=cos(147*gap+1.06*sin(29*q.y)+.68*cos(27*q.x));
                float inkLine=smoothstep(.002,.021,gap);
                col*=.51+.27*inkLine+.119*rings*detail+.18*side;
                col+=float3(.256,.114,.036)*smoothstep(.038,.137,gap);
                col=lerp(col,float3(.046,.026,.013),1.-smoothstep(.004,.011,gap));
                col+=float3(.25,.116,.039)*exp(-abs(gap-.017)*174)*detail;
            }
            if(abs(zone-4.)<.22 && abs(species-4)<.2){
                float u=abs(p.x);
                float2 q=float2(u*11.,p.z*9.+2.3*sin(2.76*u));
                q.y+=.59*sin(7.3*u+1.87*p.z);
                float2 cell=floor(q);
                float2 seed=ReefSeed(cell);
                float2 delta=frac(q)-.5-(seed-.5)*.58;
                float rad=.048+.118*seed.y;
                float spot=1-smoothstep(rad*.5,rad,length(delta));
                float back=smoothstep(.036,.125,p.y);
                col+=float3(.52,.275,.137)*spot*detail*back*smoothstep(.23,.52,seed.x);
                float whorl=sin(11*p.z-8*u+sin(4*u+p.z));
                col+=float3(.099,.021,.038)*smoothstep(.29,.97,whorl)*smoothstep(.85,1.27,u);
            }
            if(abs(species-5)<.2 && (abs(zone-5)<.25 || abs(zone-6)<.25)){
                float mask=0.,scale=0.;
                float2 uv=0.;
                if(zone>5.5){
                    mask=smoothstep(-.095,.095,p.y)*smoothstep(1.03,1.27,p.z);
                    uv=float2((p.x+.33*p.y*sign(p.x))*6.1,(p.z+p.y*.39)*5.53);
                    scale=.94;
                }else{
                    mask=smoothstep(-.248,-.077,p.y)*smoothstep(.55,.71,abs(p.x));
                    uv=float2(abs(p.x)*8.14,p.z*8.05+1.632*sin(2.3*abs(p.x)));
                    scale=.87;
                }
                float fleck=TurtleMosaic(uv);
                float3 plates=col*float3(.38,.454,.29)+float3(.035,.022,.009);
                float3 border=col*.46+float3(.624,.481,.257);
                col=lerp(col,lerp(border,plates,fleck),mask*scale*detail);
            }
            if(abs(zone-1.)<.22){
                float ribs=.5+.5*cos(ink.x*50.27);
                col+=tint*(.106+.174*rim+.075*ribs);
                col+=float3(.083,.117,.134)*rim*rim;
            }
            if(zone<.2 && abs(species-2)<.2){
                // A flat ocellus stays round on the coarse mesh too.
                float disk=length((p.zy-float2(-.417,.287))*float2(1.,.94));
                col=lerp(col,float3(.95,.91,.735),1.-smoothstep(.107,.119,disk));
                col=lerp(col,float3(.016,.019,.036),1.-smoothstep(.081,.092,disk));
            }
            if(zone<.2 && (abs(species-2)<.2 || (species>5.5 && species<7.5) || abs(species-11)<.2)){
                float2 q=p.zy*float2(21,24);
                q.x+=floor(q.y)*.5;
                float2 f=frac(q)-.5;
                float arc=length(float2(f.x,.76*f.y));
                float glint=smoothstep(.356,.46,arc)*(1-smoothstep(.473,.55,arc))*(.5-f.y);
                col+=detail*(.086*glint+.097*shine)*tint;
            }
            result=col+detail*(.03*rim*rim+.057*shine);
        }
    }
    return result;
}
#endif
