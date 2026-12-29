using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Bearings are relative to the post, so a bay or a path can turn with
// its island without rotating the chart, the landing or the mailbox.
internal sealed partial class RimSurface {
    readonly float bearing;
    readonly struct Strand {
        internal readonly Color grass,cliff,shore,path,lamp;
        internal Strand(int grass,int cliff,int shore,int path,int lamp){
            this.grass=C(grass);this.cliff=C(cliff);this.shore=C(shore);
            this.path=C(path);this.lamp=C(lamp);
        }
    }
    static readonly Strand[] Paint={
        new(0x86bda1,0x697f8c,0xe0e6cc,0xc6b693,0xffd77a), // white surf
        new(0x86a955,0x495a6b,0xb7cbb6,0xc3a778,0xffc695),
        new(0xa4ba71,0x986a74,0xe6b4a0,0xcb9574,0xffaf90),
        new(0x727baf,0x343e6a,0xc0cce6,0x928ab7,0xffdf87),
        new(0x6f9e66,0x375856,0x85cab0,0xbc885f,0xff9454),
        new(0xc5af69,0x775754,0xead18e,0xc98e4d,0xffefbf),
        new(0xcca74e,0x994e34,0xf6c780,0xc27041,0xffad53),
        new(0xb17242,0x764039,0xe4a665,0xcf9763,0xffac6d),
        new(0x558e93,0x3d507b,0xa4dada,0x879895,0x9be9ff),
        new(0x86b4aa,0x456388,0xd3e7ed,0xb5b6ae,0x82d7fd),
        new(0x74884a,0x53494c,0x9cba72,0xb57d4d,0xff8d49),
        new(0x8687af,0x534668,0xbfaccc,0xa68395,0xffc6ac),
        new(0x568951,0x23505b,0x65cfbf,0x889465,0x8effce),
        new(0x60a9a2,0x475d76,0xe2cfab,0xb4ae8e,0xb9e3ff),
        new(0xbd6a48,0x883d42,0xe9b359,0xd09147,0xff9967),
        new(0x7ba661,0x425f6c,0x84c6c9,0xb29c6a,0x8bedea),
        new(0xb39a71,0x795268,0xd9abbb,0xcc997c,0xff965e),
        new(0xaba651,0x716449,0xe9c98a,0xc68446,0xffd583)
    };
    Strand Dyes=>Paint[index];
    internal Color Afterglow=>Dyes.lamp;

    // Light origins are the actual lens, hem, or firebox in the mesh.
    // Anchor the glow on the terrain and the props in the same coordinates.
    static readonly int Fixture=Shader.PropertyToID("_MailLight"),Wash=Shader.PropertyToID("_MailDye"),
        TrackDye=Shader.PropertyToID("_MailTrail");
    internal Vector3 Lantern{
        get{
            int bank=index/6;
            return (index%6) switch{
                0=>new Vector3(0,5.225f+.671f*bank,-.453f),
                1=>new Vector3(-.786f,(4.348f+.438f*bank)*.83f,.142f),
                2=>new Vector3(0,2.653f,1.146f),
                3=>new Vector3(0,2.841f,-.557f),
                4=>new Vector3(-.745f,.655f,.615f),
                _=>new Vector3(0,3.511f+.313f*bank,-.536f)
            };
        }
    }
    internal void Light(MaterialPropertyBlock block,bool ground){
        var source=ground?lodge+rotation*Lantern*PostScale:Lantern;
        block.SetVector(Fixture,new Vector4(source.x,source.y,source.z,index+1));
        var hue=Afterglow;
        block.SetVector(Wash,new Vector4(hue.r,hue.g,hue.b,PostScale));
        if(ground)block.SetColor(TrackDye,Dyes.path);
    }
    internal static void Unlit(MaterialPropertyBlock block)=>block.SetVector(Fixture,Vector4.zero);

    // Widths around a common centre. The 18 silhouettes range from a
    // windward headland to a crescent with two sharply upturned ends.
    float Bay(float a){
        float x=Sin(a),z=Cos(a);
        return index switch {
            0=>.951f+.122f*Cos(3*a+.32f)+.071f*Sin(5*a),
            1=>.851f+.251f*Abs(Cos(a+.34f))-.107f*x*x,
            2=>.968f+.182f*Cos(5*a+.14f),
            3=>.965f+.137f*Cos(9*a)+.069f*Sin(3*a),
            4=>.903f+.166f*Cos(2*a)-.093f*Cos(4*a)-.084f*x,
            5=>.913f+.267f*Abs(x)-.139f*z*z+.046f*Sin(3*a),
            6=>.919f-.194f*Cos(2*a+.53f)+.037f*Cos(6*a),
            7=>.932f+.188f*Cos(4*a+.69f)-.069f*Cos(8*a+.84f),
            8=>.914f+.136f*Sin(3*a)+.076f*Cos(6*a),
            9=>.939f+.195f*Cos(6*a+.56f)+.041f*Sin(12*a),
            10=>.928f+.119f*Cos(2*a)-.13f*x+.052f*Sin(4*a),
            11=>.901f-.213f*Cos(2*a-.6f)+.059f*Cos(5*a),
            12=>.974f+.131f*Sin(5*a-.5f)+.076f*Sin(3*a),
            13=>1.026f-.433f*Ease(.54f,1,-z)+.114f*Cos(3*a-.064f),
            14=>.86f+.254f*Abs(Cos(a-1.05f))-.104f*Sin(4*a),
            15=>.945f+.127f*Sin(3*a-.42f)-.115f*Cos(2*a),
            16=>.966f-.172f*Cos(4*a+.589f)+.055f*Cos(8*a),
            _=>.962f+.176f*Sin(3*a+.035f)-.258f*Ease(.78f,1,-z)
        };
    }

    float Track(float s,float z){
        float a=Atan2(s,z);
        float phase=1.263f*index;
        float wide=.514f+.081f*Sin((index%3+2)*a+phase)+.044f*Sin(5*a-phase);
        // Several narrow islands have a deep cut on the leeward side.
        // Their footpaths turn in early instead of hanging off the ledge.
        float edge=Max(.544f,Bay(a))-.181f;
        float bend=Max(0,.094f-Abs(wide-edge));
        float reach=Min(wide,edge)-bend*bend/.376f;
        float join=Ease(.624f,.912f,Cos(a));
        float apron=Max(.39f*radius,6.1f)+2.78f*PostScale;
        return Lerp(reach*radius,apron,join);
    }

    internal Vector3 PathBend(float turn){
        float a=turn*Tau;
        var q=facing*Cos(a)+east*Sin(a);
        return q*Track(Sin(a),Cos(a));
    }

    // The difference between two radii overestimates clearance at a bend.
    // During layout only, test the closest part of the actual path. Use
    // the same samples for all sites and trees, then discard the guide.
    Vector3[] PathGuide(){
        var guide=new Vector3[288];
        for(int j=0;j<guide.Length;j++)guide[j]=PathBend(j/(float)guide.Length);
        return guide;
    }
    static bool OnPath(Vector3[] guide,Vector3 site,float radius){
        float limit=radius*radius;
        foreach(var q in guide)if((site-q).sqrMagnitude<limit)return true;
        return false;
    }

    float Relief(float x,float z,float u,float noise,float small){
        float a=Atan2(x,z);
        float side=index/6==1?-1:1;
        float ridge=Ease(.13f,.711f,-z*.884f+.31f*side*x);
        float height=(index%6) switch {
            // Alternating shelves, a saddle between harbour arms, rolling
            // cloth hills, a bowl, terraced clay, and a feathered ridge.
            0=>.132f*ridge+.049f*Cos(5*x-3*z),
            1=>.171f*Ease(.228f,.84f,Abs(x)+.17f*Sin(6*z))-.031f*ridge,
            2=>.073f*Sin(6.77f*x+3.712f*z)+.053f*Cos(7.1f*z+small)+.04f*ridge,
            3=>.158f*Ease(.432f,.967f,u)*(.621f+.379f*Cos(6*a+index)),
            4=>.081f*Ease(.17f,.36f,-z)+.071f*Ease(.49f,.619f,-z+.21f*x),
            _=>.199f*ridge+.061f*Sin(8*x+z*3.17f)
        };
        float scale=Min(28,radius);
        return height*scale+(noise-.476f)*(.92f+.091f*scale)+(small-.5f)*.88f;
    }
}
