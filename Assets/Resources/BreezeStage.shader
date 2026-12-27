Shader "Kongling/BreezeStage" {
 Properties {
    _Light ("Lamp", Float)=1
    _Hour ("Time on stage", Float)=0
    _Dialect ("Island", Float)=0
 }
 SubShader {
    Tags {"Queue"="Geometry+31" "RenderType"="Opaque"}
    Cull Off
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "SongWhale.cginc"
        #include "Kiln.cginc"
        float3 _IslandSun,_IslandLight;
        float _Light,_Hour,_Dialect;
        struct V {
            float4 clip:SV_POSITION;
            float3 pos:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 tint:COLOR;
            float type:TEXCOORD2;
        };
        V vert(appdata_full v){
            V o;
            if(v.texcoord.x>23.5)v.vertex.xyz=SongWhaleStroke(v.vertex.xyz,_Hour);
            o.clip=UnityObjectToClipPos(v.vertex);
            o.pos=v.vertex.xyz;
            o.n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
            o.tint=v.color.rgb;
            o.type=v.texcoord.x;
            return o;
        }
        float speck(float2 p){
            float3 a=frac(p.xyx*float3(.1031,.103,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        float wash(float2 p){
            float2 i=floor(p);
            float2 u=frac(p);u=u*u*(3-2*u);
            return lerp(lerp(speck(i),speck(i+float2(1,0)),u.x),
                lerp(speck(i+float2(0,1)),speck(i+1),u.x),u.y);
        }
        float4 frag(V i):SV_Target{
            float k=i.type;
            float3 n=normalize(i.n+1e-5);
            if(n.z<0)n=-n;
            float3 key=normalize(float3(-.38,.65,.54)+.23*mul((float3x3)UNITY_MATRIX_V,_IslandSun));
            float face=saturate(dot(n,key)*.62+.37);
            float edge=pow(saturate(1-n.z),2.5);
            float spec=pow(saturate(dot(normalize(key+float3(0,0,1)),n)),39);
            float2 p=i.pos.xy;
            float t=_Hour;
            float3 c=i.tint;
            if(k<4.5 || (k>6.5 && k<8.5)){
                // Use the same copper, lacquer, paper and glaze as the
                // hand-held pieces. The board remains in a steady key light.
                float material=k<.5?31.:k<1.5?27.:k<2.5?32.:k<3.5?34.:k<4.5?28.:k<7.5?26.:30.;
                float3 sky=lerp(float3(.99,.87,.69),saturate(_IslandLight),.29);
                float3 fired=Kiln(material,c,i.pos,n,float3(0.,0.,1.),key,sky,t,.81,3.);
                float mix=k<1.5?.92:k<2.5?.78:k<3.5?.45:.89;
                c=lerp(c*(.83+.16*face),fired,mix);
                if(k<.5)c*=.81+.34*wash(p*float2(9,41)+sin(p.yx*7)*.7);
                if(abs(k-3.)<.2)c+=.081*c+.109*edge;
            }else if(k<5.5){
                // A separate ink wash on every island. Recede toward the
                // upper rim so even a thin unlit path stays legible.
                float turn=_Dialect*4.1;
                float2 q=p*float2(.248,.518);
                float fade=saturate(1-.49*dot(q,q));
                float grain=wash(p*float2(51,206));
                float nap=wash(p*float2(137,42));
                c*=.44+.638*fade+.27*wash(p*2)+.132*grain+.11*nap;
                c+=float3(.021,.017,.009)*nap;
                float inset=1.-max(abs(q.x),abs(q.y));
                c*=.69+.31*smoothstep(.003,.074,inset);
                float2 sun=p-float2(2.69*cos(turn),1.05);
                float rad=length(sun);
                c+=float3(.16,.104,.044)*(.26*exp(-rad*1.8)+.71*(1-smoothstep(.34,.35,rad)));
                for(int j=0;j<3;j++){
                    float x=p.x*.72+turn+3.4*j;
                    float y=-1.53-j*.37+.39*wash(float2(x*3,j))+.32*sin(x)+.56*wash(float2(x,turn));
                    c=lerp(c,c*float3(.47,.66,.72)+float3(.024,.036,.033),1-smoothstep(y-.05,y+.036,p.y));
                }
                float2 dust=p*float2(3.3,3.8)+float2(0,-.19*t);
                c+=float3(.41,.29,.12)*(1-smoothstep(0,.043,length(frac(dust)-.5)))*step(.935,speck(floor(dust)));
            }else if(k>23.5){
                float2 skin=i.pos.zy*float2(2.7,8)+i.pos.x*float2(1.73,-1.6);
                float specks=wash(skin)+.52*wash(skin*5.4);
                float rim=pow(saturate(1-n.z),2);
                c*=(.45+.23*specks+.58*face);
                c+=float3(.18,.39,.4)*(rim+.59*spec);
                c+=float3(.04,.102,.16)*pow(.5+.5*sin(.73*t+i.pos.z*3.53+specks),6);
                if(k>24.5)c+=float3(.52,.82,.89)*(.77+.16*sin(t*1.94-i.pos.z*3.15));
            }else{
                float u=abs(p.y);
                c*=.94-.35*u+.28*pow(saturate(1-u),7);
                c+=.41*pow(saturate(1-abs(frac(p.x-t*.91)-.5)*6),3);
            }
            // The light value still carries play state (focused, asleep or
            // solved). Compress only the bright end so contours stay clear.
            float3 result=c*_Light;
            return float4(k<3.5 && abs(k-3.)>.1?FiredEdge(result):result,1);
        }
        ENDCG
    }
 }
}
