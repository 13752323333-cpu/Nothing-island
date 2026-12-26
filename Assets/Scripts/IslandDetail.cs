using UnityEngine;
using System.Collections.Generic;

// Small ground props follow the traveller. Forest silhouettes stay anchored
// on every island and change mesh with the viewing distance, even mid-flight.
public sealed class IslandDetail {
    readonly Meadow world;
    readonly WildGarden verge;
    readonly List<Place>[] groups;
    readonly Dictionary<string,Stack<Transform>> pool=new Dictionary<string,Stack<Transform>>();
    readonly List<Place> visible=new List<Place>();
    readonly Dictionary<Place,Transform> live=new Dictionary<Place,Transform>();
    sealed class Crown {
        public Place place;
        public Transform tree;
        public bool elder;
        public int level=2;
        public float reach;
    }
    readonly List<Crown> crowns=new List<Crown>();
    Vector3 last,lastEye,lastFeet;
    bool sampled;
    public int Active {get;private set;}=-1;
    public IslandDetail(Meadow m) {
        world=m;verge=new WildGarden(m);
        groups=new List<Place>[m.chart.islands.Length];
        for(int i=0;i<groups.Length;i++) groups[i]=new List<Place>();
    }
    public bool Track(Place a) {
        if(a.isle<0)return false;
        if((a.n=="Sedge"||a.n=="Fern"||a.n=="Mistcap"||a.n=="Honeycap") && TrailShelters.Beneath(world.chart,a))return true;
        if(a.n=="Chimes"){GroveCarvings.Gate(a,world.trees.wood);return true;}
        bool tree=a.n=="Fir"||a.n=="Elder"||a.n=="Cherry"||a.n=="Laurel"||a.n=="Maple";
        bool special=a.n=="RootSpan"||a.n=="Cascade"||a.n=="Banks"||a.n=="Pool"||a.n=="Pads";
        if(!tree&&!special&&!a.n.StartsWith("Grass")&&a.n!="Fern"&&a.n!="Stone"&&a.n!="Mistcap"&&a.n!="Honeycap"&&a.n!="Sedge")return false;
        if(a.isle==5 && (a.n=="Sedge"||a.n=="Fern"||a.n=="Mistcap"||a.n=="Honeycap"))return true;
        if(tree){
            var far=world.Part("Thicket",null,a.P);
            far.localScale=Vector3.one*a.s*(a.n=="Elder"?1:.55f);
            if(world.trees.Owns(a)){
                far.rotation=Quaternion.Euler(0,a.r,0);
                far.localScale=new Vector3(a.s,a.h,a.s);
                world.trees.Bind(far,a,true);
            }else if(a.n=="Elder" && world.forest.Owns(a)){
                far.rotation=Quaternion.Euler(0,a.r,0);
                far.localScale=new Vector3(a.s,a.h,a.s);
                world.forest.Bind(far,a,2);
            }
            float width=a.isle==4?146:a.isle==0?116:a.isle==2?113:98;
            crowns.Add(new Crown{place=a,tree=far,elder=world.forest.Owns(a),
                reach=width*Mathf.Clamp(Mathf.Sqrt(a.s),.85f,1.23f)});
        }else groups[a.isle].Add(a);
        return true;
    }
    void Show(Place a){
        if(live.ContainsKey(a))return;
        if(!pool.TryGetValue(a.n,out var stash))pool[a.n]=stash=new Stack<Transform>();
        var o=stash.Count==0?world.Part(a.n,null,a.P):stash.Pop();
        // A pooled trunk can reappear on another island. Rebind by placement.
        world.BindDetail(o,a);
        var turn=Quaternion.Euler(0,a.r,0);
        if(a.n=="Sedge" && a.tilt.w>0)turn=a.tilt*turn;
        o.SetPositionAndRotation(a.P,turn);
        float size=1;
        if(a.n=="Mistcap"||a.n=="Honeycap")size=.26f+.16f*Mathf.PerlinNoise(a.x,a.z);
        if((a.n=="Sedge"||a.n=="Fern") && world.trees.paths.LowCover(a.isle,a.P))size=.52f;
        o.localScale=new Vector3(a.s,a.h,a.s)*size;o.gameObject.SetActive(true);
        live.Add(a,o);visible.Add(a);
    }
    void Hide(int i){
        var a=visible[i];var o=live[a];
        o.gameObject.SetActive(false);pool[a.n].Push(o);
        live.Remove(a);visible[i]=visible[visible.Count-1];visible.RemoveAt(visible.Count-1);
    }
#if UNITY_EDITOR
    public void Validate(int expected){
        verge.Validate();
        if(Active!=expected||(expected<0?live.Count!=0:live.Count==0))throw new System.Exception("Wrong active island");
        foreach(var e in live)
            if(e.Key.isle!=expected||!e.Value.gameObject.activeSelf)throw new System.Exception("Leaked detail");
        foreach(var crown in crowns){
            var a=crown.place;
            var tree=crown.tree;
            var mesh=tree.GetComponent<MeshFilter>().sharedMesh;
            if(!tree.gameObject.activeSelf || live.ContainsKey(a) || mesh==null ||
               (tree.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="Kongling/OldElder")!=crown.elder)
                throw new System.Exception("Missing, duplicated or misbound crown");
            if(crown.elder && (!world.forest.Matches(a,mesh,crown.level) || mesh.GetIndexCount(0)>45000 ||
               (crown.level<2&&!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent))))
                throw new System.Exception("Invalid elder detail");
        }
        foreach(var stack in pool.Values)foreach(var o in stack)
            if(o.gameObject.activeSelf)throw new System.Exception("Pooled prop is visible");
    }
#endif
    static float Range(Place a){
        if(a.n.StartsWith("Grass")||a.n=="Pool"||a.n=="RootSpan"||a.n=="Banks"||a.n=="Cascade"||a.n=="Pads")return 200;
        return a.n=="Sedge"||a.n=="Fern"?23:a.n=="Stone"?53:31;
    }
    void Canopy(Vector3 feet,Vector3 eye){
        if(sampled && (lastEye-eye).sqrMagnitude<2.25f && (lastFeet-feet).sqrMagnitude<2.25f)return;
        sampled=true;lastEye=eye;lastFeet=feet;
        foreach(var c in crowns){
            var a=c.place;
            // A long panorama boom may have a completely different foreground.
            float d=Mathf.Min((a.P-eye).sqrMagnitude,(a.P-feet).sqrMagnitude);
            float near=(c.elder?Mathf.Clamp(13.6f*a.s,12,18):34)+(c.level==0?4:0);
            float mid=c.reach+(c.level<2?10:0);
            int level=d<near*near?0:d<mid*mid?1:2;
            if(level==c.level)continue;
            c.level=level;
            if(c.elder){
                world.forest.Bind(c.tree,a,level);
                if(level==1)c.tree.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }else if(level==1)world.trees.BindApproach(c.tree,a);
            else world.trees.Bind(c.tree,a,level==2);
        }
    }
    public void Tick(Vector3 p,int index)=>Tick(p,index,p);
    public void Tick(Vector3 p,int index,Vector3 eye){
        Canopy(p,eye);
        if(index!=Active)world.stories.shelters.Focus(index);
        verge.Tick(p,index);
        if(index!=Active){
            for(int j=visible.Count-1;j>=0;j--)Hide(j);
            Active=index;
            if(index<0)return;
        }else if(index<0||(p-last).sqrMagnitude<2.25f)return;
        last=p;
        for(int j=visible.Count-1;j>=0;j--){
            var a=visible[j];float r=Range(a)+4;
            if((a.P-p).sqrMagnitude>r*r)Hide(j);
        }
        foreach(var a in groups[Active]){
            float r=Range(a);
            float d=(a.P-p).sqrMagnitude;
            if(d<r*r)Show(a);
        }
    }
}
