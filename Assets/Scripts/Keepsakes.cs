using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;

internal sealed partial class Keepsakes : System.IDisposable {
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    sealed class Site {
        public readonly Vector3 offset;
        public readonly int index;
        public readonly float size;
        public readonly Mount mount;
        public readonly Quaternion rotation;
        public View view;
        public float struck=-100;
        public Site(Vector3 offset,int index,float size,Mount mount,Quaternion rotation){
            this.offset=offset;this.index=index;this.size=size;this.mount=mount;this.rotation=rotation;
        }
    }
    sealed class View {
        public readonly Transform root,hinge,body;
        public readonly Carving art;
        public readonly BoxCollider collider;
        readonly MeshRenderer[] renderers;
        public View(Site site,Tale story,bool upper,bool water,Transform parent){
            var m=new ForestMesh(113+site.index);
            art=new Carving(site.index,story,upper);
            var mount=site.mount;
            bool hanging=mount==Mount.Hanging || mount==Mount.Hook;
            bool flat=story.form==Form.Book || story.form==Form.Letter || story.form==Form.Key ||
                story.form==Form.Leaf || story.form==Form.Pen || story.form==Form.Compass;
            float pitch=flat?90:0;
            var turn=Quaternion.Euler(pitch,0,0);
            // Use the actual vertices. The render bounds have spare room for animation.
            var local=new Bounds(art.body.vertices[0],Vector3.zero);
            float top=float.MinValue,baseY=float.MaxValue;
            void Measure(Mesh mesh,Vector3 pivot){
                foreach(var v in mesh.vertices){
                    var p=v+pivot;
                    local.Encapsulate(p);
                    float y=(turn*p).y*site.size;
                    top=Mathf.Max(top,y);baseY=Mathf.Min(baseY,y);
                }
            }
            Measure(art.body,Vector3.zero);Measure(art.detail,art.pivot);
            float level=0;
            var timber=C(water?0x456a67:0x825436);
            var bronze=C(0xc49354);
            int metal=water?5:2;
            if(mount==Mount.Hook){
                level=2.14f;
                m.Tube(P(-.57f,-.47f,0),P(-.57f,2.49f,0),.088f,.067f,timber);
                m.Tube(P(-.76f,2.4f,0),P(.16f,2.4f,0),.063f,.049f,timber);
                m.Tube(P(-.57f,2,0),P(-.2f,2.4f,0),.04f,.033f,timber);
                m.Tube(Up*level,Up*2.42f,.015f,.015f,bronze,7,metal,false);
            }else if(mount==Mount.Hanging){
                level=-.94f;
                m.Tube(Up*level,Up*.05f,.014f,.014f,bronze,7,metal,false);
            }else if(mount==Mount.Timber || mount==Mount.Lectern){
                level=.88f;
                m.Tube(Up*-.46f,Up*.83f,.28f,.183f,timber,12);
                m.Tube(Up*.71f,Up*.759f,.217f,.214f,bronze,12,metal);
                m.Box(Up*.818f,P(1.09f,.124f,.88f),timber);
            }else if(mount==Mount.Stone || mount==Mount.Slab){
                level=mount==Mount.Slab?.12f:.72f;
                float r=Mathf.Max(.53f,Mathf.Max(local.extents.x,local.extents.z)*site.size+.075f);
                var rock=C(water?0x487475:0x696860);
                m.Tube(Up*-.5f,Up*(level-.085f),r*1.2f,r*.94f,rock,9);
                m.Tube(Up*(level-.102f),Up*level,r*1.06f,r,C(water?0x628883:0x848877),10);
            }
            root=mount==Mount.Table||mount==Mount.Floor?new GameObject(story.title).transform:
                m.Place(story.title,null,Vector3.zero);
            root.SetParent(parent,false);
            root.rotation=site.rotation;
            Transform Piece(Transform holder,Mesh mesh){
                var o=new GameObject(mesh.name);
                o.transform.SetParent(holder,false);
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                o.AddComponent<MeshRenderer>();
                return o.transform;
            }
            body=Piece(root,art.body);hinge=Piece(body,art.detail);
            body.localScale=Vector3.one*site.size;body.localRotation=turn;
            body.localPosition=Up*(level-(hanging?top:baseY));
            body.gameObject.layer=IslandContact.Layer;
            collider=body.gameObject.AddComponent<BoxCollider>();
            collider.center=local.center;collider.size=Vector3.Max(local.size,Vector3.one*.035f);
            renderers=root.GetComponentsInChildren<MeshRenderer>();
        }
        public void Bind(Material surface){
            foreach(var r in renderers)r.sharedMaterial=surface;
            root.gameObject.SetActive(true);
        }
        public void Move(float age){
            float answer=Mathf.SmoothStep(0,1,age*1.45f)*(1-Mathf.SmoothStep(0,1,(age-3.2f)*.76f));
            hinge.localPosition=art.pivot+art.travel*answer;
            hinge.localRotation=Quaternion.AngleAxis(art.degrees*answer,art.degrees==180?Up:art.axis);
        }
        public Vector3 Center=>body.TransformPoint(collider.center);
        public bool Visible(Vector3 from)=>!Physics.Linecast(from,Center,out var hit,Solid,QueryTriggerInteraction.Ignore)
            ||hit.transform.IsChildOf(root);
    }
    readonly Meadow world;
    readonly DeepSea sea;
    readonly Transform root=new GameObject("拾光").transform;
    Material sky;
    Site focus;
    const float ReadRange=4.35f,SightRange=7.5f;
    public string Caption=>focus==null?null:Stories[focus.index].title;
    public string Story=>focus==null?null:Stories[focus.index].line;
    public string Reply=>focus==null?null:Stories[focus.index].letter;
    public string Narration=>focus==null?null:Stories[focus.index].narration;
    public float Opacity {get;private set;}
    public Keepsakes(Meadow world,DeepSea sea){
        this.world=world;this.sea=sea;
        ChartWorld();
    }
    public bool ScreenPoint(Camera camera,out Vector3 screen){
        screen=default;
        if(focus==null||Opacity<=0||!focus.view.Visible(camera.transform.position))return false;
        var b=focus.view.collider.bounds;
        screen=camera.WorldToScreenPoint(b.center+Up*(b.extents.y+.16f));
        return screen.z>0&&screen.x>0&&screen.x<Screen.width&&screen.y>0&&screen.y<Screen.height;
    }
    // Both the player and the camera must have a clear sight line. The
    // third-person camera can otherwise pick up objects behind a wall.
    static bool InFrame(Camera camera,Vector3 at,float distanceSq,out float offCenter){
        var point=camera.WorldToViewportPoint(at);
        float x=point.x-.5f,y=point.y-.5f;
        offCenter=x*x+y*y;
        float limit=distanceSq<=ReadRange*ReadRange?.47f:.32f;
        return point.z>camera.nearClipPlane && point.z<camera.farClipPlane &&
            Mathf.Abs(x)<limit && Mathf.Abs(y)<limit;
    }
    public void Step(Vector3 p,float t,bool available,Camera camera=null){
        var eye=p+Up;
        float range=camera?SightRange:ReadRange;
        float best=float.MaxValue,distanceSq=range*range;
        Site nearest=null;
        if(sea.Active && (sea.Story.InReach || sea.Story.Hint!=null || sea.Nearby(p)!=null))available=false;
        foreach(var patch in patches){
            var center=patch.Center(p);
            bool water=patch.area==Area.Sea;
            float limit=patch.radius+31;
            bool active=water?sea.Active && sea.Isle==patch.id:
                !sea.Active && (!patch.Sky||p.y>86) && (p-center).sqrMagnitude<limit*limit;
            if(!active){
                if(patch.visible)foreach(var item in patch.sites)
                    if(item?.view!=null)item.view.root.gameObject.SetActive(false);
                patch.visible=false;continue;
            }
            if(!patch.ready)SetPlaces(patch,center);
            bool bind=!patch.visible;
            patch.visible=true;
            foreach(var s in patch.sites){
                if(s==null)continue;
                if(s.view==null)s.view=new View(s,Stories[s.index],patch.Sky,water,root);
                var v=s.view;
                if(bind){
                    if(patch.Sky&&!sky)sky=new Material(Resources.Load<Shader>("Haven"));
                    v.Bind(patch.Sky?sky:water?sea.WaterMaterial:world.trees.wood);
                }
                if(bind||(patch.Sky&&v.root.position!=center+s.offset))v.root.position=center+s.offset;
                if(bind||t-s.struck<5)v.Move(t-s.struck);
                if(!available)continue;
                var at=v.Center;
                float d=(at-eye).sqrMagnitude,offCenter=0;
                if(d>=range*range || (camera && !InFrame(camera,at,d,out offCenter)))continue;
                // A small bias keeps the same subject when two props overlap.
                float score=d+offCenter*90;
                if(camera && s==focus)score*=.85f;
                if(score>=best || !v.Visible(eye) || (camera && !v.Visible(camera.transform.position)))continue;
                nearest=s;best=score;distanceSq=d;
            }
        }
        if(sky)sky.SetFloat("_T",t);
        focus=nearest;
        Opacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(ReadRange,3.05f,Mathf.Sqrt(distanceSq)));
    }
    public string Listen(Vector3 p,float t){
        if(focus==null || (focus.view.Center-p-Up).sqrMagnitude>SightRange*SightRange)return null;
        focus.struck=t;return Narration;
    }
    static void Release(Object o){
        if(!o)return;
        if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);
    }
    public void Dispose(){
        if(root){
            root.gameObject.SetActive(false);
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))Release(f.sharedMesh);
            foreach(var c in root.GetComponentsInChildren<MeshCollider>(true))Release(c.sharedMesh);
            Release(root);
        }
        Release(sky);
    }
}
