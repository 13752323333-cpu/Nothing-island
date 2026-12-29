using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Feature=WildAtlas.Feature;

internal sealed partial class WildPlaces : System.IDisposable {
    internal readonly WildCircuit circuit=new WildCircuit();
    internal readonly WildAtlas atlas;
    internal readonly BriarField field;
    readonly Meadow meadow;
    internal readonly SkyPorts ports;
    internal readonly BanyanBells chimes=new BanyanBells();
    WaysideSoil survey;
    // HiddenCove is installed immediately after Meadow. Wait for the first
    // placement or frame so its jetty, gate and willows take part too.
    WaysideSoil Soil=>survey??=new WaysideSoil(atlas,meadow);
    internal int residents;
    BriarLens lens;
    internal static readonly string[] Refuges={
        "雾檐书屋","白桦风磨","榕湾织棚","绯笺亭","赤杉望台","星帆旧坞","螺声剧场"
    };
    static readonly string[] Names={
        "行舍","盛雨石","菌灯倒木","风巢","垂花门","煎茶篷","游云纸鸢","潮石塔","野蜜房","搁浅木舟",
        "日影盘","抱露花","竹风琴","萤石簇","潮音螺","榕荫编钟","枕风石","碎岩坡","蕨叶丛","野花甸","风蚀石拱"
    };
    static readonly string[] Greetings={
        "风在翻那本摊开的书。它会记得我们来过吗？",
        "听，麦粒落进风里的时候，一整座山坡都在响。",
        "织到一半的布上，还留着今天清晨的颜色。",
        "好多没寄出的信。风一来，大家同时开口了。",
        "飞上右边的木台，再沿背后的栈道走，就能摸到望远镜了。",
        "海退去以后，还有星光替它把帆托着。",
        "潮声在贝壳里绕了一圈，又回到我们身边了。"
    };
    static readonly string[] Notes={
        "","青蛙躲到石杯的另一边去了。我们轻点走吧。",
        "菌子把倒下的树点亮了，刺猬也有了回家的路。",
        "别碰那几颗小小的蛋。看，雨燕已经回来了。",
        "花藤从门里垂下来，像在等谁推开春天。",
        "茶还热着。要不要在这儿躲一阵风？",
        "风筝没有走远。线的另一头，系在这片山坡上。",
        "最上面那块石头那么小，竟然还托着一盏灯。",
        "蜜蜂在花上画了个圈，然后一路飞回家。",
        "潮水走了，船桨的方向还指着海。",
        "小小的太阳在追自己的影子。走一圈，它也走了一圈。",
        "你看，花正把藏在心里的露水捧给我们。",
        "竹筒有高有矮。风从中间穿过去，像在走楼梯。",
        "石头裂开了一道缝，里面还留着一整夜的星光。",
        "把耳朵贴近一点。听得见浪花落下的声音吗？",
        "沿着编钟慢慢走，让旅伴从另一头过来，听两串钟声在树下相遇。",
        "石面晒暖了。坐一会儿吧。","风把石缝里的种子吹到了坡下。",
        "蕨叶背面还挂着雨珠。","草尖的花一齐倒向了背风坡。","石头给风留了一扇门。"
    };
    internal sealed class Scene {
        internal WildAtlas.Stop stop;
        internal Vector3 where;
        internal MeshFilter filter;
        internal MeshRenderer view;
        internal MeshCollider solid;
        internal int model,post=-1;
        internal bool close,seen,inside,showing,crowned;
        internal float blessed=-100;
        internal float response,turn,since=-100,voiceAt=-100,coverage=1;
        internal bool Large=>stop.feature==Feature.Refuge;
        internal string Name=>post>=0?RimSurface.Names[post]:Large?Refuges[stop.island]:Names[(int)stop.feature];
    }
    sealed class Form {
        internal readonly Mesh solid,art,far;
        internal Form(Feature what,int version,string label){
            var shape=new WaysideCraft(what,version,true);
            solid=shape.Bake(label+" hull",true);
            art=shape.Bake(label,false);
            far=new WaysideCraft(what,version,false).Bake(label+" ridge",false);
        }
        internal Form(int island,string label){
            var shape=new WaysideCraft(island,true);
            solid=shape.Bake(label+" hull",true);
            art=shape.Bake(label,false);
            far=new WaysideCraft(island,false).Bake(label+" crest",false);
        }
        internal void Release(){
            IslandResources.Free(art);IslandResources.Free(far);IslandResources.Free(solid);
        }
    }
    internal readonly Scene[][] areas=new Scene[HiddenCove.Index+1][];
    readonly Dictionary<int,Form> models=new Dictionary<int,Form>();
    readonly Transform root=new GameObject("七岛 · 林野拾遗").transform;
    readonly Material paint=new Material(Resources.Load<Shader>("Wayside"));
    readonly MaterialPropertyBlock response=new MaterialPropertyBlock();
    static readonly int Answer=Shader.PropertyToID("_Answer"),LetterLit=Shader.PropertyToID("_LetterLit");
    internal WildPlaces(Meadow world){
        meadow=world;
        atlas=new WildAtlas(world);
        field=new BriarField(atlas);

        paint.SetTexture("_Bark",Resources.Load<Texture2D>("OldElder/BarkColor"));
        paint.SetTexture("_Litter",Resources.Load<Texture2D>("OldElder/Litter"));
        var regions=new List<Scene[]>();
        foreach(var region in atlas.regions){
            var stops=region.sites;
            var area=areas[region.id]=new Scene[stops.Count];
            regions.Add(area);
            for(int i=0;i<area.Length;i++){
                var stop=stops[i];
                var s=area[i]=new Scene{stop=stop,where=stop.point};
                if(s.Large){
                    for(int j=0;j<16;j++){
                        var q=stop.point+stop.rotation*ForestMesh.Rad(j*PI/8)*3.47f;
                        s.where.y=Max(s.where.y,region.Surface(q)-.151f);
                    }
                }
                Install(s);
            }
        }
        BuildRims(world,regions);
        ports=new SkyPorts(world.chart,root);
        all=regions.ToArray();
        Physics.SyncTransforms();

    }
    internal Vector3 ShoreSite(int island,int j)=>Soil.ShoreSite(island,j);
    readonly Scene[][] all;
    void Install(Scene s){
        var stop=s.stop;
        int version=s.Large?stop.island:stop.seed%3;
        // The last ordinary family used to share 200..202 with the first
        // three mail stops. Give all posts a separate range after Arch.
        s.model=s.post>=0?10*(int)Feature.Count+s.post:10*(int)stop.feature+version;
        if(!models.TryGetValue(s.model,out var model)){
            model=s.post>=0?new Form(s.post,s.Name):new Form(stop.feature,version,s.Name);
            models.Add(s.model,model);
        }
        var obj=new GameObject(s.Name){layer=IslandContact.Layer};
        var tr=obj.transform;tr.SetParent(root,false);
        tr.SetPositionAndRotation(s.where,stop.rotation);tr.localScale=Vector3.one*stop.size;
        // Unity automatically tries to cook an existing filter when
        // a MeshCollider is added. The distant art is already GPU-only.
        s.solid=obj.AddComponent<MeshCollider>();s.solid.sharedMesh=model.solid;
        s.filter=obj.AddComponent<MeshFilter>();
        s.filter.sharedMesh=model.far;
        s.view=obj.AddComponent<MeshRenderer>();s.view.sharedMaterial=paint;
        s.view.shadowCastingMode=ShadowCastingMode.Off;
        s.view.enabled=false;
        Pose(s);
    }
    void Pose(Scene s){
        response.SetVector(Answer,new Vector4(s.response,s.turn,.001f*(s.stop.seed%16181),s.seen?1:0));
        if(s.post>=0){
            atlas.rims[s.post].Light(response,false);
            response.SetFloat(LetterLit,s.crowned?1:0);
        }
        else RimSurface.Unlit(response);
        VistaFade.Set(response,0,s.coverage);
        s.view.SetPropertyBlock(response);
    }
    internal string Nearby(int id,Vector3 p){
        if(id<0 || id>=areas.Length)return null;
        foreach(var site in areas[id]){
            if((site.where-p).sqrMagnitude>(site.Large?11*11:6*6))continue;
            return site.Large?Greetings[id]:Notes[(int)site.stop.feature];
        }
        return null;
    }
    internal void Step(Transform cam,Vector3 feet,MeadowWake wake,float t,IslandSound audio=null){
        _=Soil;
        if(!lens || lens.transform!=cam){
            if(lens)lens.field=null;
            if(!cam.TryGetComponent(out lens))lens=cam.gameObject.AddComponent<BriarLens>();
            lens.field=field;
        }
        Vector3 eye=cam.position;
        float dt=Clamp(wake.Delta,0,.086f);
        wind.Begin(eye,t);
        foreach(var sites in all)foreach(var s in sites){
            var where=s.where;
            float d=(eye-where).sqrMagnitude;
            float range=VistaFade.Range(eye.y-where.y,s.Large);
            bool visible=d<range*range && eye.y>-81;
            if(visible!=s.showing)s.view.enabled=s.showing=visible;
            if(visible){
                float distance=Sqrt(d);
                float fine=VistaFade.Fine(distance,s.Large);
                bool near=fine>0;
                if(near!=s.close){
                    var form=models[s.model];
                    s.filter.sharedMesh=near?form.art:form.far;
                    s.view.shadowCastingMode=near?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
                    s.close=near;
                }
                float veil=VistaFade.Cover(distance,eye.y,range);
                float coverage=near?Min(fine,veil):veil;
                if(coverage!=s.coverage){s.coverage=coverage;Pose(s);}
                if(near && fine<veil){
                    s.view.GetPropertyBlock(response);
                    VistaFade.DrawRidge(paint,models[s.model].far,s.filter.transform,response,fine,veil);
                }
            }
            float reach=s.Large?10:5.93f;
            float dist=(where-wake.Nearest(where,feet,out _)).sqrMagnitude;
            bool inside=dist<reach*reach;
            if(inside && !s.inside){
                s.seen=true;s.since=t;
            }
            if(audio!=null && inside && t>=s.voiceAt){
                if(s.post>=0)PostSound(audio,s);
                else SiteSound(audio,s);
                s.voiceAt=t+audio.Range(6.4f,12.1f);
            }
            s.inside=inside;
            if(s.post>=0)PostAir(s,t,d);
            else Breathe(s,t,d);
            if(s.showing && d<53*53 && (s.crowned || t-s.blessed<3.1f))Welcome(s,t);
            bool ringing=s.stop.feature==Feature.Chimes && chimes.Step(s,feet,wake,t,audio,wind,response);
            if(!inside && s.response==0 && !ringing)continue;
            float goal=inside?SmoothStep(.17f,1,1-dist/(reach*reach)):0;
            s.response=MoveTowards(s.response,goal,dt*(inside?2.172f:.56f));
            s.turn=Repeat(s.turn+dt*s.response,TauTurn);
            Pose(s);
        }
        Roam(eye,feet,wake,t);
        FallsMist(eye,feet,wake,t);
        ports.Step(eye,feet,wake,t,audio);
        wind.Flush();
    }
    const float TauTurn=2*PI/1.49f;
    public void Dispose(){
        if(lens)lens.field=null;
        if(root){root.gameObject.SetActive(false);IslandResources.Free(root.gameObject);}
        foreach(var form in models.Values)form.Release();
        IslandResources.Free(paint);field.Dispose();wind.Dispose();ports.Dispose();survey?.Dispose();
    }
}
