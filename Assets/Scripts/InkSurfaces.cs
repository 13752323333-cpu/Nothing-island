using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Mark=WispCanvas.Ink;
using Fx=IslandSound.Fx;

public sealed partial class IslandGame {
    // Reuse the same paths, gardens, deck and rock classification as footsteps.
    internal Fx ImpactSound(RaycastHit hit)=>TravelNoise.Footing(this,hit);
}

internal sealed partial class InkEchoes {
    IslandGame player;
    Meadow world;
    float clock;
    internal void Bind(Meadow scene,float t,IslandGame traveler=null){
        world=scene;clock=t;player=traveler;
    }
    internal Fx Material(RaycastHit hit)=>player?player.ImpactSound(hit):Fx.Rock;
    internal static bool Crossing(IslandPools pools,Vector3 a,Vector3 b,out Vector3 point){
        point=default;
        if(Abs(b.y-a.y)<.00001f)return false;
        bool Cuts(IslandPools.Pool pool,out Vector3 p){
            p=default;
            if(pool==null || a.y==pool.level || Min(a.y,b.y)>pool.level || Max(a.y,b.y)<pool.level)return false;
            p=Vector3.LerpUnclamped(a,b,(pool.level-a.y)/(b.y-a.y));
            return pools.At(p)==pool;
        }
        if(Min(a.y,b.y)<-135)return Cuts(pools.At((a+b)*.5f),out point);
        if(Cuts(pools.secret,out point))return true;
        foreach(var pool in pools.all)if(Cuts(pool,out point))return true;
        return false;
    }
    internal bool Skim(Vector3 from,Vector3 to,bool strong){
        if(world==null || !Crossing(world.pools,from,to,out var p))return false;
        // A volley crossing the same palm-sized patch makes a single splash.
        for(int j=Count-1;j>=0 && items[j].age<.075f;j--)
            if(items[j].kind==Kind.Splash && (items[j].at-p).sqrMagnitude<.45f)return true;
        Start(Kind.Splash,p+Vector3.up*.035f,Vector3.up,power:strong?2:1,life:strong?1.17f:.83f);
        if(p.y>=-135)world.wake.Ripple(p,clock,strong?1:.59f);
        world.Sound?.Play(strong?Fx.Splash:Fx.Ripple,p,strong?.24f:.16f,24,.13f,strong?1.07f:1.37f);
        return true;
    }
    internal void Surface(InkSigns.Light bolt){
        if(bolt.normal.sqrMagnitude<.25f)return;
        // Keep a submerged bottom hit from scattering dry leaves and dust.
        var pool=world?.pools.At(bolt.end);
        if(pool!=null && bolt.end.y<pool.level+.025f)return;
        bool high=bolt.force>=4 || bolt.sign==InkSigns.Thunder;
        var fx=bolt.material;
        Start(Kind.Surface,bolt.end,bolt.normal,0,(int)fx,high?.84f:.58f);
        world?.Sound?.Play(fx,bolt.end,high?.198f:.116f,24,.107f,high?.94f:1.22f);
    }
}

internal sealed partial class InkPainter {
    void Droplets(InkEchoes.Echo e){
        float u=e.Phase,a=Fade(u,.17f),size=e.power>1?1.48f:.91f;
        for(int i=0;i<3;i++){
            float v=Clamp01(u*1.32f-.16f*i);
            if(v<=0 || v>=1)continue;
            Ring(e.at+Up*(.014f*i),East,North,(.13f+1.24f*(1-(1-v)*(1-v)))*size,
                (.052f-.027f*v)*size,i==1?ice:mint,Fade(v,.08f)*.84f,28);
        }
        for(int j=0;j<13;j++){
            float v=Min(1,u*(1.38f+.68f*Noise(j)));
            var dir=Rad(j*2.4f);
            var at=e.at+dir*size*(.12f+v*.71f)+Up*(size*3.73f*v*(1-v)*(.47f+.51f*Noise(j+3)));
            if(v<1)Stamp(at,size*.104f,ice,a,Mark.Drop,Atan2(Vector3.Dot(dir,right)*.52f,1-2*v));
        }
    }
    void Chips(InkEchoes.Echo e){
        var fx=(Fx)e.power;
        bool grass=fx==Fx.Grass || fx==Fx.Litter || fx==Fx.Leaves;
        bool wood=fx==Fx.Bark || fx==Fx.Twig || fx==Fx.Bamboo;
        bool earth=fx==Fx.Soil;
        var shade=grass?(fx==Fx.Litter?honey:jade):wood?C(0xf8c37a):earth?C(0xc59471):ice;
        var mark=grass?Mark.Leaf:wood?Mark.Feather:earth?Mark.Fog:Mark.Spark;
        float u=e.Phase,a=Fade(u,.23f),v=Rise(u);
        var x=Across(e.axis);var y=Vector3.Cross(e.axis,x);
        var origin=e.at+e.axis*.05f;
        Ring(origin,x,y,.07f+v*.61f,.026f,shade,.7f*a,20);
        for(int i=0;i<11;i++){
            float rand=Noise(i+11);
            float b=2.4f*i,dist=.26f+.76f*rand;
            var normal=e.axis*(.4f+.64f*Noise(i+6));
            var dir=Polar(x,y,b)*dist;
            var at=origin+dir*v+normal*(u*(1.96f-1.07f*u))-Up*(.73f*u*u);
            float scale=(grass?.14f:earth?.21f:wood?.113f:.074f)*(rand*.64f+.66f);
            Stamp(at,scale,shade,a*(earth?.33f:.93f),mark,b+u*5.17f,wood?.41f:.93f);
            if(!grass && !wood && !earth)Beam(at-(dir+normal)*(.47f*(1-v)),at,Vector3.zero,.032f,
                sun,white,a,4);
        }
    }
}
