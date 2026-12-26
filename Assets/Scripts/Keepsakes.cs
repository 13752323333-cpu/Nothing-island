using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed partial class Keepsakes : System.IDisposable {
    sealed class Site {
        public readonly Vector3 offset;
        public readonly int index;
        public readonly float size;
        public View view;
        public float struck=-100;
        public Site(Vector3 offset,int index,float size){
            this.offset=offset;this.index=index;this.size=size;
        }
    }
    sealed class View {
        public readonly Transform root,hinge;
        readonly MeshRenderer body,part;
        public Carving model;
        public View(Transform parent){
            MeshRenderer Piece(Transform anchor,string label){
                var o=new GameObject(label);
                o.transform.SetParent(anchor,false);
                o.AddComponent<MeshFilter>();
                var r=o.AddComponent<MeshRenderer>();
                r.shadowCastingMode=ShadowCastingMode.Off;
                return r;
            }
            body=Piece(parent,"Keepsake");root=body.transform;
            part=Piece(root,"Response");hinge=part.transform;
        }
        public void Show(Carving art,Material surface){
            model=art;
            root.name=art.body.name;
            body.GetComponent<MeshFilter>().sharedMesh=art.body;
            part.GetComponent<MeshFilter>().sharedMesh=art.detail;
            body.sharedMaterial=part.sharedMaterial=surface;
            root.gameObject.SetActive(true);
        }
    }

    readonly Meadow world;
    readonly DeepSea sea;
    readonly Stack<View> pool=new Stack<View>();
    readonly Carving[] designs;
    readonly Transform root=new GameObject("拾光").transform;
    Material sky;
    Site focus;
    public string Caption {get;private set;}
    public string Reply {get;private set;}
    public Keepsakes(Meadow world,DeepSea sea){
        this.world=world;this.sea=sea;
        designs=new Carving[Stories.Length];
        ChartWorld();
    }
    void Show(Site site,Patch patch,Vector3 eye,Vector3 at){
        if(site.view!=null)return;
        int id=site.index;
        bool high=patch.chapter>=SkyStart;
        if(high && !sky)sky=new Material(Resources.Load<Shader>("Haven"));
        if(designs[id]==null)designs[id]=new Carving(id,Stories[id],high);
        var surface=high?sky:patch.area==Area.Sea?sea.WaterMaterial:world.trees.wood;
        var v=site.view=pool.Count==0?new View(root):pool.Pop();
        v.Show(designs[id],surface);
        v.root.rotation=Facing(at-eye);
    }
    void Hide(Site site){
        if(site.view==null)return;
        site.view.root.gameObject.SetActive(false);
        pool.Push(site.view);site.view=null;
    }
    static Quaternion Facing(Vector3 d){
        d.y=0;
        return d.sqrMagnitude<.01f?Quaternion.identity:Quaternion.LookRotation(d);
    }
    static void Animate(Site s,Vector3 at,Vector3 delta,float t,float distance,float range){
        var v=s.view;var art=v.model;
        float phase=s.offset.x*.83f+s.offset.z*1.37f;
        float age=t-s.struck;
        float answer=Mathf.SmoothStep(0,1,age*1.45f)*(1-Mathf.SmoothStep(0,1,(age-3.2f)*.76f));
        float drift=Mathf.Sin(phase+t*1.53f);
        var pos=at+Up*(.086f*drift+.17f*answer);
        // Keep the engraved face legible without snapping when passing through.
        if(distance<11 && distance>.9f)
            v.root.rotation=Quaternion.Slerp(v.root.rotation,Facing(delta),1-Mathf.Exp(-Time.deltaTime*4));
        v.root.position=pos;
        float far=Mathf.SmoothStep(0,1,(range-distance)/8);
        float close=Mathf.SmoothStep(.23f,1,distance*.88f);
        v.root.localScale=Vector3.one*(s.size*far*close*(1+.12f*answer));
        v.hinge.localPosition=art.pivot+art.travel*answer;
        v.hinge.localRotation=Quaternion.AngleAxis(art.degrees*answer+drift*1.6f,art.axis);
    }
    public void Step(Vector3 p,float t,bool available){
        var eye=p+Up;
        float best=4.35f*4.35f;
        Site nearest=null;
        if(sea.Active && (sea.Story.InReach || sea.Story.Hint!=null || sea.Nearby(p)!=null))available=false;
        foreach(var patch in patches){
            var center=patch.Center(p);
            bool water=patch.area==Area.Sea;
            float range=water?42:patch.Sky?44:33;
            float limit=patch.radius+range;
            bool active=water?sea.Active && sea.Isle==patch.id:
                !sea.Active && (p-center).sqrMagnitude<limit*limit;
            if(!active){
                if(patch.visible)foreach(var item in patch.sites)Hide(item);
                patch.visible=false;continue;
            }
            if(!patch.ready)Scatter(patch,center);
            patch.visible=true;
            foreach(var s in patch.sites){
                var at=center+s.offset;
                var delta=at-eye;
                float d=delta.sqrMagnitude;
                if(d>=range*range){Hide(s);continue;}
                Show(s,patch,eye,at);
                Animate(s,at,delta,t,Mathf.Sqrt(d),range);
                if(!available || d>=best || Physics.Linecast(eye,at,Solid,QueryTriggerInteraction.Ignore))continue;
                nearest=s;best=d;
            }
        }
        if(sky)sky.SetFloat("_T",t);
        focus=nearest;
        Caption=Reply=null;
        if(focus==null)return;
        var tale=Stories[focus.index];
        bool read=t-focus.struck<4.6f;
        Caption=read?tale.title:tale.hint;
        if(read)Reply=tale.line;
    }
    public string Listen(Vector3 p,float t){
        if(focus?.view==null || (focus.view.root.position-p-Up).sqrMagnitude>22)return null;
        focus.struck=t;
        return Stories[focus.index].line;
    }
    static void Release(Object o){
        if(!o)return;
        if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);
    }
    public void Dispose(){
        if(root)root.gameObject.SetActive(false);
        Release(root);
        foreach(var art in designs)if(art!=null){Release(art.body);Release(art.detail);}
        Release(sky);
    }
}
