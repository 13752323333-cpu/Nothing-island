using UnityEngine;

// The camera, pool and the live skinned characters all belong to this page.
// IslandGame remains dormant until the last frame of the confirmation fade.
[DisallowMultipleComponent]
public sealed class TravelerEntrance : MonoBehaviour {
    const int Layer=24;
    const float Column=214,Pixels=215,Water=160,FadeTime=.36f;
    static readonly Color Ink=new Color(.046f,.14f,.15f);
    static readonly Color Pearl=new Color(.982f,.927f,.804f);
    static readonly Color Mist=new Color(.784f,.864f,.789f);
    static readonly Color Amber=new Color(.943f,.758f,.479f);
    static readonly Color Shadow=new Color(.01f,.074f,.076f,.66f);
    readonly Spirit[] cast=new Spirit[2];
    readonly float[] glow=new float[2];
    readonly float[] hover=new float[3];
    IslandGame owner;
    Camera lens;
    GameObject stage;
    Transform backdrop;
    Material glade;
    readonly TextMesh[] names=new TextMesh[2],captions=new TextMesh[2];
    TextMesh enter;
    int pressed=-1;
    Font textFont,titleFont;
    float clock,exit,press;
    bool confirming;
    public bool Male { get; private set; }
    public bool Confirming=>confirming;
    public event System.Action<bool> SelectionChanged;
    public event System.Action Confirmed;

    public static void Remember(bool male){
        if(PlayerPrefs.GetInt(TravelerRig.Preference,-1)==(male?1:0))return;
        PlayerPrefs.SetInt(TravelerRig.Preference,male?1:0);
        PlayerPrefs.Save();
    }

    internal void Show(IslandGame game){
        owner=game;
        Male=PlayerPrefs.GetInt(TravelerRig.Preference,0)==1;
        stage=new GameObject("Traveler clearing");
        lens=stage.AddComponent<Camera>();
        if(!FindAnyObjectByType<AudioListener>())stage.AddComponent<AudioListener>();
        lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=Ink;lens.cullingMask=1<<Layer;
        lens.orthographic=true;lens.nearClipPlane=.05f;lens.farClipPlane=12;
        lens.depth=12;lens.allowHDR=false;
        SilkFinish.Attach(stage);
        lens.transform.SetPositionAndRotation(new Vector3(0,0,-5),Quaternion.identity);
        var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(plane.GetComponent<Collider>());
        plane.name="Bellflower pool";plane.layer=Layer;
        backdrop=plane.transform;backdrop.SetParent(stage.transform,false);
        backdrop.localPosition=Vector3.forward*9;
        glade=new Material(Resources.Load<Shader>("TravelerDawn")){
            mainTexture=Resources.Load<Texture2D>("Travelers/Glade")};
        var art=plane.GetComponent<MeshRenderer>();
        art.sharedMaterial=glade;art.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<2;i++){
            var actor=cast[i]=new Spirit(i==1);
            actor.root.name=i==0?"铃兰":"花楸";
            actor.root.SetParent(stage.transform,false);
            foreach(var node in actor.root.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer=Layer;
            glow[i]=Male==(i==1)?1:0;
        }
        Typeset();
        Place(0);
    }

    public void Select(bool male){
        if(confirming || Male==male)return;
        Male=male;
        cast[male?1:0].Cue(male?SpiritGestures.Gesture.Wonder:SpiritGestures.Gesture.CatchLight);
        SelectionChanged?.Invoke(male);
    }

    public void Confirm(){
        if(confirming)return;
        confirming=true;
        Remember(Male);
        Confirmed?.Invoke();
    }

    static float Fit=>Mathf.Max(.01f,Mathf.Min(Screen.width/1000f,Screen.height/720f));
    // Layout units are centered on the screen, just like the backdrop shader.
    static Rect Box(float x,float y,float width,float height){
        float f=Fit;
        return new Rect(Mathf.Round(Screen.width*.5f+(x-width*.5f)*f),
            Mathf.Round(Screen.height*.5f+(y-height*.5f)*f),Mathf.Round(width*f),Mathf.Round(height*f));
    }
    static Rect Hit(int index)=>index==2?Box(0,Water+111,260,60):
        Box(index==0?-Column:Column,Water-178,Column*2-4,498);

    void Place(float dt){
        float w=Screen.width/Fit,h=Screen.height/Fit;
        lens.orthographicSize=h/(2*Pixels);
        backdrop.localScale=new Vector3(w/Pixels,h/Pixels,1);
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            float blend=glow[i]=Mathf.MoveTowards(glow[i],Male==(i==1)?1:0,dt*4.7f);
            float k=Mathf.SmoothStep(0,1,blend);
            var actor=cast[i];
            float size=.908f+.11f*k+.017f*hover[i];
            actor.root.localScale=Vector3.one*size;
            float y=(-Water+3*k+hover[i]*3)/Pixels;
            actor.Put(new Vector3(s*Column/Pixels,y,0),180+s*(13-7*k)+2*Mathf.Sin(clock*.79f+i),0,0,clock,y);
            var ink=Color.Lerp(Color.Lerp(Mist,Pearl,hover[i]),Amber,k);
            if(names[i].color!=ink)names[i].color=captions[i].color=ink;
        }
        enter.transform.localScale=Vector3.one*(1+.035f*hover[2]-.046f*press);
        glade.SetVector("_Layout",new Vector4(w,h,Column,Water));
        glade.SetVector("_Choice",new Vector4(glow[0],glow[1],hover[0],hover[1]));
        glade.SetVector("_Flow",new Vector4(clock,hover[2],press,confirming?1:0));
    }
    void Update(){
        if(!stage || Screen.height<=0 || Screen.width<=0)return;
        float dt=Mathf.Min(.075f,Time.unscaledDeltaTime);
        clock+=dt;
        if(!confirming){
            if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))Select(false);
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))Select(true);
            if(Input.GetKeyDown(KeyCode.Tab))Select(!Male);
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space))Confirm();
        }
        var pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
        Pointer(pointer,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),Application.isFocused,dt);
        Place(dt);
        if(!confirming)return;
        exit+=dt;
        if(exit<FadeTime)return;
        enabled=false;
        stage.SetActive(false);
        Destroy(this);
        owner.BeginJourney(Male);
    }
    void Pointer(Vector2 pointer,bool start,bool end,bool focused,float dt){
        int hit=-1;
        for(int i=0;i<3;i++){
            bool over=!confirming && focused && Hit(i).Contains(pointer);
            if(over)hit=i;
            hover[i]=Mathf.MoveTowards(hover[i],over?1:0,dt*7);
        }
        if(!focused)pressed=-1;
        if(start)pressed=hit;
        if(end){
            if(pressed==hit && hit>=0){
                if(hit==2)Confirm();else Select(hit==1);
            }
            pressed=-1;
        }
        bool down=confirming || (pressed==2 && hit==2);
        press=Mathf.MoveTowards(press,down?1:0,dt*10);
    }
    TextMesh Label(float x,float y,string value,int size,Color ink,bool title=false,bool shadow=true){
        TextMesh Line(float offset,Color color){
            var t=new GameObject(value){layer=Layer}.AddComponent<TextMesh>();
            t.transform.SetParent(stage.transform,false);
            t.transform.localPosition=new Vector3(x/Pixels,-(y+offset)/Pixels,1+offset*.1f);
            t.font=title?titleFont:textFont;
            t.fontSize=size*2;t.characterSize=5/Pixels;
            t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
            t.richText=false;t.color=color;t.text=value;
            var r=t.GetComponent<MeshRenderer>();
            r.sharedMaterial=t.font.material;
            r.sortingOrder=offset==0?2:1;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
        if(shadow)Line(1.4f,Shadow);
        return Line(0,ink);
    }
    void Typeset(){
        textFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"},40);
        titleFont=Font.CreateDynamicFontFromOSFont(new[]{"STZhongsong","Songti SC","SimSun","Microsoft YaHei","Noto Serif CJK SC","Arial"},68);
        Label(0,-306,"选 择 形 象",39,Pearl,true);
        for(int i=0;i<2;i++){
            float x=i==0?-Column:Column;
            names[i]=Label(x,Water+33,i==0?"铃 兰":"花 楸",26,Pearl,true);
            captions[i]=Label(x,Water+63,i==0?"M U G U E T":"R O W A N",12,Pearl);
        }
        enter=Label(0,Water+106.5f,"进 入 空 灵 岛",22,Ink,true,false);
        Label(0,Water+167,"←   →    切换形象           回车    确认",14,Mist);
    }
    void OnGUI(){
        if(!confirming)return;
        var shade=new Color(.021f,.078f,.096f,Mathf.SmoothStep(0,1,exit/(FadeTime*.77f)));
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,shade,0,0);
    }
    #if UNITY_EDITOR
    // Script recompilation restores Unity object references but drops the
    // pose drivers. Recreate just the page and keep the current selection.
    void OnEnable(){
        if(!Application.isPlaying || !stage || !owner || cast[0]!=null)return;
        var choice=Male;
        stage.SetActive(false);
        Release();
        Show(owner);
        Select(choice);
    }
    #endif
    void OnDestroy()=>Release();
    void Release(){
        if(stage)Destroy(stage);
        if(glade)Destroy(glade);
        IslandResources.FreeRuntimeFont(titleFont);titleFont=null;
        IslandResources.FreeRuntimeFont(textFont);textFont=null;
    }
}
