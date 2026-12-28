using UnityEngine;
using static UnityEngine.Mathf;

internal static class ShoreGrowth {
    // One continuous curve for both surface and submerged plants. The
    // shortened picking stroke and the opening buds meet at rest at each end.
    internal static float Size(float left){
        float elapsed=Clamp(DewLedger.Regrow-left,0,DewLedger.Regrow);
        float bud=Lerp(.145f,.72f,VistaFade.Rise(0,DewLedger.Regrow,elapsed));
        return bud+.28f*VistaFade.Rise(DewLedger.Regrow-9,DewLedger.Regrow,elapsed)
                +.855f*(1-VistaFade.Rise(0,.26f,elapsed));
    }
    internal static float Gleam(float d2){
        float t=1-InverseLerp(23*23,42*42,d2);
        return t*t*(3-2*t);
    }
    // Traversal owns the interactive island. Independently keep the
    // nearest bank resident until its last small prop is outside the view.
    internal static int Neighbour(Meadow world,int current,Vector3 feet,Vector3 eye,int previous){
        if(current>=0 && current<=HiddenCove.Index)return current;
        int pick=-1;
        float best=94;
        foreach(var region in world.wild.atlas.regions){
            float gap=Min(-region.Edge(feet),-region.Edge(eye));
            if(previous==region.id)gap-=8;
            if(gap>=best || Min(feet.y,eye.y)>region.origin.y+141)continue;
            best=gap;pick=region.id;
        }
        return pick;
    }
    // Cooldown is per permanent plant. Prefer shade for white leaves,
    // higher clear ground for gold, lower hollows for blue, and sunny
    // trail shoulders for red. Only reorder the new wild survey, never
    // touch a story patch, the inventory or the global random stream.
    internal static void Arrange(WildAtlas.Region bank,Vector3[] spots,int count){
        const int first=DewLedger.TrailSlots;
        for(int head=first;head+3<count;head+=4){
            for(int pair=0;pair<3;pair++){
                int kind=pair==0?3:pair==1?1:2;
                int best=head+kind;
                float score=float.NegativeInfinity;
                for(int i=0;i<4;i++){
                    if((pair>=1 && i==3) || pair==2 && i==1)continue;
                    var p=spots[head+i];
                    float y=p.y-bank.origin.y;
                    float rank=kind==3?-y+(bank.Edge(p)<15?1.1f:0):
                        kind==1?(bank.Tree(p,6)?5:0)-.12f*y:y+(bank.AlongPath(p,1)?0:.68f);
                    if(rank>score){score=rank;best=head+i;}
                }
                (spots[best],spots[head+kind])=(spots[head+kind],spots[best]);
            }
        }
    }
}
