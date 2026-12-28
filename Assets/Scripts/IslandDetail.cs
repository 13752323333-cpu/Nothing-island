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
        public Vector3 full;
        public float growth;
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
        if(herb && !Rooted(world,a))return true;
        // The profile of the bridge, river and falls should not change when
        // 'Nearby' crosses the flight limit. Leave these on the land itself.
        if(a.n=="RootSpan" || a.n=="Banks" || a.n=="Cascade" || a.n=="Pads"){
            var fixedPart=world.Part(a.n,null,a.P);
            world.BindDetail(fixedPart,a);
            fixedPart.rotation=Quaternion.Euler(0,a.r,0);
            fixedPart.localScale=new Vector3(a.s,a.h,a.s);
            return true;
        }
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
            bool wide=a.n.StartsWith("Grass");
            if(!wide && !herb)return false;
            float radius=wide?200:a.n=="Sedge"||a.n=="Fern"?23:31;
            groups[a.isle].Add(new Prop{place=a,range=radius});
        }
        return true;
    }
    internal static bool Rooted(Meadow world,Place a){
        if(a.isle==5 || TrailShelters.Beneath(world.chart,a))return false;
        if(a.tilt.w<=0 || (a.tilt*Vector3.up).y<.55f)return false;
        var water=world.pools.At(a.P);
        return water==null || a.y>=water.level-(a.n=="Sedge"?.131f:.024f);
    }
    void Show(Prop prop){
        var a=prop.place;
        if(!pool.TryGetValue(a.n,out var stash))pool[a.n]=stash=new Stack<Transform>();
        var o=stash.Count==0?world.Part(a.n,null,a.P):stash.Pop();
        world.BindDetail(o,a);
        var turn=Quaternion.Euler(0,a.r,0);
        if(a.n=="Sedge")turn=a.tilt*turn;
        else if(a.n=="Fern")turn=Quaternion.Slerp(Quaternion.identity,a.tilt,.65f)*turn;
        o.SetPositionAndRotation(a.P,turn);
        float size=1;
        if(a.n=="Mistcap"||a.n=="Honeycap")size=.26f+.16f*Mathf.PerlinNoise(a.x,a.z);
        if((a.n=="Sedge"||a.n=="Fern") && world.trees.paths.LowCover(a.isle,a.P))size=.52f;
        prop.full=new Vector3(a.s,a.h,a.s)*size;prop.growth=1;
        o.localScale=prop.full;o.gameObject.SetActive(true);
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
            refresh=true;
        }else if(index<0)return;

        // Contacts and the verge above still advance when the player stands still.
        // Prop visibility and scale depend only on these two positions.
        if(!refresh && p.Equals(scaleFeet) && eye.Equals(scaleEye))return;
        scaleFeet=p;scaleEye=eye;
        if(refresh || (p-last).sqrMagnitude>1 || (eye-lastLens).sqrMagnitude>1){
            refresh=false;last=p;lastLens=eye;
            foreach(var prop in groups[index]){
                if(prop.view!=null)continue;
                float r=prop.range+1.1f;
                if(Nearer(prop,p,eye)<r*r)Show(prop);
            }
        }
        // Soften the last few metres around *both* the player and the eye.
        // The mesh keeps its contact point. A cut to a dialogue camera can
        // reveal a patch of foreground before the traveller reaches it.
        float bank=VistaFade.Coast(world,index,p);
        for(int j=visible.Count-1;j>=0;j--){
            var prop=visible[j];
            float r=prop.range;
            float d=Nearer(prop,p,eye);
            if(d>(r+3)*(r+3)){Hide(j);continue;}
            if(bank==1 && prop.growth==1 && d<r*r*(.66f*.66f))continue;
            float size=Mathf.Max(.0002f,bank*Mathf.SmoothStep(0,1,Mathf.InverseLerp(r,r*.66f,Mathf.Sqrt(d))));
            if(Mathf.Abs(size-prop.growth)<.002f)continue;
            prop.growth=size;
            var scale=prop.full;
            // Preserve some width as the herb disappears below its neighbours.
            float width=Mathf.Sqrt(size);
            prop.view.localScale=new Vector3(scale.x*width,scale.y*size,scale.z*width);
        }
    }

    bool refresh;
    Vector3 lastLens,scaleFeet,scaleEye;
    static float Nearer(Prop prop,Vector3 feet,Vector3 eye){
        var at=prop.place.P;
        return Mathf.Min((at-feet).sqrMagnitude,(at-eye).sqrMagnitude);
    }
}
