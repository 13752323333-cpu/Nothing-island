using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    readonly Transform[] animals=new Transform[38];
    static readonly string[] Fauna={"月冠水母","琥珀蝶鱼","双尾海马","飞花鳐","灯背海龟","星纹鲸","苇叶鱼"};
    // Preserve each silhouette, but let small animals travel in shoals at
    // a scale that leaves room for the diver to see beyond them.
    static readonly float[] AdultSize={.43f,.39f,.19f,.71f,.39f,1.72f,.34f};
    void Populate(){
        for(int j=0;j<animals.Length;j++){
            // A single whale swims a slow loop. Its shoal is much smaller,
            // leaving the central disc and the camera line unobstructed.
            bool fry=j>=26 || (isle==5 && j>0);
            if(j==0 || j==(isle==5?1:26)){
                var m=new ForestMesh(isle*5+j);
                if(fry)Fry(m);else Creature(m);
                animals[j]=Add(m,j==0?Fauna[isle]:"引路鱼");
            }else{
                animals[j]=Object.Instantiate(animals[fry?(isle==5?1:26):0],root);
            }
            float scale=fry?.62f:AdultSize[isle]*(j==0?1.43f:.81f+.19f*Sin(j*24.18f));
            animals[j].localScale=Vector3.one*scale;
        }
    }
    void Fry(ForestMesh m){
        m.ReefFish(new Vector3(.105f,.147f,.42f),Color.Lerp(stone,green,.45f),C(0xbccac1),9,8);
        for(int side=-1;side<=1;side+=2)
            m.Oval(Y*.043f+Z*.223f+X*side*.089f,Vector3.one*.023f,C(0x0d2229),6,5,4);
    }
    void Creature(ForestMesh m){
        Color ink=C(0x102337);
        void Eye(Vector3 p,float size){
            m.Oval(p,Vector3.one*size,ink,6,8,6);
            m.Oval(p+Y*size*.48f+Z*size*.66f,Vector3.one*size*.37f,Color.white,4,6,4);
        }
        if(isle==0){
            // A hollow, scalloped bell and four internal horseshoes.
            Vector3 Bell(float a,float u){
                float r=1.15f*Sin(u*1.79f)*(1+.039f*u*Cos(16*a));
                return Rad(a)*r+Y*(1.02f*Cos(u*1.57f)+.081f*u*u*Sin(16*a));
            }
            for(int j=0;j<40;j++)for(int band=0;band<8;band++){
                float a=j*Tau/40,b=(j+1)*Tau/40,f=band/8f,u=(band+1)/8f;
                m.Quad(Bell(a,f),Bell(a,u),Bell(b,u),Bell(b,f),Color.Lerp(bud,C(0x83999e),f),11);
            }
            for(int j=0;j<4;j++)m.Hoop(Rad(j*Tau/4)*.35f+Y*.25f,X,Z,.19f,.033f,C(0xdaa699),6,12);
            for(int j=0;j<16;j++){
                var d=Rad(j*Tau/16);
                var b=d*1.08f;
                m.StemArc(b,b*1.129f+Y*.93f,Y*1.027f,.023f,.011f,bud,5,11);
                var tip=b*.55f-Y*m.Range(1.3f,3.43f);
                m.StemArc(b,d*1.37f-Y*1.24f,tip,.067f,.019f,bud,5,11);
                m.Oval(tip,Vector3.one*.042f,bud,11,5,3);
            }
            return;
        }
        if(isle==1){
            m.ReefFish(new Vector3(.27f,.59f,.84f),bud,C(0xe7d5ac),18,14);
            for(int s=-1;s<=1;s+=2){
                Eye(X*s*.211f+Z*.5f+Y*.13f,.098f);
                m.Facet(Y*s*.47f+Z*.39f,Y*s*1.14f-Z*1.23f,Y*s*.29f-Z*.59f,bud,6);
                var gill=X*s*.23f+Z*.19f;
                m.Quad(gill,gill-Y*.15f,gill+X*s*.34f-Z*.42f,gill+X*s*.23f-Z*.32f+Y*.1f,
                    Color.Lerp(bud,green,.33f),6);
            }
        }else if(isle==2){
            m.Oval(Vector3.zero,new Vector3(.33f,.64f,.42f),bud,6,12,9);
            m.StemArc(Y*.31f,Y-Z*.36f,Y*1.14f+Z*.29f,.36f,.27f,bud,9,6);
            m.Oval(Y*1.12f+Z*.27f,new Vector3(.33f,.34f,.45f),bud,6,12,9);
            m.Tube(Y*1.1f+Z*.51f,Y*.88f+Z*1.02f,.15f,.102f,light,8,6,false);
            for(int s=-1;s<=1;s+=2){
                Eye(Y*1.2f+Z*.44f+X*s*.26f,.093f);
                for(int j=0;j<8;j++){
                    float f=j/7f;
                    var baseFin=Y*(.51f-.56f*f)-Z*.21f;
                    var tip=baseFin+X*s*(.16f+.18f*Sin(f*3.14f))-Z*(.16f+.29f*Sin(f*3.14f));
                    m.Quad(baseFin,baseFin-Y*.081f,tip-Y*.081f,tip,Color.Lerp(bud,stone,.35f*f),6);
                    m.Tube(baseFin,tip,.017f,.007f,bud,5,6,false);
                }
                for(int j=0;j<9;j++){
                    float f=j/8f;
                    var spur=Y*(.04f+1.23f*f)-Z*(.41f-.36f*f*f)+X*s*.12f;
                    m.Tube(spur,spur-Z*(.16f+.07f*Sin(3*j))+Y*.19f,.079f,.007f,bud,6,6,false);
                }
            }
            Vector3 a=-Y*.43f;
            for(int k=0;k<22;k++){
                float u=k/21f;var p=-Y*1.1f-Z*.3f+(Y*Cos(u*Tau*1.27f)+Z*Sin(u*Tau*1.27f))*(.7f-.56f*u);
                m.Tube(a,p,.21f-.16f*u,.21f-.16f*u,bud,7,6,false);
                m.Oval(p+X*(.204f-.16f*u),Vector3.one*.051f,Color.Lerp(bud,light,.37f),6,5,4);
                a=p;
            }
        }else if(isle==3){
            m.Oval(Vector3.zero,new Vector3(.48f,.33f,1.22f),bud,6,14,9);
            for(int s=-1;s<=1;s+=2){
                Eye(X*s*.29f+Y*.17f+Z*.73f,.092f);
                for(int j=0;j<14;j++){
                    Vector3 P(int k,float edge){
                        float f=k/14f;
                        return X*s*f*2.48f+Y*(.39f*Sin(4*f))+Z*(.89f-1.27f*f-edge*(1-f)*2.37f);
                    }
                    m.Quad(P(j,0),P(j,1),P(j+1,1),P(j+1,0),Color.Lerp(green,bud,j/13f),12);
                    m.Tube(P(j,0),P(j+1,0),.055f,.054f,light,5,12,false);
                    m.Oval(P(j,.24f)+Y*.018f,Vector3.one*.063f,light,12,5,3);
                }
                m.StemArc(-Z*.86f,-Z*2+X*s*.38f,-Z*3.57f+Y*.22f,.084f,.009f,light,5,6);
            }
        }else if(isle==4){
            m.Oval(Vector3.zero,new Vector3(.96f,.57f,1.26f),green,6,14,9);
            m.Oval(Z*1.34f+Y*.099f,new Vector3(.42f,.36f,.48f),green,6);
            for(int k=0;k<8;k++){
                var a=Rad(Tau*k/8);
                m.Oval(new Vector3(a.x*.61f,.412f,a.z*.82f),new Vector3(.285f,.077f,.31f),Color.Lerp(green,stone,k%2==0?.39f:.73f),6,7);
            }
            m.Oval(Y*.53f,new Vector3(.43f,.096f,.51f),C(0x7a7446),6);
            for(int s=-1;s<=1;s+=2){
                Eye(Z*1.51f+Y*.19f+X*s*.354f,.083f);
                m.StemArc(X*s*.68f+Z*.54f,X*s*1.83f+Z*.83f,X*s*2-Z*.67f,.33f,.028f,green,9,12);
                m.Oval(X*s*.64f-Z, new Vector3(.26f,.13f,.63f),green,12);
            }
        }else if(isle==6){
            // Thin, leaf-like fish that disappear edge-on among the reeds.
            m.Oval(Vector3.zero,new Vector3(.12f,.48f,.93f),green,6,12,8);
            m.Quad(-Z*.63f,-Z*1.49f+Y*.44f,-Z*1.24f,-Z*1.52f-Y*.4f,bud,6);
            for(int s=-1;s<=1;s+=2){
                Eye(X*s*.089f+Z*.62f+Y*.12f,.057f);
                m.StemArc(X*s*.12f+Z*.36f,X*s*.46f-Z*.08f,X*s*.23f-Z*.63f,.096f,.012f,light,7,6);
            }
        }else{
            m.Oval(Z*.61f,new Vector3(1.1f,.93f,2.07f),stone,6,18,12);
            m.Oval(Z*.92f-Y*.31f,new Vector3(1,.71f,1.66f),bud,6,16,9);
            m.StemArc(-Z*.58f,-Z*2,-Z*3.14f+Y*.19f,.88f,.22f,stone,12,6);
            for(int s=-1;s<=1;s+=2){
                m.StemArc(X*s*.84f+Z*.65f,X*s*1.88f-Z*.46f,X*s*2.37f-Z*1.29f,.36f,.02f,light,9,12);
                for(int k=0;k<9;k++){
                    Vector3 Fluke(float f,float trailing){
                        float breadth=(1-f*f)*(.68f+.42f*Sin(f*Mathf.PI));
                        return X*(s*1.78f*f)-Z*(2.99f+.83f*f+trailing*breadth)+Y*(.14f+.16f*f);
                    }
                    float u=k/9f,v=(k+1)/9f;
                    m.Quad(Fluke(u,0),Fluke(v,0),Fluke(v,1),Fluke(u,1),stone,6);
                }
                Eye(X*s*.85f+Z*1.65f,.134f);
                for(int j=0;j<16;j++){
                    float a=j*2.4f;
                    var b=new Vector3(s*(.91f-.17f*Sin(a)),.43f+.21f*Sin(a),1.66f-j*.14f);
                    m.Oval(b,Vector3.one*m.Range(.019f,.072f),C(0x91aaa8),6,6,4);
                }
            }
        }
    }
    Vector3 SwimPath(int j,float t,Vector3 p){
        if(j>=26){
            float u=(j-26)/12f;
            return Route(u)+new Vector3(2.79f*Sin(8*u+t*.62f),3.12f+1.39f*Cos(j*2+t),1.3f*Sin(t+j));
        }
        float time=t*(isle==0?.13f:isle==1?.36f:isle==5?.097f:.22f);
        if(j>=10){
            float u=time+j*2.31f;
            float x=(j%2==0?-1:1)*(29+15*Cos(u));
            float z=46*Sin(u)+9;
            return new Vector3(x,Mathf.Max(Ground(x,z)+5,-23+7*Cos(2*u+j)),z);
        }
        int k=isle==2?j/2:j;
        float a=time+k*2.4f;
        float f=Sin(.43f*t+j);
        Vector3 q=altar+new Vector3(Sin(a)*9.3f,6.5f+2.8f*Sin(a*2+k),-11+Cos(a)*4.1f);
        if(isle==0)q.y+=1.1f*f;
        if(isle==1)q.x=9.2f*Sin(k*1.93f+2.21f*Sin(time));
        if(isle==2)q+=X*((j%2-.5f)*1.89f)+Y*(j%2)*.72f;
        if(isle==3)q.y+=7*S(-.9f,1,Sin(time*.8f+j));
        if(isle==4 && j<3 && p.z<16 && p.z> -64 && Mathf.Abs(p.x)<12)
            q=Vector3.Lerp(q,p+new Vector3((j==0?-1:1)*(3+j*.86f),1.4f+f,2.7f+j),1-S(11,22,(p-q).magnitude));
        if(isle==5 && j==0){
            q.x=7*Sin(t*.13f);
            q.y=altar.y+14+1.5f*f;
            q.z=-25+Cos(t*.13f)*3.5f;
        }
        q.y=Mathf.Max(q.y,Ground(q.x,q.z)+3.31f);
        return q;
    }
    void School(float t,Vector3 p){
        var camera=Camera.main;
        var eye=camera?camera.transform.position-Origin:p;
        Vector3 sight=p+Y-eye;
        float length2=Mathf.Max(.001f,sight.sqrMagnitude);
        for(int j=0;j<animals.Length;j++){
            var a=SwimPath(j,t,p);
            var delta=SwimPath(j,t+.13f,p)-a;
            if(j<26 && isle==0)delta=Z;
            if(delta.sqrMagnitude<.000001f)delta=X;
            if(isle==5 && j==0)delta.y*=.36f;
            if(j!=0 || isle!=5){
                // Steer around the whole third-person sightline, including
                // the space behind the swimmer when the camera orbits.
                var closest=eye+sight*Mathf.Clamp01(Vector3.Dot(a-eye,sight)/length2);
                Vector3 away=a-closest;
                float d=away.magnitude;
                float margin=1.46f+animals[j].localScale.x*(isle==3?3.2f:1.94f);
                if(d<margin){
                    var axis=d>.01f?away/d:Rad(j);
                    a+=axis*(margin-d)*.89f;
                    a.y=Mathf.Clamp(a.y,Mathf.Min(-2,Ground(a.x,a.z)+1.4f),-1.3f);
                }
            }
            animals[j].localPosition=a;
            animals[j].localRotation=Quaternion.LookRotation(delta.normalized);
        }
    }
}
