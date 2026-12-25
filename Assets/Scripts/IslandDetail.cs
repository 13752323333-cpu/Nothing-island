using UnityEngine;
using System.Collections.Generic;

// Distant islands keep their terrain, landmarks and a thin layer of simple crowns.
// Only one island owns the small models. Reuse renderers on the next landing.
public sealed class IslandDetail {
    readonly Meadow world;
    readonly WildGarden verge;
    readonly List<Place>[] groups;
    readonly Dictionary<string,Stack<Transform>> pool=new Dictionary<string,Stack<Transform>>();
    readonly List<Place> visible=new List<Place>();
    readonly Dictionary<Place,Transform> live=new Dictionary<Place,Transform>();
    readonly Dictionary<Place,Transform> crowns=new Dictionary<Place,Transform>();
    Vector3 last;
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
        groups[a.isle].Add(a);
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
            crowns.Add(a,far);
        }
        return true;
    }
    void Show(Place a){
        if(live.ContainsKey(a))return;
        if(!pool.TryGetValue(a.n,out var stash))pool[a.n]=stash=new Stack<Transform>();
        var o=stash.Count==0?world.Part(a.n,null,a.P):stash.Pop();
        // A pooled trunk can reappear on another island. Rebind by placement.
        world.BindDetail(o,a);
        o.SetPositionAndRotation(a.P,Quaternion.Euler(0,a.r,0));
        float size=1;
        if(a.n=="Mistcap"||a.n=="Honeycap")size=.26f+.16f*Mathf.PerlinNoise(a.x,a.z);
        o.localScale=new Vector3(a.s,a.h,a.s)*size;o.gameObject.SetActive(true);
        if(crowns.TryGetValue(a,out var tree))tree.gameObject.SetActive(false);
        live.Add(a,o);visible.Add(a);
    }
    void Hide(int i){
        var a=visible[i];var o=live[a];
        o.gameObject.SetActive(false);pool[a.n].Push(o);
        if(crowns.TryGetValue(a,out var tree))tree.gameObject.SetActive(true);
        live.Remove(a);visible[i]=visible[visible.Count-1];visible.RemoveAt(visible.Count-1);
    }
#if UNITY_EDITOR
    public void Validate(int expected){
        verge.Validate();
        if(Active!=expected||(expected<0?live.Count!=0:live.Count==0))throw new System.Exception("Wrong active island");
        foreach(var e in live)
            if(e.Key.isle!=expected||!e.Value.gameObject.activeSelf)throw new System.Exception("Leaked detail");
        foreach(var pair in live){
            if(pair.Key.n!="Elder")continue;
            var mesh=pair.Value.GetComponent<MeshFilter>().sharedMesh;
            var material=pair.Value.GetComponent<MeshRenderer>().sharedMaterial;
            bool special=world.forest.Owns(pair.Key);
            if((world.forest.Matches(pair.Key,mesh,0)||world.forest.Matches(pair.Key,mesh,1))!=special || (material.shader.name=="Kongling/OldElder")!=special)
                throw new System.Exception("An Elder renderer was reused with the wrong model or bark");
            if(special && (mesh.GetIndexCount(0)>45000 || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)))
                throw new System.Exception("Invalid elder triangle budget or tangent data");
        }
        foreach(var a in groups[0]){
            if(a.n!="Elder")continue;
            if(!world.forest.Owns(a)||!world.forest.Matches(a,crowns[a].GetComponent<MeshFilter>().sharedMesh,2)||
                live.ContainsKey(a)==crowns[a].gameObject.activeSelf)
                throw new System.Exception("Unbound or duplicated grove elder");
        }
        foreach(var stack in pool.Values)foreach(var o in stack)
            if(o.gameObject.activeSelf)throw new System.Exception("Pooled prop is visible");
    }
#endif
    static float Range(Place a){
        if(a.n.StartsWith("Grass")||a.n=="Pool"||a.n=="RootSpan"||a.n=="Banks"||a.n=="Cascade"||a.n=="Pads")return 200;
        return a.n=="Sedge"||a.n=="Fern"?23:a.n=="Stone"?53:a.n=="Elder"?33:31;
    }
    public void Tick(Vector3 p,int index){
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
            if(index==0 && a.n=="Elder" && live.TryGetValue(a,out var tree) && world.forest.Owns(a))
                world.forest.Detail(tree,a,d);
        }
    }
}
