using UnityEngine;
using System.Collections.Generic;

// Small ground props follow the traveller. Forest silhouettes stay anchored
// on every island and change mesh with the viewing distance, even mid-flight.
public sealed class IslandDetail {
    readonly Meadow world;
    readonly WildGarden verge;
    sealed class Prop {
        public Place place;
        public float range;
        public Transform view;
    }
    readonly List<Prop>[] groups;
    readonly Dictionary<string,Stack<Transform>> pool=new Dictionary<string,Stack<Transform>>();
    readonly List<Prop> visible=new List<Prop>();
    readonly List<HangingBell> chimes=new List<HangingBell>();
    sealed class Crown {
        public Place place;
        public Transform tree;
        public bool elder;
        public int level=2;
        public float near,reach;
    }
    readonly List<Crown> crowns=new List<Crown>();
    Vector3 last,lastEye,lastFeet;
    bool sampled;
    public int Active {get;private set;}=-1;
    public IslandDetail(Meadow m) {
        world=m;verge=new WildGarden(m);
        groups=new List<Prop>[m.chart.islands.Length];
        for(int i=0;i<groups.Length;i++) groups[i]=new List<Prop>();
    }
    public bool Track(Place a) {
        if(a.isle<0)return false;
        if(a.n=="Stone")return true; // Batched together with the rigid world.
        bool herb=a.n=="Sedge" || a.n=="Fern" || a.n=="Mistcap" || a.n=="Honeycap";
        if(herb && (a.isle==5 || TrailShelters.Beneath(world.chart,a)))return true;
        if(a.n=="Chimes"){GroveCarvings.Gate(a,world.trees.wood,chimes);return true;}
        bool tree=a.n=="Fir"||a.n=="Elder"||a.n=="Cherry"||a.n=="Laurel"||a.n=="Maple";
        if(tree){
            var far=world.Part("Thicket",null,a.P);
            bool elder=world.forest.Owns(a);
            if(elder || world.trees.Owns(a)){
                far.rotation=Quaternion.Euler(0,a.r,0);
                far.localScale=new Vector3(a.s,a.h,a.s);
                if(elder)world.forest.Bind(far,a,2);
                else world.trees.Bind(far,a,true);
            }else far.localScale=Vector3.one*a.s*(a.n=="Elder"?1:.55f);
            float width=a.isle==4?146:a.isle==0?116:a.isle==2?113:98;
            crowns.Add(new Crown{place=a,tree=far,elder=elder,
                near=elder?Mathf.Clamp(13.6f*a.s,12,18):34,
                reach=width*Mathf.Clamp(Mathf.Sqrt(a.s),.85f,1.23f)});
        }else{
            bool wide=a.n=="RootSpan"||a.n=="Cascade"||a.n=="Banks"||a.n=="Pool"||a.n=="Pads"||a.n.StartsWith("Grass");
            if(!wide && !herb)return false;
            float radius=wide?200:a.n=="Sedge"||a.n=="Fern"?23:31;
            groups[a.isle].Add(new Prop{place=a,range=radius});
        }
        return true;
    }
    void Show(Prop prop){
        var a=prop.place;
        if(!pool.TryGetValue(a.n,out var stash))pool[a.n]=stash=new Stack<Transform>();
        var o=stash.Count==0?world.Part(a.n,null,a.P):stash.Pop();
        world.BindDetail(o,a);
        var turn=Quaternion.Euler(0,a.r,0);
        if(a.n=="Sedge" && a.tilt.w>0)turn=a.tilt*turn;
        o.SetPositionAndRotation(a.P,turn);
        float size=1;
        if(a.n=="Mistcap"||a.n=="Honeycap")size=.26f+.16f*Mathf.PerlinNoise(a.x,a.z);
        if((a.n=="Sedge"||a.n=="Fern") && world.trees.paths.LowCover(a.isle,a.P))size=.52f;
        o.localScale=new Vector3(a.s,a.h,a.s)*size;o.gameObject.SetActive(true);
        prop.view=o;visible.Add(prop);
    }
    void Hide(int i){
        var prop=visible[i];
        prop.view.gameObject.SetActive(false);pool[prop.place.n].Push(prop.view);
        prop.view=null;
        visible[i]=visible[visible.Count-1];visible.RemoveAt(visible.Count-1);
    }
#if UNITY_EDITOR
    public void Validate(int expected){
        verge.Validate();
        if(Active!=expected||(expected<0?visible.Count!=0:visible.Count==0))throw new System.Exception("Wrong active island");
        var live=new HashSet<Place>();
        foreach(var prop in visible)
            if(!live.Add(prop.place)||prop.place.isle!=expected||!prop.view.gameObject.activeSelf)
                throw new System.Exception("Leaked or duplicate detail");
        foreach(var crown in crowns){
            var a=crown.place;
            var tree=crown.tree;
            var mesh=tree.GetComponent<MeshFilter>().sharedMesh;
            if(!tree.gameObject.activeSelf || live.Contains(a) || mesh==null ||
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
    void Canopy(Vector3 feet,Vector3 eye){
        if(sampled && (lastEye-eye).sqrMagnitude<2.25f && (lastFeet-feet).sqrMagnitude<2.25f)return;
        sampled=true;lastEye=eye;lastFeet=feet;
        foreach(var c in crowns){
            var a=c.place;
            // A long panorama boom may have a completely different foreground.
            float d=Mathf.Min((a.P-eye).sqrMagnitude,(a.P-feet).sqrMagnitude);
            float near=c.near+(c.level==0?4:0);
            float mid=c.reach+(c.level<2?10:0);
            int level=d<near*near?0:d<mid*mid?1:2;
            if(level==c.level)continue;
            c.level=level;
            if(c.elder)world.forest.Bind(c.tree,a,level);
            else if(level==1)world.trees.BindApproach(c.tree,a);
            else world.trees.Bind(c.tree,a,level==2);
        }
    }
    public void Tick(Vector3 p,int index)=>Tick(p,index,p);
    public void Tick(Vector3 p,int index,Vector3 eye){
        Canopy(p,eye);
        Vector3? guest=world.wake.Guest(out var q)?q:null;
        // Each hinge already gates its own contact. Another bell struck by
        // a companion in the same frame must keep its position and attack.
        foreach(var bell in chimes)
            if(bell.Step(world.wake.Delta,p,guest))world.Sound?.Reply(IslandSound.Fx.Chimes,bell.Point,.158f,22,0,bell.Pitch);
        if(index!=Active)world.stories.shelters.Focus(index);
        verge.Tick(p,index);
        if(index!=Active){
            for(int j=visible.Count-1;j>=0;j--)Hide(j);
            Active=index;
            if(index<0)return;
        }else if(index<0||(p-last).sqrMagnitude<2.25f)return;
        last=p;
        for(int j=visible.Count-1;j>=0;j--){
            var prop=visible[j];float r=prop.range+4;
            if((prop.place.P-p).sqrMagnitude>r*r)Hide(j);
        }
        foreach(var prop in groups[Active])
            if(prop.view is null && (prop.place.P-p).sqrMagnitude<prop.range*prop.range)Show(prop);
    }
}
