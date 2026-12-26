Shader "Kongling/Traveler Dawn" {
 Properties {
    _MainTex("Glade", 2D) = "white" {}
    _Gold("Sunlight", Color) = (1, .845, .495, 1)
 }
 SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Background" }
    Pass {
        Cull Off ZWrite Off ZTest Always
        CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize,_Gold;
        float _Study;   // plain pool or portrait in the editor motion review
        float4 _Layout;  // virtual canvas, column offset, distance to water
        float4 _Choice;  // two selection weights and two hover weights
        float4 _Flow;    // time, enter button hover, press, click flash
        float hash(float2 p) {
            float3 t=frac(p.xyx*float3(.1031,.1030,.0973));
            t+=dot(t,t.yzx+33.33);
            return frac((t.x+t.y)*t.z);
        }
        float soft(float2 p){return exp2(-dot(p,p));}
        float stroke(float distance,float width){
            float aa=max(.37,fwidth(distance)*.54);
            return 1.-smoothstep(width-aa,width+aa,abs(distance));
        }
        float spark(float2 p){
            float2 s=abs(p);
            return saturate(soft(p*1.05)+soft(s*float2(.19,2.55))+soft(s*float2(2.55,.19)));
        }
        float stars(float2 p,float t,float scale){
            p=p/scale+float2(.16*sin(t*.16),t*.084);
            float2 id=floor(p);
            float h=hash(id);
            float j=hash(117.3+id.yx);
            float2 c=(frac(p)-.5-.5*(float2(h,j)-.5))*scale;
            c+=float2(sin(h*63+t*.78),sin(j*43+t*.5))*7.;
            float power=smoothstep(.15,1.,.5+.5*sin(42.*h+t*.92));
            c/=.56+1.27*j*j;
            return power*(soft(c)*.95+.19*soft(c*.19)+.048*soft(c*.10));
        }
        float rhombus(float2 p,float d){
            return stroke(abs(p.x)+abs(p.y)-d,.65);
        }
        float quill(float2 p,float2 a,float2 b){
            float2 ab=b-a;
            float s=saturate(dot(p-a,ab)/dot(ab,ab));
            return stroke(length(p-a-ab*s),.57);
        }
        float ornament(float2 p){
            float2 b=float2(abs(p.x),p.y);
            float ray=stroke(b.y,.48)*smoothstep(104.,129.,b.x)*(1.-smoothstep(141.,219.,b.x));
            float2 l=b-float2(142.,0);
            float wing=0;
            if(abs(l.x)<24. && abs(l.y)<16.){
                l.y=abs(l.y);
                wing=quill(l,float2(-13,1),float2(5,9)) + quill(l,float2(5,9),float2(2,4))
                     +quill(l,float2(2,4),float2(-13,1));
            }
            return saturate(ray+wing+rhombus(b-float2(161.,0),3.1)+spark(b-float2(119.,0)));
        }
        float3 water(float3 c,float2 d,float k,float h,float t,float3 gold){
            float wave=sin(.15*d.x+.39*d.y-1.8*t)*sin(d.x*.091+d.y*.445-t*.75);
            float2 q=d*float2(1,6.);
            q.y+=wave*1.22;
            float radius=length(q);
            float phase=frac(t*.49);
            float ripples=stroke(radius-60.-46.*phase,.83)*sin(phase*3.14159);
            phase=frac(phase+.5);
            ripples+=stroke(radius-60.-46.*phase,.83)*sin(phase*3.14159);
            float shine=stroke(radius-62.-5.*sin(t*1.77),1.15)
                       +.56*stroke(radius-109.-5.*sin(t*1.27),.92);
            float light=.54+.26*sin(q.x*.097+t)+.17*wave;
            float3 tone=lerp(float3(.47,.93,.94),gold,k);
            c*=1.-.44*soft(q*float2(.026,.039));
            c+=tone*(.23+.66*k+.29*h)*light*(shine+ripples*.57);
            c+=tone*(.18+.168*k)*soft(q/113.);
            c+=tone*(.21+.25*k)*soft(q/45.);
            return c;
        }
        float4 frag(v2f_img i):SV_Target{
            float t=_Flow.x;
            float2 p=(i.uv-.5)*_Layout.xy*float2(1,-1);
            float aspect=_Layout.x/_Layout.y;
            float ratio=_MainTex_TexelSize.z/_MainTex_TexelSize.w;
            float2 uv=(i.uv-.5)*min(1.,float2(aspect/ratio,ratio/aspect))+.5;
            if(_Study>.5){
                uv.x+=.137*sin(_Flow.y);
                if(_Study>1.5)uv.y=uv.y*.72+.236;
            }
            float lake=1.-smoothstep(.26,.405,uv.y);
            uv.y+=lake*.0018*sin(uv.y*547.+t*1.7)*sin(uv.x*53.+t*.6+uv.y*90.);
            float3 c=tex2Dbias(_MainTex,float4(uv,0,_Study>1.5?3.:0.)).rgb;
            float3 gold=_Gold.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToGammaSpace(c);
                gold=LinearToGammaSpace(gold);
            #endif
            float side=smoothstep(-96.,96.,p.x);
            float k=lerp(_Choice.x,_Choice.y,side);
            float h=lerp(_Choice.z,_Choice.w,side);
            float2 d=float2(abs(p.x)-_Layout.z,p.y-_Layout.w);
            float shade=_Study>.5?.81-.21*smoothstep(211.,354.,abs(p.y)):
                .84-.44*smoothstep(142.,260.,p.y)-.29*smoothstep(209.,356.,-p.y);
            c=lerp(float3(.016,.072,.104),c,shade);
            c+=float3(.018,.034,.045)*soft(p/310.);
            float2 a=(d+float2(0,188.))/float2(150.,197.);
            float alpha=.4+.375*h+.55*k;
            float3 light=lerp(float3(.03,.27,.31),float3(.37,.259,.105),k);
            // A shaft of haze behind each traveler, with a pool of reflected light.
            c+=alpha*light*.61*soft(a);
            c+=light*k*.235*soft(a*float2(2.7,.91));
            float motes=.17+.83*(1.-smoothstep(118.,212.,p.y));
            c+=motes*(gold*stars(p,t,107.)*.81+float3(.83,1.,.99)*stars(p+119.,t*.66,78.)*.48);
            if(abs(d.y)<49.)c=lerp(c,water(c,d,k,h,t,gold),1.-smoothstep(124.,194.,abs(d.x)));
            if(_Study>.5){
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return float4(c,1);
            }
            if(p.y<-266.)c+=gold*ornament(p+float2(0,298.))*.87;
            // Slim stems and the active marker stay clear of both nameplates.
            float2 n=float2(abs(d.x),d.y-38.);
            if(abs(n.y)<16.){
                float rule=stroke(n.y,.44)*smoothstep(51.,65.,n.x)*(1.-smoothstep(68.,122.,n.x));
                c+=lerp(float3(.66,.88,.84),gold,k)*(rule*.73+rhombus(n-float2(50,0),4.)*.93)*
                   (.38+.58*k+.26*h);
                c+=gold*(spark(n-float2(50,0))+.18*soft((n-float2(50,0))*.14))*k;
            }
            // Rounded, gilded enter button with two cut-in terminal ornaments.
            float2 b=p-float2(0,_Layout.w+111.);
            float hover=_Flow.y,down=_Flow.z;
            b/=1.+.035*hover-.046*down;
            float2 e=float2(max(0.,abs(b.x)-100.),b.y);
            float r=length(e)-24.;
            float aa=max(.4,fwidth(r)*.6);
            float band=1.-smoothstep(-aa,aa,r);
            c+=gold*soft(b/float2(110,28.))*(.13+.24*hover);
            c=lerp(c,float3(.043,.066,.085),soft(float2(e.x,b.y-2.5)/30.)*.73);
            float3 enamel=lerp(float3(.865,.695,.39),float3(1.,.925,.68),saturate(.51-b.y*.021));
            enamel+=hover*float3(.082,.078,.075)-down*.095;
            c=lerp(c,enamel,band);
            c+=gold*stroke(r-3.7,.64)*(.77+.19*hover);
            c+=.21*stroke(r+1.5,.62);
            float2 tip=float2(abs(b.x)-97.,b.y);
            if(abs(tip.y)<18&&abs(tip.x)<24){
                c=lerp(c,float3(.26,.285,.19),saturate(.87*rhombus(tip,5.6)+.73*quill(tip,float2(5,0),float2(16,0))));
            }
            c+=gold*(_Flow.w*.16)*soft(b/float2(155.,65.));
            #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
            #endif
            return float4(c,1);
        }
        ENDCG
    }
 }
}
