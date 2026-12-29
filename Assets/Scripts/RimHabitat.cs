using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static ForestMesh;
using Feature=WildAtlas.Feature;
using Cover=WildAtlas.Cover;

// The outer islands share the mainland's instanced undergrowth. Open
// a lane from the landing to the lodge and leave the loop around it clear.
internal sealed partial class RimSurface {
    internal readonly List<WildAtlas.Stop> sites=new List<WildAtlas.Stop>();
    internal readonly List<WildAtlas.Patch> cells=new List<WildAtlas.Patch>();
    static readonly Feature[][] Places={
        new[]{Feature.Conch,Feature.Tidal,Feature.Dial,Feature.Cairn,Feature.StoneGate},
        new[]{Feature.Tidal,Feature.Birdhouse,Feature.Tea,Feature.Pipes,Feature.Conch},
        new[]{Feature.Kites,Feature.MoonBloom,Feature.Apiary,Feature.StoneGate,Feature.Tea},
        new[]{Feature.Dial,Feature.Geode,Feature.MoonBloom,Feature.Pipes,Feature.Cairn},
        new[]{Feature.Nursery,Feature.Tea,Feature.Geode,Feature.MossLog,Feature.Apiary},
        new[]{Feature.Birdhouse,Feature.MossLog,Feature.Nursery,Feature.Kites,Feature.MoonBloom}
    };
    internal float PostScale=>Clamp(radius*.061f,.812f,1.14f);
    internal void Sow(){
        int group=index%6;
        var random=new System.Random(132785+index*137);
        float Roll()=>(float)random.NextDouble();
        int count=Clamp(RoundToInt(radius*.202f),3,7);
        var palette=Places[group];
        var guide=PathGuide();
        // Prefer a broad level shoulder to a sloping ledge. The loop and the
        // landing lawn remain free of blocking fixtures at every size.
        for(int k=0;k<count;k++){
            float angle=(k+1)*Tau/(count+1);
            Feature feature=palette[(k+index/6)%palette.Length];
            float lowest=float.PositiveInfinity;
            Vector3 best=default,front=default;
            for(int t=0;t<53;t++){
                float a=angle+(Roll()-.5f)*(t<26?.276f:.761f);
                var v=facing*Cos(a)+east*Sin(a);
                float bank=Coast(Atan2(v.z,v.x));
                float distance=Min(bank-2.93f,Lerp(.69f*radius,.82f*bank,Roll()));
                if(distance<4.811f || Lane(v*distance)<2.47f || OnPath(guide,v*distance,2.296f))continue;
                var q=OnGround(Center+v*distance);
                if((q-lodge).sqrMagnitude<6.17f*6.17f)continue;
                bool crowded=false;
                foreach(var site in sites)if((site.point-q).sqrMagnitude<5.34f*5.34f){crowded=true;break;}
                if(crowded)continue;
                float spread=0;
                for(int sample=0;sample<8;sample++)spread=Max(spread,Abs(q.y-Surface(q+Rad(sample*PI/4)*1.32f)));
                if(spread>=lowest)continue;
                best=q;front=-v;lowest=spread;
            }
            if(lowest>.75f)continue;
            float size=Clamp(.96f+Roll()*.21f-lowest*.47f,.74f,1.13f);
            sites.Add(new WildAtlas.Stop(best,Quaternion.LookRotation(front),feature,season,random.Next(),size));
        }

        Copse(guide);
        DressPost();
        var patches=new Dictionary<Vector2Int,WildAtlas.Patch>();
        void Clump(Vector3 d,Cover kind,float size){
            float length=d.magnitude;
            if(length<1.14f*tree.s || length>Coast(Atan2(d.z,d.x))-.57f)return;
            float path=Lane(d);
            bool high=kind==Cover.Hazel || kind==Cover.Reeds;
            if(path<(high?1.89f:.79f+Roll()*.47f))return;
            var delta=Quaternion.Inverse(rotation)*(Center+d-lodge);
            if(Abs(delta.x)<(high?3.79f:2.71f)*PostScale && Abs(delta.z)<3.08f*PostScale)return;
            // Keep a low fan of grass between the touchdown and the box.
            if(delta.z>0 && delta.z<9 && Abs(delta.x)<3.94f){
                if(high || kind==Cover.Fern)return;
                size*=.57f;
            }
            var q=OnGround(Center+d);
            foreach(var item in grove){
                if((q-item.prop.P).sqrMagnitude<(high?3.166f:.819f)*item.prop.s*item.prop.s)return;
            }
            foreach(var stop in sites){
                var offset=Quaternion.Inverse(stop.rotation)*(q-stop.point)/stop.size;
                if(offset.sqrMagnitude<(high?8:3.31f) || offset.z>=0 && offset.z<3 && Abs(offset.x)<1) return;
            }
            const float b=.162f;
            float y=Surface(q+Vector3.right*b)-Surface(q-Vector3.right*b);
            float z=Surface(q+Vector3.forward*b)-Surface(q-Vector3.forward*b);
            var normal=new Vector3(-y,b*2,-z).normalized;
            if(normal.y<.54f)return;
            var tilt=Quaternion.FromToRotation(Vector3.up,Vector3.Lerp(normal,Vector3.up,.32f).normalized);
            var pose=tilt*Quaternion.Euler(0,360*Roll(),0);
            var scale=new Vector3(size,size*(.62f+.61f*Roll()),size*(.76f+.47f*Roll()));
            var key=new Vector2Int(FloorToInt(d.x/19),FloorToInt(d.z/19));
            if(!patches.TryGetValue(key,out var patch)){
                patches.Add(key,patch=new WildAtlas.Patch());
                cells.Add(patch);
            }
            patch.Add(new WildAtlas.Plant(q,pose,scale,kind));
        }
        int n=CeilToInt(radius*.64f);
        for(int i=-n;i<=n;i++)for(int j=-n;j<=n;j++){
            var q=new Vector3(i+Roll(),0,j+Roll())*1.91f;
            float green=PerlinNoise(q.x*.127f+47,q.z*.128f+21+index*8);
            float size=.744f+.464f*Roll()+.427f*green;
            float x=Roll();
            var family=x<.134f?Cover.Fern:x<.217f?Cover.Hazel:x<.325f?Cover.Berries:
                x<.39f?Cover.Mushroom:x<.67f?Cover.Blossom:x<.739f?Cover.Reeds:Cover.Grass;
            // Quiet areas let the soil and the larger colour masses read.
            if(green<.381f)family=Cover.Grass;
            if(group==1 && x<.27f)family=Cover.Reeds;
            if(group==2 && x>.64f)family=Cover.Blossom;
            if(group==4 && x>.62f)family=Cover.Fern;
            if(group==5 && x<.346f)family=Cover.Grass;
            size*=group==4?.872f:.802f;
            if(green>.57f && x<.38f)family=group==3?Cover.Mushroom:Cover.Blossom;
            Clump(q,family,size);
            if(green>.36f)Clump(q+Rad(6.28f*Roll())*.771f,Roll()<.62f?Cover.Grass:family,size*.722f);
            if(green>.51f)Clump(q+Rad(6.28f*Roll())*.91f,Cover.Fern,size*.639f);
        }
        foreach(var patch in cells)patch.bounds.Expand(6.3f);
    }
}
