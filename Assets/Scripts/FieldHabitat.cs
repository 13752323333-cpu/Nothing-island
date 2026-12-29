using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Feature=WildAtlas.Feature;

// Keep trail, habitat and save indices independent of how the scene is dressed.
// Survey after reserving the original clearings. No new roll on a camera change.
internal sealed partial class WildAtlas {
    internal sealed partial class Region {
        internal bool AlongPath(Vector3 p,float shoulder)=>Trail(p)<shoulder+3.82f ||
            route.Contains(p,shoulder) || land!=null && paths.Contains(id,p,shoulder);
        internal bool Waterline(Vector3 p){
            if(Wet(p))return false;
            for(int j=0;j<16;j++){
                var pool=water.At(p+Rad(j*PI/8)*2.4f);
                if(pool!=null && !pool.shallow && Abs(pool.level-p.y)<1.2f)return true;
            }
            return false;
        }
        // Moor only at a low, dry lip of a substantial pool. Face the aisle
        // towards dry land. Reserve the story ferry and the starting bridge.
        internal static Vector3 Berth(int island)=>island==0?new Vector3(24.39f,-1.05f,-17.02f):
            new Vector3(-398.52f,4.59f,313.04f);
        internal static Vector3 Shoreward(int island)=>Rad((island==0?4:44)*PI/48);
        void FindBerth(){
            // Surveyed boat ramps. The rest of the small pools are occupied
            // by a quest, a landing, or the working ferry. Use the cooked bed,
            // not the original slope under the water.
            if(id!=0 && id!=1)return;
            var point=Berth(id);
            var front=Shoreward(id);
            float bed=IslandContact.Surface(point,1.24f);
            if(Abs(point.y-bed)>.41f)return;
            point.y=bed;
            if(!Waterline(point) || Wet(point+front*2.4f) || Nearest(point)<7 || Tree(point,2.3f))return;
            sites.Add(new Stop(point,Quaternion.LookRotation(front),Feature.Tidal,id,11789+id,.87f,true));
        }

        void DressClearings(){
            var tally=new int[(int)Feature.Count];
            for(int i=1;i<sites.Count;i++){
                var site=sites[i];
                var p=site.point;
                var source=site.feature;
                if(source==Feature.Chimes)continue;
                bool path=AlongPath(p,8);
                bool grove=Tree(p,8);
                bool cape=Edge(p)<10;
                bool high=p.y>origin.y+6;
                bool coast=(id==5 || id==HiddenCove.Index) && cape;
                bool scatter=site.size<.8f;
                int n=tally[(int)source];
                bool keep=source switch {
                    Feature.Tidal=>false,
                    Feature.Conch=>coast && n<2,
                    Feature.Tea=>n<2 && path && !cape,
                    Feature.StoneGate=>n<3 && path,
                    Feature.Apiary=>n<2 && path && id!=5 && !cape,
                    Feature.Birdhouse=>n<3 && grove && !cape,
                    Feature.Kites=>n<2 && !grove && (high || cape),
                    Feature.Dial=>n<1 && !grove && path,
                    Feature.Pipes=>n<2 && (cape || high),
                    Feature.MossLog=>n<5 && (grove || coast),
                    Feature.Nursery=>n<2 && path && !cape,
                    Feature.Cairn=>n<3 && (high || path),
                    Feature.Geode=>n<3 && (high || cape || id==5),
                    Feature.MoonBloom=>n<4 && !cape,
                    _=>true
                };
                if(keep){tally[(int)source]++;continue;}
                Feature local;
                if(source==Feature.StoneGate)local=Feature.Arch;
                else if(source==Feature.Tidal || source==Feature.Tea)local=Feature.Ledge;
                else if(cape || high)local=Feature.Scree;
                else if(grove)local=Feature.FernBed;
                else if(scatter || (site.seed&3)==0)local=Feature.Scree;
                else local=Feature.Meadow;
                sites[i]=new Stop(p,site.rotation,local,id,site.seed,site.size,true);
            }
            FindBerth();
        }
    }
}

internal sealed partial class RimSurface {
    // These little wind posts have a lodge and a ring trail but no
    // navigable water. Dress after placing the grove so the slope, shelter
    // and working path determine which outbuildings make sense.
    internal void DressPost(){
        bool outfitted=false;
        for(int i=0;i<sites.Count;i++){
            var site=sites[i];
            var p=site.point;
            bool woods=false;
            foreach(var tree in grove)if((tree.prop.P-p).sqrMagnitude<9*9){woods=true;break;}
            bool near=Lane(p-Center)<5.6f;
            bool station=near && (p-lodge).sqrMagnitude<16*16;
            bool fit=site.feature switch {
                Feature.Tidal or Feature.Conch=>false,
                Feature.MossLog=>woods,
                Feature.Birdhouse=>woods && near,
                Feature.Nursery or Feature.Tea or Feature.Apiary=>station,
                Feature.Kites or Feature.Pipes=>!woods && near,
                Feature.StoneGate or Feature.Dial=>near,
                _=>true
            };
            bool built=site.feature is Feature.Tea or Feature.Apiary or Feature.Birdhouse or
                Feature.Nursery or Feature.Kites or Feature.Pipes or Feature.StoneGate or Feature.Dial;
            if(fit && (!built || !outfitted)){
                outfitted|=built;
                continue;
            }
            Feature local=site.feature switch {
                Feature.StoneGate=>Feature.Arch,
                Feature.Tidal or Feature.Tea=>Feature.Ledge,
                _=>woods?Feature.FernBed:(site.seed&1)==0?Feature.Scree:Feature.Meadow
            };
            sites[i]=new WildAtlas.Stop(p,site.rotation,local,season,site.seed,site.size,true);
        }
    }
}

internal sealed partial class WaysideCraft {
    // Soft contours recur in the island stone. Keep the aisle above the
    // original path open even in the scaled-down outer groves.
    void Arch(){
        float span=1.67f,high=3.48f+design*.19f;
        for(int s=-1;s<=1;s+=2){
            var baseAt=X*(s*span);
            for(int i=0;i<4;i++){
                var q=baseAt+Y*(.18f+i*.872f)+Z*(.21f*Sin(i*5+s));
                Stone(q,V(.68f-i*.081f,.941f,.733f-i*.067f),Color.Lerp(Slate,Salt,.23f*i));
            }
            Fan(baseAt+Z*.421f,1.21f);
        }
        for(int i=0;i<=6;i++){
            var a=i*PI/6;
            var q=V(span*Cos(a),high+.61f*Sin(a),.12f*Sin(a*3));
            Stone(q,V(.83f,.55f,.71f),Color.Lerp(Slate,Salt,.37f+.27f*Sin(3*a)));
            if(i%2==0)Fan(q+Y*.39f,.64f);
        }
    }
    void RockSeat(){
        var shale=Color.Lerp(Slate,Salt,design*.16f);
        Stone(V(0,-.18f,0),V(1.28f,.57f,.74f),shale);
        Stone(V(.64f,.048f,-.532f),V(.754f,.594f,.493f),shale*.89f);
        Stone(V(-1.03f,-.14f,.21f),V(.51f,.397f,.498f),shale*1.08f);
        Fan(V(.932f,.14f,-.11f),.82f);
        Fan(V(-1.11f,.124f,-.131f),.542f);
    }
    void Outlying(Feature f){
        bool ridge=f==Feature.Scree;
        bool ferns=f==Feature.FernBed;
        float loft=ridge?1.01f+.21f*design:ferns?.513f:.342f;
        var tone=Color.Lerp(Slate,Salt,.18f*design+.06f);
        Stone(V(.16f,-.197f,0),V(.931f,loft,.678f),tone);
        for(int i=0;i<5;i++){
            float k=i*2.4f+.719f*design;
            var p=Rad(k)*(.76f+.102f*i);
            float r=.74f-.097f*i;
            Stone(p-Y*.147f,V(r,loft*r,r*.82f),tone*(.79f+.082f*i),i<2);
            if(!ridge || i%2==0)Fan(p+Y*(loft*r*.69f-.091f),ferns?1.28f:.51f,9);
        }
        if(ridge || ferns)return;
        for(int j=0;j<(fine?16:6);j++){
            var foot=Rad(j*2.4f)*(.882f+.292f*Cos(j*2));
            var tip=foot+V(.092f*Cos(j),.433f+.201f*Sin(j*3.71f),.086f*Sin(j));
            Timber(foot-Y*.098f,tip,.012f,Leaf,false,.72f,Foliage);
            var pigment=design==1?Flame:design==0?Cream:warm;
            m.Oval(tip,V(.064f,.052f,.061f),pigment,Flower,5,3);
        }
    }
}
