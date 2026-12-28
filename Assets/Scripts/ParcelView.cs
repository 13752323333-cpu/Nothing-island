using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;

// Chunk colliders share the same contact layer as paths, stairs and roofs.
internal sealed partial class ParcelView : IDisposable {
    readonly Material timber;
    readonly DewCraft craft;
    readonly HearthMap map;
    readonly Action<HearthMap.House> leave;
    readonly Transform root=new GameObject("营造 · 群岛").transform;
    readonly Transform actors=new GameObject("营造 · 邻居").transform;
    readonly Dictionary<Cell,Transform> chunks=new Dictionary<Cell,Transform>();
    readonly Dictionary<Cell,HearthMap.House> furniture=new Dictionary<Cell,HearthMap.House>();
    readonly Dictionary<Cell,Transform> pets=new Dictionary<Cell,Transform>();
    readonly Dictionary<Cell,int> growth=new Dictionary<Cell,int>();
    readonly Dictionary<Cell,Bounds> soft=new Dictionary<Cell,Bounds>();
    readonly HashSet<Cell> rebuild=new HashSet<Cell>();
    readonly Collider[] test=new Collider[24];
    readonly Transform marker;
    readonly Transform[,] edges=new Transform[2,12];
    readonly Transform[] rails=new Transform[2];
    internal readonly ParcelLand land;
    int lastTime;
    internal int Count=>chunks.Count;
    static readonly Vector3 Y=Vector3.up;
    static Cell Chunk(Cell q)=>new Cell(q.x>>3,q.y>>3,q.z>>3);
    internal ParcelView(ParcelLand data,Material wood,DewCraft kit,HearthMap homes,Action<HearthMap.House> exit){
        land=data;timber=wood;craft=kit;map=homes;leave=exit;
        marker=new GameObject("营造 · 边界").transform;
        marker.SetParent(root,false);
        for(int i=0;i<2;i++){
            rails[i]=new GameObject(i==0?"可用":"受阻").transform;
            rails[i].SetParent(marker,false);
            var mesh=new ForestMesh(273,ForestMesh.Detail.Distant);
            mesh.Box(Vector3.zero,Vector3.one,i==0?new Color(.46f,1,.74f):new Color(1,.21f,.095f),8,false);
            var tr=edges[i,0]=mesh.Place("格线",timber,Vector3.zero,false);
            tr.SetParent(rails[i],false);
            tr.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int j=1;j<12;j++)edges[i,j]=UnityEngine.Object.Instantiate(tr,rails[i],false);
        }
        Hide();
        foreach(var pair in land.all)Changed(pair.Key,default,pair.Value);
        land.Changed+=Changed;
        Flush();
    }
    internal void Show(Bounds b,bool allowed){
        marker.position=b.center;
        marker.gameObject.SetActive(true);
        rails[0].gameObject.SetActive(allowed);rails[1].gameObject.SetActive(!allowed);
        // Keep the outline narrow even when previewing a thirty-metre wall.
        int edge=0;
        for(int axis=0;axis<3;axis++)for(int a=-1;a<=1;a+=2)for(int c=-1;c<=1;c+=2){
            int h=(axis+1)%3,v=(axis+2)%3;
            var tr=edges[allowed?0:1,edge++];
            Vector3 pos=Vector3.zero,size=Vector3.one*.033f;
            pos[h]=(b.extents[h]+.013f)*a;pos[v]=(b.extents[v]+.013f)*c;
            size[axis]=b.size[axis]+.055f;
            tr.localPosition=pos;tr.localScale=size;
        }
    }
    internal void Hide()=>marker.gameObject.SetActive(false);
    void Changed(Cell q,TileData old,TileData v){
        rebuild.Add(Chunk(q));
        // Joining a ridge or a gable can change the next chunk even when
        // neither the old nor the new piece fills a complete grid cell.
        if(old.Block!=v.Block || old.kind==Piece.Roof || v.kind==Piece.Roof ||
            old.kind==Piece.Window || v.kind==Piece.Window)
            foreach(var d in ParcelLand.Sides)rebuild.Add(Chunk(q+d));
        if(old.kind==Piece.Roof || v.kind==Piece.Roof)
            foreach(var d in ParcelLand.Sides)if(d.y==0)rebuild.Add(Chunk(q+Cell.up+d));
        if(old.Block && v.Block)return;
        if(v.Crop || v.Tree)growth[q]=v.Stage(land.time);else growth.Remove(q);
        if(!v.Block && v.kind!=0)soft[q]=ParcelLand.Shape(q,v);else soft.Remove(q);
        PenChange(q,old,v);
        if(old.kind==v.kind)return;
        if(pets.Remove(q,out var pet))DewCraft.Release(pet);
        if(v.Animal){
            var tr=craft.Pet((int)v.kind-(int)Piece.Hare,actors);
            tr.position=v.Foot(q);
            pets.Add(q,tr);
        }
        if(furniture.Remove(q,out var was)){
            leave?.Invoke(was);map.houses.Remove(was);DewCraft.Release(was.origin);
        }
        if(v.kind!=Piece.Bench && v.kind!=Piece.Desk)return;
        var anchor=new GameObject("家园 · "+ParcelLand.Name(v.kind)).transform;
        anchor.SetParent(root,false);
        anchor.SetPositionAndRotation(v.Foot(q),Quaternion.Euler(0,90*v.turn,0));
        var h=new HearthMap.House(anchor.name,anchor,4,null);
        int volume=Abs((q.x*31+q.z*73+q.y*5)%36);
        if(v.kind==Piece.Bench)h.Bench(Y*.52f,Vector3.back,0,volume);
        else h.Place(HearthMap.Use.Read,"翻开桌上的书",Vector3.back*1.09f,Y*.91f,1.6f,volume);
        map.houses.Add(h);furniture.Add(q,h);
    }
    internal void Flush(){
        if(lastTime!=land.time){
            lastTime=land.time;
            foreach(var pair in land.living){
                if(pair.Value.Animal)continue;
                int stage=pair.Value.Stage(lastTime);
                if(growth[pair.Key]==stage)continue;
                growth[pair.Key]=stage;rebuild.Add(Chunk(pair.Key));
            }
        }
        if(rebuild.Count==0)return;
        foreach(var key in rebuild){
            if(chunks.Remove(key,out var old))IslandResources.FreeMeshes(old,true);
            Cell start=key*8;
            ForestMesh m=null;
            for(int y=0;y<8;y++)for(int z=0;z<8;z++)for(int x=0;x<8;x++){
                Cell q=start+new Cell(x,y,z);
                var v=land.Get(q);
                if(v.kind==0)continue;
                m??=new ForestMesh(key.GetHashCode(),ForestMesh.Detail.Distant);
                ParcelArt.Draw(m,land,q,v,start);
            }
            if(m==null || m.VertexCount==0)continue;
            var tr=m.Place("营造 · "+key,timber,start,true);
            tr.SetParent(root,true);chunks.Add(key,tr);
        }
        rebuild.Clear();Physics.SyncTransforms();
    }
    internal void Roam(float clock,Vector3 master,Vector3 eye,AnimalDays world=null,bool guest=false){
        SettlePets(world,guest);
        foreach(var pair in pets){
            Cell q=pair.Key;var tr=pair.Value;var v=land.Get(q);
            int id=(int)v.kind-(int)Piece.Hare;
            var origin=v.Foot(q);
            bool follow=v.turn==1 && (origin-master).sqrMagnitude<48*48;
            var anchor=follow?master:origin;
            bool visible=(eye-anchor).sqrMagnitude<108*108;
            if(tr.gameObject.activeSelf!=visible)tr.gameObject.SetActive(visible);
            if(!visible)continue;
            tr.localScale=Vector3.one*WildSize.Pen(id,v.level,land.wildHomes.Contains(q));
            if(life!=null){
                var day=minds[q];
                if(visiting)day.Think(life,-1);
                else day=life.Get(day.key,(AnimalKind)id);
                day.AtHome(life,tr,anchor,follow?1.72f:1.16f,DewLedger.Animals[id],true);
                continue;
            }
            float age=clock*.57f+Abs((q.x*43+q.z*73)%173);
            float phase=age+.77f*Sin(age);
            Vector3 path=new Vector3(Sin(phase),0,Cos(phase*1.37f));
            var at=anchor+path*(follow?1.65f:1.21f);
            var reach=at-anchor;
            if(reach.sqrMagnitude>.01f)
                at=anchor+reach.normalized*IslandContact.Reach(anchor+Y*.38f,reach.normalized,reach.magnitude,.19f);
            float y=IslandContact.Surface(at,.45f);
            if(Abs(y-anchor.y)>.62f)at=follow?master:origin;
            else at.y=y;
            float bob=Sin(age*7);
            if(id>=3)at.y+=.89f+.21f*bob;
            else at.y+=.048f+(id==0?.12f:.035f)*Max(0,bob);
            var turn=new Vector3(Cos(phase),0,-1.37f*Sin(phase*1.37f));
            tr.SetPositionAndRotation(at,turn.sqrMagnitude>.001f?Quaternion.LookRotation(turn):tr.rotation);
        }
    }
    internal bool Free(Bounds b){
        int n=Physics.OverlapBoxNonAlloc(b.center,b.extents,test,Quaternion.identity,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        if(n==test.Length)return false;
        for(int i=0;i<n;i++)if(!test[i].transform.IsChildOf(root))return false;
        return true;
    }
    internal struct Aim {
        internal Cell target,next;
        internal bool existing;
        internal byte lift;
    }
    internal bool Pick(Ray ray,Piece k,out Aim aim){
        aim=default;
        float near=30;
        bool found=Physics.Raycast(ray,out var hit,near,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
        if(found)near=hit.distance;
        bool focus=false;Cell at=default;
        foreach(var pair in soft)if(pair.Value.IntersectRay(ray,out float d) && d>0 && d<near){
            near=d;at=pair.Key;focus=true;
        }
        foreach(var pair in pets){
            var tr=pair.Value;
            if(!tr.gameObject.activeSelf)continue;
            int id=(int)land.Get(pair.Key).kind-(int)Piece.Hare;
            float growth=tr.localScale.x/WildSize.Pet(id);
            var center=tr.position+Y*(WildSize.Centre(id)*growth);
            var box=new Bounds(center,Vector3.one*Max(.88f,2*WildSize.Radius(id)*growth));
            if(!box.IntersectRay(ray,out float d) || d<=0 || d>=near)continue;
            near=d;at=pair.Key;focus=true;
        }
        if(focus){
            aim.target=at;aim.existing=true;
            var old=land.Get(at);
            aim.next=old.kind==Piece.Bed && new TileData(k).Crop?at:at+Cell.up;
            return true;
        }
        if(!found)return false;
        if(hit.transform.IsChildOf(root)){
            var q=Cell.FloorToInt(hit.point-hit.normal*.023f);
            aim.target=land.Owner(q);aim.existing=land.Get(aim.target).kind!=0;
            aim.next=q+Cell.RoundToInt(hit.normal);
            return true;
        }
        var site=hit.point+hit.normal*.015f;
        var cell=Cell.FloorToInt(site);
        if(new TileData(k).Grounded){
            aim.lift=(byte)Clamp(RoundToInt((site.y-cell.y)*100),0,99);
        }else cell.y=RoundToInt(site.y);
        aim.next=cell;
        return true;
    }
    public void Dispose(){
        land.Changed-=Changed;
        foreach(var house in furniture.Values){leave?.Invoke(house);map.houses.Remove(house);}
        DewCraft.Release(actors);
        IslandResources.FreeMeshes(root,true);
    }
}
