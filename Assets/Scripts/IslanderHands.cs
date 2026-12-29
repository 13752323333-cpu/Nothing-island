using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    Vector3 Arm(int s)=>V(Shoulder*s,id==4?1.584f:1.59f);
    Vector3 Bend(int s){
        float wide=id switch{0=>.299f,1=>.284f,2=>.336f,3=>.302f,4=>.401f,5=>.294f,_=>.314f};
        return V(s*wide,id==3?1.354f:Paired?1.273f:1.267f,Paired?.089f:s==ToolSide?.029f:-.013f);
    }
    Vector3 Grip(int s){
        if(Paired)return id switch{
            1=>ToolOrigin+scrollAxis*(-s*.158f),
            3=>ToolOrigin+V(.214f*s,-.068f,.027f),
            _=>ToolOrigin+V(.068f*s,-.165f,.008f)
        };
        if(s!=ToolSide)return V(s*(id==4?.494f:id==0?.386f:.408f),.967f,.064f);
        return id switch{
            0=>V(.426f,1.023f,.249f),
            2=>V(-.536f,1.352f,.291f),
            4=>V(.499f,.942f,.117f),
            _=>V(.414f,.964f,.087f)
        };
    }

    Color SleeveDye=>id switch{1=>Dye(0x9badbc),3=>Dye(0xffc9bc),5=>Dye(0x39486c),_=>robe};
    static float Wrinkle(float a,float t)=>.55f*Sin(7*a-3*t)+.26f*Sin(4*a+27*t)+.19f*Sin(2*a-34*t);

    void Sleeve(VillageMesh m,int s){
        var shoulder=Arm(s);
        var elbowAt=Bend(s);
        var axis=(elbowAt-shoulder).normalized;
        var right=Vector3.Cross(Z,axis).normalized;
        var front=Vector3.Cross(axis,right);
        bool smith=id==4,rolled=smith || id==2 || id==6;
        float hem=smith?.619f:rolled?.919f:1;
        float size=smith?.138f:id==3?.115f:id==0?.086f:id==6?.102f:.099f;
        var dye=SleeveDye;
        Vector3 Panel(float u,float v){
            float a=u*Tau;
            float t=Clamp01((v-.213f)/.599f);
            float end=(v-.213f-.599f*t)*(v<.213f?7.366f:8.34f);
            float wave=Sin(PI*t);
            float r=size*(1+.083f*wave-.082f*t)+.009f*Wrinkle(a,t)*(.16f+wave);
            var p=Vector3.Lerp(shoulder,elbowAt,hem*t)+X*(s*.009f*wave);
            // Round the sleeve head into the sloping shoulder instead of two domes.
            if(Artisan)p-=X*(s*(smith?.084f:.053f)*Pow(1-Clamp01(v/.508f),2));
            return p+axis*(Sin(end)*(rolled && v>.7f?.041f:size))+
                (right*(r*Cos(a))+front*((r+.009f)*Sin(a)))*Cos(end);
        }
        m.Surface(30,27,Panel,dye,Linen,(u,t)=>{
            float inside=.5f-.5f*Cos(Tau*u)*s;
            return dye*(.957f+.083f*Wrinkle(Tau*u,t)-.22f*inside*inside);
        });
        if(rolled || id==1){
            float edge=id==1?.423f:.797f;
            float width=id==1?.081f:smith?.136f:.115f;
            Color band=id switch{1=>lining,2=>Dye(0x8193a0),4=>Dye(0x823b2c),_=>Dye(0xc1dbca)};
            Vector3 Roll(float u,float t){
                var a=u*Tau;
                var normal=right*Cos(a)+front*Sin(a);
                float fold=Sin(PI*t);
                return Panel(u,edge-width+width*t)+normal*(.006f+.009f*fold)+axis*(.004f*Sin(2*a+s));
            }
            m.Surface(7,32,Roll,band,Linen,(u,t)=>band*(.73f+.26f*Sin(2.4f*t)+.086f*Cos(12*t+3*Tau*u)));
            foreach(float v in new[]{.08f,.98f})
                m.Line(u=>Roll(u,v),.0056f,.0056f,band*.87f,Linen,31,6);
            if(id==1)m.Line(u=>Roll(u,.31f),.0021f,.0021f,accent,Silk,28,5);
        }
    }

    // The free hands have a short wrist lever in addition to the elbow.
    // Keep the smith's uncovered sleeve seam on the upper arm. Split the
    // wrist along the forearm axis, also for the raised ferryman's grip.
    readonly Transform[] handBones=new Transform[2];
    float HandScale=>id==4?1.21f:id==3?.946f:id==0?.876f:1;
    Transform Wrist(int s)=>handBones[s>0?1:0];
    void BindHand(int s,Transform forearm,Mesh mesh,Material material){
        var sleeve=forearm.parent;
        var finger=Grip(s)-Bend(s);
        var along=finger.normalized;
        var wrist=handBones[s>0?1:0]=new GameObject(s==1?"右手腕":"左手腕").transform;
        wrist.SetParent(forearm,false);
        wrist.localPosition=finger-along*(.086f*HandScale);
        var points=mesh.vertices;
        var weights=new BoneWeight[points.Length];
        for(int i=0;i<points.Length;i++){
            float depth=Vector3.Dot(along,points[i]-wrist.localPosition);
            float hand=SmoothStep(0,1,InverseLerp(-.042f,.038f,depth));
            weights[i]=id==4 && points[i].y>-.078f?
                Between(0,1,SmoothStep(0,1,InverseLerp(.088f,-.078f,points[i].y))):Between(1,2,hand);
        }
        mesh.bindposes=new[]{sleeve.worldToLocalMatrix*forearm.localToWorldMatrix,Matrix4x4.identity,
            wrist.worldToLocalMatrix*forearm.localToWorldMatrix};
        mesh.boneWeights=weights;
        var part=forearm.gameObject.AddComponent<SkinnedMeshRenderer>();
        part.rootBone=forearm;
        part.bones=new[]{sleeve,forearm,wrist};
        part.sharedMesh=mesh;
        part.localBounds=new Bounds(-Y*.061f,Vector3.one*1.268f);
        part.sharedMaterial=material;
        part.quality=SkinQuality.Bone2;
        part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
    }

    void SmithArm(VillageMesh m,int s,Vector3 joint,Vector3 wrist,Vector3 hand,Vector3 side){
        var start=Vector3.Lerp(Arm(s),joint,.526f);
        Vector3 Center(float t){
            var a=Vector3.Lerp(start,joint,Min(1,t/.39f));
            var b=Vector3.Lerp(joint,wrist,Max(0,(t-.39f)/.61f));
            var straight=a+b-joint;
            return Vector3.Lerp(straight,Arc(start,joint,wrist,t),.319f*Hill((t-.39f)/.19f));
        }
        Vector2 Shape(float t){
            float r=.108f+.008f*Hill((t-.164f)/.147f)-.024f*SmoothStep(0,1,InverseLerp(.16f,.397f,t))+
                .012f*Hill((t-.566f)/.147f)-.027f*SmoothStep(0,1,InverseLerp(.602f,.984f,t));
            return new Vector2(r,r*(1+.094f*Hill((t-.216f)/.178f)));
        }
        m.Sweep(t=>t<.8f?Center(t/.8f):Vector3.Lerp(wrist,hand,(t-.8f)*5),
            t=>t<.8f?Shape(t/.8f):Vector2.Lerp(Shape(1),new Vector2(.051f,.055f),(t-.8f)*5),
            side,skin,Skin,45,28,(u,v)=>{
            float t=Min(1,v/.8f);
            return skin*
            (.956f-.216f*Hill(t/.173f)+.038f*Sin(Tau*u*3+2*t)-.063f*Hill((t-.399f)/.071f));
        });
    }

    void Cuff(VillageMesh m,int s){
        var a=Bend(s);
        var b=Grip(s);
        var dir=(b-a).normalized;
        var side=Vector3.ProjectOnPlane(X,dir).normalized;
        var up=Vector3.Cross(dir,side);
        bool smith=id==4,rolled=smith || id==2 || id==6;
        float scale=HandScale;
        float length=(b-a).magnitude;
        var wrist=b-dir*(.086f*scale);
        float elbowSize=rolled?(smith?.086f:.065f):id==3?.114f:id==0?.087f:.098f;
        float hem=rolled?.05f*scale:id switch{0=>.103f,3=>.126f,5=>.123f,_=>.099f};
        Color tint=rolled?skin:SleeveDye;
        Vector3 Center(float t)=>Vector3.Lerp(a,wrist,t)-Y*((rolled?.004f:.022f)*Sin(t*PI));
        float Radius(float t)=>Lerp(elbowSize,hem,t)+(rolled?.022f*scale:.009f)*Sin(Pow(t,.82f)*PI);
        if(smith)SmithArm(m,s,a,wrist,b,side);
        else{
            m.Egg(a,V(elbowSize,elbowSize,elbowSize*1.06f),tint,rolled?Skin:Linen,21,13);
            if(rolled){
                // Keep the exposed wrist continuous with the forearm as the palm turns.
                m.Sweep(t=>Vector3.Lerp(a,b,t)-Y*(.004f*Sin(t*PI)),t=>{
                    float f=SmoothStep(0,1,InverseLerp(.48f,.835f,t));
                    float r=Lerp(elbowSize,hem,t)+.016f*Hill((t-.32f)/.231f)-.007f*f;
                    return new Vector2(r,r*(1.024f+.048f*f));
                },side,skin,Skin,27,24,(u,t)=>skin*(.977f-.048f*Hill(t/.22f)+.034f*Sin(Tau*u*3+1.3f*t)));
            }else{
                m.Sweep(Center,t=>new Vector2(Radius(t),Radius(t)*1.088f),side,tint,Linen,18,24,
                    (u,t)=>tint*(.951f+.085f*Wrinkle(u*Tau,t)-.12f*Pow(t,4)));
            }
        }
        if(!rolled){
            var edge=id switch{0=>Dye(0x645438),1=>Dye(0x607385),3=>Dye(0xffb3a2),_=>Dye(0x4b5a78)};
            float first=id==1?.697f:.755f;
            Vector3 Band(float u,float t){
                float v=Lerp(first,1,t);
                float r=Radius(v)+.004f+.004f*Sin(t*PI);
                return Center(v)+(side*Cos(u*Tau)+up*(Sin(u*Tau)*1.084f))*r;
            }
            m.Surface(9,29,Band,edge,id==1?Felt:Silk);
            foreach(float v in new[]{.04f,.89f})
                m.Line(u=>Band(u,v),.0037f,.0037f,id==1?ochre:id==3?pearl:accent,Silk,29,6);
            // Roll the cloth back inside the bell. The dark lining is recessed
            // towards the forearm so the wrist sits inside an opening.
            m.Surface(6,30,(u,t)=>Vector3.Lerp(Band(u,1),wrist-dir*.034f,t*.62f),
                edge,Linen,(u,t)=>Color.Lerp(edge*.64f,edge*.44f,t));
            m.Egg(wrist-dir*.022f,V(hem*.52f,hem*.58f,.006f),edge*.48f,Felt,25,9,Quaternion.LookRotation(dir,up));
        }
        if(!rolled)m.Sweep(t=>Vector3.Lerp(wrist-dir*Min(.068f,length*.25f),b,t),
            t=>new Vector2(.048f-.006f*t,.046f)*scale,side,skin,Skin,12,22,
            (u,t)=>skin*(.75f+.249f*t));
        if(Paired && id!=1)Cradle(m,s,b,dir);
        else if(id==1 || s==ToolSide)Grasp(m,s,b,dir,scale);
        else Relax(m,s,b,dir,scale);
    }

    void Finger(VillageMesh m,Vector3 a,Vector3 b,Vector3 c,float r){
        m.Sweep(t=>Arc(a,b,c,t),t=>Vector2.one*(r*(1-.26f*t+.062f*Sin(t*PI*3))),Y,
            skin,Skin,9,8,(u,t)=>Color.Lerp(skin,skin*Dye(0xffd6cc),t*.54f));
        m.Egg(c,Vector3.one*(.756f*r),skin,Skin,9,6);
    }
    void Grasp(VillageMesh m,int s,Vector3 p,Vector3 arm,float f){
        Vector3 axis=id switch{0=>lanternAxis,1=>scrollAxis,2=>Y,4=>hammerAxis,_=>X};
        var outer=Vector3.ProjectOnPlane(X*s-arm*.21f,axis).normalized;
        if(id==0 || id==4)outer=Vector3.ProjectOnPlane(-arm+X*.38f,axis).normalized;
        if(id==1)outer=Vector3.ProjectOnPlane(X*s-Y*.81f-Z*.53f,axis).normalized;
        if(id==6)outer=Vector3.ProjectOnPlane(-arm-Z*.319f,axis).normalized;
        var curl=Vector3.Cross(axis,outer).normalized;
        if(curl.z<0)curl=-curl;
        float r=id==1?.046f:id==6?.014f:.024f*f;
        var palmCenter=p+outer*(r+.018f*f)-curl*.004f;
        m.Egg(palmCenter,V(.052f,.061f,.032f)*f,skin,Skin,18,12,Quaternion.LookRotation(outer,axis));
        m.Egg(Vector3.Lerp(p-arm*(.059f*f),palmCenter,.48f),V(.046f,.044f,.049f)*f,skin,Skin,17,10);
        for(int j=0;j<4;j++){
            var q=p+axis*((.035f-.023f*j)*f);
            var a=q+outer*(r+.016f*f);
            var mid=q+curl*(r+.013f*f);
            var end=q-outer*(r+.006f*f)+curl*(.005f*j);
            Finger(m,a,a+curl*(r+.011f*f),mid,.0143f*f);
            Finger(m,mid,end+curl*(r+.014f*f),end,.0124f*f);
        }
        var thumb=p+axis*(.048f*f);
        Finger(m,thumb+outer*r-curl*.009f,thumb-curl*(r+.048f*f),
            thumb-outer*(r+.009f*f)+curl*.007f,.019f*f);
    }
    void Relax(VillageMesh m,int s,Vector3 p,Vector3 dir,float f){
        var side=Vector3.Cross(dir,X*s).normalized;
        m.Egg(p-dir*(.017f*f),V(.033f,.052f,.065f)*f,skin,Skin,19,13,Quaternion.LookRotation(dir,side));
        for(int j=0;j<4;j++){
            var start=p+dir*(.019f*f)+side*((.0345f-.023f*j)*f);
            var tip=start+dir*((.081f-.012f*Abs(1-j))*f)-X*(s*(.019f+.004f*j)*f);
            Finger(m,start,start+dir*(.058f*f)+X*s*.008f,tip,.0133f*f);
        }
        Finger(m,p-dir*.043f+Z*.027f,p+Z*.09f-X*s*.006f,p+Z*.063f+dir*.031f-X*s*.033f,.019f*f);
    }
    void Cradle(VillageMesh m,int s,Vector3 p,Vector3 dir){
        var into=V(-s*.73f,0,.685f);
        var across=Vector3.Cross(Y,into);
        m.Egg(p-dir*.021f,V(.058f,.037f,.076f),skin,Skin,22,12,Quaternion.LookRotation(into));
        for(int j=0;j<4;j++){
            var q=p+Y*(.0315f-.021f*j)+across*.006f;
            float reach=.105f-.011f*Abs(j-1);
            Finger(m,q,q+into*.083f+Z*.022f,q+into*reach+Y*(id==3?.008f:.004f),.0131f);
        }
        Finger(m,p+V(s*.019f,-.012f,-.051f),p+V(s*.063f,.052f,.018f),
            p+V(s*.029f,.063f,.055f),.0193f);
    }
}
