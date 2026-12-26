#ifndef KONG_DEW_FRIENDS
#define KONG_DEW_FRIENDS

float4 _DewStep;

float2x2 FriendRotation(float a){
    float s=sin(a),c=cos(a);
    return float2x2(c,-s,s,c);
}
void DewPaw(inout float3 p,float diagonal){
    float stride=sin(_DewStep.x+diagonal*3.141593);
    float weight=(1.-smoothstep(.11,.606,p.y))*_DewStep.y;
    p.z+=stride*.165*weight;
    p.y+=max(0.,cos(_DewStep.x+diagonal*3.141593))*.114*weight;
}
float3 PetPose(float3 p,float part,inout float3 n){
    float t=_WindTime;
    float side=p.x>0.?1.:-1.;
    float blink=1.-smoothstep(.022,.121,abs(frac(t*.2681+.177)-.53)*3.73);
    if(part<19.5){
        if(part>14.5){
            DewPaw(p,part-15.);
        }else if(part>11.5){
            if(part>13.5){
                float twitch=pow(saturate(sin(t*1.821+side*1.13)),12.)+.43*_DewStep.z;
                float w=smoothstep(1.221,1.702,p.y);
                p.x+=side*.092*twitch*w;
                p.z-=.144*twitch*w;
            }else if(part>12.5)p.y=lerp(p.y,1.073,blink*.91);
            float2x2 r=FriendRotation(.083*sin(t*1.29)+.274*_DewStep.z);
            float2 neck=float2(.836,.42);
            p.yz=mul(r,p.yz-neck)+neck;
            n.yz=mul(r,n.yz);
        }else if(part>10.5){
            float w=smoothstep(.465,1.26,-p.z);
            p.x+=w*(.314+.292*_DewStep.z)*sin(4.58*t+2.99*p.z);
            p.y+=w*.126*sin(3.736*t+2.31*p.z);
        }else p.x*=1.+.013*sin(3.72*t);
    }else if(part<29.5){
        if(part>22.5){
            float swing=.328*sin(t*6.21)+.26*_DewStep.w+.095*sin(t*12.42);
            float2x2 r=FriendRotation(side*swing*smoothstep(.27,1.,abs(p.x)));
            float2 shoulder=float2(side*.319,.511);
            p.xy=mul(r,p.xy-shoulder)+shoulder;
            n.xy=mul(r,n.xy);
        }else if(part>20.5){
            if(part>21.5)p.y=lerp(p.y,.777,blink*.94);
            float2x2 r=FriendRotation(.342*sin(1.147*t)+.171*sin(1.761*t)+.138*_DewStep.z);
            p.xz=mul(r,p.xz);
            n.xz=mul(r,n.xz);
        }
    }else if(part<39.5){
        float3 world=float3(unity_ObjectToWorld._m03,unity_ObjectToWorld._m13,unity_ObjectToWorld._m23);
        float swim=2.96*t+.386*world.y;
        if(part>32.5){
            float pulse=frac(t*.347);
            float jet=.061+.923*pow(saturate(sin(3.141593*pulse)),4.);
            p.y=.514+(p.y-.514)*jet;
            p.x=side*.051+(p.x-side*.051)*jet;
        }else if(part>31.5){
            p.y+=smoothstep(.42,1.22,abs(p.x))*.231*sin(swim+.649);
        }else if(part>30.5)p.y=lerp(p.y,-.049,blink*.83);
        float2x2 tail=FriendRotation(.254*sin(swim+1.71*p.z)*smoothstep(.137,1.68,-p.z));
        p.yz=mul(tail,p.yz);
        n.yz=mul(tail,n.yz);
    }else{
        if(part>42.5)p.y=lerp(p.y,.533,blink*.93);
        float pulse=sin(3.074*t+1.138*p.y);
        p.xz*=1.+.109*pulse;
        p.y=.393+(p.y-.393)*(1.-.139*pulse);
        float w=smoothstep(-.252,.932,-p.y);
        p.x+=.238*w*sin(t*2.63+p.y*4.39);
        p.z+=.119*w*sin(t*3.06+p.y*5.5+.6);
    }
    return p;
}

float3 DewSkin(float3 color,float3 p,float tag,float3 n,float3 viewDir,float light,float time){
    float shine=saturate(dot(n,normalize(viewDir+float3(.332,.894,-.41))));
    float rim=pow(1.-saturate(dot(n,viewDir)),3.);
    float3 c=color*lerp(float3(.586,.498,.612),float3(1.16,1.069,.996),light);
    if(tag<-15.5 || abs(tag+13.)<.39){
        float r=length(p.xz);
        float vein=cos(atan2(p.x,p.z+.00001)*12.);
        float ripple=sin(27.*r+13.*p.y-time*2.+.47*vein);
        c+=.109*ripple*float3(.103,.64,1.)+.45*pow(shine,29.);
        c=lerp(c,float3(.43,1.,1.),(.43+.12*sin(time*1.813+p.y*21.))*rim);
        c+=.116*pow(saturate(vein),5.)*float3(1.,.744,.89);
    }else if(tag<-14.5){
        c=color*(.765+.282*light+.109*sin(5.*p.y+6.*p.x+time*2.1))+.168*rim+.12*pow(shine,24.);
    }else if(tag<-13.5){
        c+=rim*.155+.376*pow(shine,47.);
    }else if(tag<-11.5){
        c+=float3(.18,.46,.54)*rim+.284*pow(shine,35.);
        float caustic=sin(17.*p.x+24.*p.z+4.32*sin(p.y*13.+time*1.04));
        c+=.061*pow(saturate(caustic),6.)*light;
    }else{
        float2 uv=float2(p.x+.51*p.z,p.y+.163*sin(7.1*p.z));
        float2 tuft=uv*float2(362.,214.);
        float band=frac(sin(dot(floor(tuft),float2(16.322,88.43)))*42483.);
        float aa=saturate(1.-fwidth(uv.x)*201.);
        c*=1.+.036*(band-.5)*aa;
        c+=float3(.274,.217,.148)*rim+.041*pow(shine,9.);
    }
    return c;
}
#endif
