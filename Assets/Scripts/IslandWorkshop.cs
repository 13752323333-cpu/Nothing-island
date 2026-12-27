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
        float height=Index==3?.827f:1.189f;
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
            if(Index==1){
                parcel.center=V(-.399f,.98f,-.021f);parcel.size=V(.471f,.267f,.399f);
                var writing=tr.gameObject.AddComponent<BoxCollider>();
                writing.center=V(.267f,.901f,.019f);writing.size=V(.476f,.113f,.439f);
            }else{
                parcel.center=V(-.102f,.91f,-.024f);parcel.size=V(.902f,.145f,.318f);
                var plane=tr.gameObject.AddComponent<BoxCollider>();
                plane.center=V(-.221f,1.054f,0);plane.size=V(.304f,.166f,.151f);
            }
            var shelf=tr.gameObject.AddComponent<BoxCollider>();
            shelf.center=Y*.576f;shelf.size=V(1.146f,.189f,.325f);
            for(int i=-1;i<=1;i+=2){
                var leg=tr.gameObject.AddComponent<BoxCollider>();
                leg.center=V(.567f*i,.255f,0);leg.size=V(.128f,.879f,.519f);
            }
        }else if(Index==5){
            for(int i=0;i<3;i++){
                var foot=LegEnd(at,turn,i);
                TubeStop(tr,"架脚",foot,fulcrum,.052f);
            }
            TubeStop(tr,"目镜",fulcrum-axis*.445f,fulcrum-axis*.139f,.106f);
            TubeStop(tr,"物镜",fulcrum-axis*.021f,fulcrum+axis*.346f,.167f);
        }else{
            var main=tr.gameObject.AddComponent<CapsuleCollider>();
            main.radius=Index==3?.394f:.367f;
            main.height=height+.19f;
            main.center=Y*(height*.5f-.096f);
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
        Rushes(m,at,turn,letters);
        LowerRack(m,letters);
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
            Binder(m);
            for(int i=0;i<4;i++){
                var book=V(-.39f+.014f*Sin(2*i),.874f+i*.066f,-.021f);
                Plank(m,book,V(.437f,.052f,.392f),ivory,Linen);
                Plank(m,book+Y*.029f,V(.449f,.012f,.401f),i%2==0?slate:silk,Felt);
                Plank(m,book-X*.211f,V(.035f,.068f,.396f),i%2==0?slate:silk,Felt);
                for(int j=0;j<5;j++)
                    m.Rod(book+V(-.228f,.031f,.066f*(j-2)),book+V(-.189f,.036f,.066f*(j-2)),.0051f,ivory,Linen,6);
            }
            for(int i=0;i<2;i++){
                var a=V(.271f,.902f,i*.127f-.112f);
                m.Rod(a-X*.22f,a+X*.22f,.053f,ivory,Linen,18);
                m.Rod(a-X*.227f,a+X*.227f,.023f,bark,Wood);
                m.Ring(a,Y*.054f,Z*.054f,.009f,silk,Silk);
            }
        }else{
            Joiner(m);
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
        m.Surface(14,51,(u,t)=>{
            var a=u*Tau;
            float cut=.019f*Sin(8*a)+.009f*Cos(13*a+.74f*t);
            return Rad(a+.081f*t)*(.364f-.067f*t+cut)+Y*(t*.953f-.241f);
        },bark,Wood,(u,t)=>bark*(.76f+.32f*t+.12f*Sin(11*Tau*u)));
        m.Egg(Y*.703f,V(.314f,.048f,.314f),ochreWood,Wood,36,12);
        m.Ring(Y*.581f,X*.314f,Z*.314f,.028f,slate,Glaze,33);
        for(int j=0;j<10;j++){
            var n=Rad(j*Tau/10);
            m.Egg(Y*.581f+n*.341f,Vector3.one*.011f,bronze,Gold,10,6);
        }
        for(int j=0;j<4;j++){
            float r=.193f+.028f*j;
            float y=.703f+.048f*Sqrt(1-r*r/(.314f*.314f));
            m.Ring(Y*y,X*r,Z*r,.0037f,cedar,Wood,33);
        }
        var o=Y*.738f;
        var patina=Dye(0x44665c);
        Vector3 Casting(float a,float t){
            float hammered=.0014f*Sin(14*a+9*t)*Sin(27*t);
            return o+Y*(.327f*t)+Rad(a)*(.201f-.107f*t+.019f*Sin(PI*t*2)+hammered);
        }
        m.Surface(30,58,(u,t)=>Casting(u*Tau,t),bronze,Gold,(u,t)=>{
            float soot=.31f*Hill(3.6f*(t-.75f))+.081f*Sin(Tau*(u*8+t));
            return Color.Lerp(bronze,patina,soot)*(.9f+.09f*Sin(u*Tau*13+t*24));
        });
        float Hill(float x)=>Exp(-x*x);
        foreach(float t in new[]{.031f,.099f,.189f,.695f,.91f})
            m.Line(u=>Casting(Tau*u,t),.009f,.009f,t==.189f?patina:bronze,Gold,37,7);
        m.Egg(o+Y*.319f,V(.103f,.041f,.102f),bronze,Gold);
        m.Ring(o+Y*.383f,X*.045f,Y*.064f,.013f,bronze);
        for(int j=0;j<12;j++){
            float a=j*Tau/12;
            var tooth=Casting(a,.576f);
            m.Egg(tooth,Vector3.one*.012f,patina,Glaze,11,7);
            m.Line(t=>Casting(a+t*Tau/12,.359f+.11f*Sin(t*PI)),.0042f,.0042f,ochreWood,Gold,11,6);
        }
        // Hong Jiu's spoiled first casting. The split widens at the lip.
        m.Line(t=>{
            float a=-.26f+.089f*Sin(t*14)+.029f*Sin(39*t);
            float band=t*.49f;
            float height=.002f+.009f*Max(Hill((band-.031f)*31),Max(Hill((band-.099f)*31),Hill((band-.189f)*31)));
            return Casting(a,band)+Rad(a)*height;
        },.0061f,.0011f,slate,Felt,36,6);
        for(int s=-1;s<=1;s+=2){
            var a=V(-.238f,.741f,.077f*s);
            m.Curve(a,a+V(.014f,.033f,-.117f*s),V(-.253f,.733f,-.129f*s),
                .009f,.013f,slate,Glaze,12);
            m.Ring(a+Z*(s*.031f),Z*.054f,X*.022f,.006f,bronze);
        }
    }
    static readonly Vector3 fulcrum=Y*1.37f,axis=(X+Y*.36f).normalized;
    static Vector3 LegEnd(Vector3 at,Quaternion turn,int side){
        var xz=Rad(side*Tau/3+.193f)*.37f;
        var q=at+turn*xz;
        var h=Clamp(IslandContact.Surface(q,.91f)-q.y,-.264f,.264f);
        return xz+Y*h;
    }
    static void TubeStop(Transform tr,string label,Vector3 start,Vector3 end,float radius){
        var arm=new GameObject(label).transform;
        arm.gameObject.layer=tr.gameObject.layer;
        arm.SetParent(tr,false);
        arm.localPosition=(start+end)*.5f;
        arm.localRotation=Quaternion.FromToRotation(Y,end-start);
        var solid=arm.gameObject.AddComponent<CapsuleCollider>();
        solid.radius=radius;
        solid.height=(end-start).magnitude+2*radius;
    }
    static void Spyglass(VillageMesh m,Vector3 at,Quaternion turn){
        for(int i=0;i<3;i++){
            var foot=LegEnd(at,turn,i);
            var dir=(fulcrum-foot).normalized;
            var side=Vector3.Cross(Y,dir).normalized;
            var up=Vector3.Cross(dir,side);
            m.Rod(foot-dir*.079f,fulcrum,.042f,bark,Wood);
            m.Rod(foot-dir*.064f,foot+dir*.147f,.048f,bronze);
            for(int j=0;j<3;j++){
                var joint=foot+dir*(.104f+j*.026f);
                m.Ring(joint,side*.048f,up*.048f,.005f,j==1?slate:bark,Felt,15);
            }
            m.Rod(Vector3.Lerp(foot,fulcrum,.59f),Y*.891f,.017f,bronze);
            m.Egg(Vector3.Lerp(foot,fulcrum,.59f),Vector3.one*.057f,bronze,Gold,14,8);
        }
        m.Ring(Y*.9f,X*.146f,Z*.146f,.021f,bronze);
        m.Rod(Y*.863f,Y*1.246f,.022f,slate,Glaze);
        m.Egg(Y*.899f,V(.072f,.029f,.072f),jade,Glaze,16,8);
        var pivot=fulcrum;
        var across=Vector3.Cross(axis,Z);
        m.Rod(pivot-axis*.44f,pivot+axis*.184f,.099f,bark,Wood,22);
        m.Rod(pivot-axis*.124f,pivot+axis*.451f,.149f,slate,Glaze,26);
        m.Rod(pivot-axis*.505f,pivot-axis*.396f,.057f,bronze,Gold,20);
        m.Rod(pivot-axis*.502f,pivot-axis*.444f,.065f,slate,Felt,20);
        m.Egg(pivot-axis*.501f,V(.012f,.063f,.063f),jade,Glaze,18,9,Quaternion.FromToRotation(X,axis));
        foreach(float v in new[]{-.435f,-.384f,-.184f,-.12f,-.08f,.187f,.365f,.416f,.452f}){
            float r=v<-.122f?.101f:.151f;
            m.Ring(pivot+axis*v,Z*r,across*r,.012f,bronze,Gold,25);
        }
        // A hinged yoke, focus knob and a graduated collar for declination.
        for(int j=0;j<22;j++){
            float a=Tau*j/22;
            var rim=pivot+(Z*Cos(a)+across*Sin(a))*.151f;
            m.Rod(rim+axis*.372f,rim+axis*(j%3==0?.404f:.391f),.0037f,bronze,Gold,6);
        }
        for(int s=-1;s<=1;s+=2){
            var hub=pivot+s*Z*.174f;
            m.Rod(Y*1.155f,hub,.026f,bronze);
            m.Rod(hub-s*Z*.043f,hub+s*Z*.025f,.054f,bronze);
            m.Egg(hub+s*Z*.026f,V(.038f,.038f,.016f),jade,Glaze,16,9);
        }
        var glass=Quaternion.FromToRotation(X,axis);
        m.Egg(pivot+axis*.442f,V(.029f,.148f,.148f),Dye(0x315d69),Glaze,25,14,glass);
        m.Egg(pivot+axis*.469f-across*.068f-Z*.043f,V(.005f,.023f,.043f),jade,Glaze,15,8,glass);
    }

    static void Posies(VillageMesh m){
        var darkLeaf=Dye(0x35665a);
        var honey=Dye(0xd8a741);
        m.Surface(9,36,(u,t)=>Rad(u*Tau)*(.213f+.127f*t)+Y*(.55f*t-.184f),cedar,Linen);
        for(int k=0;k<12;k++){
            float r=.254f+.0084f*k;
            m.Line(u=>Rad(u*Tau)*(r+.0058f*Sin(16*Tau*u+PI*k))+Y*(.031f+.03f*k),
                .014f,.014f,k%4==0?cedar:ochreWood,Wood,68,6);
        }
        for(int k=0;k<32;k++){
            var n=Rad(Tau*k/32);
            m.Line(t=>n*(.253f+.102f*t+.008f*Cos(11*PI*t+k*PI))+Y*(.028f+.331f*t),
                .0081f,.013f,bark,Wood,22,5);
        }
        m.Egg(Y*.341f,V(.331f,.048f,.334f),darkLeaf,Felt,22,8);
        m.Ring(Y*.361f,X*.351f,Z*.351f,.023f,cedar,Wood,36);
        m.Ring(Y*.291f,X*.349f,Z*.349f,.018f,silk,Silk,36);
        for(int j=-1;j<=1;j+=2){
            var bow=V(0,.298f,.363f);
            m.Line(t=>bow+V(j*.108f*Sin(PI*t),.036f*Sin(Tau*t)+.026f*Sin(PI*t),.014f*Sin(PI*t)),
                .012f,.014f,silk,Silk,19,7);
            m.Curve(bow,bow+V(j*.043f,-.076f,.023f),bow+V(j*.052f,-.156f+j*.046f,-.027f),
                .012f,.017f,silk,Silk);
        }
        m.Egg(V(0,.289f,.379f),Vector3.one*.027f,bronze,Gold,12,8);
        // Two high loops and a wrapped handhold clear the flower heads.
        for(int j=-1;j<=1;j+=2)
            m.Line(t=>V(.348f*Cos(PI*t),.334f+.455f*Sin(PI*t),-.083f*Sin(PI*t)+j*.014f),
                .013f,.015f,cedar,Wood,30,7);
        m.Rod(V(-.104f,.787f,-.082f),V(.104f,.787f,-.082f),.034f,bark,Wood,13);
        for(int j=-4;j<=4;j++)
            m.Ring(V(.022f*j,.787f,-.082f),Y*.035f,Z*.035f,.0057f,j%3==0?silk:ochreWood,Linen,14);
        for(int i=0;i<16;i++){
            float a=i*2.4f;
            var d=Rad(a);
            var side=Vector3.Cross(Y,d);
            var top=d*(.043f+.241f*Sqrt(i/16f))+Y*(.655f-.129f*i/16+.049f*Sin(i*3.94f));
            m.Curve(Y*.316f,Y*.477f,top,.008f,.005f,darkLeaf,Linen);
            var center=Y*.384f+d*.105f;
            var tip=d*(.389f+.031f*Cos(7*i))+Y*(.405f+.074f*Cos(11*i));
            Vector3 Leaf(float u,float t){
                float f=u*2-1;
                var q=Arc(center,Y*.579f+d*.26f,tip,t);
                return q+(side*(.06f*f)+Y*.022f*Abs(f))*Sin(PI*t);
            }
            m.Surface(10,6,Leaf,jade,Silk,(u,t)=>Color.Lerp(darkLeaf,jade,(.3f+.27f*Cos(7*i))+.17f*t),false);
            m.Line(t=>Leaf(.5f,t)+Y*.003f,.004f,.001f,jade,Linen,10,5);
            var shade=i%3==0?ivory:i%3==1?Dye(0xe78e89):Dye(0xce6259);
            var turn=Quaternion.FromToRotation(Y,(Y+.93f*d).normalized);
            for(int j=0;j<5;j++){
                var axis=turn*Rad(a+j*Tau/5);
                var across=Vector3.Cross(turn*Y,axis);
                Vector3 Petal(float u,float t){
                    float f=2*u-1;
                    float span=.033f*Sin(PI*Pow(t,1.36f));
                    return top+axis*(.073f*t)+across*(span*f)+turn*Y*(.033f*t*t+.009f*Abs(f)*t);
                }
                m.Surface(6,5,Petal,shade,Silk,(u,t)=>Color.Lerp(ochreWood,shade,.35f+.65f*t),false);
            }
            m.Egg(top+turn*Y*.011f,V(.022f,.014f,.022f),honey,Gold,11,7,turn);
        }
    }
}
