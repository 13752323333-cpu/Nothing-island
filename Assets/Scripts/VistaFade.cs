using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Visibility is independent of the island used by input and quest logic.
// A pair of meshes partitions the same pixels; neither writes a transparent
// surface over the other. The solid underneath stays put throughout.
internal static class VistaFade {
    internal static readonly int Cut=Shader.PropertyToID("_VistaCut");
    internal static float Rise(float low,float high,float x)=>SmoothStep(0,1,InverseLerp(low,high,x));
    // The weather/interaction neighbourhood ends twelve metres off the
    // shore and forty-two above it. Leave a little slack for a fast flight.
    internal static float Coast(Meadow world,int id,Vector3 feet){
        if(id<0)return 0;
        var bank=world.wild.atlas.regions[id];
        float y=Max(bank.origin.y,bank.Surface(feet));
        return Rise(-11,-1,bank.Edge(feet))*(1-Rise(25,40,feet.y-y));
    }
    internal static float Vessel(float distance,float altitude)=>
        (1-Rise(418,585,distance))*Rise(-29,-5,altitude);
    internal static float Terrace(Vector3 offset)=>
        Rise(-37,-19,offset.y)*(1-Rise(88,122,offset.magnitude));
    internal static float Station(float inland,float height)=>Rise(.25f,12,inland)*(1-Rise(91,132,height));
    internal static float Range(float altitude,bool landmark)=>landmark?625:Lerp(139,249,Rise(26,84,altitude));
    internal static float Cover(float distance,float height,float range){
        return (1-Rise(.72f*range,range,distance))*Rise(-81,-49,height);
    }
    internal static float Fine(float distance,bool landmark)=>1-(landmark?Rise(52,82,distance):Rise(25,44,distance));
    internal static void Set(MaterialPropertyBlock block,float lower,float upper){
        block.SetVector(Cut,new Vector4(lower,1-upper,0,0));
    }
    internal static void DrawRidge(Material material,Mesh shape,Transform anchor,MaterialPropertyBlock block,float fine,float cover=1){
        Set(block,fine,cover);
        var options=new RenderParams(material){
            matProps=block,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
            lightProbeUsage=LightProbeUsage.Off,motionVectorMode=MotionVectorGenerationMode.Camera
        };
        Graphics.RenderMesh(options,shape,0,anchor.localToWorldMatrix);
    }

    // X/Y delimit the transition into this mesh, Z/W the handoff to the next.
    // Use the same limits to submit batches and to evaluate coverage on GPU.
    internal static Vector4 Stand(WildAtlas.Cover kind,int tier,float high,bool instanced){
        bool tall=kind is WildAtlas.Cover.Sapling or WildAtlas.Cover.Hazel or WildAtlas.Cover.Stones or WildAtlas.Cover.Deadwood;
        bool sprig=kind is WildAtlas.Cover.Blossom or WildAtlas.Cover.Reeds;
        float reach=tall?Lerp(132,kind==WildAtlas.Cover.Sapling?548:310,high):sprig?92:68;
        var a=tall?new Vector2(19,25):new Vector2(11,15);
        var b=tall?new Vector2(48,60):new Vector2(27,35);
        if(!instanced && kind!=WildAtlas.Cover.Sapling){
            // Non-instanced devices should not need a third mesh beyond 26 m.
            b=new Vector2(23,26);
            if(tall)a=new Vector2(15,21);
            reach=26;
        }
        return tier switch {
            0=>new Vector4(-2,-1,a.x,a.y),
            1=>new Vector4(a.x,a.y,b.x,b.y),
            _=>new Vector4(b.x,b.y,.75f*reach,reach)
        };
    }
}

// One property block per group. Apply it to the current renderers only while
// crossing a boundary. Furniture can still be replaced close to home.
internal sealed class VistaGroup {
    Transform root;
    MeshRenderer[] parts;
    MaterialPropertyBlock mask;
    float previous=-1;
    internal float Visibility=>Max(0,previous);

    internal void Show(Transform group,float amount){
        if(!group)return;
        if(group!=root){
            root=group;parts=null;previous=-1;
        }
        amount=Clamp01(amount);
        if(group.gameObject.activeSelf!=(amount>0))group.gameObject.SetActive(amount>0);
        if(amount==previous)return;
        bool full=amount>=1;
        if(amount>0 && (!full || parts!=null)){
            parts??=root.GetComponentsInChildren<MeshRenderer>(true);
            mask??=new MaterialPropertyBlock();
            foreach(var item in parts){
                if(!item)continue;
                item.GetPropertyBlock(mask);
                VistaFade.Set(mask,0,amount);
                item.SetPropertyBlock(mask);
            }
        }
        if(full)parts=null;
        previous=amount;
    }
}

internal sealed partial class ShoreKin {
    internal void CoastLight(float cover){
        Vector4 loss=new Vector4(0,1-cover,0,0);
        ink.SetVector(VistaFade.Cut,loss);
        if(earth)earth.SetVector(VistaFade.Cut,loss);
    }
}

internal sealed partial class IslandFolk {
    internal void CoastLight(float cover)=>mat.SetVector(VistaFade.Cut,new Vector4(0,1-cover,0,0));
}
