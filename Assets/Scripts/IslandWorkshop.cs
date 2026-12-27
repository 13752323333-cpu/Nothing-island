using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class IslandFolk {
    readonly Transform[] stalls=new Transform[7];
    static readonly int Shop=Shader.PropertyToID("_VillageWork");
    static readonly Color cedar=Dye(0x945736),bark=Dye(0x52372c),bronze=Dye(0xcc944a),
        silk=Dye(0xb8492d),ivory=Dye(0xf5dbac),slate=Dye(0x254143),jade=Dye(0x619683);

    // Huts, lanterns and the ferry already furnish the first and third stops.
    // Where work takes place outside, look for a dry shoulder away from the
    // visitor, the door, the nearest incident and the active walking line.
    // Pick the work surface at the same time as the worker. An inviting
    // stretch of path may have no space behind it for the stand or basket.
    static bool WorkSite(Meadow world,ShoreKin kin,int index,Vector3 foot,Vector3 facing,out Vector3 at){
        at=default;
        if(index==0 || index==2)return true;
        bool bench=index==1 || index==6;
        float clearance=bench?.934f:.665f;
        var home=index==6?HiddenCove.Spawn:world.chart.Home(index);
        var lane=world.trees.paths.Route(index);
        var grain=Quaternion.LookRotation(facing);
        // A basket or a tripod can sit closer to its owner than a workbench.
        float best=float.PositiveInfinity;
        for(int j=0;j<84;j++){
            float x=((bench?1.66f:1.49f)+.146f*(j/12))*(j%2==0?-1:1);
            float z=-.21f-.258f*((j%12)/2);
            var p=foot+grain*V(x,0,z);
            if(!Physics.Raycast(p+Y*1.73f,-Y,out var contact,3.25f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
            if(contact.collider.name!=(index==6?HiddenCove.Name:"Field"+index) || contact.normal.y<.95f)continue;
            p=contact.point;
            if(Abs(p.y-foot.y)>.55f || index==1 && WetPaper(world,p))continue;
            if(Horizontal(p,home)<9 || lane.Wear(p)>.29f || world.pools.At(p)!=null)continue;
            bool kept=true;
            foreach(var q in kin.Sites)if(Horizontal(q,p)<14.44f){kept=false;break;}
            if(!kept || Physics.CheckSphere(p+Y*(clearance+.137f),clearance,IslandContact.Obstacles,
                    QueryTriggerInteraction.Ignore))continue;
            float grade=0;
            for(int k=0;k<8;k++){
                var q=p+Rad(Tau*k/8)*(clearance*.83f);
                grade=Max(grade,Abs(IslandContact.Surface(q,1)-p.y));
            }
            if(grade>(bench?.292f:.176f))continue;
            float cost=Abs(x)+Abs(z)*.33f+grade*2.4f+(j%2==1?.11f:0);
            if(cost>=best)continue;
            best=cost;at=p;
        }
        return !float.IsInfinity(best);
    }
    Transform Station(Vector3 at){
        if(Index==0 || Index==2)return null;
        bool bench=Index==1 || Index==6;
        var grain=Actor.root.rotation;
        var m=new VillageMesh();
        var turn=grain*Quaternion.Euler(0,Index==1?-9:13,0);
        float height=Index==3?.71f:Index==4?1.072f:Index==5?1.52f:1.06f;
        if(bench)Bench(m,at,turn,Index==1);
        else if(Index==4)Forge(m);
        else if(Index==5)Spyglass(m,at,turn);
        else Posies(m);
        var tr=m.Place(null,Vector3.zero,"手边 · "+Names[Index],mat);
        tr.SetPositionAndRotation(at,turn);tr.gameObject.layer=IslandContact.MovingLayer;
        if(bench){
            var desk=tr.gameObject.AddComponent<BoxCollider>();
            desk.center=Y*.765f;desk.size=V(1.478f,.198f,.669f);
            var parcel=tr.gameObject.AddComponent<BoxCollider>();
            parcel.center=V(-.159f,.956f,0);parcel.size=V(.947f,.219f,.441f);
            for(int i=-1;i<=1;i+=2){
                var leg=tr.gameObject.AddComponent<BoxCollider>();
                leg.center=V(.567f*i,.255f,0);leg.size=V(.128f,.879f,.519f);
            }
        }else{
            var main=tr.gameObject.AddComponent<CapsuleCollider>();
            main.radius=Index==3?.394f:Index==4?.367f:.257f;
            main.height=height+.19f;
            main.center=Y*(height*.5f-.096f);
            if(Index==5){
                var tube=tr.gameObject.AddComponent<CapsuleCollider>();
                tube.direction=0;tube.center=Y*1.37f;tube.radius=.202f;tube.height=.976f;
            }
        }
        return tr;
    }

    static void Plank(VillageMesh m,Vector3 at,Vector3 size,Color color,int kind=Wood){
        // A flat core and a small bevel on both exposed edges.
        m.Surface(5,36,(u,t)=>{
            var d=Rad(Tau*u);
            float edge=1/Max(Abs(d.x),Abs(d.z));
            int row=RoundToInt(t*5);
            float f=row==0 || row==5?.001f:row==1 || row==4?.954f:1;
            float y=row<=1?-.5f:row==2?-.416f:row==3?.416f:.5f;
            return at+Vector3.Scale(d*(edge*f*.5f)+Y*y,size);
        },color,kind);
    }
    static void Bench(VillageMesh m,Vector3 at,Quaternion turn,bool letters){
        for(int i=-1;i<=1;i+=2){
            var side=X*(i*.567f);
            for(int j=-1;j<=1;j+=2){
                var foot=side+Z*(j*.216f);
                var point=at+turn*foot;
                float ground=Clamp(IslandContact.Surface(point,.884f)-point.y,-.32f,.32f);
                m.Rod(foot+Y*(ground-.14f),foot+Y*.759f,.068f,bark,Wood);
                m.Ring(foot+Y*(ground+.061f),X*.068f,Z*.068f,.009f,bronze);
                m.Egg(foot+Y*.712f+Z*(j*.069f),Vector3.one*.024f,bronze,Gold);
            }
            Plank(m,side+Y*.476f,V(.085f,.089f,.538f),cedar);
            Plank(m,Y*.697f+Z*(i*.239f),V(1.326f,.112f,.068f),bark);
        }
        Plank(m,Y*.467f,V(1.269f,.072f,.052f),bark);
        for(int i=-1;i<=1;i++)
            Plank(m,Y*.799f+Z*(i*.224f),V(1.492f,.09f,.219f),cedar*(1-.067f*i));
        if(letters){
            for(int i=0;i<4;i++){
                var book=V(-.39f+.014f*Sin(2*i),.874f+i*.066f,-.021f);
                Plank(m,book,V(.437f,.052f,.392f),ivory,Linen);
                Plank(m,book+Y*.029f,V(.449f,.012f,.401f),i%2==0?slate:silk,Felt);
                Plank(m,book-X*.211f,V(.035f,.068f,.396f),i%2==0?slate:silk,Felt);
                for(int j=0;j<5;j++)
                    m.Rod(book+V(-.228f,.031f,.066f*(j-2)),book+V(-.189f,.036f,.066f*(j-2)),.0051f,ivory,Linen,6);
            }
            for(int i=0;i<3;i++){
                var a=V(.271f,.902f,i*.127f-.112f);
                m.Rod(a-X*.22f,a+X*.22f,.053f,ivory,Linen,18);
                m.Rod(a-X*.227f,a+X*.227f,.023f,bark,Wood);
                m.Ring(a,Y*.054f,Z*.054f,.009f,silk,Silk);
            }
        }else{
            // Half-finished mortises, a plane and strips of curled cedar.
            for(int i=0;i<2;i++){
                var joint=V(-.134f,.914f,.061f-.171f*i);
                Plank(m,joint,V(.831f,.137f,.138f),i==0?bark:cedar);
                Plank(m,joint+X*.48f,V(.168f,.071f,.073f),ochreWood);
                m.Ring(joint-X*.314f,Y*.094f,Z*.094f,.011f,silk,Silk,14);
            }
            Plank(m,V(-.216f,1.032f,0),V(.317f,.093f,.153f),ochreWood);
            Plank(m,V(-.237f,1.099f,0),V(.043f,.108f,.103f),slate,Glaze);
            for(int i=0;i<7;i++){
                var chip=V(.527f+.098f*Sin(i*3),.873f,.183f*Cos(i*4));
                m.Sweep(t=>chip+V(.033f*Cos(t*9),.029f*Sin(t*9),.089f*t),t=>new Vector2(.012f,.003f),
                    Z,ivory,Wood,20,5);
            }
        }
    }
    static readonly Color ochreWood=Dye(0xc98750);
    static void Forge(VillageMesh m){
        m.Surface(7,29,(u,t)=>Rad(u*Tau)*(.359f-.07f*t+.019f*Sin(8*Tau*u))+Y*(t*.953f-.241f),
            bark,Wood);
        m.Egg(Y*.709f,V(.307f,.044f,.307f),ochreWood,Wood,26,9);
        m.Ring(Y*.581f,X*.314f,Z*.314f,.028f,slate,Glaze,33);
        var o=Y*.746f;
        m.Surface(19,31,(u,t)=>o+Y*(.327f*t)+Rad(Tau*u)*(.201f-.107f*t+.019f*Sin(PI*t*2)),bronze,Gold);
        foreach(float h in new[]{.019f,.047f,.193f,.297f})
            m.Ring(o+Y*h,X*(.207f-.32f*h),Z*(.207f-.32f*h),.012f,bark,Gold);
        m.Egg(o+Y*.319f,V(.103f,.041f,.102f),bronze,Gold);
        m.Ring(o+Y*.383f,X*.045f,Y*.064f,.013f,bronze);
        for(int s=-1;s<=1;s+=2)
            m.Rod(o+V(-.222f,.02f,0),o+V(-.282f,.049f,s*.27f),.014f,slate,Glaze);
    }
    static void Spyglass(VillageMesh m,Vector3 at,Quaternion turn){
        var pivot=Y*1.37f;
        for(int i=0;i<3;i++){
            var f=Rad(i*Tau/3+.193f)*.37f;
            var q=at+turn*f;
            float ground=Clamp(IslandContact.Surface(q,.91f)-q.y,-.264f,.264f);
            m.Rod(f+Y*(ground-.116f),pivot,.042f,bark,Wood);
            m.Rod(f+Y*(ground-.061f),Vector3.Lerp(f+Y*ground,pivot,.113f),.047f,bronze);
        }
        m.Ring(Y*.9f,X*.146f,Z*.146f,.021f,bronze);
        var axis=(X+Y*.36f).normalized;
        var across=Vector3.Cross(axis,Z);
        m.Rod(pivot-axis*.44f,pivot+axis*.184f,.108f,bronze,Gold,22);
        m.Rod(pivot-axis*.124f,pivot+axis*.451f,.152f,slate,Glaze,26);
        for(int j=0;j<7;j++){
            float r=j<2?.106f:.154f;
            m.Ring(pivot+axis*(j*.142f-.418f),Z*r,across*r,.013f,bronze,Gold,23);
        }
        m.Egg(pivot+axis*.443f,V(.036f,.146f,.146f),jade,Glaze,22,13,Quaternion.FromToRotation(X,axis));
    }
    static void Posies(VillageMesh m){
        m.Surface(9,29,(u,t)=>Rad(u*Tau)*(.213f+.127f*t)+Y*(.55f*t-.184f),cedar,Linen);
        for(int k=0;k<10;k++){
            float r=.254f+.0097f*k;
            m.Ring(Y*(.041f+.036f*k),X*r,Z*r,.015f,k%3==0?bark:ochreWood,Wood,26);
        }
        for(int i=0;i<18;i++){
            var d=Rad(i*2.4f);
            var top=d*(.123f+.238f*i/18)+Y*(.556f+.121f*Sin(i*3.94f));
            m.Curve(Y*.236f,Y*.497f,top,.009f,.007f,slate,Linen);
            m.Sweep(t=>Arc(Y*.293f,Y*.594f+d*.229f,Y*.49f+d*.476f,t),
                t=>new Vector2(.078f*(.01f+Sin(t*PI)),.009f),Vector3.Cross(Y,d),jade*.69f,Silk);
            for(int j=0;j<5;j++){
                var petal=Rad(Tau*j/5);
                m.Egg(top+petal*.037f,V(.039f,.034f,.036f),i%2==0?ivory:Dye(0xe78e89),Silk,9,6);
            }
            m.Egg(top+Y*.03f,V(.026f,.023f,.027f),bronze,Gold,11,7);
        }
    }
}
