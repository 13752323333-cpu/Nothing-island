using UnityEngine;
using UnityEngine.Rendering;

// Shared species meshes and one material. The pose vector belongs to a renderer,
// never to a material instance. Changing LOD cannot restart the gait or blink.
internal sealed class ForestFriends : System.IDisposable {
    static readonly string[] Names={"MossFrog","Bramble","DewSnail","Swift"};
    static readonly int Motion=Shader.PropertyToID("_Creature");
    readonly Material paint=new Material(Resources.Load<Shader>("ForestFriends"));
    readonly MaterialPropertyBlock pose=new MaterialPropertyBlock();
    readonly Mesh[] models=new Mesh[Names.Length*2];
    Mesh firefly;
    internal static Mesh Beetle(){
        var source=new ForestMesh(642,ForestMesh.Detail.Distant);
        new LanternBeetle(source).Build();
        var mesh=source.Bake("Lantern beetle");
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(1.91f,1.65f,1.73f));
        return mesh;
    }
    internal void Flash(Vector3 at,Quaternion angle,float pulse,float air,AnimalDay animal){
        if(!firefly){
            firefly=Beetle();
            firefly.UploadMeshData(true);
        }
        var matrix=Matrix4x4.TRS(at,angle,Vector3.one*LanternBeetle.Length);
        pose.SetVector(AnimalDay.Pose,animal.Shape);
        pose.SetVector(Motion,new Vector4(animal.time+animal.phase,air,pulse,4));
        Graphics.DrawMesh(firefly,matrix,paint,0,null,0,pose,ShadowCastingMode.Off,false);
    }
    internal sealed class Body {
        readonly ForestFriends gallery;
        readonly MeshFilter filter;
        readonly MeshRenderer view;
        readonly int kind;
        bool near;
        internal readonly Transform root;
        internal Body(ForestFriends source,int species,Vector3 where){
            gallery=source;kind=species;
            var obj=new GameObject(Names[kind]);
            filter=obj.AddComponent<MeshFilter>();
            view=obj.AddComponent<MeshRenderer>();
            view.sharedMaterial=gallery.paint;
            view.shadowCastingMode=kind==3?ShadowCastingMode.Off:ShadowCastingMode.On;
            root=obj.transform;root.position=where;
            root.localScale=Vector3.one*WildSize.Forest(kind,1);
            Pose(0,0,0,0);
        }
        internal void Pose(float clock,float jump,float alert,float distanceSq,Vector4 habit=default){
            float radius=kind==3?21:11;
            if(near)radius+=2;
            bool close=distanceSq<radius*radius;
            if(near!=close || !filter.sharedMesh){
                near=close;
                filter.sharedMesh=gallery.models[2*kind+(near?0:1)];
            }
            gallery.pose.SetVector(AnimalDay.Pose,habit);
            gallery.pose.SetVector(Motion,new Vector4(clock,jump,alert,kind));
            view.SetPropertyBlock(gallery.pose);
        }
    }
    internal ForestFriends(){
        for(int i=0;i<models.Length;i++){
            bool near=i%2==0;
            int kind=i/2;
            var source=new ForestMesh(571+kind,ForestMesh.Detail.Distant);
            new WoodlandAnimal(source,near).Make(kind);
            var mesh=source.Bake(Names[kind]+(near?" • detail":" • silhouette"));
            var bounds=mesh.bounds;
            bounds.Expand(kind==3?new Vector3(.2f,1.9f,.6f):new Vector3(.25f,.35f,.74f));
            mesh.bounds=bounds;
#if UNITY_EDITOR
            WoodlandAnimal.Validate(mesh,kind,near);
#endif
            mesh.UploadMeshData(true);
            models[i]=mesh;
        }
    }
    internal Body Spawn(int id,Vector3 at)=>new Body(this,id,at);
    internal static int Species(string name)=>name switch{"MossFrog"=>0,"Bramble"=>1,"DewSnail"=>2,"Swift"=>3,_=>-1};
    public void Dispose(){
        foreach(var model in models)IslandResources.Free(model);
        IslandResources.Free(firefly);
        IslandResources.Free(paint);
    }
}
