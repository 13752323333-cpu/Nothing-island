using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // A paper puppet shares the frame's mesh. Put the hinge and motion on its
    // own vertices so a whole play, including the reverse, costs one draw.
    public int PaperMark=>p.Count;
    public void PaperJoint(int first,int action,Vector3 pivot){
        for(int i=first;i<p.Count;i++){
            uv[i]=new Vector2(uv[i].x,action);
            grain[i]=new Vector2(pivot.x,pivot.y);
        }
    }
}

// The spring is open to swimmers even when the frame hangs above it.
// Either traveller can deflect the pendant without moving the other.
// A silk line runs from its eye to a branch on the water's edge. The
// vertical swim path stays open. Contacts transfer motion to the charm only.
internal struct HangingCharm {
    Vector2 offset,velocity,side;
    static Vector2 Plane(Vector3 v)=>new Vector2(v.x,v.z);
    static Vector2 Across(Vector2 v)=>new Vector2(-v.y,v.x);
    static float Clearance(float y)=>1.87f*SmoothStep(0,1,InverseLerp(-1.68f,-.62f,y))*
        SmoothStep(0,1,InverseLerp(3.94f,2.72f,y));

    // Project onto the outside of two disks. Projecting first against one
    // then the other alone can trap the glass between the two visitors.
    static Vector2 Outside(Vector2 q,Vector2 a,float ra,Vector2 b,float rb,Vector2 fallback){
        var da=q-a;
        if(da.sqrMagnitude<ra*ra)
            q=a+ra*(da.sqrMagnitude>.00001f?da.normalized:fallback);
        var db=q-b;
        if(db.sqrMagnitude>=rb*rb)return q;
        q=b+rb*(db.sqrMagnitude>.00001f?db.normalized:fallback);
        if((q-a).sqrMagnitude>=ra*ra)return q;
        var axis=b-a;
        float span=axis.magnitude;
        if(span<=Abs(ra-rb)+.0001f || span>=ra+rb)
            return a+ra*(span>.0001f?-axis/span:fallback);
        axis/=span;
        float x=.5f*(span+(ra*ra-rb*rb)/span);
        var hinge=a+axis*x;
        var dy=Across(axis)*Sqrt(Max(0,ra*ra-x*x));
        return Vector2.Dot(q-hinge+fallback*.0001f,dy)>=0?hinge+dy:hinge-dy;
    }
    public Vector3 Move(Vector3 anchor,Vector3 feet,Vector3? other,float dt,out float lean){
        var a=Plane(feet-anchor);
        float ra=Clearance(anchor.y-feet.y);
        var b=other.HasValue?Plane(other.Value-anchor):Vector2.zero;
        float rb=other.HasValue?Clearance(anchor.y-other.Value.y):0;
        // Pick one side on approach and keep it on the way out. Deciding
        // anew every frame makes a head-on encounter flicker between sides.
        float wa=ra*SmoothStep(0,1,InverseLerp(4.35f,.32f,a.magnitude));
        float wb=rb*SmoothStep(0,1,InverseLerp(4.35f,.32f,b.magnitude));
        var near=wa>=wb?a:b;
        if(wa+wb==0 && offset.sqrMagnitude<.002f)side=default;
        if(side==default && wa+wb>0)
            side=near.sqrMagnitude>.25f?Across(near).normalized:Vector2.right;
        Vector2 desired=side*(1.13f*Max(wa,wb));
        float h=Clamp(dt,0,.12f);
        while(h>0){
            float step=Min(h,1f/90);
            float k=wa+wb>.001f?12:4.9f;
            velocity+=((desired-offset)*(k*k)-velocity*(1.48f*k))*step;
            offset+=velocity*step;
            h-=step;
        }
        var contact=Outside(offset,a,ra,b,rb,side);
        var normal=(contact-offset).normalized;
        velocity-=normal*Min(0,Vector2.Dot(velocity,normal));
        offset=contact;
        lean=Clamp(-4*velocity.x+6*offset.x,-23,23);
        return anchor+new Vector3(offset.x,Min(.67f,.07f*offset.sqrMagnitude),offset.y);
    }
}

internal sealed class RainWindow : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Gold=IslandPigments.Gilt,Teal=IslandPigments.Pine,Ink=IslandPigments.Ink,
        Copper=IslandPigments.Patina,Pale=IslandPigments.Wick,Lacquer=IslandPigments.Cinnabar,Blue=IslandPigments.Sea;
    const float Tau=PI*2;
    readonly Material paper=new Material(Resources.Load<Shader>("RainPaper"));
    Transform root;
    int island=-1;
    HangingCharm charm;
    SpringBough bough;
    float age;
    void Clear(){
        charm=default;
        bough?.Dispose();bough=null;
        if(!root)return;
        root.gameObject.SetActive(false);
        IslandResources.Free(root.GetComponent<MeshFilter>().sharedMesh);IslandResources.Free(root.gameObject);
    }
    public void Dispose(){Clear();IslandResources.Free(paper);}

    static Vector3 Axis(Vector3 pool,Vector3 visitor){
        var d=visitor-pool;d.y=0;
        if(d.sqrMagnitude<.04f)return Z;
        return Quaternion.Euler(0,31,0)*d.normalized;
    }
    // Put the traveller on the far side of the paper during the insert.
    // Keep the camera within the narrowest pool even in a portrait viewport.
    static Vector3 Centre(Vector3 pool,int id,Vector3 p,bool reading){
        // The moonship carries a lantern off its bowsprit at Z +2.17.
        // Keep even a north-facing camera on the near side of that light.
        var at=pool+Y*3.14f-(id==5?Z*1.85f:Vector3.zero);
        if(reading)at.y=Max(at.y,p.y+3.07f);
        return at;
    }
    public static void Frame(Vector3 pool,Vector3 p,RainRitual ritual,float aspect,
                             ref Vector3 eye,ref Vector3 focus,ref float lens){
        float k=RainFinale.Ease(ritual.SceneAge,0,3);
        var center=Centre(pool,ritual.VisitIsland,p,true);
        var along=Axis(center,p);
        eye=center-along*2.19f+Y*(.14f-.07f*k);
        lens=Max(51-2.4f*k,2*Rad2Deg*Atan(.333f/Max(.6f,aspect)));
        focus=center-Y*(.158f*4.38f*Tan(lens*Deg2Rad*.5f));
    }
    public void Hide(){
        charm=default;
        bough?.Hide();
        if(root && root.gameObject.activeSelf)root.gameObject.SetActive(false);
    }
    void Bind(int id,float dt){
        if(id!=island || !root){
            Clear();island=id;
            var m=new ForestMesh(920+id);
            Make(m,id);
            root=m.Place("窗里窗外 · "+RainWindows.At(id).title,paper,Vector3.zero,false);
            paper.SetColor("_Glass",C(RainBell.Pigment(id)));
        }
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        age+=dt;
        paper.SetVector("_Visitor",Vector4.zero);
        paper.SetFloat("_TimeAtWater",age);
    }
    public void Recall(int last,Vector3 p,float elapsed,float dt){
        Bind(last%7,dt);
        bough?.Hide();
        float rise=RainFinale.Ease(elapsed,0,.81f);
        var at=RainRitual.Start(p)+Y*(.61f+.51f*rise+.04f*Sin(1.87f*age));
        var facing=Quaternion.Euler(0,27+(last>=7?180:0)+67*(1-rise),0);
        root.SetPositionAndRotation(at,facing);
        root.localScale=Vector3.one*Max(.001f,.859f*rise);
        paper.SetFloat("_Listening",.6f);
    }
    public void Home(int last,Vector3 door,float elapsed,float dt){
        Bind(last%7,dt);
        bough?.Hide();
        float turn=RainFinale.Ease(elapsed,0,1.42f);
        var at=door+RainThreshold.Centre+Y*(.013f*Sin(age*1.8f));
        // Both witnesses have come home. End on the lit room.
        float heading=(last>=7?180:35)*(1-turn);
        root.SetPositionAndRotation(at,Quaternion.Euler(0,heading,.79f*Sin(age)));
        root.localScale=Vector3.one*.392f;
        paper.SetFloat("_Listening",.33f);
    }
    public void Show(int id,Vector3 pool,Vector3 p,RainRitual ritual,float dt,Vector3? partner=null){
        Bind(id,dt);
        float facing=0,turn=0;
        var center=Centre(pool,id,p,ritual.AtWindow);
        if(ritual.AtWindow){
            var d=Axis(center,p);
            facing=Atan2(d.x,d.z)*Rad2Deg;
            turn=ritual.WindowStart?0:RainFinale.Ease(ritual.TurnAge,0,.74f);
            if(!ritual.WindowStart)facing+=Lerp(ritual.TurnFromOutside?180:0,ritual.Outside?180:0,turn);
        }else facing=12*Sin(age*.74f)+age*8;
        float size=.527f;
        var at=center+Y*(ritual.AtWindow?.018f:.089f)*Sin(age*1.64f);
        float lean=0;
        if(ritual.AtWindow)charm=default;
        else{
            at=charm.Move(at,p,partner,dt,out lean);
            paper.SetVector("_Visitor",new Vector4(p.x,p.y+1.32f,p.z,1));
        }
        root.SetPositionAndRotation(at,Quaternion.Euler(0,facing,lean+1.25f*Sin(age*.85f)));
        root.localScale=Vector3.one*size;
        if(ritual.AtWindow)bough?.Hide();
        else{
            if(bough==null || (bough.center-center).sqrMagnitude>.01f){
                bough?.Dispose();
                bough=new SpringBough(id,center);
            }
            bough.Step(root,p,partner,dt,age);
        }
        paper.SetFloat("_Listening",ritual.AtWindow?.34f+.51f*Sin(PI*turn):0);
    }

    static void Make(ForestMesh m,int id){
        // Material indices: bronze 0, warm/cool paper 1/2, cut paper 3,
        // translucent peaks 4, light 5, restored glass 6.
        m.SeaRing(Vector3.zero,X,Y,.824f,.085f,Teal,0,84,10);
        m.SeaRing(Vector3.zero,X,Y,.934f,.018f,Gold,0,84,7);
        m.SeaRing(Vector3.zero,X,Y,.788f,.074f,Gold,0,84,8);
        for(int i=0;i<56;i++){
            var dir=X*Cos(Tau*i/56)+Y*Sin(Tau*i/56);
            bool jewel=i%8==2;
            m.Oval(dir*.91f,Vector3.one*(jewel?.071f:.024f),jewel?Pale:Gold,jewel?6:0,8,6);
            if(!jewel)continue;
            var side=Vector3.Cross(dir,Z);
            m.SeaRing(.91f*dir,side,Z,.069f,.012f,Gold,0,14,5);
        }
        for(int s=-1;s<=1;s+=2){
            Vector3 right=X*(-s),outward=Z*s;
            m.SeaRing(outward*.083f,X,Y,.854f,.023f,Gold,0,84,7);
            m.SeaRing(outward*.096f,X,Y,.75f,.016f,Copper,0,84,7);
            for(int i=0;i<28;i++){
                var a=Tau*i/28;
                var tangent=Y*Cos(a)-X*Sin(a);
                var dir=Y*Sin(a)+X*Cos(a);
                m.Vane(outward*.077f+dir*.796f-tangent*.073f,
                    tangent*.146f,dir*.036f,outward*.028f,Gold,Pale,0);
            }
            Vector3 At(float x,float y,float z=.1f)=>right*x+Y*y+outward*z;
            void Stick(float x,float y,float u,float v,float r,Color c,float z=.112f){
                m.Tube(At(x,y,z),At(u,v,z),r,r,c,6,3,false);
            }
            for(int i=0;i<84;i++){
                Vector3 Rim(float a)=>At(.774f*Cos(a),.774f*Sin(a),.031f);
                m.Facet(At(0,0,.031f),Rim(Tau*i/84),Rim(Tau*(i+1)/84),Pale,s<0?1:2);
            }
            if(s<0){
                // Inside, a low sill and interlocking wood lattice.
                Stick(-.646f,-.39f,.646f,-.39f,.031f,Ink);
                for(int a=-1;a<=1;a+=2){
                    Stick(a*.46f,-.596f,a*.46f,.596f,.019f,Ink);
                    Stick(a*.51f,-.54f,a*.51f,.54f,.009f,Ink);
                    for(int k=-1;k<=1;k++){
                        float y=.255f*k;
                        Stick(a*.51f,y-.127f,a*.65f,y,.012f,Ink);
                        Stick(a*.65f,y,a*.51f,y+.127f,.012f,Ink);
                        Stick(a*.65f,y,a*Sqrt(.749f*.749f-y*y),y,.01f,Ink);
                    }
                }
                Stick(-.56f,.51f,.56f,.51f,.021f,Ink);
                Stick(-.595f,.465f,.595f,.465f,.009f,Ink);
                Stick(-.335f,.46f,-.335f,.21f,.01f,Copper);
                m.Oval(At(-.335f,.158f),new Vector3(.079f,.109f,.062f),Lacquer,3,16,9);
                m.Oval(At(-.335f,.158f,.141f),new Vector3(.056f,.082f,.036f),Pale,5,12,7);
                Stick(-.335f,.059f,-.335f,-.033f,.012f,Lacquer);
                Stick(-.41f,-.283f,.353f,-.283f,.025f,Ink,.154f);
                Stick(-.24f,-.29f,-.24f,-.495f,.016f,Ink);
                Stick(.26f,-.29f,.26f,-.495f,.016f,Ink);
            }else{
                // Outside, actual overlapping layers of cut-paper hills.
                m.Oval(At(.273f,.33f,.05f),new Vector3(.181f,.181f,.012f),C(0xffefd0),5,32,16);
                for(int j=0;j<3;j++){
                    float z=.066f+j*.015f;
                    for(int i=0;i<51;i++){
                        Vector3 Hill(int k,bool baseLine){
                            float x=(k/51f-.5f)*1.5f;
                            float limit=Sqrt(Max(0,.756f*.756f-x*x));
                            float slope=.037f-.143f*j+.107f*Sin(8*x+id+3*j)+.057f*Sin(x*17+j)+.024f*Cos(46*x+id);
                            return At(x,baseLine?-limit:Clamp(slope,-limit,limit),z);
                        }
                        var a=Hill(i,true);var b=Hill(i+1,true);
                        m.Quad(a,b,Hill(i+1,false),Hill(i,false),Color.Lerp(C(0x6f9b9b),Blue,j*.47f),4);
                    }
                }
                Stick(-.74f,-.09f,-.46f,.255f,.043f,Blue);
                Stick(-.46f,.255f,-.183f,.411f,.022f,Blue);
                for(int i=0;i<11;i++){
                    var a=At(-.58f+i*.041f,.117f+.03f*i,.137f);
                    var b=a+right*(.102f*Sin(i*2))+Y*(.078f+.073f*Cos(i*3.6f));
                    m.Tube(a,b,.012f,.004f,Blue,5,3,false);
                    m.Vane(b,Y*.107f+right*.068f,(-right+Y)*.027f,outward*.024f,Blue,Teal,3);
                    m.Oval(b,Vector3.one*.018f,Pale,5,7,4);
                }
            }
            Relic(m,id,right,outward);
            // Reeds and a second, much nearer plane of leaves give the paper
            // figures a grounded silhouette when seen from the turning edge.
            if(s>0){
                Stick(-.52f,-.288f,.51f,-.288f,.012f,Blue,.165f);
                for(int a=-1;a<=1;a+=2)for(int i=0;i<9;i++){
                    var start=At((.235f+.039f*i)*a,-.485f,.145f);
                    var end=start+right*(a*.07f*Sin(i*1.65f))+Y*(.13f+.023f*i);
                    m.Vane(start,end-start,right*.023f,outward*.042f,Blue,Teal,3);
                }
            }
        }
        for(int s=-1;s<=1;s+=2){
            var tip=X*(s*.87f)-Y*.35f;
            m.Tube(tip,tip-Y*.42f,.013f,.013f,Copper,6,0,false);
            m.Oval(tip-Y*.46f,new Vector3(.046f,.086f,.046f),Pale,6);
            for(int j=0;j<7;j++)
                m.Tube(tip-Y*.51f+Rad(Tau*j/7)*.01f,tip-Y*(.71f+.04f*Sin(j))+Rad(Tau*j/7)*.052f,
                    .016f,.009f,j==2?Gold:Lacquer,6,0,false);
        }
        m.Hoop(Y*.98f,X,Y,.096f,.026f,Gold,0,22);
        m.SeaRing(-Y*.942f,X,Z,.092f,.026f,Gold,0,21,7);
    }

    static void Relic(ForestMesh m,int id,Vector3 right,Vector3 outward){
        bool indoor=outward.z<0;
        Vector3 At(float x,float y,float z=0)=>right*x+Y*y+outward*(.173f+z);
        void Rod(float a,float b,float c,float d,float width,Color color,float z=0)=>
            m.Tube(At(a,b,z),At(c,d,z),width,width,color,7,3,false);
        void Dot(float x,float y,float w,float h,Color c,int kind=3,float extra=0)=>
            m.Oval(At(x,y,extra),new Vector3(w,h,.029f),c,kind,13,9);
        void Paper(float x,float y,float w,float h,Color color,float z=0)=>
            m.Quad(At(x-w,y-h,z),At(x+w,y-h,z),At(x+w,y+h,z),At(x-w,y+h,z),color,3);
        int first=m.PaperMark;
        switch(id){
            case 0:
                if(indoor){
                    // The two patterned ends rest on opposite sides of the sill.
                    Paper(.026f,-.106f,.189f,.222f,C(0xffde99));
                    Paper(.026f,-.116f,.189f,.014f,Teal,.005f);
                    Paper(.026f,-.148f,.189f,.006f,Lacquer,.005f);
                    for(int i=0;i<11;i++){
                        float x=i*.034f-.145f;
                        Rod(x,-.292f,x+.009f,-.354f,.006f,Copper,.008f);
                        m.Facet(At(x-.014f,-.087f,.008f),At(x,-.052f,.008f),
                            At(x+.014f,-.087f,.008f),Teal,3);
                    }
                    Dot(.02f,.011f,.045f,.038f,Lacquer,3,.01f);
                    Dot(-.003f,.054f,.012f,.035f,Lacquer,3,.009f);
                    Dot(.038f,.054f,.013f,.041f,Lacquer,3,.009f);
                    m.PaperJoint(first,1,At(0,.111f));
                    Rod(-.31f,.126f,.344f,.126f,.022f,Copper,.024f);
                    Rod(-.178f,.126f,.226f,.126f,.029f,C(0xffe1ac),.026f);
                    break;
                }
                Dot(-.033f,-.128f,.176f,.137f,Ink);
                Dot(.098f,.002f,.116f,.102f,Ink);
                Dot(.153f,-.218f,.078f,.038f,Ink);
                Dot(-.206f,-.103f,.059f,.058f,Copper);
                Dot(.143f,.019f,.013f,.013f,Pale,5,.027f);
                Dot(.067f,-.155f,.051f,.104f,Ink);
                Dot(.194f,.015f,.023f,.012f,Ink);
                for(int j=0;j<3;j++)
                    m.Tube(At(.163f,-.006f,.022f),At(.257f,.022f-.028f*j,.026f),.004f,.001f,Ink,5,3,false);
                first=m.PaperMark;
                Dot(.034f,.163f,.046f,.148f,Ink);
                Dot(.119f,.155f,.032f,.115f,Ink);
                Dot(.028f,.18f,.021f,.095f,Copper,3,.014f);
                m.PaperJoint(first,2,At(.081f,.061f));
                break;
            case 1:
                if(indoor){
                    // The unfinished letter slides above the envelope.
                    Paper(.015f,.081f,.196f,.207f,C(0xffffd8));
                    for(int i=0;i<4;i++)
                        Rod(-.129f,.183f-i*.047f,.125f-.08f*(i%2),.183f-i*.047f,.007f,Copper,.009f);
                    Paper(.018f,-.127f,.249f,.143f,C(0xdf994e),.016f);
                    for(int s=-1;s<=1;s+=2){
                        m.Facet(At(.018f,-.169f,.041f),At(.018f+s*.248f,.016f,.041f),
                            At(.018f,.016f,.041f),Pale,3);
                        Rod(.018f,-.11f,.018f+s*.249f,-.269f,.008f,Copper,.026f);
                    }
                    Dot(.018f,-.132f,.052f,.048f,Lacquer,3,.066f);
                }else{
                    // Two palms touch through the paper. Curve each finger
                    // back into its own sleeve, with the thumbs facing in.
                    for(int s=-1;s<=1;s+=2){
                        first=m.PaperMark;
                        var c=s<0?Ink:C(0xffda89);
                        float x=s*.137f;
                        Rod(x*1.74f,-.266f,x,-.069f,.076f,c);
                        Rod(x*1.85f,-.173f,x*.84f,-.211f,.019f,s<0?Gold:Lacquer,.06f);
                        Dot(x,-.017f,.102f,.134f,c);
                        Rod(x*.62f,-.049f,s*.012f,.038f,.029f,c,.009f);
                        Dot(s*.013f,.04f,.026f,.028f,c);
                        for(int j=0;j<4;j++){
                            float finger=s*(.067f+.045f*j);
                            float tip=.24f-.023f*(j-1)*(j-1);
                            Rod(finger,.034f,finger+s*.012f*(j-1),tip,.018f,c);
                            Dot(finger+s*.012f*(j-1),tip,.018f,.018f,c);
                        }
                        if(s>0)m.PaperJoint(first,3,At(x*1.74f,-.266f));
                    }
                }
                break;
            case 2:
                // The fire travels down the lane. The most distant lamp
                // swings on its own phase, hung low enough for a child.
                void Lamp(float x,float y,float size){
                    int begin=m.PaperMark;
                    m.Hoop(At(x,y+.216f*size),right,Y,.072f*size,.012f*size,Ink,3,22);
                    Dot(x,y,.161f*size,.184f*size,Lacquer);
                    Dot(x,y,.134f*size,.145f*size,Pale,5,.027f);
                    for(int i=-1;i<=1;i++)
                        Rod(x+i*.071f*size,y-.142f*size,x+i*.071f*size,y+.142f*size,.009f*size,Copper,.052f);
                    for(int s=-1;s<=1;s+=2)
                        Rod(x-.122f*size,y+s*.157f*size,x+.122f*size,y+s*.157f*size,.021f*size,Ink,.029f);
                    for(int i=-1;i<=1;i++)
                        Rod(x+i*.017f*size,y-.17f*size,x+i*.03f*size,y-.284f*size,.009f*size,Lacquer);
                    m.PaperJoint(begin,4,At(x,y+.278f*size));
                }
                if(indoor)Lamp(.014f,.024f,1.24f);
                else{
                    m.StemArc(At(-.529f,.34f),At(.083f,.14f),At(.58f,.082f),.011f,.006f,Ink,6,3);
                    Lamp(-.245f,.027f,.91f);Lamp(.107f,.019f,.56f);Lamp(.359f,.006f,.376f);
                }
                break;
            case 3:
                if(indoor){
                    m.Hoop(At(-.144f,.091f),right,Y,.115f,.028f,Copper,3,32);
                    Rod(-.073f,.005f,.213f,-.214f,.027f,Gold);
                    Rod(.155f,-.176f,.234f,-.061f,.026f,Gold);
                    Rod(.073f,-.117f,.125f,-.042f,.021f,Copper);
                    Dot(-.03f,.164f,.023f,.023f,Pale,5,.02f);
                }else{
                    var silver=C(0xeafff6);
                    Dot(.012f,-.019f,.178f,.095f,silver,5);
                    m.Facet(At(-.112f,-.024f),At(-.285f,.097f),At(-.21f,-.026f),Pale,5);
                    m.Facet(At(-.112f,-.024f),At(-.27f,-.13f),At(-.21f,-.026f),Pale,5);
                    m.Facet(At(-.1f,.03f),At(-.061f,.128f),At(.054f,.057f),Pale,5);
                    m.Facet(At(-.084f,-.11f,.04f),At(-.118f,-.04f,.04f),At(.03f,-.024f,.04f),Gold,3);
                    Dot(.124f,-.004f,.017f,.017f,Ink,3,.021f);
                    m.PaperJoint(first,5,At(0,0));
                    for(int j=0;j<3;j++)
                        m.Hoop(At(.282f+.059f*j,.075f+.052f*j),right,Y,.014f+.006f*j,.005f,silver,5,12);
                }
                break;
            case 4:
                if(indoor){
                    for(int s=-1;s<=1;s+=2){
                        var c=s<0?Lacquer:Teal;
                        float x=.117f*s,y=s<0?.027f:-.043f;
                        Rod(x,-.29f,x,.223f+y,.015f,Copper);
                        m.StemArc(At(x,.205f+y),At(x-.001f,.387f+y),At(x+.105f,.259f+y),.018f,.014f,Ink,7,3);
                        for(int i=-1;i<=1;i++){
                            float a=x+i*.057f;
                            m.Facet(At(x,-.231f,.032f),At(a-.036f,.145f+y),
                                At(a+.036f,.145f+y),i==0?c:Color.Lerp(c,Ink,.35f),3);
                        }
                        Rod(x-.055f,-.054f,x+.055f,-.054f,.016f,Gold,.026f);
                    }
                    break;
                }
                // A single wide canopy over two different heights.
                for(int s=-1;s<=1;s+=2){
                    float x=s*.097f,head=s<0?-.101f:-.066f;
                    var c=s<0?Ink:Teal;
                    Dot(x,-.239f,.098f,.106f,c);
                    Dot(x,head,.072f,.078f,c);
                    if(s>0)Dot(x+.041f,head+.073f,.035f,.037f,c);
                    Rod(x-.064f,head-.069f,x+.064f,head-.069f,.016f,s<0?Gold:Lacquer,.041f);
                }
                first=m.PaperMark;
                Rod(.008f,-.18f,.008f,.36f,.014f,Ink,.042f);
                for(int k=0;k<12;k++){
                    Vector3 Hem(int j)=>At((j-6)*.066f,.092f+.022f*(j%2)-.055f*Abs(j-6)/6,.047f);
                    m.Facet(At(.008f,.316f,.077f),Hem(k),Hem(k+1),k%2==0?Lacquer:Copper,3);
                    m.Tube(At(.008f,.316f,.083f),Hem(k)+outward*.004f,.004f,.003f,Gold,5,3,false);
                }
                m.PaperJoint(first,6,At(.008f,-.18f));
                break;
            case 5:
                if(indoor){
                    Rod(-.187f,-.26f,-.187f,.229f,.027f,Ink);
                    Rod(.143f,-.267f,.143f,.229f,.027f,Ink);
                    Rod(-.231f,-.083f,.19f,-.083f,.031f,Copper);
                    Rod(-.219f,.22f,.18f,.22f,.034f,Copper);
                    for(int i=-1;i<=1;i++)Rod(-.022f+i*.071f,.219f,-.022f+i*.071f,-.063f,.012f,Copper);
                    Paper(-.012f,-.048f,.173f,.021f,Lacquer,.021f);
                    break;
                }
                m.StemArc(At(-.476f,-.166f),At(-.211f,-.214f),At(.39f,-.143f),.029f,.011f,Ink,6,3);
                Rod(-.04f,-.084f,-.093f,-.185f,.012f,Gold);
                Rod(.014f,-.084f,-.023f,-.187f,.012f,Gold);
                Dot(0,-.024f,.158f,.115f,Blue);
                Dot(.105f,.076f,.091f,.085f,Blue);
                Dot(.135f,.092f,.016f,.016f,Pale,5,.026f);
                m.Facet(At(.163f,.084f),At(.28f,.094f),At(.179f,.116f),Gold,3);
                m.Facet(At(.163f,.074f),At(.265f,.043f),At(.179f,.047f),Gold,3);
                m.Vane(At(-.077f,-.031f),-right*.227f+Y*.057f,Y*.041f,outward*.022f,Teal,Blue,3);
                first=m.PaperMark;
                for(int j=0;j<4;j++)
                    m.Vane(At(.015f,-.018f,.041f),-right*(.169f+.013f*j)+Y*(.034f+.042f*j),
                        Y*.046f,outward*.023f,j%2==0?Copper:Teal,Ink,3);
                m.PaperJoint(first,7,At(.015f,-.018f));
                break;
            default:
                if(indoor){
                    for(int s=-1;s<=1;s+=2){
                        Paper(.165f*s,0,.161f,.28f,Ink);
                        for(int k=0;k<3;k++)Paper(s*(.058f+.107f*k),0,.049f,.273f,Copper,.008f);
                        Paper(.137f*s,-.081f,.037f,.071f,Ink,.027f);
                        Dot(.147f*s,.1f,.046f,.048f,Gold,3,.015f);
                        m.Hoop(At(.147f*s,.061f,.041f),right,Y,.055f,.012f,Gold,3,19);
                    }
                    Paper(-.028f,-.08f,.237f,.025f,Gold,.036f);
                    break;
                }
                Dot(-.052f,-.24f,.266f,.06f,Lacquer);
                Dot(.199f,-.221f,.114f,.055f,Copper);
                Dot(0,-.088f,.225f,.139f,Teal,3,.017f);
                Rod(-.243f,-.025f,.243f,-.025f,.019f,Gold,.042f);
                Rod(-.108f,-.208f,.108f,-.208f,.018f,Gold,.04f);
                m.Hoop(At(0,-.112f,.045f),right,Y,.049f,.009f,Gold,3,18);
                first=m.PaperMark;
                for(int j=-1;j<=1;j++){
                    float x=.089f*j;
                    m.StemArc(At(x,-.018f,.047f),At(x+.1f,.12f,.047f),
                        At(x-.04f,.237f-.052f*Abs(j),.046f),.014f,.003f,Pale,6,5);
                }
                m.PaperJoint(first,8,At(0,-.018f));
                break;
        }
    }
}
