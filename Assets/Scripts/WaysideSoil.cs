using UnityEngine;
using static UnityEngine.Mathf;
using Cover=WildAtlas.Cover;
using Feature=WildAtlas.Feature;

// One island-space soil survey shared by all three terrain materials. Only
// the footprints of roots, posts and thresholds change the colour of soil.
// Independent of streaming distance, so a retreating camera leaves no seam.
internal sealed class WaysideSoil : System.IDisposable {
    const int Resolution=1536;
    static readonly int Field=Shader.PropertyToID("_WaysideSoil");
    static readonly int Window=Shader.PropertyToID("_WaysideWindow");
    readonly Texture2D texture;
    readonly Vector4 window;
    readonly Vector3[,] stops=new Vector3[HiddenCove.Index+1,9];
    internal Vector3 ShoreSite(int island,int j)=>stops[island,j];
    internal WaysideSoil(WildAtlas atlas,Meadow world){
        var low=Vector2.positiveInfinity;
        var high=Vector2.negativeInfinity;
        foreach(var region in atlas.regions){
            var center=new Vector2(region.origin.x,region.origin.z);
            float reach=region.radius*1.46f+7;
            low=Vector2.Min(low,center-Vector2.one*reach);
            high=Vector2.Max(high,center+Vector2.one*reach);
        }
        float span=Max(high.x-low.x,high.y-low.y);
        window=new Vector4(-low.x/span,-low.y/span,1/span,1);
        float pitch=Resolution/span;
        var pixels=new Color32[Resolution*Resolution];
        void Stamp(Vector3 foot,float r,float shade=0,float dirt=0,float grass=0,float damp=0){
            float x=(foot.x-low.x)*pitch-.5f,z=(foot.z-low.y)*pitch-.5f;
            r=Max(1.368f,r*pitch);
            float scale=1/(r*r);
            int left=Max(0,FloorToInt(x-r)),right=Min(Resolution-1,CeilToInt(x+r));
            int back=Max(0,FloorToInt(z-r)),front=Min(Resolution-1,CeilToInt(z+r));
            for(int j=back;j<=front;j++)for(int k=left;k<=right;k++){
                float f=1-((j-z)*(j-z)+(k-x)*(k-x))*scale;
                if(f<=0)continue;
                f=255*f*f*(3-2*f);
                ref var c=ref pixels[j*Resolution+k];
                c.r=(byte)Max(c.r,shade*f);
                c.g=(byte)Max(c.g,dirt*f);
                c.b=(byte)Max(c.b,grass*f);
                c.a=(byte)Max(c.a,damp*f);
            }
        }
        foreach(var region in atlas.regions){
            foreach(var patch in region.cells)foreach(var tuft in patch.plants){
                float size=tuft.pose.GetColumn(0).magnitude;
                switch(tuft.kind){
                    case Cover.Sapling:Stamp(tuft.foot,3.56f*size,.867f,.071f,.18f);break;
                    case Cover.Hazel:Stamp(tuft.foot,1.862f*size,.581f,0,.41f);break;
                    case Cover.Deadwood:
                    case Cover.Stones:Stamp(tuft.foot,1.49f*size,.89f,.379f);break;
                    case Cover.Reeds:Stamp(tuft.foot,1.863f*size,.364f,0,.26f,.327f);break;
                    case Cover.Mushroom:Stamp(tuft.foot,1.72f*size,.351f,0,.192f,.444f);break;
                    default:Stamp(tuft.foot,1.873f*size,.347f,0,.648f);break;
                }
            }
            foreach(var site in region.sites){
                bool house=site.feature==Feature.Refuge;
                float r=house?5.326f:2.193f*site.size;
                float wet=site.feature==Feature.Nursery?.943f:site.feature==Feature.Tidal?.524f:0;
                Stamp(site.point,r,.97f,.718f,0,wet);
                if(house)for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
                    Stamp(site.point+site.rotation*new Vector3(2.81f*j,0,2.37f*k),2.3f,.976f,.512f);
                int steps=house?17:7;
                for(int k=1;k<=steps;k++){
                    float f=k/(float)steps;
                    var d=new Vector3(Sin(f*5+site.seed%97)*.637f,0,k*.681f);
                    Stamp(site.point+site.rotation*d,house?2.167f:1.442f,.416f*(1-f),
                        (house?1:.691f)*(1-f*f),0,wet*(1-f));
                }
            }
        }
        // Survey the completed island once. Mesh placement and the earth
        // around a support must agree, even when the player is far away.
        foreach(var rock in world.chart.props)
            if(rock.n=="Stone" && rock.isle>=0)
                Stamp(rock.P,rock.s*1.48f,Min(.79f,rock.s*.77f),.063f,.314f,0);
        var used=new Vector3[9];
        for(int i=0;i<=HiddenCove.Index;i++){
            var trail=world.trees.paths.Route(i);
            for(int j=0;j<used.Length;j++){
                var q=stops[i,j]=used[j]=ShoreKin.Locate(world,i,j,used);
                bool toy=BreezeTrial.Site(i)==j && i!=3;
                bool built=toy || j%3==2;
                bool bed=!toy && j%3==1;
                float size=toy || j==8?1.97f:built?1.41f:bed?1.263f:1.685f;
                Stamp(q,size,built?.95f:.67f,built?.89f:bed?.12f:.49f,bed?.97f:.16f,bed?.34f:0);
                var side=trail.PathSide(q);
                var flank=new Vector3(side.z,0,-side.x).normalized;
                float sign=((i+3*j)&1)==0?1:-1;
                Stamp(q-side.normalized*(size*.54f)+flank*sign*.38f,size*.89f,.61f,0,.91f,.111f);
                if(!built || side.sqrMagnitude<.32f)continue;
                for(int k=0;k<=7;k++){
                    float u=k/7f;
                    var p=q+ShoreKin.TurnIn(side,u,sign);
                    Stamp(p,Lerp(size*.78f,.93f,u),.47f*(1-u),.83f+.083f*Cos(8*u),0);
                    if(k%2==0)Stamp(p+flank*sign*(.94f+.16f*u),.84f,.23f,0,.843f);
                }
            }
        }
        texture=new Texture2D(Resolution,Resolution,TextureFormat.RGBA32,true,true){
            name="七岛 · 林荫与门前路",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
        };
        texture.SetPixels32(pixels);texture.Apply(true,true);
        Shader.SetGlobalTexture(Field,texture);Shader.SetGlobalVector(Window,window);
    }
    public void Dispose(){
        if(Shader.GetGlobalTexture(Field)==texture){
            Shader.SetGlobalTexture(Field,null);
            Shader.SetGlobalVector(Window,Vector4.zero);
        }
        IslandResources.Free(texture);
    }
}
