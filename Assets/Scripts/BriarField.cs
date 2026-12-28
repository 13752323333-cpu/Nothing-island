using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static ForestMesh;
using Kind=WildAtlas.Cover;

// No per-plant updates or permanent renderers. The
// camera streams only the patches inside its current frustum. Instances are
// batched per species, distance and island, including in the shadow map.
internal sealed class BriarField : System.IDisposable {
    const int Types=(int)Kind.Count,Limit=384;
    readonly Dictionary<WildAtlas.Patch,List<WildAtlas.Plant>> trimmed=new();
    // Only clip loose sprigs. A plant with a physical shell must remain
    // visible, and the atlas kept by the island must survive scene changes.
    internal void MakeRoom(WildAtlas.Region region,CacheField.Box[] boxes){
        cached=false;
        trimmed.Clear();
        if(region==null)return;
        foreach(var cell in region.cells){
            bool near=false;
            foreach(var box in boxes)if(cell.bounds.SqrDistance(box.Foot)<(box.Cave?144:25)){near=true;break;}
            if(!near)continue;
            for(int j=cell.plants.Count-1;j>=0;j--){
                var plant=cell.plants[j];
                if(shells[(int)plant.kind])continue;
                float width=plant.kind==Kind.Hazel || plant.kind==Kind.Berries?2.49f:1.58f;
                foreach(var box in boxes){
                    if((plant.foot-box.Foot).sqrMagnitude>(box.Cave?144:25))continue;
                    var delta=box.root.InverseTransformPoint(plant.foot);
                    float z=delta.z-Clamp(delta.z,-.64f,box.Cave?7.74f:.94f);
                    if(delta.x*delta.x+z*z>=width*width)continue;
                    if(!trimmed.TryGetValue(cell,out var cut))
                        trimmed.Add(cell,cut=new List<WildAtlas.Plant>(cell.plants));
                    cut.RemoveAt(j);
                    break;
                }
            }
        }
    }
    static readonly int[,] Colours={
        // low leaves / lit tips / blossom / reeds / shale / fruit
        {0x184437,0x87c957,0xfff6bc,0x83b36f,0x626d64,0xfc6250},
        {0x714215,0xf0b230,0xffe081,0xe7b04d,0x957454,0xd25022},
        {0x043c42,0x44c88a,0xff532c,0x32a47a,0x4c6966,0xff7257},
        {0x534464,0xaabf93,0xff8fbd,0xce9bb0,0x77657f,0xcf375e},
        {0x6c391d,0xeb9036,0xffcf7c,0xe89b39,0x8e5d43,0xff5025},
        {0x272c63,0x65bcbc,0x9efbff,0x8698e6,0x485665,0x53e7ea},
        {0x005468,0x65dfc0,0xffa060,0x5acbc5,0x51607a,0xf8b438}
    };
    readonly Matrix4x4[][] batches=new Matrix4x4[Types*3][];
    readonly int[] used=new int[Types*3];
    // Cache only placements. Materials, wind, lighting, shadows and camera
    // submission stay live on every render, including photos and reflections.
    readonly List<(int group,Material paint,Matrix4x4[] poses,int count,Vector4 band)> draws=new();
    readonly Vector4[] bands=new Vector4[Types*3];
    readonly MaterialPropertyBlock fades=new MaterialPropertyBlock();
    static readonly int Band=Shader.PropertyToID("_StandRange");
    readonly Stack<Matrix4x4[]> spare=new();
    Matrix4x4 lastProjection,lastView;
    Vector3 lastPoint;
    bool cached;
    readonly Mesh[] shapes=new Mesh[Types*3],shells=new Mesh[Types];
    readonly Transform solids=new GameObject("七岛 · 山石与树桩").transform;
    internal int Obstacles=>solids.childCount;
    readonly int[] triangles=new int[Types*3];
    readonly Material[] pigments=new Material[HiddenCove.Index+1];
    readonly Plane[] planes=new Plane[6];
    readonly WildAtlas atlas;
    readonly bool instancing=SystemInfo.supportsInstancing;
    internal int rendered,faces,calls;
    internal BriarField(WildAtlas data){
        atlas=data;
        // The material is part of Resources. Unity can then see the instanced
        // variant at build time, before the seven seasonal copies exist.
        var source=Resources.Load<Material>("BriarSeason");
        string[] keys={"_LowLeaf","_SunLeaf","_Flower","_Reed","_Slate","_Fruit"};
        for(int i=0;i<pigments.Length;i++){
            var skin=pigments[i]=new Material(source){enableInstancing=instancing};
            skin.SetTexture("_Sprigs",Resources.Load<Texture2D>("OldElder/Sprigs"));
            skin.SetTexture("_Bark",Resources.Load<Texture2D>("OldElder/BarkColor"));
            for(int j=0;j<keys.Length;j++)skin.SetVector(keys[j],C(Colours[i,j]));
        }
        for(int i=0;i<shapes.Length;i++){
            new BriarShapes((Kind)(i%Types),i/Types,out shapes[i],out var shell);
            if(i<Types)shells[i]=shell;
            triangles[i]=(int)shapes[i].GetIndexCount(0)/3;
        }
        // All seven islands share just three cooked meshes. Use exactly
        // the matrix used for instancing, including the cross-slope tilt.
        foreach(var region in atlas.regions)foreach(var patch in region.cells)foreach(var point in patch.plants){
            var shell=shells[(int)point.kind];
            if(!shell)continue;
            var obj=new GameObject(shell.name){layer=IslandContact.Layer};
            var tr=obj.transform;
            tr.SetParent(solids,false);
            tr.SetPositionAndRotation(point.foot,point.pose.rotation);
            tr.localScale=point.pose.lossyScale;
            obj.AddComponent<MeshCollider>().sharedMesh=shell;
        }
    }
    void Seal(int group,Material material){
        int count=used[group];
        if(count==0)return;
        draws.Add((group,material,batches[group],count,bands[group]));
        batches[group]=null;
        used[group]=0;
    }
    void Submit(int group,Material material,Matrix4x4[] poses,int count,Vector4 band,Camera eye){
        fades.SetVector(Band,band);
        var options=new RenderParams(material){
            shadowCastingMode=group<Types?ShadowCastingMode.TwoSided:ShadowCastingMode.Off,
            camera=eye,matProps=fades,receiveShadows=true,lightProbeUsage=LightProbeUsage.Off,
            motionVectorMode=MotionVectorGenerationMode.Camera
        };
        rendered+=count;faces+=triangles[group]*count;calls++;
        if(instancing)Graphics.RenderMeshInstanced(options,shapes[group],0,poses,count);
        else for(int i=0;i<count;i++)Graphics.RenderMesh(options,shapes[group],0,poses[i]);
    }
    internal void Render(Camera eye){
        rendered=faces=calls=0;
        if(!eye || !pigments[0])return;
        Vector3 p=eye.transform.position;
        if(p.y< -61 || p.y>601)return;
        var projection=eye.projectionMatrix;
        var view=eye.worldToCameraMatrix;
        if(!cached || !lastPoint.Equals(p) || !lastProjection.Equals(projection) || !lastView.Equals(view)){
            foreach(var draw in draws)spare.Push(draw.poses);
            draws.Clear();
            GeometryUtility.CalculateFrustumPlanes(projection*view,planes);
            Collect(p);
            cached=true;lastPoint=p;lastProjection=projection;lastView=view;
        }
        foreach(var draw in draws)Submit(draw.group,draw.paint,draw.poses,draw.count,draw.band,eye);
    }
    void Collect(Vector3 p){
        foreach(var region in atlas.regions){
            float high=VistaFade.Rise(24,74,p.y-region.origin.y);
            float far=Lerp(132,548,high);
            float limit=region.radius*1.38f+far;
            if((p-region.origin).sqrMagnitude>limit*limit)continue;
            DrawPatches(p,high,far,pigments[region.id],region.cells);
        }
        foreach(var rim in atlas.rims){
            float limit=rim.radius*1.22f+134;
            if((p-rim.Center).sqrMagnitude>limit*limit)continue;
            DrawPatches(p,0,132,pigments[rim.season],rim.cells);
        }
    }
    void DrawPatches(Vector3 p,float high,float far,Material pigment,System.Collections.Generic.List<WildAtlas.Patch> cells){
        float far2=far*far;
        for(int i=0;i<bands.Length;i++)
            bands[i]=VistaFade.Stand((Kind)(i%Types),i/Types,high,instancing);
        foreach(var cell in cells){
            if(cell.bounds.SqrDistance(p)>far2 || !GeometryUtility.TestPlanesAABB(planes,cell.bounds))continue;
            foreach(var plant in trimmed.TryGetValue(cell,out var subset)?subset:cell.plants){
                float dist=(plant.foot-p).sqrMagnitude;
                // Submit both only in a handoff band. Preserve the plant's
                // world pose and leave all colliders out of the render pool.
                for(int k=(int)plant.kind;k<bands.Length;k+=Types){
                    var band=bands[k];
                    if(!instancing && k>=2*Types && plant.kind!=Kind.Sapling)break;
                    if(dist>=band.w*band.w)continue;
                    if(band.x>=0 && dist<=band.x*band.x)break;
                    batches[k]??=spare.Count>0?spare.Pop():new Matrix4x4[Limit];
                    batches[k][used[k]++]=plant.pose;
                    if(used[k]>=Limit)Seal(k,pigment);
                    if(dist<=band.z*band.z)break;
                }
            }
        }
        for(int i=0;i<used.Length;i++)Seal(i,pigment);
    }
    public void Dispose(){
        if(solids){solids.gameObject.SetActive(false);IslandResources.Free(solids.gameObject);}
        foreach(var mesh in shells)IslandResources.Free(mesh);
        foreach(var mesh in shapes)IslandResources.Free(mesh);
        foreach(var paint in pigments)IslandResources.Free(paint);
    }
}
