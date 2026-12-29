using UnityEngine;
using static UnityEngine.Mathf;
using static InkSigns;
using Mark=WispCanvas.Ink;

// The next successful numbered cast resolves the link. Looking around,
// guarding, a missed input or a full projectile pool do not consume it.
internal struct InkPairs {
    internal const float Window=3;
    int source;
    internal float time,shine;
    internal int Joined {get;private set;}
    internal int Next=>Partner(source);
    static int Partner(int from)=>from switch{
        Tide=>Thunder,Return=>Crane,Rain=>Ember,Dream=>Comet,Dew=>Bamboo,_=>0
    };
    internal static string Name(int end)=>end switch{
        Thunder=>"雷池",Crane=>"鹤归",Ember=>"焰花",Comet=>"星蝶",Bamboo=>"青篱",_=>""
    };
    internal static string Note(int id)=>id switch{
        Tide or Thunder=>"雷池   鲸潮 → 引雷    波及其余露出的墨影",
        Return or Crane=>"鹤归   回风 → 纸鹤    回复一点心光",
        Rain or Ember=>"焰花   花雨 → 烛羽    烧尽场上的飞刺",
        Dream or Comet=>"星蝶   蝶眠 → 星瀑    额外凝聚两瓣莲光",
        Dew or Bamboo=>"青篱   凝露 → 竹屏    额外生出一片竹叶",
        _=>null
    };
    internal void Tick(float dt){
        time=Max(0,time-dt);shine=Max(0,shine-dt);
        if(time==0)source=0;
        if(shine==0)Joined=0;
    }
    internal void Sync(InkArts arts){
        if(source!=0 && (!arts.Grants(source) || !arts.Grants(Next))){
            source=0;time=0;
        }
    }
    internal bool Record(int id,InkArts arts,InkEchoes effects,Vector3 hand,Vector3 aim){
        if(id==0)return false;
        bool joined=id==Next && time>0 && arts.Grants(id);
        source=Partner(id)!=0 && arts.Grants(Partner(id))?id:0;
        time=source==0?0:Window;
        Joined=joined?id:0;shine=joined?1.31f:0;
        if(joined)effects?.Start(InkEchoes.Kind.Pair,hand,aim,id,life:1.28f);
        return joined;
    }
}

internal sealed partial class InkDuel {
    void ResolvePair(int id,Vector3 hand,Vector3 aim){
        if(!blessings.pair.Record(id,Arts,echoes,hand,aim))return;
        // Conductive thunder is attached to the projectile, so a bolt that
        // never reaches the mask can never hit a neighbour.
        if(id==Crane)Hearts=Min(Arts.Hearts,Hearts+1);
        if(id==Comet)Gather(2);
        if(id==Bamboo)blessings.leaves=3;
        if(id==InkSigns.Ember)Dissolve(InkSigns.Ember);
    }
    void Dissolve(int id){
        for(int k=0;k<Sparks.Length;k++){
            ref var bolt=ref Sparks[k];
            if(bolt.Life<=0 || bolt.Friendly)continue;
            echoes?.Start(InkEchoes.Kind.Strike,bolt.At,-bolt.Velocity,id,1,.53f);
            bolt.Life=0;
        }
    }
    void Relay(int target){
        var start=Foes[target].Position;
        bool shield=Protected;
        for(int k=0;k<Count;k++){
            var foe=Foes[k];
            if(k==target || foe.Hearts==0 || k==0 && shield)continue;
            foe.Hearts--;foe.Flash=.28f;
            echoes?.Start(InkEchoes.Kind.Fork,start,foe.Position-start,Thunder,life:.53f);
            echoes?.Start(InkEchoes.Kind.Strike,foe.Position,foe.Position-start,Tide,life:.74f);
        }
    }
}

internal sealed partial class InkPainter {
    void Flourish(InkEchoes.Echo e){
        var p=e.at;
        var z=Plane(e.axis);var x=Across(z);
        float u=e.Phase,a=Envelope(u,.14f,.43f),v=Rise(u);
        var floor=p-Up*.74f;
        switch(e.sign){
            case Thunder:
                var baseAt=floor+z*2.73f;
                for(int i=0;i<4;i++){
                    float b=i*PI*.5f+v;
                    var dir=ForestMesh.Rad(b);
                    var node=baseAt+dir*(v*2.32f);
                    var crown=node+Up*(.21f+1.41f*(1-u))+dir*.31f;
                    Lightning(crown,node,u,a*.81f);
                    Sweep(baseAt,East,North,v*2.31f,b,1.53f,.111f,blue,ice,a,.04f,.04f,17);
                }
                Rainfall(baseAt,u,ice,Mark.Drop,31,.12f,2.84f,1.7f);
                break;
            case Crane:
                for(int j=-1;j<=1;j+=2){
                    float b=j*PI*.5f+u*4.3f;
                    var end=floor+Up*(v*2.34f)+ForestMesh.Rad(b)*(1.91f*(1-v)+.64f);
                    Beam(end,floor+ForestMesh.Rad(b-.71f)*1.25f,ForestMesh.Rad(b-PI*.38f),.118f,honey,mint,a,18);
                    Flash(end,.43f,mint,a);
                }
                Rainfall(floor,u,jade,Mark.Feather,26,.19f,1.32f,2.26f,1.77f);
                break;
            case InkSigns.Ember:
                for(int j=0;j<5;j++){
                    var dir=ForestMesh.Rad(j*Circle/5+.63f*u);
                    var root=floor+dir*(.42f+v*1.95f)+Up*(u*.71f);
                    var span=Vector3.Cross(Up,dir);
                    for(int i=0;i<5;i++){
                        var leaf=Polar(span,Up,i*Circle/5+u*1.55f);
                        Petal(root,leaf*(.41f*v),-dir*.16f,Vector3.Cross(dir,leaf)*.137f,pink,honey,a,i,5);
                    }
                    Flash(root,.41f,honey,a);
                }
                Rainfall(floor,u,sun,Mark.Petal,29,.148f,3.32f,2.16f,1.91f);
                break;
            case Comet:
                for(int j=0;j<2;j++){
                    float b=PI*j+u*4;
                    var root=floor+ForestMesh.Rad(b)*1.43f+Up*(1.21f+Sin(PI*u)*1.03f);
                    Beam(root,p,ForestMesh.Rad(b+1.61f)*1.21f+.45f*Up,.096f,violet,honey,a,20);
                    Stamp(root,.53f,blush,a,Mark.Moth,-.52f*Sin(u*7.33f));
                    Flash(root,.29f,honey,a);
                }
                Rainfall(floor,u,violet,Mark.Moth,15,.224f,2.49f,2.53f,3.17f);
                break;
            case Bamboo:
                for(int j=0;j<3;j++){
                    float b=Circle*j/3+u*3.18f;
                    var dir=Polar(x,z,b);
                    var root=floor+dir*1.73f;
                    var crest=root+dir*(1.14f*(1-v))+Up*(.27f+v*1.44f);
                    Beam(root,crest,Vector3.Cross(dir,Up)*.81f,.085f,sea,jade,a,14);
                    Stamp(crest,.4f,jade,a,Mark.Leaf,b);Flash(crest,.24f,mint,a);
                }
                Ring(floor,East,North,v*1.74f,.082f,mint,a);
                break;
        }
    }
}
