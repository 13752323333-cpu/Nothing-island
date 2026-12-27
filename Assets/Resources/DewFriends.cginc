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
                float w=smoothstep(1.16,1.423,p.y);
                p.x+=side*.092*twitch*w;
                p.z-=.144*twitch*w;
            }else if(part>12.5)p.y=lerp(p.y,1.073,blink*.91);
            float2x2 r=FriendRotation(.083*sin(t*1.29)+.192*_DewStep.z);
            float2 neck=float2(.836,.42);
            p.yz=mul(r,p.yz-neck)+neck;
            n.yz=mul(r,n.yz);
        }else if(part>10.5){
            float w=smoothstep(.465,1.26,-p.z);
            p.x+=w*(.314+.292*_DewStep.z)*sin(4.58*t+2.99*p.z);
            p.y+=w*.126*sin(3.736*t+2.31*p.z);
        }else p.x*=1.+.013*sin(3.72*t);
    }else if(part>29.5 && part<39.5){
        float swim=2.96*t+.386*unity_ObjectToWorld._m13;
        if(part>31.5){
            float2 pivot=float2(.263*side,-.074);
            float2x2 flap=FriendRotation(.344*side*sin(swim+.649));
            p.xy=pivot+mul(flap,p.xy-pivot);
            n.xy=mul(flap,n.xy);
        }else if(part>30.5)p.y=lerp(p.y,-.042,blink*.83);
        float2x2 tail=FriendRotation(.217*sin(swim+1.71*p.z)*smoothstep(.137,1.62,-p.z));
        p.yz=mul(tail,p.yz);
        n.yz=mul(tail,n.yz);
    }
    return p;
}

float3 DewSkin(float3 color,float3 p,float tag,float3 n,float3 viewDir,float light,float time){
    float shine=saturate(dot(n,normalize(viewDir+float3(.332,.894,-.41))));
    float rim=pow(1.-saturate(dot(n,viewDir)),3.);
    float3 c=color*lerp(float3(.586,.498,.612),float3(1.16,1.069,.996),light);
    if(tag<-13.5){
        c+=rim*.155+.376*pow(shine,47.);
    }else if(tag<-11.5){
        float web=sin(23.*p.x+6.*sin(13.*p.z)+p.y*26.)*cos(22.*p.y+4.3*sin(p.x*22.)+p.z*26.);
        c*=1.+.19*web+.09*cos(27.*p.z+41.*p.x+5.*web);
        c+=float3(.154,.287,.343)*rim+.386*pow(shine,42.);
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
