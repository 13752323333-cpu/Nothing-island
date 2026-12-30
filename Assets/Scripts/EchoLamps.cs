using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static EchoPassage;

internal sealed partial class EchoGrotto {
    static void Ring(ForestMesh m,Vector3 p,Vector3 u,Vector3 v,float width,Color c,int kind,int n=32){
        Vector3 At(int i)=>p+u*Cos(i*2*PI/n)+v*Sin(i*2*PI/n);
        for(int j=0;j<n;j++)m.Tube(At(j),At(j+1),width,width,c,5,kind,false);
    }
    MeshRenderer windGate;
    int windStage=-1;
    void WindGate(){
        // One non-solid pair of wings travels between halls. An open arc
        // and swept feathers keep it distinct from the numbered lamp faces.
        var ribbon=new ForestMesh(plan.seed+997,Detail.Distant);
        Color foam=C(0xa4ffeb);
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            Vector3 RimAt(float angle)=>WindRadius*(side*Cos(angle)+Y*Sin(angle));
            for(int j=0;j<20;j++){
                float a=(j-10)*.139f;
                float thickness=.023f+.042f*Cos(a);
                ribbon.Tube(RimAt(a),RimAt(a+.139f),thickness,thickness,foam,5,8,false);
            }
            for(int j=0;j<3;j++){
                var root=side*(WindRadius-.01f)+Y*(.24f-j*.23f);
                var tip=root+side*(1.24f-j*.23f)+Y*(.77f-j*.22f)+Z*(.34f+j*.04f);
                ribbon.Quill(root,tip,Y*.15f,-Z*.13f,j==0?Gilt:foam,8);
                ribbon.Tube(root,tip,.043f,.017f,Gilt,5,8,false);
            }
            for(int j=0;j<3;j++){
                var nose=Z*(.86f+j*1.1f)-Y*1.29f;
                ribbon.Quill(nose-side*.48f-Z*.46f,nose,(side-Z)*.062f,Y*.04f,foam,8);
            }
        }
        windGate=Place("借风 · 双羽",ribbon);
    }
    void Lamps(){
        WindGate();
        for(int i=0;i<Heart+1;i++){
            var m=new ForestMesh(plan.seed+611+i,Detail.Distant);
            var foot=plan.stones[i];
            bool end=i==Heart;
            float r=end?2.09f:1.27f;
            m.Tube(foot-Y*.57f,foot+Y*.24f,r,.91f*r,shale,12,0);
            m.Tube(foot+Y*.24f,foot+Y*.31f,.895f*r,.895f*r,Rim,24,6,false);
            m.Tube(foot+Y*.315f,foot+Y*.36f,.878f*r,.854f*r,rock,24,0,false);
            Ring(m,foot+Y*.369f,X*r*.75f,Z*r*.75f,.031f,light,5);
            m.Tube(foot+Y*.33f,foot+Y*.94f,r*.47f,r*.286f,shale,10,0);
            m.Tube(foot+Y*.87f,foot+Y*1.13f,r*.291f,r*.5f,Rim,10,6,false);
            m.Tube(foot+Y*1.13f,foot+Y*1.23f,r*.5f,r*.45f,Gilt,10,5,false);
            if(!end){
                int n=plan.Mark(i);
                var center=foot+Y*2.37f;
                // A dark enamel inset separates the count from a bright
                // waterfall. The seeds have faces on both sides of the dial.
                m.Tube(center-Z*.047f,center+Z*.047f,1.051f,1.051f,rock*.59f,24,9,false);
                Ring(m,center,X*1.08f,Y*1.08f,.078f,Rim,6);
                for(int s=-1;s<=1;s+=2){
                    var face=center+Z*(s*.067f);
                    Ring(m,face,X*.943f,Y*.943f,.022f,light,5,24);
                    for(int n0=-3;n0<=3;n0++){
                        float angle=n0*PI/12;
                        var ray=X*Sin(angle)+Y*Cos(angle);
                        var tangent=X*Cos(angle)-Y*Sin(angle);
                        m.Quill(face+ray*1.05f,face+ray*(n0==0?1.44f:1.26f),
                            tangent*.089f,Z*(.074f*s),n0==0?Gilt:Rim,6);
                    }
                }
                for(int j=-1;j<=1;j+=2){
                    var side=center+X*j*1.08f;
                    m.Tube(side-Y*.233f,side+X*.29f*j,.044f,.117f,Rim,6,6,false);
                    m.Tube(side+X*.29f*j,side+Y*.23f,.117f,.044f,Rim,6,6,false);
                }
                // Floating seeds are countable from either side. Glow and
                // colour support the silhouette rather than carrying the clue.
                for(int j=0;j<n;j++){
                    var at=center+X*((j-(n-1)*.5f)*.562f)+Y*((n==3 && j==1)?.21f:0);
                    float w=n==1?.327f:.208f;
                    for(int s=-1;s<=1;s+=2){
                        var face=at+Z*s*.126f;
                        m.Quill(face-Y*.43f,face+Y*.43f,X*w,Z*(s*.145f),Gilt,7);
                        haze.EchoHalo(face+Z*s*.178f,Gilt,.79f);
                    }
                }
                for(int j=0;j<8;j++){
                    var u=Rad(j*.785398f);
                    var start=foot+u*.68f+Y*.31f;
                    var edge=start+u*.232f+Y*.72f;
                    m.Quill(start,edge,Vector3.Cross(u,Y)*.24f,u*.194f,leaf,3);
                    m.Tube(start,edge,.045f,.017f,light,4,5,false);
                }
            }else{
                var center=foot+Y*2.42f;
                m.Tube(center-Y*1.15f,center,.023f,.62f,spark,8,5,false);
                m.Tube(center,center+Y*1.3f,.62f,.01f,light,8,7,false);
                Ring(m,center,X*3.36f,Y*3.36f,.073f,Rim,6,48);
                Ring(m,center,Z*3,Y*3,.064f,light,5,48);
                for(int j=0;j<corolla.Length;j++){
                    var petal=new ForestMesh(plan.seed+j+77,Detail.Distant);
                    float h=j%2==0?3:2.41f;
                    var tint=j%2==0?light:spark;
                    Vector3 RimPoint(int n,int side){
                        float u=n/9f;
                        return new Vector3(side*(.02f+Sin(PI*u)*.65f),u*h,.34f*Sin(PI*u)+.169f*Abs(side)+u*u*.33f);
                    }
                    for(int x=0;x<9;x++){
                        var a=RimPoint(x,0);var b=RimPoint(x+1,0);
                        for(int d=-1;d<=1;d+=2){
                            var c=RimPoint(x+1,d);var e=RimPoint(x,d);
                            petal.Quad(a,b,c,e,Color.Lerp(leaf,tint,x/8f),4);
                            petal.Tube(c,e,.026f,.026f,Rim,5,6,false);
                        }
                        petal.Tube(a,b,.034f,.031f,tint,5,4,false);
                    }
                    var pet=corolla[j]=Place("星蕊 · "+(j+1),petal).transform;
                    pet.localPosition=foot+Y*1.22f+Rad(j*PI/6)*.41f;
                }
                haze.EchoHalo(center,Gilt,3.51f);
            }
            beacons[i]=Place(end?"归泉花心":Stars(plan.Mark(i))+"灯",m,true);
        }
    }
    static readonly int Resonance=Shader.PropertyToID("_Resonance");
    float head=12;
    internal void Shadow(Vector3 local)=>stone.SetVector("_Glider",local);
    internal void Step(float time,float dt){
        if(windStage!=plan.Stage){
            windStage=plan.Stage;
            windGate.enabled=plan.HasWind;
            if(plan.HasWind)windGate.transform.localPosition=plan.WindEye;
        }
        float goal=plan.Stage==0?Depth(0)-10:plan.Stage>=Chambers?Depth(Chambers):Depth(plan.Stage)-10;
        head=MoveTowards(head,goal,dt*21);
        stone.SetFloat(TimeKey,time);air.SetFloat(TimeKey,time);
        stone.SetFloat(Flow,head);
        for(int i=0;i<=Heart;i++){
            int chamber=i/3;
            bool done=chamber<plan.Stage && plan.Answer(chamber)==i;
            float value=MoveTowards(charged[i],done?1:0,dt*1.06f);
            bool current=plan.Stage==chamber;
            charged[i]=value;
            state.SetFloat(Glow,value);state.SetFloat(Listen,current?1:0);
            beacons[i].SetPropertyBlock(state);
        }
        float bloom=SmoothStep(0,1,charged[Heart]);
        var response=new Vector4(charged[plan.Answer(0)],charged[plan.Answer(1)],charged[plan.Answer(2)],bloom);
        stone.SetVector(Resonance,response);
        air.SetVector(Resonance,response);
        for(int j=0;j<corolla.Length;j++){
            float opening=(j%2==0?13:23)+(50+j%2*4)*bloom;
            corolla[j].localRotation=Quaternion.Euler(0,90-30*j,0)*Quaternion.Euler(opening+1.8f*Sin(1.9f*time+j*1.7f),0,0);
        }
    }
}
