using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// One dynamic draw for the soot, the companion, illuminated waypoints and
// breaking wave. Centres are world-space. The shader makes camera-facing quads.
internal sealed class WindMotes : System.IDisposable {
    const int MaxCount=1080;
    static readonly int Track=Shader.PropertyToID("_WindTrack");
    static readonly int TrackAxis=Shader.PropertyToID("_WindTrackAxis");
    const float Tau=PI*2;
    readonly Mesh mesh;
    readonly Material mat;
    readonly GameObject root;
    readonly int[] ids=new int[6*MaxCount];
    readonly Vector3[] xyz=new Vector3[4*MaxCount];
    readonly Vector2[] corners=new Vector2[4*MaxCount],data=new Vector2[4*MaxCount];
    readonly Color32[] colors=new Color32[4*MaxCount];
    readonly Vector3[] line=new Vector3[23];
    readonly float[] rise=new float[23];
    readonly Color light=C(0xffdf82),pale=C(0xb4fff7),ash=C(0x271931);
    int count;
    float refresh;
    Vector3 last,goal,companion;
    static readonly Vector3 Y=Vector3.up;
    public WindMotes(){
        for(int i=0;i<MaxCount;i++){
            int k=i*4,f=i*6;
            corners[k]=new Vector2(-1,-1);corners[k+1]=new Vector2(1,-1);
            corners[k+2]=new Vector2(1,1);corners[k+3]=new Vector2(-1,1);
            ids[f]=ids[f+3]=k;ids[f+1]=k+1;ids[f+2]=ids[f+4]=k+2;ids[f+5]=k+3;
        }
        mat=new Material(Resources.Load<Shader>("WindMotes"));
        root=new GameObject("风 · 引路的光");
        mesh=new Mesh{name="潮雾、风痕与归来的光"};mesh.MarkDynamic();
        mesh.vertices=xyz;mesh.uv=corners;
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=root.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;
    }
    void Dot(Vector3 p,float size,Color color,float opacity=1,float kind=0){
        if(count==MaxCount || opacity<=0 || size<=0)return;
        color.a=Clamp01(opacity);
        var dataPoint=new Vector2(size,kind);
        int first=count++*4;
        for(int i=first;i<first+4;i++){
            xyz[i]=p;data[i]=dataPoint;colors[i]=color;
        }
    }
    void Smoke(ShoreKin kin,RainStory story,Vector3 player,float t,float fog,bool guide,Vector3 goal){
        for(int i=0;i<9;i++){
            if(story.Restored(kin.Island,i))continue;
            var at=kin.Sites[i];
            float range=(at-player).sqrMagnitude;
            if(range>58*58)continue;
            // Leave the silhouette legible through the ink. Distant sites
            // recede until the player turns toward them or comes close.
            bool focus=range<8*8 || (guide && (at-goal).sqrMagnitude<4);
            float weight=(focus?.9f:.49f)*(1-InverseLerp(30*30,58*58,range));
            int wisps=focus?10:5;
            for(int k=0;k<wisps;k++){
                float f=Repeat(k*.472f+t*.194f,1);
                var p=at+Rad(k*2.4f+f*2.74f)*(.95f+f*.24f)+Y*f*3.18f;
                Dot(p,.61f+f*.61f,ash,.57f*weight*Sin(f*PI),1);
                Dot(p,.054f+f*.048f,C(0xda6d92),weight*Sin(PI*f));
            }
        }
        for(int j=0;j<32;j++){
            float f=Repeat(t*.052f+j*.3182f,1);
            Vector3 q=player+Rad(j*2.4f)*(10+j*.82f)+Y*(1+Sin(j*5.2f)*2+f*3);
            Dot(q,3.7f+f*3,C(0x362044),fog*.27f*Sin(PI*f),1);
        }
    }
    void Thread(Vector3 from,Vector3 to,float t,Meadow world,bool surface,WalkRoute route){
        if(route!=null && route.Searching)return;
        bool guided=route!=null && route.For(to);
        var delta=(guided?route.Aim:to)-from;
        float distance=guided?route.Distance:delta.magnitude;
        if(distance<(guided?1.83f:4.1f))return;
        float length=Min(distance,34);
        var axis=delta.normalized;
        var side=Vector3.Cross(Y,axis).normalized;
        if(side.sqrMagnitude<.1f)side=Vector3.right;
        if(surface && axis.x*axis.x+axis.z*axis.z>.25f){
            Shader.SetGlobalVector(Track,new Vector4(from.x,from.z,t*.53f,guided?Min(delta.magnitude,length):length));
            Shader.SetGlobalVector(TrackAxis,new Vector4(axis.x,axis.z,side.x,side.z));
        }
        // Refresh ground clearance at walking intervals, never raycast each mote.
        bool sample=refresh<=t || (goal-to).sqrMagnitude>4 || (last-from).sqrMagnitude>1.56f;
        if(sample){refresh=t+.22f;last=from;goal=to;}
        for(int j=0;j<line.Length;j++){
            float u=j/22f,z=u*length,f=z/distance;
            float weight=SmoothStep(0,1,Min(z,distance-z)*.38f);
            var q=(guided?route.Sample(from,z):from+axis*z)+weight*(side*(Sin(z*.49f+t*.53f)*.51f+Sin(z*.91f)*.18f)+
                Y*(.21f+.36f*Sin(z*.77f-t*.93f)));
            if(sample){
                rise[j]=-500;
                if(surface && j>0 && f<.99f){
                    float ground=HiddenCove.Above(q)?HiddenCove.Floor(q):world.chart.Floor(q,out _);
                    if(ground> -80){
                        q.y=Max(q.y,ground+1);
                        var at=q;at.y=ground+1.1f;
                        rise[j]=Max(ground,IslandContact.Surface(at,1.2f))+.91f;
                    }
                }
            }
            q.y=Max(q.y,rise[j]);line[j]=q;
        }
        int total=CeilToInt(length*3);
        for(int k=0;k<total;k++){
            float u=Repeat((k+t*9.2f)/total,1);
            float v=u*22;int i=Min(21,(int)v);
            float w=k*2.41f+t;
            float fade=Min(1,(1-u)*6)*SmoothStep(0,1,(distance-u*length-.85f)*.63f);
            fade*=SmoothStep(0,1,(u*length-.61f)*.83f);
            var q=Vector3.Lerp(line[i],line[i+1],v-i);
            Dot(q,.132f+.094f*Sin(w*.34f+.7f),light,fade);
            Dot(q+(Y*Sin(w)+side*Cos(w))*(.1f+.14f*Sin(w*.4f)),.092f,pale,fade*.91f);
            if(k%13==0)Dot(q,.47f,light,fade*.38f);
        }
        if(distance<35){
            for(int i=0;i<15;i++){
                var q=to+Rad(t+i*2.4f)*.64f+Y*(.5f+.57f*Sin(t*.97f+i));
                Dot(q,.103f,pale,.73f);
            }
        }
    }
    void Wind(Vector3 from,Vector3 aim,float t,float dt,bool speaking,bool still){
        if((companion-aim).sqrMagnitude>64)companion=aim;
        companion=Vector3.Lerp(companion,aim,1-Exp(-dt*7));
        if(still)t=0;
        var w=companion+Y*(.194f*Sin(t*2.34f));
        for(int j=0;j<42;j++){
            float u=j/41f;
            Vector3 p=w+Rad(u*5+t*2.3f)*(.08f+u*.25f)-Y*(u*.41f)+u*(from-w)*.62f;
            Dot(p,.083f-.058f*u,j%2==0?pale:light,.79f*(1-u));
        }
        Dot(w,.48f,pale,speaking?.71f:.39f);
        Dot(w,.23f,Color.white);
        for(int s=-1;s<=1;s+=2)
            for(int i=1;i<11;i++){
                var side=Rad(t*.64f)*s;
                float a=i*.1f;
                Dot(w+a*(side*.31f+Y*(.1f+.16f*Sin(t*12)))+Y*Sin(a*PI)*.1f,.061f,pale,.81f);
            }
    }
    void Burst(Vector3 at,int island,float seconds,bool wide){
        int total=wide?301:76;
        float u=seconds/(wide?6:2.6f);
        if(u<0 || u>=1)return;
        for(int i=0;i<total;i++){
            float a=Tau*i*.618034f;
            float v=Repeat(i*.721f,1);
            float s=Clamp01((u-v*.18f)*1.24f);
            float r=(1-Pow(1-s,3))*(wide?4+v*23:.88f+v*3.66f);
            float h=s*(wide?6+17*Repeat(i*.143f,1):4.3f);
            var q=at+Rad(a+s*(wide?.76f:2.4f))*r+Y*(h+.65f+Sin(a*4)*s);
            Dot(q,(wide?.45f:.18f)*(.57f+v),i%3==0?light:C(RainBell.Pigment(island)),Sin(PI*s));
        }
        if(wide)Coda(at,island,u);
    }
    // Different memories are visible even with every caption switched off.
    void Coda(Vector3 at,int island,float u){
        var hue=C(RainBell.Pigment(island));
        for(int j=0;j<7;j++)for(int i=0;i<26;i++){
            float v=i/25f,a=j*Tau/7;
            float s=Clamp01(u*1.45f-v*.34f-j*.016f);
            float size=.31f;
            Vector3 q;
            switch(island){
                case 0: // The shelter opens like the two halves of the shell.
                    float angle=PI*(.04f+.92f*v);
                    q=Rad(a)*(Cos(angle)*(2+s*11))+Y*(Sin(angle)*(2+s*13));
                    break;
                case 1: // Seven strokes unroll in the air, the last one unfinished.
                    q=Rad(a)*(3+v*7+s*3)+Y*(1+9*s+Sin(13*v+a)*1.25f)+Rad(a+PI*.5f)*Cos(13*v);
                    break;
                case 2: // A lamp on every boat, heading away from the shore.
                    q=Rad(a)*(.64f+16*s)+Y*(.5f+.43f*Sin(s*Tau*2+a)+s*4);
                    q+=Rad(Tau*v*2)*.27f+Y*(.7f*v);
                    size=.41f;
                    break;
                case 3: // Loose petals settle on the surface, then drift apart.
                    q=Rad(a+s*3+v*2)*(2+v*7+s*5)+Y*((12+6*v)*(1-s)+Sin(a+9*v)*.48f);
                    hue=C(0xff97ba);
                    break;
                case 4: // A seed opens into a seven-petalled flower overhead.
                    q=(Rad(a)*Sin(PI*v)*8+Rad(a+PI*.5f)*Sin(Tau*v)*1.36f)*s+Y*(s*(10+Cos(Tau*v)*2));
                    break;
                case 5: // The whale's answering voice, in concentric ripples.
                    s=Clamp01(u*1.7f-j*.128f);
                    q=Rad(v*Tau)*(1+17*s)+Y*(1.68f+.44f*Sin(v*Tau*3+a)+s*4);
                    break;
                default: // All seven pigments reunite in the last updraft.
                    q=Rad(a+s*4.7f)*(3+Sin(s*PI)*8)+Y*(s*24);
                    hue=C(RainBell.Pigment(j));size=.46f;
                    break;
            }
            Dot(at+q,size,hue,Sin(PI*s));
        }
    }
    void Clash(InkDuel fight,Vector3 chest){
        var rose=C(0xff4258);
        for(int j=0;j<fight.Count;j++){
            var foe=fight.Foes[j];
            if(foe.Hearts<=0)continue;
            var q=foe.Position;
            if(foe.Flash>0)Dot(q,2.2f,light,foe.Flash*3);
            if(j==0 && fight.Protected){
                for(int k=0;k<48;k++){
                    float a=k*Tau/48+fight.Age;
                    Dot(q+Rad(a)*2.16f+Y*Sin(3*a+fight.Age),.31f,rose,.92f);
                }
            }
            if(!foe.Charging)continue;
            for(int k=0;k<20;k++){
                float a=k*Tau/20;
                Dot(foe.Lock+Rad(a)*(1.75f-.75f*foe.Warning),.162f,rose,.96f);
                Dot(Vector3.Lerp(q,foe.Lock,k/20f),.102f,rose,.69f);
            }
        }
        foreach(var bolt in fight.Sparks){
            if(bolt.Life<=0)continue;
            var c=bolt.Friendly?pale:rose;
            Dot(bolt.At,1.12f,c);
            for(int k=0;k<9;k++)
                Dot(bolt.At-bolt.Velocity.normalized*(k*.18f),.44f-k*.036f,c,1-k*.09f);
        }
        if(fight.Guard>0 || fight.Peace>0 || fight.Hurt>0){
            for(int j=0;j<87;j++){
                float y=j/43f-1;
                var n=Rad(2.4f*j+fight.Age*2.6f)*Sqrt(1-y*y)+Y*y;
                Dot(chest+n*(1.32f+fight.Peace*3),.185f,fight.Hurt>0?rose:fight.Guard>0?pale:light,.94f);
            }
        }
    }
    void TraceScene(ShoreKin kin,ShoreVisit scene,Vector3 player,float t){
        Vector3 p=kin.Sites[scene.Site];
        if(scene.Chapter==3){
            var flower=kin.Falling;
            for(int i=0;i<21;i++){
                var v=Rad(i*2.4f+t)*(.22f+.13f*Sin(i*1.6f));
                Dot(flower+v+Y*(v.sqrMagnitude+.23f*Sin(t*3+i)),.059f,C(0xffb297),.54f);
            }
            return;
        }
        for(int i=0;i<29;i++){
            float s=i/29f;
            float a=Tau*s;
            if(scene.Chapter==1){
                Dot(p+Y*(1.68f+.31f*Sin(6*a))+(s-.5f)*Vector3.right*2.17f,.135f,light,scene.Progress);
            }else if(scene.Chapter==5){
                float u=Repeat(t*1.04f,1);
                Dot(p+Rad(a)*(u*1.31f+.46f)+Y*(1.28f+.35f*scene.Beat),.132f,pale,1-u);
            }else if(scene.Choosing){
                Dot(p+Rad(a)*.94f+Y*.21f,.093f,light);
                Dot(p+Rad(.76f)*(.9f+s*2.8f)+Y*(.28f+.11f*Sin(a+t)),.105f,pale);
            }else if(scene.SteppingOut){
                float radius=scene.Reply?2.9f:scene.Chapter==2?8:6;
                Dot(p+Rad(a+t*.46f)*radius+Y*(.96f+.29f*Sin(a*3+t)),.21f,light);
            }else if(scene.ClosingEyes){
                Dot(Vector3.Lerp(p+Y,player+Y,s)+Y*Sin(a*.5f),.145f,pale,1-scene.Progress);
            }
        }
    }
    // The answering ripple begins at the hand that made the sound.
    // It remains legible even if both narration and audio are disabled.
    void Answer(Vector3 origin,Transform camera,float age,Color color){
        float u=Clamp01(age/1.6f);
        if(u>=1)return;
        for(int j=0;j<48;j++){
            float a=j*Tau/48;
            var ray=camera.right*Cos(a)+camera.up*Sin(a);
            Dot(origin+ray*(.18f+u*2.2f),.093f,color,1-u);
        }
    }
    void DoorLight(Vector3 door,Vector3 player,float t,int first){
        float reach=SmoothStep(0,1,t/1.46f);
        for(int j=0;j<7;j++){
            float u=Clamp01(1.6f*reach-j*.1f);
            var from=door+Rad(j*Tau/7)*(.26f+Sin(PI*u)*.62f);
            var to=player+Y*.27f;
            if(first==2)to=Vector3.Lerp(door-Y*.7f,to,(j+1)/7f);
            var at=Vector3.Lerp(from,to,u)+Y*(Sin(PI*u)*.68f);
            var col=Color.Lerp(C(RainBell.Pigment(j)),light,u);
            Dot(at,.48f,col,.5f);Dot(at,.16f,Color.white);
        }
    }
    // Each light travels to its shore, then climbs back out of the mist.
    // World space (including the western cove), never a screen-space map.
    void SevenShores(Chart chart,Vector3 tower,float t){
        var source=tower+Y*9;
        for(int j=0;j<7;j++){
            var basePoint=j==HiddenCove.Index?HiddenCove.Center:chart.islands[j].P;
            var color=C(RainBell.Pigment(j));
            var foot=basePoint+Y*36;
            float age=t-RainFinale.Beat(j);
            if(age<0)continue;
            float reach=RainFinale.Ease(age,0,1.19f);
            var side=Vector3.Cross(Y,foot-source).normalized;
            float fade=1-RainFinale.Ease(age,1.6f,4.6f)*.8f;
            for(int k=0;k<59;k++){
                float u=reach*k/58;
                var q=Vector3.Lerp(source,foot,u)
                    +Sin(u*PI)*(Y*(73+7*j)+side*(22+9*Sin(Tau*u+j)));
                Dot(q,8.8f+3*Cos(k*1.7f),color,fade*(.31f+.6f*k/58)*reach);
                if(k==58)Dot(q,34,Color.white,.86f*reach);
            }
            if(reach<1)continue;
            float ring=RainFinale.Ease(age,1.19f,2.74f);
            for(int k=0;k<41;k++){
                float u=k/41f;
                var q=foot+Rad(Tau*u)*(6+ring*53)+Y*(3+4*Sin(u*Tau*3+age));
                Dot(q,12,color,.9f-.55f*ring);
                var lift=foot+Y*(u*164*ring)+Rad(u*Tau*1.38f+t+j)*(7+9*u);
                Dot(lift,(1-u)*22+4,color,(1-u*.85f)*ring);
            }
            Dot(foot,65,color,.69f);
        }
        Dot(source,62,light,.78f);
    }
    void Skyfall(Meadow world,Vector3 p,Transform camera,float t,int ending,Spirit player){
        var tower=RainRitual.Bell(p);
        if(RainFinale.Overhead(t)){
            SevenShores(world.chart,RainRitual.Bell(Vector3.zero),t);
            return;
        }
        if(t<RainFinale.Wide){
            var striker=tower+Y*2.18f;
            for(int j=0;j<7;j++){
                float u=RainFinale.Ease(t,RainFinale.Bronze+j*.31f,3.84f+j*.31f);
                if(u<=0)continue;
                var color=C(RainBell.Pigment(j));
                for(int k=0;k<57;k++){
                    float f=u*k/56;
                    var q=striker+Rad(Tau*j/7+1.5f*f)*(1+f*f*18)+Y*(f*16+Sin(f*PI)*2);
                    Dot(q,.55f+.25f*Cos(3*k),color,.23f+.6f*f);
                }
            }
            float shock=RainFinale.Ease(t,RainFinale.Bronze,4.42f);
            for(int k=0;k<142;k++)Dot(striker+Rad(Tau*k/142)*(1+33*shock),1.22f,light,(1-shock)*Min(1,shock*18));
            return;
        }
        // Let one (or two) drops land in front of the open palm before
        // the surrounding shower. Keep the centre of the face clear.
        for(int j=0;j<ending;j++){
            var hand=player!=null?player.Palm(1-j)+Y*.045f:
                p+Y*1.22f+camera.right*(j==0?.39f:-.39f)-camera.forward*.18f;
            float hit=RainFinale.Drop+j*.38f;
            float u=RainFinale.Ease(t,hit-1.8f,hit);
            var q=hand+Y*(1-u)*2.1f;
            Color color=j==0?light:pale;
            float show=1-RainFinale.Ease(t,hit,hit+.36f);
            Dot(q,.29f,color,show);Dot(q,.074f,Color.white,show);
            if(t>=hit)Answer(hand,camera,t-hit,color);
        }
        float rain=RainFinale.Ease(t,RainFinale.Shower,18.93f)-RainFinale.Ease(t,20.6f,RainFinale.Duration);
        if(rain<=0)return;
        for(int k=0;k<428;k++){
            float u=Repeat(t*(.71f+.25f*Repeat(k*.62f,1))+k*.381966f,1);
            var q=p+Rad(k*2.4f)*(1.62f+Repeat(k*.417f,1)*8)+Y*(7-u*12)+camera.right*(.45f*u);
            Dot(q,.22f+.21f*Repeat(k*.37f,1),k%7==0?light:pale,.59f*Sin(PI*u)*rain,2);
        }
    }
    public void Draw(Meadow world,ShoreKin kin,RainStory story,Vector3 p,Transform camera,float t,float dt,
        float fog,bool guide,Vector3 destination,bool surface,bool speaking,Vector3 flare,int isle,float age,bool wide,
        ShoreVisit scene=null,InkDuel fight=null,RainRitual ritual=null,bool resting=false,float replyAge=10,Spirit player=null,WalkRoute route=null){
        count=0;
        if(fight!=null && fight.Active)Clash(fight,p+Y);
        else if(scene!=null && scene.Active && scene.Chapter>=0 && kin.Island>=0)TraceScene(kin,scene,p,t);
        if(kin.Island>=0 && fog>.001f)Smoke(kin,story,p,t,fog,guide,destination);
        bool home=ritual!=null && ritual.Stage==RainRitual.Act.Reply;
        bool key=ritual!=null && ritual.AtKey;
        bool finale=ritual!=null && ritual.Performing;
        bool above=finale && RainFinale.Overhead(ritual.PageAge);
        if(finale)Skyfall(world,p,camera,ritual.PageAge,story.Ending,player);
        else if(home)DoorLight(flare,p,ritual.LightAge,story.FirstLight);
        else if(age>=0 && isle>=0)Burst(flare,isle,age,wide);
        Shader.SetGlobalVector(Track,Vector4.zero);
        if(guide)Thread(p+Y*1.08f,destination,t,world,surface,route);
        if(!above && (!story.Healed || speaking || age>=0 || home || finale || resting || kin.Island>=0)){
            var at=p+Y*1.57f+camera.right*1.38f+camera.forward*.32f;
            var hand=p+Y*1.14f+camera.right*.42f+camera.forward*.32f;
            bool still=key && !ritual.KeyAnswered;
            if(finale){
                float local=ritual.PageAge;
                if(local<RainFinale.Wide){
                    var striker=RainRitual.Bell(p)+Y*2.18f;
                    at=Vector3.Lerp(hand,striker,RainFinale.Ease(local,0,1.19f));
                    at+=Y*(RainFinale.Ease(local,1.5f,5)*11);
                }else at=Vector3.Lerp(p+Y*2.62f-camera.right*.78f,hand,RainFinale.Ease(local,18.55f,20.24f));
            }else if(key){
                bool palm=ritual.WaitingForWind || (ritual.KeyAnswered && story.KeyReply==RainStory.Manner.Listen);
                if(player!=null)hand=player.Palm(1)+Y*.113f;
                at=Vector3.Lerp(p+Y*1.4f-camera.right*.714f-camera.forward*.19f,hand,
                    !palm?0:ritual.KeyAnswered?1:RainFinale.Ease(ritual.PageAge,0,1.14f));
                if(ritual.KeyAnswered)Answer(palm?hand:p+Y*1.24f,camera,ritual.PageAge,palm?pale:light);
                else if(ritual.KeyKnocks){
                    Answer(at,camera,ritual.PageAge,pale);
                    if(ritual.PageAge>=.92f)Answer(at,camera,ritual.PageAge-.92f,light);
                }
            }
            else if(ritual!=null && (ritual.Stage==RainRitual.Act.Listen || ritual.Stage==RainRitual.Act.Choice)){
                at=hand;still=true;
            }else if(ritual!=null && ritual.Visiting && kin.Island>=0){
                var site=kin.Heart;
                at=Vector3.Lerp(at,site+Y*1.4f,.68f);
                if(kin.Island==6){at=site+Y*1.07f;still=true;}
            }else if(resting){
                at=p+camera.right*.71f+Y*.57f;still=true;
            }else if(scene!=null && scene.Active && kin.Island>=0){
                // Hover a little farther away when a creature needs space.
                var site=kin.Sites[scene.Site];
                at=Vector3.Lerp(at,site+Y*1.53f,story.KeyReply==RainStory.Manner.Unknown?.29f:.58f);
                if(scene.ClosingEyes || scene.Choosing){at=hand;still=true;}
            }else if(guide && surface && (destination-p).sqrMagnitude>49){
                float lead=story.KeyReply==RainStory.Manner.Unknown?.23f:.78f;
                var onward=((route!=null && route.For(destination)?route.Aim:destination)-p).normalized;
                var scout=p+Y*1.61f+onward*(2.9f+Sin(t*1.63f))+.6f*camera.right;
                at=Vector3.Lerp(at,scout,lead*(.59f+.41f*Sin(t*.95f)));
            }
            if(replyAge<1.6f && kin.Island>=0){
                at=Vector3.Lerp(hand,at,RainFinale.Ease(replyAge,.26f,1.47f));
                Answer(at,camera,replyAge,pale);
            }
            Wind(p+Y*1.14f,at,t,dt,speaking,still);
        }
        mat.SetFloat("_WindTime",t);
        mesh.vertices=xyz;mesh.colors32=colors;mesh.uv2=data;
        mesh.SetIndices(ids,0,count*6,MeshTopology.Triangles,0,false);
        mesh.bounds=above?new Bounds(Y*151,Vector3.one*1400):new Bounds(p,Vector3.one*190);
    }
    internal void Show(bool value){if(root.activeSelf!=value)root.SetActive(value);}
    public void Dispose(){
        Shader.SetGlobalVector(Track,Vector4.zero);
        Object.Destroy(root);Object.Destroy(mesh);Object.Destroy(mat);
    }
}
