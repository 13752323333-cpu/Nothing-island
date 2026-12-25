using System;
using System.Net;
using UnityEngine;

public sealed class IslandGame : MonoBehaviour {
    static readonly string[] Names={"风栖原","听潮屿","日晷台","落樱汀","风信坡","金穗丘"};
    const string SaveKey="isle.lights.1";
    Camera view;
    Meadow meadow;
    Hare self,friend;
    readonly BreezeRoom room=new BreezeRoom();
    Vector3 p,velocity,other;
    float up,yaw,pitch=6,face,otherFace,clock,toastEnd,pulseTime=-9,zoom=7.65f;
    int mask,home,current;
    bool grounded,rest,menu,quiet,hidden,paired;
    byte calls,heard;
    string address="127.0.0.1",localAddress="",toast="";
    GUIStyle text,button,field;
    Texture2D panel;
    AudioSource bell,air;
    AudioClip chime;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init(){
        if(FindAnyObjectByType<IslandGame>()==null)new GameObject("空灵岛").AddComponent<IslandGame>();
    }
    void Awake(){
        if(!Resources.Load<TextAsset>("Meadow") || !Resources.Load<TextAsset>("Isles")){
            Debug.LogError("请先退出 Play 模式，选择 Kongling > Generate with Blender 生成模型。");
            enabled=false;return;
        }
        Application.runInBackground=true;
        Application.targetFrameRate=75;
        QualitySettings.antiAliasing=4;
        view=Camera.main;
        if(view==null){
            view=new GameObject("Breeze").AddComponent<Camera>();
            view.gameObject.tag="MainCamera";view.gameObject.AddComponent<AudioListener>();
        }
        view.clearFlags=CameraClearFlags.Skybox;view.nearClipPlane=.066f;view.farClipPlane=445;
        view.fieldOfView=58;
        meadow=new Meadow();self=new Hare(meadow);friend=new Hare(meadow,true);
        friend.root.gameObject.SetActive(false);
        mask=PlayerPrefs.GetInt(SaveKey,0)&262143;
        quiet=PlayerPrefs.GetInt("isle.quiet",0)!=0;
        Sound();Return(0);
    }
    void Sound(){
        bell=gameObject.AddComponent<AudioSource>();air=gameObject.AddComponent<AudioSource>();
        var rng=new System.Random(111);
        float[] a=new float[22050*5];float b=0;
        for(int i=0;i<a.Length;i++){
            b=.971f*b+.029f*((float)rng.NextDouble()*2-1);
            a[i]=b*Mathf.Sin(i*Mathf.PI/a.Length);
        }
        var wind=AudioClip.Create("Meadow air",a.Length,1,22050,false);wind.SetData(a,0);
        air.clip=wind;air.loop=true;air.Play();
        a=new float[44100];
        for(int i=0;i<a.Length;i++){
            float t=i/22050f;
            a[i]=Mathf.Min(t*72,1)*Mathf.Exp(-3.5f*t)*(.51f*Mathf.Sin(3028*t)+.13f*Mathf.Sin(8154*t)*Mathf.Exp(-5*t));
        }
        chime=AudioClip.Create("Wind bell",a.Length,1,22050,false);chime.SetData(a,0);
        var music=Resources.Load<AudioClip>("Breeze");
        if(music!=null){var bg=gameObject.AddComponent<AudioSource>();bg.loop=true;bg.clip=music;bg.volume=.38f;bg.Play();}
        AudioListener.volume=quiet?0:1;
    }
    void Ring(){bell.PlayOneShot(chime,.46f);pulseTime=Time.time;}
    void Say(string s){toast=s;toastEnd=Time.time+3;}
    void Return(int i){
        var a=meadow.chart.islands[i];home=current=i;
        p=a.P+Vector3.back*(i==0?13:a.s*.43f);p.y=a.Floor(p);
        yaw=face=0;pitch=6;velocity=Vector3.zero;up=0;rest=false;grounded=true;
    }
    void Save(int next){
        if(mask==next)return;
        mask=next;PlayerPrefs.SetInt(SaveKey,mask);PlayerPrefs.Save();Ring();
        Say(mask==262143?"风已吹遍六座岛，慢慢回家吧":"拾到一颗光种    "+Count()+" / 18");
    }
    int Count(){int n=0;for(int a=mask;a>0;a>>=1)n+=a&1;return n;}
    void Travel(float dt){
        if(Input.GetKeyDown(KeyCode.R))Return(home);
        if(Input.GetKeyDown(KeyCode.E)){Ring();unchecked{calls++;}}
        if(Input.GetKeyDown(KeyCode.F)&&grounded)rest=!rest;
        if(Input.GetMouseButton(1)||Input.GetMouseButton(0)){
            yaw+=Input.GetAxisRaw("Mouse X")*3.1f;
            pitch-=Input.GetAxisRaw("Mouse Y")*2.2f;
        }
        yaw=(yaw+Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*dt*91)%360;
        pitch=Mathf.Clamp(pitch+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*dt*60,-23,61);
        zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.64f,3.4f,13);
        float x=Axis(KeyCode.D,KeyCode.A),z=Axis(KeyCode.W,KeyCode.S);
        bool rise=Input.GetKey(KeyCode.Space),sink=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        Vector3 move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
        if(move.sqrMagnitude>.01f || rise)rest=false;
        if(rise&&grounded){grounded=false;up=6;}
        velocity=Vector3.MoveTowards(velocity,move*(grounded?6.1f:11.4f),dt*(grounded?29:17));
        if(move.sqrMagnitude>.01f)face=Mathf.LerpAngle(face,Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*12))%360;
        p+=velocity*dt;
        foreach(var a in meadow.chart.props){
            float r=a.n=="Mill"?2.42f:a.n=="Cherry"||a.n=="Maple"||a.n=="Laurel"?.43f:0;
            if(r==0 || p.y>a.y+(a.n=="Mill"?9:2.6f)*a.s)continue;
            Vector3 d=p-a.P;d.y=0;
            float limit=r*a.s+.31f;
            if(d.sqrMagnitude<limit*limit)p+=d.normalized*(limit-d.magnitude);
        }
        float floor=meadow.chart.Floor(p,out current);
        if(grounded && current<0)grounded=false;
        if(!grounded){
            up=Mathf.MoveTowards(up,rise?6.8f:sink?-9:-1.28f,dt*13);
            p.y=Mathf.Min(39,p.y+up*dt);
            if(p.y<=floor&&!rise){grounded=true;up=0;}
            if(p.y<floor)p.y=floor;
        }
        if(grounded){
            p.y=floor;
            if(home!=current&&current>=0){home=current;Say(Names[current]);Ring();}
        }
        if(p.y< -12 || Mathf.Abs(p.x)>124 || Mathf.Abs(p.z)>135){Return(home);Say("风送你回到了"+Names[home]);}
        for(int k=0;k<meadow.chart.seeds.Length;k++){
            if((mask&(1<<k))==0 && (p+Vector3.up-meadow.chart.seeds[k].P).sqrMagnitude<2.65f)Save(mask|(1<<k));
        }
    }
    int Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
    void Update() {
        float dt=Mathf.Min(Time.deltaTime,.06f);
        clock+=dt;
        if(Input.GetKeyDown(KeyCode.Escape))ToggleMenu();
        if(!menu){
            if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
            Travel(dt);
        }
        int mode=rest?2:grounded?0:1;
        room.Tick(new BreezeRoom.Pose{x=p.x,y=p.y,z=p.z,yaw=face,speed=velocity.magnitude,
            time=clock,seeds=mask,mode=(byte)mode,call=calls},Time.realtimeSinceStartupAsDouble);
        friend.root.gameObject.SetActive(room.Paired);
        if(room.Paired){
            var v=room.Friend;
            if(!room.Host)clock=v.time;
            float blend=paired?1-Mathf.Exp(-dt*17):1;
            other=Vector3.Lerp(other,new Vector3(v.x,v.y,v.z),blend);
            otherFace=Mathf.LerpAngle(otherFace,v.yaw,blend);
            friend.Put(other,otherFace,v.speed,v.mode,clock,meadow.chart.Floor(other,out _));
            Save(mask|v.seeds);
            if(paired&&heard!=v.call){Ring();Say("旅伴在向你问好");}
            if(!paired)Say("有一位旅伴来到了岛上");
            heard=v.call;
        }
        paired=room.Paired;
        self.Put(p,face,velocity.magnitude,mode,clock,meadow.chart.Floor(p,out _));
        var rot=Quaternion.Euler(pitch,yaw,0);
        var focus=p+Vector3.up*(rest?1.12f:1.88f);
        float distance=zoom+(grounded?0:1.47f);
        Vector3 eye=focus-rot*Vector3.forward*distance;
        foreach(var a in meadow.chart.props){
            if(a.n!="Mill"&&a.n!="Cherry"&&a.n!="Laurel"&&a.n!="Maple")continue;
            bool mill=a.n=="Mill";
            Vector3 ctr=a.P+Vector3.up*(mill?4.1f:4.35f)*a.s;
            float radius=(mill?3:2.95f)*a.s;
            Vector3 ray=eye-focus;
            float w=Vector3.Dot(ctr-focus,ray.normalized);
            if(w<1||w>ray.magnitude+radius)continue;
            float d=radius*radius-((focus+ray.normalized*w)-ctr).sqrMagnitude;
            if(d>0)eye=focus+ray.normalized*Mathf.Min(ray.magnitude,Mathf.Max(2.5f,w-Mathf.Sqrt(d)));
        }
        eye.y=Mathf.Max(eye.y,meadow.chart.Floor(eye,out _)+.45f);
        view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        meadow.Step(clock,view.transform,p,mask);
        air.volume=grounded?.116f:.32f;
    }
    void ToggleMenu(){
        menu=!menu;
        if(!menu)return;
        localAddress="";
        try{foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))if(BreezeRoom.Lan(ip)&&!IPAddress.IsLoopback(ip))localAddress+=ip+"  ";}catch(Exception){}
    }
    void Styles(){
        Font font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"},36);
        text=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
        button=new GUIStyle(GUI.skin.button){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter};
        field=new GUIStyle(GUI.skin.textField){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter};
        panel=new Texture2D(49,49,TextureFormat.RGBA32,false);
        for(int x=0;x<49;x++)for(int y=0;y<49;y++)
            panel.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(24.5f-Vector2.Distance(new Vector2(x,y),new Vector2(24,24)))));
        panel.Apply();
        var pattern=new GUIStyleState{background=panel,textColor=Color.white};
        button.normal=button.hover=button.active=pattern;
        button.border=new RectOffset(22,22,22,22);button.padding=new RectOffset(4,4,3,3);
    }
    void Box(Rect r,float opacity=.62f){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.053f,.162f,.219f,opacity),0,Mathf.Min(21,r.height*.5f));
    }
    void Label(Rect r,string s,int size=17,float alpha=1){
        text.fontSize=size;
        text.normal.textColor=new Color(.05f,.11f,.16f,alpha*.41f);
        GUI.Label(new Rect(r.x,r.y+1,r.width,r.height),s,text);
        text.normal.textColor=new Color(1,.991f,.925f,alpha);GUI.Label(r,s,text);
    }
    bool Action(Rect r,string s){
        GUI.backgroundColor=r.Contains(Event.current.mousePosition)?new Color(.89f,.58f,.31f):new Color(.18f,.49f,.53f);
        bool hit=GUI.Button(r,s,button);GUI.backgroundColor=Color.white;return hit;
    }
    void OnGUI(){
        if(text==null)Styles();
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        if(!hidden&&!menu){
            Box(new Rect(30,28,233,54));Label(new Rect(31,28,132,54),current<0?"云海":Names[current],23);
            Label(new Rect(160,28,96,54),Count()+"  /  18",18);
            Box(new Rect(w-240,28,210,48));Label(new Rect(w-240,28,210,48),room.Status+"    ·    Esc 菜单",16);
            if(Time.time<toastEnd){Box(new Rect(w/2-184,107,368,45));Label(new Rect(w/2-184,107,368,45),toast);}
            if(Time.time-pulseTime<1.1f){
                float dt=Time.time-pulseTime;
                Vector3 pt=view.WorldToScreenPoint(p+Vector3.up);
                float r=23+133*dt;
                GUI.DrawTexture(new Rect(pt.x/scale-r,h-pt.y/scale-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1,.94f,.61f,1-dt/1.1f),2,r);
            }
            if(Time.timeSinceLevelLoad<32||rest||Input.GetKey(KeyCode.Tab)){
                Box(new Rect(w/2-400,h-73,800,45),.51f);
                Label(new Rect(w/2-400,h-73,800,45),rest?"F  起身      ·      E  摇铃      ·      H  隐藏界面":
                "WASD  移动      鼠标拖动  环视      空格  上升      Shift  下降      E  摇铃      F  坐下      R  回岛",16);
            }
        }
        if(!menu)return;
        Box(new Rect(0,0,w,h),.28f);
        float a=w*.5f-280,b=h*.5f-276;
        Box(new Rect(a,b,560,552),.94f);
        Label(new Rect(a,b+22,560,48),"空  灵  岛",34);
        Label(new Rect(a,b+75,560,30),room.Status+"   ·   已收集 "+Count()+" 颗光种",17);
        Label(new Rect(a,b+122,560,31),"双人同行  /  同一局域网    ·    共同点亮光种",17);
        if(!room.Online){
            if(Action(new Rect(a+55,b+168,450,44),"创建双人房间"))room.Open(null,Time.realtimeSinceStartupAsDouble);
            address=GUI.TextField(new Rect(a+55,b+224,244,42),address,15,field);
            if(Action(new Rect(a+307,b+224,198,42),"加入房主 IP"))room.Open(address,Time.realtimeSinceStartupAsDouble);
        }else{
            Label(new Rect(a+12,b+161,536,52),room.Host?"本机地址  "+localAddress:"房主地址  "+address,16);
            if(Action(new Rect(a+55,b+224,450,42),"离开房间，回到单机"))room.Dispose();
        }
        Label(new Rect(a,b+286,560,28),"方向键或拖动鼠标环视    ·    滚轮调整距离",16);
        Label(new Rect(a,b+316,560,28),"按住空格飞起，松开滑翔，在光种旁自动拾取",16);
        Label(new Rect(a,b+346,560,28),"Tab  操作提示     H  隐藏界面     R  回到上座岛",16);
        if(Action(new Rect(a+55,b+400,216,45),quiet?"开启声音":"关闭声音")){
            quiet=!quiet;AudioListener.volume=quiet?0:1;PlayerPrefs.SetInt("isle.quiet",quiet?1:0);PlayerPrefs.Save();
        }
        if(Action(new Rect(a+289,b+400,216,45),"回到风栖原")){Return(0);menu=false;}
        if(Action(new Rect(a+55,b+461,450,51),"继续漫游"))menu=false;
    }
    void OnDestroy(){room.Dispose();}
}
