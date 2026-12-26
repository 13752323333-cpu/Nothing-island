using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Object=UnityEngine.Object;

// A single nine-mesh set follows the occupied shore. The mesh's first UV
// tags soft parts, luminous cores and the knots of ink for the vertex shader.
internal sealed class ShoreKin : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Milk=C(0xffedcf),Mahogany=C(0x683a32),Night=C(0x21132d),
        Honey=C(0xffbc54),Stem=C(0x47896c),Jade=C(0x9dcc72),Flame=C(0xfff1a0);
    const float Tau=PI*2;
    readonly Transform[] models=new Transform[9];
    readonly Renderer[] skins=new Renderer[9];
    readonly float[] bloom=new float[9];
    readonly Transform[] returned=new Transform[7];
    public Vector3 Heart=>Island<0?Vector3.zero:Sites[ShoreVisit.Heart(Island)];
    readonly Material ink;
    readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
    public int Island {get;private set;}=-1;
    public readonly Vector3[] Sites=new Vector3[9];
    public ShoreKin(){
        ink=new Material(Resources.Load<Shader>("ShoreKin"));
        for(int i=0;i<9;i++){
            var m=new ForestMesh(345+i);
            int kind=i/3;
            if(i%3==0)Animal(m,kind);
            else if(i%3==1)Plant(m,kind);
            else Relic(m,kind);
            // Loose ends of the seven knots wind up around each witness.
            for(int j=0;j<3;j++){
                Vector3 Tendril(float t)=>Rad(2.09f*j+t*3.8f)*(.46f+.34f*Sin(t*3.8f)+.06f*j)+Y*(t*(i%3==0?.94f:1.67f)-.04f);
                for(int k=0;k<13;k++){
                    float u=k/13f;
                    var a=Tendril(u);
                    m.Tube(a,Tendril((k+1)/13f),.093f*(1-u),.093f*(1-(k+1)/13f),Night,5,4,false);
                    if(k%4==1)m.Tube(a,a+Y*.26f+Rad(j*2+k)*.18f,.061f,.002f,Night,5,4,false);
                }
            }
            models[i]=m.Place("逆雨 · "+ShoreVoice.Name(i),ink,Vector3.zero,false);
            skins[i]=models[i].GetComponent<Renderer>();
            skins[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var mesh=models[i].GetComponent<MeshFilter>().sharedMesh;
            var b=mesh.bounds;b.Expand(2);mesh.bounds=b;
            models[i].gameObject.SetActive(false);
        }
    }
    static void Animal(ForestMesh m,int n){
        bool bird=n==1,deer=n==2;
        Color fur=bird?C(0x59b9e4):deer?C(0xd88554):Milk;
        float y=deer?.89f:bird?.56f:.52f;
        Vector3 head=Y*(y+(deer?.63f:bird?.4f:.45f))+Z*(deer?.57f:.37f);
        m.Oval(Y*y,new Vector3(.39f,.41f,deer?.69f:.54f),fur,1,16,10);
        m.Oval(Y*(y+.01f)+Z*.254f,new Vector3(.33f,.36f,.36f),Milk,1,12,9);
        if(deer)m.Tube(Y*y+Z*.33f,head,.26f,.2f,fur,13,1,false);
        m.Oval(head,new Vector3(.37f,.342f,.345f),fur,1,18,12);
        m.Oval(head+Z*.242f-Y*.106f,new Vector3(.217f,.161f,.206f),Milk,1,14,8);
        if(bird)m.Tube(head+Z*.33f,head+Z*.63f-Y*.055f,.117f,.001f,Honey,8,1,false);
        else m.Oval(head+Z*.442f-Y*.066f,new Vector3(.065f,.052f,.048f),Mahogany,1);
        for(int side=-1;side<=1;side+=2){
            var x=X*side;
            var eye=head+x*.178f+Z*.29f+Y*.024f;
            m.Oval(eye,new Vector3(.056f,.077f,.046f),Night,1);
            m.Oval(eye+Z*.043f+Y*.024f,Vector3.one*.018f,Milk,3);
            if(!bird){
                Vector3 ear=head+x*.151f+Y*.15f;
                var tip=ear+x*(deer?.42f:.235f)+Y*(deer?.26f:.84f+side*.065f)-Z*.095f;
                m.Tube(ear,Vector3.Lerp(ear,tip,.55f),.11f,.126f,fur,10,1,false);
                m.Tube(Vector3.Lerp(ear,tip,.55f),tip,.126f,.018f,fur,10,1,false);
                m.Tube(ear+Z*.124f,tip+Z*.034f,.074f,.012f,C(0xe78b8a),9,1,false);
                if(deer){
                    var antler=head+x*.16f+Y*.53f;
                    m.Tube(head+x*.12f,antler,.051f,.027f,Honey,7,1,false);
                    m.Tube(antler,antler+x*.14f+Y*.23f,.026f,.004f,Honey,7,1,false);
                    m.Tube(antler,antler-x*.045f+Y*.165f,.026f,.006f,Honey,7,1,false);
                    for(int i=0;i<4;i++)m.Oval(Y*(y+.195f)+x*.32f+Z*(.15f-.133f*i),Vector3.one*.04f,Milk,1);
                }
            }else{
                m.Oval(x*.321f+Y*y-Z*.065f,new Vector3(.152f,.25f,.452f),C(0x35649f),2);
                for(int k=0;k<3;k++)
                    m.Tube(x*(.1f+.038f*k)+Y*.5f-Z*.25f,x*(.13f+.1f*k)+Y*(.68f+k*.082f)-Z*(1.15f-.1f*k),.12f,.018f,fur,8,2,false);
            }
            for(int k=0;k<(bird?1:2);k++){
                Vector3 foot=x*.216f+Z*(bird?.06f:k==0?.265f:-.26f);
                m.Tube(foot-Y*.06f,foot+Y*y,bird?.026f:.082f,deer?.143f:.112f,bird?Honey:fur,9,1,false);
                m.Oval(foot+Y*.046f+Z*.05f,new Vector3(.11f,.095f,.17f),deer?Mahogany:bird?Honey:Milk,1);
            }
        }
        if(!bird)m.Oval(Y*y-Z*(deer?.652f:.52f),Vector3.one*.14f,Milk,2);
        m.Oval(Y*y+Z*.604f,Vector3.one*.076f,Flame,3);
    }
    static void Plant(ForestMesh m,int n){
        for(int j=0;j<13;j++){
            var d=Rad(j*2.4f);
            var s=Vector3.Cross(d,Y);
            float tall=m.Range(.56f,1.12f);
            Vector3 Curve(float t)=>Y*(Sin(t*2.12f)*tall*(n==1?1.24f:.57f))+d*t*(.7f+.28f*tall);
            for(int k=0;k<8;k++){
                float t=k*.125f;
                Vector3 Edge(float u,int sign)=>Curve(u)+s*(sign*Sin(PI*u)*(n==1?.021f:.136f))-Y*(.077f*Sin(PI*u));
                for(int a=-1;a<=1;a+=2){
                    var p=Curve(t);var q=Curve(t+.125f);
                    m.Quad(p,Edge(t,a),Edge(t+.125f,a),q,a==1?Jade:Stem,2);
                    if(n==1 && k>=2){
                        var tip=q+s*(a*.213f*Sin(PI*t))+d*.15f;
                        m.Quad(p,q,tip,Vector3.Lerp(p,tip,.55f)-Y*.049f,k>5?Jade:Stem,2);
                    }
                }
            }
        }
        for(int j=0;j<(n==2?1:5);j++){
            var d=Rad(j*2.4f);
            var high=Y*(1.61f-j*.153f)+d*(.085f+.098f*j);
            var blossom=n==0?high+d*.22f-Y*.19f:high;
            m.Tube(-Y*.15f,high,.048f,.023f,Stem,8,1,false);
            if(n==0)m.Tube(high,blossom,.024f,.017f,Stem,8,1,false);
            m.Oval(blossom,Vector3.one*(n==2?.185f:.102f),Flame,3);
            for(int k=0;k<(n==2?13:7);k++){
                var ray=Rad(k*2.4f);var cross=Vector3.Cross(ray,Y);
                var axis=n==0?-Y:Y;
                float size=n==2?(k%2==0?.49f:.39f):.186f;
                var mid=blossom+(ray*.68f+axis*.29f)*size;
                var tip=blossom+(ray*(n==0?.96f:1.15f)+axis*(n==0?1.29f:.83f))*size;
                m.Quad(blossom-axis*(size*.6f),mid-cross*(.41f*size),tip,mid+cross*(.41f*size),k%2==0?Milk:Honey,2);
            }
        }
    }
    static void Relic(ForestMesh m,int n){
        void Rod(Vector3 a,Vector3 b,float r,Color c,int k=1)=>m.Tube(a,b,r,r,c,9,k,false);
        if(n==2){
            m.Box(Y*.58f,new Vector3(1.14f,.1f,.95f),Mahogany,1,false);
            for(int s=-1;s<=1;s+=2){
                for(int i=-1;i<=1;i+=2){
                    var p=X*.46f*s+Z*.38f*i;
                    Rod(p-Y*.16f,p+Y*(i<0?1.62f:.57f),.059f,Mahogany);
                }
                Rod(X*.46f*s+Y*.24f-Z*.38f,X*.46f*s+Y*.24f+Z*.38f,.04f,Honey);
            }
            for(int i=-2;i<=2;i++)Rod(X*.154f*i-Z*.38f+Y*.55f,X*.154f*i-Z*.38f+Y*1.53f,.031f,Honey);
            m.Box(Y*1.53f-Z*.38f,new Vector3(1.08f,.18f,.13f),Mahogany,1,false);
            m.Oval(Y*.66f,new Vector3(.37f,.044f,.33f),Milk,1);
            m.Oval(Y*.72f,Vector3.one*.08f,Flame,3);
            return;
        }
        Rod(-X*.51f-Y*.22f,-X*.51f+Y*2.16f,.077f,Mahogany);
        Rod(Y*2-X*.69f,Y*2+X*.35f,.056f,Mahogany);
        Rod(-X*.51f+Y*1.54f,Y*2-X*.12f,.043f,Honey);
        Rod(Y*2,Y*1.61f,.019f,Honey);
        m.Tube(Y*1.53f,Y*1.75f,.48f,.063f,Honey,16,1,false);
        for(int j=0;j<8;j++){
            var off=Rad(Tau*j/8)*.32f;
            if(n==0)Rod(off+Y*.73f,off+Y*1.53f,.027f,Mahogany);
            else{
                var a=off+Y*1.27f;var b=off+Y*(.54f+.046f*j);
                Rod(a,off+Y*1.57f,.013f,Honey);
                Rod(a,b,.055f,j%2==0?Honey:Stem,2);
                m.Oval(b,.061f*Vector3.one,Milk,3);
            }
        }
        if(n==0)m.Tube(Y*.63f,Y*.75f,.24f,.42f,Honey,12,1,false);
        m.Oval(Y*1.1f,new Vector3(.26f,.412f,.26f)*(n==0?1:.48f),Flame,3);
    }

    // Sample the actual baked collision surface after all roots and structures
    // have loaded. Avoid the lake beds and leave room for the player's capsule.
    public static Vector3 Locate(Meadow world,int island,int i,Vector3[] used){
        bool cove=island==HiddenCove.Index;
        var center=cove?HiddenCove.Center:world.chart.islands[island].P;
        float radius=cove?HiddenCove.Size:world.chart.islands[island].s;
        var spawn=cove?HiddenCove.Spawn:world.chart.Home(island);
        float a=-PI*.5f+(i-1)*Tau/8+.16f*island;
        var aim=i==0?spawn+(island==0?X*8.9f+Z*.45f:Z*3.4f+X*5.8f):
            center+Rad(a)*(radius*(i%2==1?.69f:.442f));
        // A capsule fitting on the spot is not enough. Prefer a clearing
        // where a turn and a short glide work in several directions.
        float best=float.NegativeInfinity;
        Vector3 choice=aim;
        for(int n=0;n<380;n++){
            var q=aim+Rad(n*2.39996f)*(.85f*Sqrt(n));
            if(ShoreVisit.Margin(world.chart,q,island)>-4 || world.pools.At(q)!=null)continue;
            bool bad=false;
            for(int j=0;j<i;j++){
                var gap=q-used[j];
                if(gap.x*gap.x+gap.z*gap.z<100){bad=true;break;}
            }
            if(bad)continue;
            q.y=cove?HiddenCove.Floor(q):world.chart.islands[island].Floor(q);
            if(!Physics.Raycast(q+Y*1.55f,-Y,out var hit,4,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) ||
                hit.normal.y<.78f || Abs(hit.point.y-q.y)>1.11f)continue;
            q=hit.point;
            if(Physics.CheckCapsule(q+Y*.91f,q+Y*2,.74f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
            float score=0;
            for(int k=0;k<8;k++){
                var d=Rad(k*Tau/8);
                score+=IslandContact.Reach(q+Y*1.42f,d,6,.61f);
                score+=.55f*IslandContact.Reach(q+Y*1.58f,(d+Y*.22f).normalized,8,.25f);
            }
            score-=.11f*n+8*(1-hit.normal.y);
            if(score>best){choice=q;best=score;}
            // Even a completely open candidate cannot outscore this one.
            if(best>=8*(6+.55f*8)-.11f*(n+1))break;
        }
        if(float.IsNegativeInfinity(best))choice.y=IslandContact.Surface(aim,8);
        return choice;
    }
    // A small, non-colliding still life grows beside each healed witness.
    // Build a particular shore only once. Progress lives in the sea mask.
    Transform BuildReturn(int island){
        var m=new ForestMesh(8341+island);
        Color tint=C(RainBell.Pigment(island));
        void Twig(Vector3 a,Vector3 b,float w)=>m.Tube(a,b,w,.45f*w,Stem,7,1,false);
        void Paper(Vector3 p,float size){
            var a=X*size;var b=Z*size*.64f;
            m.Quad(p-a-b,p+a-b,p+a+b,p-a+b,Milk,1);
            m.Facet(p-a+b,p+a+b,p-b*.24f+Y*.052f,Honey,1);
            m.Oval(p+Y*.05f,new Vector3(.053f,.015f,.055f),tint,3);
        }
        void Hatch(Vector3 p,float size){
            m.Oval(p,Vector3.one*(.23f*size),Milk,1,12,8);
            m.Oval(p+Y*.2f*size,Vector3.one*(.19f*size),tint,1,12,8);
            for(int k=-1;k<=1;k+=2)
                m.Oval(p+new Vector3(k*.084f,.238f,.16f)*size,Vector3.one*(.024f*size),Night,1);
            m.Tube(p+(Y*.2f+Z*.15f)*size,p+(Y*.27f+Z*.32f)*size,.073f*size,.006f,Honey,8,1,false);
        }
        switch(island){
            case 0:
                Animal(m,0);
                m.Oval(Y*.18f+Z*.87f,Vector3.one*.14f,Flame,3);
                break;
            case 1:
                var seat=Y*.79f;
                Paper(seat,.38f);
                for(int k=0;k<4;k++){
                    var d=Rad(k*2.4f);
                    var tip=seat+Y*(.49f-.073f*k)+d*.19f;
                    Twig(seat,tip,.016f);
                    var side=Vector3.Cross(Y,d)*.074f;
                    m.Quad(tip,tip+d*.13f-side,tip+d*.31f+Y*.09f,tip+d*.13f+side,Jade,2);
                }
                break;
            case 2:
                m.Box(Y*.13f,new Vector3(1.38f,.11f,.82f),Mahogany,1,false);
                for(int k=-1;k<=1;k+=2){
                    var p=Y*.31f+X*(k*.34f);
                    m.Oval(p,new Vector3(.24f,.145f,.24f),Milk,1,16,7);
                    m.Oval(p+Y*.104f,new Vector3(.206f,.068f,.206f),Honey,3);
                    m.Hoop(p+Y*.11f,X,Z,.224f,.024f,tint,1,16);
                }
                break;
            case 3:
                for(int j=0;j<13;j++){
                    m.Hoop(Y*(.07f+.021f*j),X,Z,.37f+.019f*j,.043f,j%2==0?Honey:Mahogany,2,21);
                }
                for(int k=0;k<3;k++)Hatch(Rad(k*Tau/3)*.263f+Y*.327f,.78f);
                break;
            case 4:
                for(int k=-1;k<=1;k+=2){
                    var p=X*(.64f*k);
                    m.Tube(p,p+Y*1.35f,.024f,.024f,Mahogany,8,1,false);
                    for(int j=0;j<12;j++){
                        var a=p+Rad(j*Tau/12)*.53f+Y*.89f;
                        var b=p+Rad((j+1)*Tau/12)*.53f+Y*.89f;
                        m.Facet(p+Y*1.24f,a,b,j%2==0?Milk:k>0?tint:Honey,2);
                        m.Tube(a,p+Y*1.24f,.013f,.008f,Honey,6,1,false);
                    }
                }
                break;
            case 5:
                m.Tube(-X*1.24f+Y*.25f,X*1.01f+Y*.41f,.12f,.084f,Mahogany,9,1,false);
                for(int j=0;j<3;j++)Hatch(new Vector3(j*.58f-.68f,.56f+j*.051f,0),.81f+j*.08f);
                break;
            default:
                // A screen on only one side. Leave the open front of the seat free.
                for(int i=0;i<2;i++)Twig(Z*(i-.5f),Z*(i-.5f)+Y*2.32f,.063f);
                for(int j=0;j<15;j++){
                    var a=Y*(.38f+j*.13f);
                    var b=a+X*(.074f*Sin(j*2));
                    m.Quad(a-Z*.54f,b+Z*.54f,b+Z*.54f+Y*.106f,a-Z*.54f+Y*.106f,j%2==0?Jade:Stem,2);
                }
                m.Oval(Y*2.31f+Z*.48f,Vector3.one*.091f,tint,3);
                break;
        }
        var tr=m.Place("雨后 · "+RainLines.ReturnTitles[island],ink,Vector3.zero,false);
        props.SetFloat("_Ease",1);
        tr.GetComponent<Renderer>().SetPropertyBlock(props);
        return tr;
    }
    public void Bind(Meadow world,int i,RainStory story){
        if(i==Island)return;
        if(Island>=0 && returned[Island])returned[Island].gameObject.SetActive(false);
        Island=i;
        if(i>=0)Physics.SyncTransforms();
        for(int j=0;j<9;j++){
            models[j].gameObject.SetActive(i>=0);
            if(i<0)continue;
            Sites[j]=Locate(world,i,j,Sites);
            models[j].localScale=Vector3.one;
            bloom[j]=story.Restored(i,j)?1:0;
            models[j].SetPositionAndRotation(Sites[j],Quaternion.Euler(0,j==0 && i==0?-95:180-45*j-i*12,0));
        }
        if(i<0 || !story.Free(i))return;
        if(!returned[i])returned[i]=BuildReturn(i);
        var anchor=models[ShoreVisit.Heart(i)];
        var at=Heart;
        if(i!=1){
            float gap=i==6?.84f:i==4?1.51f:i==3?1.17f:1.02f;
            // Prefer the nearest level patch so the new props stay out of the path.
            float best=float.MaxValue;
            for(int n=0;n<(i==6?2:12);n++){
                var q=Heart+(i==6?anchor.right*(n==0?-1:1):Rad(n*Tau/12))*gap;
                if(world.pools.At(q)!=null || !Physics.Raycast(q+Y*1.5f,-Y,out var hit,3,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
                float cost=Abs(hit.point.y-Heart.y)+1-hit.normal.y;
                if(cost>=best || Physics.CheckSphere(hit.point+Y*.61f,.37f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
                best=cost;at=hit.point;
            }
            if(best==float.MaxValue)at=Heart+anchor.right*gap;
        }
        var tr=returned[i];
        tr.SetPositionAndRotation(at,anchor.rotation);
        tr.localScale=Vector3.one*(i==0?.54f:1);
        tr.gameObject.SetActive(true);
    }
    public int Nearest(RainStory story,Vector3 feet,float radius){
        int best=-1;
        if(Island<0 || Island!=story.Frontier)return best;
        float limit=radius*radius;
        for(int i=0;i<9;i++){
            float d=(Sites[i]-feet).sqrMagnitude;
            if(d>=limit || story.Restored(Island,i))continue;
            limit=d;best=i;
        }
        return best;
    }
    public void Animate(float t,float dt,RainStory story,ShoreVisit visit,Vector3 player){
        if(Island<0)return;
        ink.SetColor("_Tint",C(RainBell.Pigment(Island)));
        ink.SetFloat("_WindTime",t);
        for(int i=0;i<9;i++){
            float f=story.Restored(Island,i)?1:i==visit.Site?visit.Progress*.66f:0;
            bloom[i]=MoveTowards(bloom[i],f,dt*1.37f);
            props.SetFloat("_Ease",bloom[i]);
            skins[i].SetPropertyBlock(props);
            if(i%3==0){
                Vector3 dir=player-Sites[i];dir.y=0;
                if(dir.sqrMagnitude<32 && dir.sqrMagnitude>.01f)
                    models[i].rotation=Quaternion.Slerp(models[i].rotation,Quaternion.LookRotation(dir),dt*3);
                float h=i==3?.68f+.22f*Sin(t*3):.036f*(1+Sin(t*3.1f+i));
                Vector3 step=Vector3.zero;
                if(story.Free(Island)){
                    float u=Repeat(t*.18f+Island*.12f+i*.14f,1);
                    if(i==0){
                        float hop=Clamp01((u-.23f)*6);
                        h+=.32f*Sin(hop*PI);
                        if(Island==0 && returned[0] && dir.sqrMagnitude>9)
                            models[i].rotation=Quaternion.Slerp(models[i].rotation,
                                Quaternion.LookRotation((returned[0].position-Sites[0]).normalized),dt*2);
                    }else if(i==3){
                        step=Rad(t*.94f)*.76f;
                        h+=.56f+.41f*Sin(Tau*u);
                    }else if(dir.sqrMagnitude<25 && dir.sqrMagnitude>.01f){
                        var bow=Quaternion.LookRotation(dir.normalized)*Quaternion.Euler(13*Sin(u*PI),0,0);
                        models[i].rotation=Quaternion.Slerp(models[i].rotation,bow,dt*3);
                    }
                }
                models[i].position=Sites[i]+Y*(bloom[i]*h)+step;
            }
        }
    }
    public void Dispose(){
        foreach(var o in models){
            Object.Destroy(o.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(o.gameObject);
        }
        foreach(var tr in returned)if(tr){
            Object.Destroy(tr.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(tr.gameObject);
        }
        Object.Destroy(ink);
    }
}
