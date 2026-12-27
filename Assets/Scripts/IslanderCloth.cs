using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    float Shoulder=>id==4?.292f:female?.221f:.245f;
    float Waist=>id==4?.218f:female?.157f:.185f;
    float Hem=>female?.337f:id==2?.292f:.254f;
    float RimY=>female?.161f:id==4?.849f:id==6?.789f:.526f;

    void Lower(VillageMesh m){
        for(int s=-1;s<=1;s+=2){
            var foot=X*(s*.157f)+Z*(s*.038f);
            // Leg wraps sit inside the cuff. Rolled soles have an independent
            // contour so both feet keep their weight planted on the ground.
            var sole=foot+Z*.055f;
            var turn=Quaternion.Euler(0,s*8,0);
            m.Egg(sole+Y*.042f,V(.105f,.05f,.191f),dark,Wood,23,10,turn);
            m.Egg(sole+Y*.093f,V(.101f,.081f,.179f),indigo,Felt,22,14,turn);
            m.Ring(sole+Y*.064f,turn*X*.103f,turn*Z*.188f,.0083f,id==2?ochre:pearl,Linen);
            m.Line(t=>foot+turn*(Y*(.182f-.077f*t)+Z*(.027f+.189f*t)),.019f,.006f,accent,Silk,10);
            if(female){
                m.Rod(foot+Y*.084f,foot+Y*.306f,.073f,indigo,Felt,20);
                continue;
            }
            m.Sweep(t=>foot+Y*(.078f+.439f*t),t=>new Vector2(.086f+.024f*t,.099f+.008f*t),
                X,indigo,Felt,10,18);
            for(int j=0;j<4;j++){
                float height=.194f+j*.066f;
                m.Ring(foot+Y*height,X*(.095f+j*.004f)+Y*(j%2==0?.015f:-.015f),Z*.108f,.0088f,
                       j==3?gold:accent,Linen,22);
            }
            // End the trousers just inside the lower coat, never through it.
            m.Sweep(t=>foot+Y*Lerp(.431f,RimY+.096f,t)-X*(s*.032f*t)-Z*(t*(s*.038f)),
                t=>new Vector2(.105f+.024f*Sin(PI*t)-.022f*t,.108f+.03f*Sin(PI*t)),X,dark,Linen,14,21);
        }
        float folds=female?23:15;
        Vector3 Cut(float u,float t){
            float a=u*Tau;
            float wave=(.65f*Sin(a*folds+.79f*t)+.41f*Sin(a*(folds-3)-.74f*t))*(1-.69f*t);
            float w=Lerp(Hem,Waist+.013f,t)+.033f*Sin(t*2.7f)+.014f*wave;
            float y=Lerp(RimY,1.238f,t)+(.019f*Sin(a*4)+.05f*Cos(a+.44f))*(1-t);
            float z=(w*(female?.77f:.851f)+.019f)*Cos(a);
            return V(w*Sin(a),y,z-.019f);
        }
        Color DyePanel(float u,float t){
            float fold=Sin(Tau*folds*u+.8f*t);
            bool second=u<.09f || u>.826f;
            Color c=female?(second?robe:lining):(second?lining:robe);
            if(t<.087f)c=accent;
            return c*(.866f+.145f*fold+.052f*t);
        }
        m.Surface(22,120,Cut,robe,Silk,DyePanel);
        foreach(float v in new[]{0,.069f,.094f})
            m.Line(u=>Cut(u,v),v==0?.011f:.005f,v==0?.011f:.005f,v==0?lining:gold,v==0?Silk:Gold,118,6);
        for(int j=-1;j<=1;j+=2){
            m.Line(t=>Cut(j==1?.089f:.826f,t),.008f,.005f,accent,Silk,22,6);
        }
        // Two stitched vine repeats growing out of the woven border.
        // Work in the skirt's own (u,t) coordinates so the leaves wrap the
        // actual pleats. The carpenter's apron takes a stamped mark instead.
        if(id!=4 && id!=6)for(int s=-1;s<=1;s+=2){
            Vector3 Needle(float u,float t){
                var q=Cut(u,t);
                return q+Vector3.ProjectOnPlane(q,Y).normalized*.006f;
            }
            float start=s==1?.071f:-.068f;
            float length=female?.193f:.134f;
            Vector3 Vine(float t)=>Needle(start-s*.039f*Sin(t*PI*.76f),.088f+t*length);
            m.Line(Vine,.0043f,.0021f,gold,Gold,19,6);
            for(int j=0;j<5;j++){
                float t=.116f+.172f*j;
                float u=start-s*.039f*Sin(t*PI*.76f);
                float d=s*(j%2==0?1:-1);
                float v=.088f+t*length;
                var end=Needle(u+d*.012f,v+.031f);
                m.Sweep(x=>Arc(Vine(t),Needle(u+d*.016f,v+.018f),end,x),
                    x=>new Vector2(.0087f*(Sin(PI*x)+.023f),.0026f),X,
                    j%2==0?gold:pearl,Silk,7,6);
            }
            m.Egg(Vine(1),V(.011f,.014f,.011f),s==1?jade:pearl,Glaze,10,7);
        }
        // The smith and carpenter wear a shorter split work apron.
        if(id==4 || id==6){
            Vector3 Apron(float u,float t){
                float y=Lerp(.621f+.045f*(u-.5f)*(u-.5f),1.219f,t);
                return V((u-.5f)*(.491f-.093f*t),y,.313f-.073f*t-.113f*(u-.5f)*(u-.5f)+.004f*Sin(u*11));
            }
            m.Surface(15,18,Apron,id==4?ochre:indigo,Felt,null,false);
            m.Line(u=>Apron(u,.037f),.006f,.006f,pearl,Linen,20);
            for(int j=0;j<4;j++){
                var a=Apron(.121f+j*.233f,.819f)+Z*.019f;
                m.Rod(a-Y*.124f,a+Y*.102f,.017f,j%2==0?wood:gold,j%2==0?Wood:Gold);
            }
            m.Surface(4,18,(u,t)=>Apron(u,.544f+.232f*t)+Z*.041f,lining,Linen,null,false);
            foreach(float row in new[]{.554f,.765f})
                m.Line(u=>Apron(u,row)+Z*.044f,.0045f,.0045f,ochre,Linen,24);
            m.Ring(Apron(.234f,.663f)+Z*.053f,X*.029f,Y*.029f,.004f,gold);
            m.Egg(Apron(.234f,.663f)+Z*.057f,V(.016f,.016f,.007f),id==4?red:jade,Glaze);
        }
    }

    void Jacket(VillageMesh m){
        m.Sweep(t=>Y*(1.615f+.394f*t),t=>new Vector2(.102f+.018f*(1-t),.104f)*(.91f+.14f*t),
             X,skin,Skin,16,26);
        // Wrap the right and left lapels over the shaped body. Their trim
        // follows the fit at each height rather than hovering above a cone.
        float Breadth(float t)=>Waist+.021f+(Shoulder-Waist+.027f)*Sin(t*1.93f)-.174f*Pow(t,9);
        float Depth(float t)=>.158f+.041f*Sin(t*3)-.052f*Pow(t,8);
        const float lo=1.133f;
        const float hi=1.764f;
        Vector3 Body(float u,float t){
            float a=Tau*u;
            float r=1+.029f*Sin(11*a+4*t)*Sin(PI*t);
            return V(Breadth(t)*Sin(a)*r,Lerp(lo,hi,t),Depth(t)*Cos(a)*r);
        }
        m.Surface(26,73,Body,robe,Linen,(u,t)=>robe*(.95f+.069f*Sin(8*Tau*u-t*3)));
        m.Surface(4,36,(u,t)=>Y*(1.719f+.097f*t)+Rad(Tau*u)*(.137f-.012f*t),pearl,Felt);
        for(int j=1;j>=-1;j-=2){
            Vector3 Fold(float u,float t){
                float y=Lerp(1.773f,1.186f,t)+.039f*(.5f-u);
                float s=Clamp01((y-lo)/(hi-lo));
                float x=j*(Lerp(-.102f,Waist+.013f,t)+.084f*(u-.5f));
                float z=Depth(s)*Sqrt(Max(.12f,1-Pow(x/Breadth(s),2)));
                z+=.014f+(j==1?0:.016f)+.029f*Sin(PI*t);
                if(t<.19f)z=Lerp(.116f,z,t/.19f);
                return V(x,y,z);
            }
            m.Surface(33,7,Fold,j==1?pearl:accent,Silk,null,false);
            m.Line(t=>Fold(.11f,t),.006f,.004f,gold,Gold,31);
            m.Line(t=>Fold(.97f,t),.009f,.007f,lining,Linen,32);
        }
        m.Ring(Y*1.813f,X*.125f,Z*.125f,.009f,lining,Linen,42);
        m.Ring(Y*1.784f,X*.13f,Z*.13f,.0038f,gold,Gold,44);
        // A shoulder cape, cut away at the front and long across the back.
        if(id==0 || id==1 || id==2 || id==5 || id==6){
            float back=id==5?.767f:id==0?.497f:.314f;
            Vector3 Shawl(float u,float t){
                float a=(.047f+.906f*u)*Tau;
                float width=Lerp(.128f,Shoulder+.136f,Sqrt(t));
                float length=.181f+back*(.5f-.5f*Cos(a));
                float fold=.013f*Sin(16*a+.62f*t)*t;
                return V((width+fold)*Sin(a),1.786f-length*t*t-.026f*t,(.149f+.126f*Sqrt(t)+fold)*Cos(a));
            }
            m.Surface(16,87,Shawl,id==2?ochre:lining,id==2?Linen:Silk,null,false);
            m.Line(t=>Shawl(t,1),.009f,.009f,accent,Silk,96);
            m.Line(t=>Shawl(t,.953f),.0037f,.0037f,gold,Gold,89);
            for(int j=0;j<49;j++){
                var a=Shawl(j/48f,1);
                float length=(id==2?.159f:.048f)*(.93f+.23f*Sin(21*j));
                m.Rod(a,a-Y*length-Z*(id==2?.067f:0),id==2?.009f:.0043f,j%3==0?gold:accent,Linen,5);
            }
            m.Rod(V(-.059f,1.715f,.207f),V(.059f,1.715f,.207f),.008f,gold);
            m.Egg(V(0,1.715f,.219f),V(.028f,.023f,.015f),jade,Glaze);
        }
        if(id==3)Bloom(m,V(-.149f,1.605f,.176f),accent,.076f);
        float girth=Waist+.061f;
        m.Surface(8,48,(u,t)=>V(Sin(Tau*u)*girth,1.113f+.152f*t+.017f*Sin(Tau*u),Cos(Tau*u)*.21f),indigo,Felt);
        for(int j=0;j<3;j++)
            m.Ring(Y*(1.142f+.049f*j),X*girth+Y*(.014f*j-.011f),Z*.213f,j==1?.023f:.008f,
                j==1?accent:gold,j==1?Silk:Gold,39);
        var clasp=V(.053f,1.189f,id==4||id==6?.255f:.218f);
        m.Egg(clasp,V(.064f,.047f,.022f),gold,Gold);
        m.Egg(clasp+Z*.018f,V(.036f,.028f,.018f),jade,Glaze);
        m.Ring(clasp+Z*.032f,X*.029f,Y*.023f,.0027f,pearl,Glaze);
        for(int j=0;j<2;j++){
            var a=clasp-X*.046f;
            var b=a+V(-.109f-j*.047f,-.243f-j*.083f,.049f);
            m.Curve(a,a-X*.13f-Y*.039f+Z*.056f,b,.009f,.007f,accent,Silk,24);
            m.Egg(b,V(.021f,.026f,.021f),jade,Glaze);
            m.Ring(b-Y*.025f,X*.016f,Z*.016f,.006f,gold);
            for(int k=0;k<9;k++){
                var d=Rad(Tau*k/9);
                m.Curve(b-Y*.026f,b-Y*.077f+d*.018f,b-Y*.132f+d*.029f,
                        .007f,.004f,red*(1+.12f*Sin(k*14)),Silk,9);
            }
        }
    }
}
