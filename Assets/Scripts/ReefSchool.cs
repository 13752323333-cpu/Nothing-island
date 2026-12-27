using UnityEngine;

// A sea owns only two meshes per species, shared by the entire school.
// Both are children of the existing root so FreeMeshes can also retire
// whichever LOD was invisible at the time of a dive or a scene change.
public sealed partial class DeepSea {
    Material veil;
    static readonly int FinBeat=Shader.PropertyToID("_FinBeat");
    MaterialPropertyBlock stroke;
    readonly MeshRenderer[][] fishViews=new MeshRenderer[38][];
    readonly float[] beat=new float[38],alarm=new float[38];
    static readonly float[] Frequency={2.7f,5.6f,2.52f,2.18f,2.39f,7.98f,3.91f};

    static void SetBounds(Transform piece,int species){
        var mesh=piece.GetComponent<MeshFilter>().sharedMesh;
        var bounds=mesh.bounds;
        bounds.Expand(species==3?1.86f:species==0?.91f:species==4?1.23f:.67f);
        mesh.bounds=bounds;
    }
    Transform Swimmer(int species,string label){
        Transform body=null;
        var levels=new LOD[2];
        for(int i=0;i<2;i++){
            bool close=i==0;
            string name=close?label:label+" · 远景";
            var shell=Add(ReefAnimal.Make(species,close,bud,light,green),name);
            if(close)body=shell;
            else shell.SetParent(body,true);
            SetBounds(shell,species);
            var skin=shell.GetComponent<MeshRenderer>();
            if(species==0){
                if(!veil)veil=new Material(Resources.Load<Shader>("MoonVeil"));
                var crown=Add(ReefAnimal.Veil(close),"月冠薄伞");
                crown.SetParent(shell,true);
                SetBounds(crown,species);
                var soft=crown.GetComponent<MeshRenderer>();
                soft.sharedMaterial=veil;
                levels[i]=new LOD(close?.08f:0,new Renderer[]{skin,soft});
            }else levels[i]=new LOD(close?.079f:0,new Renderer[]{skin});
        }
        var lod=body.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(levels);
        lod.RecalculateBounds();
        return body;
    }
    void Populate(){
        // IslandGame constructs DeepSea while the scene is deserializing.
        // Create the native block when the water cell opens on the main thread.
        stroke??=new MaterialPropertyBlock();
        int young=isle==TideMoment.Whale?1:26;
        for(int j=0;j<animals.Length;j++){
            bool fry=j>=young;
            if(j==0 && isle==TideMoment.Whale){
                var singer=new ForestMesh(isle*5);
                singer.SongWhale();
                animals[j]=Add(singer,Fauna[isle]);
            }else if(j==0 || j==young){
                animals[j]=Swimmer(fry?5:isle,fry?"引路鱼":Fauna[isle]);
            }else{
                animals[j]=Object.Instantiate(animals[fry?young:0],root);
            }
            float scale=SchoolScale(isle,j,fry);
            animals[j].localScale=Vector3.one*scale;
            fishViews[j]=animals[j].GetComponentsInChildren<MeshRenderer>();
        }
    }

    // Integrate the phase instead of sampling the animal's world position.
    // Turns and pauses keep the same rhythm. A nearby second swimmer can
    // accelerate it just as the local diver can, without snapping a fin.
    void Stroke(int j,int species,float t,float dt,Vector3 center,Vector3 feet,float radius,float tempo=1){
        float d2=(center-feet-Y).sqrMagnitude;
        if(partner.HasValue)d2=Mathf.Min(d2,(center-partner.Value-Y).sqrMagnitude);
        float near=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(radius+1,radius+4.4f,Mathf.Sqrt(d2)));
        float speed=Frequency[species]*(1+.112f*Sin(j*157.9f))*Mathf.Clamp(tempo,.26f,1.79f);
        if(dt<0 || dt>.32f){
            beat[j]=Mathf.Repeat(t*speed+j*2.39996f,Tau);
            alarm[j]=near;
        }else{
            float rate=near>alarm[j]?8.1f:1.63f;
            alarm[j]=Mathf.Lerp(alarm[j],near,1-Mathf.Exp(-rate*dt));
            // Four cycles preserve the slower secondary motion of the crest.
            beat[j]=Mathf.Repeat(beat[j]+dt*speed*(1+alarm[j]*.71f),Tau*4);
        }
        stroke.SetVector(FinBeat,new Vector4(beat[j],alarm[j],j*.027f,radius));
        foreach(var display in fishViews[j])display.SetPropertyBlock(stroke);
    }
}
