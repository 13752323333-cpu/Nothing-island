using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;
using static UnityEngine.Vector3;
using Effects=IslandOptics.Effects;

// -batchmode -quit -executeMethod IslandOpticsReview.Run -lensProof scout
// No player state, OS input, editor scene save, or picture encoding in timings.
public static class IslandOpticsReview {
    static string Arg(string key,string fallback){
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,key);
        return i<0 || i+1>=args.Length?fallback:args[i+1];
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use an isolated batch project.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var proof=Arg("-lensProof","scout");
        int w=int.Parse(Arg("-lensWidth","1280")),h=w*9/16;
        if(w<640||w>3840||w%16!=0)throw new ArgumentOutOfRangeException("lensWidth");
        var path=Path.GetFullPath("Build/Optics/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(path);
        var before=RenderTexture.active;
        bool asyncShaders=ShaderUtil.allowAsyncCompilation;
        int aa=int.Parse(Arg("-lensAA","4"));
        if(aa!=1 && aa!=2 && aa!=4)throw new ArgumentOutOfRangeException("lensAA");
        var oldQuality=QualitySettings.GetQualityLevel();var oldAA=QualitySettings.antiAliasing;
        int quality=int.Parse(Arg("-lensQuality",oldQuality.ToString()));
        bool sweep=Arg("-lensMotion","0")=="1";
        bool check=Arg("-lensCheck","0")=="1";
        if(quality<0 || quality>=QualitySettings.names.Length)throw new ArgumentOutOfRangeException("lensQuality");
        var target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){antiAliasing=aa};
        var frame=new Texture2D(w,h,TextureFormat.RGB24,false);
        var sync=new Texture2D(1,1,TextureFormat.RGBA32,false);
        var randomState=UnityEngine.Random.state;
        var log=new List<string>();
        void Record(string msg){log.Add(msg);Debug.Log("[Optics] "+msg);}
        Record("Folder "+path);
        try{
            if(quality!=oldQuality)QualitySettings.SetQualityLevel(quality);
            QualitySettings.antiAliasing=aa==1?0:aa;
            Record(Application.unityVersion+" | "+SystemInfo.graphicsDeviceName+" | "+SystemInfo.graphicsDeviceType+
            " | "+w+"x"+h+" | "+QualitySettings.names[QualitySettings.GetQualityLevel()]+" | "+QualitySettings.activeColorSpace+
                " | "+(GraphicsSettings.currentRenderPipeline?GraphicsSettings.currentRenderPipeline.name:"Built-in")+" | "+proof+
                " | MSAA "+aa+" | motion "+sweep+" | forcePonds "+(Arg("-lensContinuous","1")=="1"));
            ShaderUtil.allowAsyncCompilation=false;
            UnityEngine.Random.InitState(7121);
            var meadow=new Meadow();
            var cam=new GameObject("Meadow benchmark").AddComponent<Camera>();
            cam.enabled=false;cam.aspect=(float)w/h;cam.nearClipPlane=.066f;cam.farClipPlane=1160;
            cam.clearFlags=CameraClearFlags.Skybox;cam.targetTexture=target;
            var tr=cam.transform;
            var clouds=cam.gameObject.AddComponent<CloudSea>();clouds.enabled=false;
            var self=new Spirit(meadow);var friend=new Spirit(meadow,true);
            friend.root.gameObject.SetActive(false);
            self.SetAppearance(true);self.SetAppearance(false);
            using var mirrors=new IslandMirror(meadow,cam,self,friend);
            var glass=cam.GetComponent<IslandOptics>();
            mirrors.Continuous=Arg("-lensContinuous","1")=="1";
            var timings=new List<string>{"scene,mode,round,frames,ms_per_frame"};
            int series=int.Parse(Arg("-lensRounds","8")),frames=int.Parse(Arg("-lensFrames","16"));
            if(series<0 || frames<1)throw new ArgumentException("Expected non-negative rounds and positive frames.");
            string only=Arg("-lensOnly",proof=="suite"?
                "grove,canopy1,canopy3,canopy8,belt,stone,isle1,isle2,arch,valley,flight,eyes,rowan,talk,talkclose,orbit,duel":"");
            int Stage(string name){
                if(proof=="suite")return name switch{
                    "roots" or "fern" or "grove"=>1,
                    "belt" or "boot" or "boots" or "stone" or "slate" or "maker" or "door"=>2,
                    "valley" or "flight" or "clouds" or "vista" or "hills" or "meadow" or "village"=>4,
                    "eyes" or "rowan" or "duel" or "rear" or "orbit" or "talk" or "talkclose"=>5,
                    _=>name.StartsWith("canopy")?1:3
                };
                return proof=="scout"?0:proof=="all"?6:int.Parse(proof);
            }
            using var skin=new LumenShots.PosePreview(self.root);
            var skins=self.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            const float t=11.72f,dt=1f/60;
            var anchor=meadow.chart.Home(0)+right*3.41f;
            anchor.y=meadow.chart.Floor(anchor,out _);
            void Sync(){
                RenderTexture.active=target;
                sync.ReadPixels(new Rect(0,0,1,1),0,0,false);
                RenderTexture.active=before;
            }
            void Shot(string name,int island,Vector3 feet,Vector3 eye,Vector3 at,float fov=52,bool hero=true,float yaw=0,Vector3? speaker=null){
                if(only!="" && Array.IndexOf(only.Split(','),name)<0)return;
                self.SetAppearance(name=="rowan");
                self.root.gameObject.SetActive(hero);
                mirrors.Compose(name!="duel",speaker);
                self.Put(feet,yaw,0,0,t,feet.y);
                skin.Sample();
                Vector3 eyes=speaker??feet;
                if(hero){
                    var pose=skin.Display(Array.Find(skins,s=>s.name=="Iris" && s.gameObject.activeInHierarchy));
                    pose.sharedMesh.RecalculateBounds();
                    eyes=pose.transform.TransformPoint(pose.sharedMesh.bounds.center);
                }
                if(name=="eyes" || name=="rowan" || name=="duel"){eye=eyes+new Vector3(.49f,.032f,1.09f);at=eyes+new Vector3(.094f,-.121f,0);}
                if(name=="orbit" || name=="rear"){
                    at=feet+up*1.54f;
                    eye=at+new Vector3(1.37f,.42f,name=="rear"?-2.96f:2.96f).normalized*3.4f;
                }
                tr.position=eye;tr.LookAt(at);cam.fieldOfView=fov;
                for(int i=0;i<3;i++){
                    meadow.wake.Tick(t,dt,feet,false,zero);
                    meadow.Step(t,tr,feet,262143,island);
                }
                clouds.SetHeight(eye.y,t);
                void Draw(int tick=-1){
                    float time=t;
                    if(sweep && tick>=0){
                        float f=(float)tick/Mathf.Max(1,frames-1);
                        time+=tick*dt;
                        tr.position=eye+right*(.48f*Mathf.Sin(f*Mathf.PI*2));tr.LookAt(at);
                        meadow.wake.Tick(time,dt,feet,false,zero);
                        meadow.Step(time,tr,feet,262143,island);
                        clouds.SetHeight(eye.y,time);
                    }
                    mirrors.Step(island,feet,yaw,0,0,time,dt);
                    cam.Render();
                }
                void Save(string file){
                    RenderTexture.active=target;
                    frame.ReadPixels(new Rect(0,0,w,h),0,0,false);
                    RenderTexture.active=before;
                    File.WriteAllBytes(Path.Combine(path,file+".png"),frame.EncodeToPNG());
                }
                Record(name+" cam="+eye+" aim="+at+" iris="+eyes+" key="+Shader.GetGlobalVector("_GroveDir"));
                int feature=Stage(name);
                int off=feature==6?0:(1<<Mathf.Max(0,feature-1))-1,on=(1<<Mathf.Min(5,feature))-1;
                void Switch(bool after){
                    glass.Features=(Effects)(after?on:off);
                    if(sweep){tr.position=eye;tr.LookAt(at);}
                    int settle=after && feature>=5?11:2;
                    for(int j=0;j<settle;j++)Draw();
                    Sync();
                }
                var priorShadow=RenderSettings.sun?RenderSettings.sun.shadows:LightShadows.None;
                var priorCull=GL.invertCulling;
                Switch(false);Save(name+"-off");
                Switch(true);Save(name+"-on");
                if(check && (GL.invertCulling!=priorCull || (RenderSettings.sun && RenderSettings.sun.shadows!=priorShadow)))
                    throw new Exception("Capture leaked culling or shadows in "+name);
                if(check && quality<2 && glass.SunSamples)throw new Exception("Sun pass on low quality");
                if(check && feature==1 && name=="grove" && quality>=2 && !glass.SunSamples)
                    throw new Exception("Sun pass missing");
                if(glass.SunSamples){
                    var field=glass.SunSamples;
                    var samples=new Texture2D(field.width,field.height,TextureFormat.RGBAFloat,false,true);
                    RenderTexture.active=field;
                    samples.ReadPixels(new Rect(0,0,field.width,field.height),0,0,false);
                    RenderTexture.active=before;
                    float total=0,max=0,z=0;
                    foreach(var s in samples.GetPixels()){total+=s.r;max=Mathf.Max(max,s.r);z+=Mathf.Min(s.g,45);}
                    int count=field.width*field.height;
                    Record("Sun "+name+" weight "+Shader.GetGlobalFloat("_SunPath").ToString("F3")+" scatter avg "+(total/count).ToString("F4")+" max "+max.ToString("F3")+" depth "+(z/count).ToString("F2"));
                    if(Arg("-lensDebug","0")=="1"){
                        var debug=new Texture2D(field.width,field.height,TextureFormat.RGB24,false,true);
                        var data=samples.GetPixels();
                        for(int k=0;k<data.Length;k++)data[k]=new Color(data[k].r/5,Mathf.Min(1,data[k].g/30),Mathf.Min(1,data[k].g/30));
                        debug.SetPixels(data);debug.Apply();
                        File.WriteAllBytes(Path.Combine(path,name+"-field.png"),debug.EncodeToPNG());
                        UnityEngine.Object.DestroyImmediate(debug);
                    }
                    if(name=="grove" && feature==1){
                        // A shadow-only canopy must extinguish the volume without changing eye depth.
                        var roof=GameObject.CreatePrimitive(PrimitiveType.Cube);
                        try{
                            roof.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.ShadowsOnly;
                            Vector3 light=Shader.GetGlobalVector("_IslandSun");
                            roof.transform.SetPositionAndRotation(eye+light*25,Quaternion.LookRotation(light));
                            roof.transform.localScale=new Vector3(88,88,.34f);
                            Draw();Sync();
                            RenderTexture.active=field;
                            samples.ReadPixels(new Rect(0,0,field.width,field.height),0,0,false);
                            RenderTexture.active=before;
                            float blocked=0;
                            foreach(var s in samples.GetPixels())blocked+=s.r;
                            Record("Shadow-only obstruction ratio "+(blocked/Mathf.Max(.01f,total)).ToString("F5"));
                            if(check && (total<.01f || blocked>total*.16f))throw new Exception("Shadow visibility failed");
                        }finally{UnityEngine.Object.DestroyImmediate(roof);}
                    }
                    UnityEngine.Object.DestroyImmediate(samples);
                }
                if(feature>=5){
                    float measured=cam.WorldToViewportPoint(eyes).z;
                    bool portrait=name=="eyes" || name=="rowan" || name.StartsWith("talk");
                    if(check && quality>=2 && portrait && (glass.BlurRadius<.65f || Mathf.Abs(measured-glass.FocusMetres)>.017f))
                        throw new Exception("Eye focus "+name);
                    if(check && (quality<2 || name=="duel" || name=="rear" || name=="grove") && glass.BlurRadius>.001f)
                        throw new Exception("Unexpected blur "+name);
                    if(glass.BlurRadius==0)Record("Focus "+name+" inactive radius=0");
                    else Record("Focus "+name+" iris="+measured.ToString("F4")+" plane="+glass.FocusMetres.ToString("F4")+
                        " error_mm="+(1000*Mathf.Abs(measured-glass.FocusMetres)).ToString("F2")+" radius="+glass.BlurRadius.ToString("F2"));
                }
                if(feature==3){
                    if(check && quality>=2 && name.StartsWith("pool")){
                        var expected=meadow.pools.all[int.Parse(name.Substring(4))];
                        if(mirrors.Focus==null || Mathf.Abs(expected.level-mirrors.Focus.level)>.001f)
                            throw new Exception("Incorrect reflection plane "+name);
                    }
                    if(check && quality<2 && mirrors.Focus!=null && !mirrors.Focus.mirror)
                        throw new Exception("Extra pond on low quality");
                    if(check && (name=="isle3" || name=="isle5") && !(mirrors.Focus?.mirror??false))
                        throw new Exception("Story mirror lost "+name);
                    Record("Pond "+name+" chosen="+(mirrors.Focus?.renderer?mirrors.Focus.renderer.name:"none")+" updates="+mirrors.Exposures);
                }
                if(name=="grove" && Arg("-lensPanel","0")=="1")IslandGame.ReviewPicturePage(cam,self,path);
                if(feature==0 || series==0)return;
                // Preheat both paths equally. Hold the same pose, or repeat
                // the exact same traversal for each timed block.
                for(int pass=0;pass<2;pass++){
                    Switch(pass==1);
                    for(int n=0;n<frames;n++)Draw(n);
                    Sync();
                }
                var watch=new Stopwatch();
                for(int pass=0;pass<2*series;pass++){
                    bool after=pass%4==1 || pass%4==2;
                    Switch(after);
                    watch.Restart();
                    for(int n=0;n<frames;n++)Draw(n);
                    Sync();
                    watch.Stop();
                    var ms=watch.Elapsed.TotalMilliseconds/frames;
                    timings.Add(FormattableString.Invariant($"{name},{(after?"on":"off")},{pass/2},{frames},{ms:F5}"));
                }
                File.WriteAllLines(Path.Combine(path,"timings.csv"),timings);
            }
            Shot("grove",0,anchor,new Vector3(0,2.79f,-21.53f),new Vector3(1,2.5f,-7));
            Shot("roots",0,anchor,new Vector3(-6,2.8f,-11.25f),new Vector3(4,5,-3),61,false);
            Shot("fern",0,anchor,new Vector3(4,2.2f,-12.7f),new Vector3(12,4,-8),57,false);
            Shot("fir",0,anchor,new Vector3(1.9f,2.3f,-15),new Vector3(12,5,-6),49,false);
            Shot("trunk",0,anchor,new Vector3(-7,2.15f,-8),new Vector3(2,4.6f,-5),57,false);
            Shot("moss",0,anchor,new Vector3(.1f,1.64f,-12),new Vector3(1,.36f,-2),55,false);
            if(only.Contains("canopy")){
                var trees=Array.FindAll(meadow.chart.props,q=>q.isle==0 && (q.n=="Fir"||q.n=="Elder"));
                Array.Sort(trees,(a,b)=>(a.P-anchor).sqrMagnitude.CompareTo((b.P-anchor).sqrMagnitude));
                for(int j=0;j<Mathf.Min(trees.Length,9);j++){
                    var tree=trees[j];
                    var foot=tree.P-new Vector3(12,0,8.1f);
                    foot.y=meadow.chart.Floor(foot,out _);
                    Record(tree.n+" "+tree.P);
                    Shot("canopy"+j,0,foot,foot+up*1.61f,tree.P+up*4.9f,54,false);
                }
            }
            if(only=="" || only.Contains("maker") || only.Contains("boot") || only.Contains("belt") || only.Contains("talk")){
                using var maker=new OpticsFixtures(4,anchor,0,t);
                using var fitting=new LumenShots.PosePreview(maker.Root);
                fitting.Sample();
                Physics.SyncTransforms();
                maker.Dialogue(false,cam.aspect,out var start,out var aim,out float focal);
                Shot("talk",0,anchor,start,aim,focal,false,0,maker.Eyes);
                maker.Dialogue(true,cam.aspect,out start,out aim,out focal);
                Shot("talkclose",0,anchor,start,aim,focal,false,0,maker.Eyes);
                Shot("maker",0,anchor,anchor+new Vector3(.71f,1.21f,1.41f),anchor+up*1.1f,39,false);
                Shot("belt",0,anchor,anchor+new Vector3(.37f,1.39f,.84f),anchor+new Vector3(.048f,1.18f,.19f),28,false);
                Shot("boots",0,anchor,anchor+new Vector3(.39f,.286f,.865f),anchor+up*.207f,33,false);
                Shot("boot",0,anchor,anchor+new Vector3(.582f,.224f,.376f),anchor+new Vector3(.201f,.181f,.1f),35,false);
            }
            Shot("latch",0,anchor,new Vector3(-.73f,2.56f,-14.9f),new Vector3(-1.44f,2.39f,-13),39,false);
            Shot("door",0,anchor,new Vector3(-.26f,2.68f,-14.1f),new Vector3(.173f,2.7f,-13),43,false);
            Shot("stone",0,anchor,new Vector3(4.2f,2.01f,-12.47f),new Vector3(7.18f,1.1f,-11.94f),48,false);
            Shot("slate",0,anchor,new Vector3(2.43f,2.06f,-12.52f),new Vector3(6.28f,1.19f,-12.16f),35,false);
            Shot("shore",0,anchor,new Vector3(-1.5f,.89f,-19),new Vector3(2,.73f,-11),55);
            Shot("arch",0,anchor,new Vector3(2.7f,.28f,-7.9f),new Vector3(-3,.87f,-16),59);
            Shot("vista",0,anchor,new Vector3(16,24,-42),new Vector3(-3,4,-3),54,false);
            Shot("clouds",0,anchor,new Vector3(33,49,-95),new Vector3(0,7,19),54,false);
            Shot("valley",0,anchor,new Vector3(-15,10,-32),new Vector3(0,8,-5),48,false);
            Shot("hills",0,anchor,new Vector3(24,17,-31),new Vector3(-4,4,4),45,false);
            Shot("village",0,anchor,new Vector3(-11,5,-24),new Vector3(0,4,-11),48,false);
            Shot("meadow",0,anchor,new Vector3(29,6,-14),new Vector3(-10,7,-4),47,false);
            Shot("flight",-1,new Vector3(33,38,-97),new Vector3(33,42,-105),new Vector3(0,8,12),44,false);
            Shot("eyes",0,anchor,zero,zero,35);
            Shot("duel",0,anchor,zero,zero,35);
            Shot("rowan",0,anchor,zero,zero,36);
            Shot("orbit",0,anchor,zero,zero,62);
            Shot("rear",0,anchor,zero,zero,62);
            foreach(int i in new[]{1,2,3,4,5}){
                var pond=meadow.pools.all.Find(l=>l.isle==i && (l.mirror||i!=3 && i!=5));
                var c=pond.At(0,0);
                var q=c-back*(pond.rz+2.3f);
                q.y=Mathf.Max(c.y,meadow.chart.Floor(q,out _));
                Shot("isle"+i,i,q,c+new Vector3(1.1f,1.4f,-pond.rz*.78f),c+up*1.22f,56,false);
            }
            if(only==""||only.Contains("cove")){
                using var cove=new HiddenCove(meadow.pools);
                var c=HiddenCove.Center;
                cove.Step(t);
                Shot("cove",-1,c+forward*12,c+new Vector3(2.6f,1.96f,-9.86f),c+up*1.27f,53,false);
            }
            if(only==""||only.Contains("pool")){
                for(int j=0;j<meadow.pools.all.Count;j++){
                    var pond=meadow.pools.all[j];
                    var c=pond.At(0,0);
                    Shot("pool"+j,pond.isle,c+right*(pond.rx+.45f),c+new Vector3(-.2f,1.8f,-.86f*pond.rz),c+up*.91f,56,false);
                }
            }
            if(check){
                // Exercise frame-to-frame state changes outside the measurements.
                var lake=meadow.pools.all.Find(x=>x.isle==1 && !x.stream);
                var c=lake.At(0,0);
                var pos=c+new Vector3(1.1f,1.4f,-lake.rz*.78f);
                var data=new MaterialPropertyBlock();
                float Strength(IslandPools.Pool pool){
                    pool.renderer.GetPropertyBlock(data);
                    return data.GetFloat("_PondStrength");
                }
                void TestView(Vector3 at,Vector3 towards,Effects enabled){
                    tr.position=at;tr.LookAt(towards);cam.fieldOfView=56;
                    glass.Features=enabled;
                    mirrors.Compose(false);
                    meadow.Step(t,tr,c,262143,1);
                    clouds.SetHeight(at.y,t);
                    mirrors.Step(1,c,0,0,0,t,dt);
                    cam.Render();
                }
                var sun=RenderSettings.sun;
                int buffers=sun?sun.commandBufferCount:0;
                float water=Shader.GetGlobalFloat("_WaterView");
                mirrors.Continuous=false;
                TestView(pos,c+up,Effects.None);
                cam.depthTextureMode=DepthTextureMode.DepthNormals;
                TestView(pos,c+up,Effects.All);
                var stream=meadow.pools.all.Find(x=>x.stream);
                if(quality>=2){
                    if(Strength(lake)<.01f || Strength(stream)!=Strength(lake))
                        throw new Exception("Co-planar stream lost the lake");
                    int first=mirrors.Exposures;
                    TestView(pos,c+up,Effects.All);
                    if(mirrors.Exposures!=first)throw new Exception("Reflection cache miss");
                    TestView(pos+right*.33f,c+up,Effects.All);
                    if(mirrors.Exposures!=first+1)throw new Exception("Reflection stale after pan");
                    if(!glass.SunSamples || (cam.depthTextureMode&DepthTextureMode.Depth)==0)
                        throw new Exception("Depth request absent");
                }
                TestView(pos,pos+up+back*.05f,Effects.All);
                if(mirrors.Focus!=null || Strength(lake)!=0 || Strength(stream)!=0)
                    throw new Exception("Reflection survived camera cut");
                TestView(pos+up*78,c,Effects.All);
                if(clouds.enabled && (cam.depthTextureMode&DepthTextureMode.Depth)==0)
                    throw new Exception("Depth not transferred to clouds");
                TestView(pos,c+up,Effects.None);
                if(cam.depthTextureMode!=DepthTextureMode.DepthNormals || glass.SunSamples ||
                   Shader.GetGlobalFloat("_Handwork")!=0 || Shader.GetGlobalFloat("_SunPath")!=0 ||
                   Shader.GetGlobalFloat("_AerialWeight")!=0 || mirrors.Focus!=null)
                    throw new Exception("Disabling effects changed the camera");
                cam.depthTextureMode=DepthTextureMode.Depth;
                TestView(pos,c+up,Effects.All);
                Shader.SetGlobalFloat("_WaterView",1);
                mirrors.Step(1,c,0,0,0,t,dt);
                if(glass.SunSamples || mirrors.Focus!=null || Shader.GetGlobalFloat("_AerialWeight")!=0)
                    throw new Exception("Atmosphere leaked underwater");
                Shader.SetGlobalFloat("_WaterView",water);
                TestView(pos,c+up,Effects.None);
                if(cam.depthTextureMode!=DepthTextureMode.Depth || (sun && sun.commandBufferCount!=buffers))
                    throw new Exception("Pre-existing depth or light buffers changed");
                Record("Transitions passed | pond visibility, underwater, atmosphere, clouds, borrowed depth, light buffers");
            }
            foreach(var shader in new[]{"IslandLens","Islanders","Wayside","TrailRelic","Painted","Stream","Spore"}){
                var lens=Resources.Load<Shader>(shader);
                if(!lens || ShaderUtil.ShaderHasError(lens) || !lens.isSupported)throw new Exception(shader+" failed");
            }
            Record("Finished");
        }finally{
            File.WriteAllLines(Path.Combine(path,"review.txt"),log);
            UnityEngine.Random.state=randomState;
            ShaderUtil.allowAsyncCompilation=asyncShaders;
            if(quality!=oldQuality)QualitySettings.SetQualityLevel(oldQuality);
            QualitySettings.antiAliasing=oldAA;
            RenderTexture.active=before;target.Release();
            UnityEngine.Object.DestroyImmediate(frame);
            UnityEngine.Object.DestroyImmediate(sync);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
