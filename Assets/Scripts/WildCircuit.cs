using UnityEngine;
using static UnityEngine.Mathf;
using Scene=WildPlaces.Scene;

// A short, optional walk. It follows the same walkable cells and turns as
// the story compass. It never writes to a story slot or teleports a player.
internal sealed class WildCircuit {
    internal const int Legs=5;
    readonly Scene[] stages=new Scene[Legs];
    internal readonly int[] completed=new int[HiddenCove.Index+1];
    internal int Island {get;private set;}=-1;
    internal int Stage {get;private set;}
    internal bool Single {get;private set;}
    internal Scene At(int i)=>stages[i];
    WildPin chosen;
    internal WildPin Next=>Single?chosen:new WildPin(stages[Stage]);
    internal Vector3 Goal {get;private set;}
    internal int Approach {get;private set;}
    internal bool Active(int id)=>id>=0 && id==Island;
    internal void End(){Island=-1;}
    internal void Direct(WildPlaces land,WildPin pin){
        Island=pin.Island;Stage=0;Single=true;
        chosen=pin;
        Aim(land,0);
    }
    internal void Begin(WildPlaces land,int id){
        var sites=land.areas[id];
        Stage=0;Island=id;Single=false;
        stages[0]=stages[Legs-1]=sites[0];
        int used=1;
        for(int k=1;k<Legs-1;k++){
            float best=float.PositiveInfinity;
            for(int j=1;j<sites.Length;j++){
                var stop=sites[j];
                int bit=1<<(int)stop.stop.feature;
                if((used&bit)!=0)continue;
                float here=Vector3.Distance(stages[k-1].where,stop.where);
                float back=Vector3.Distance(stages[0].where,stop.where);
                float sameTrail=0;
                if(k==2){
                    var a=stages[1].where-stages[0].where;
                    var b=stop.where-stages[1].where;
                    sameTrail=Max(0,-Vector3.Dot(a.normalized,b.normalized))*27;
                }
                int hash=unchecked(stop.stop.seed*113+completed[id]*35879+j*completed[id]*137);
                float score=here+back*(k==3?.85f:.17f)+sameTrail+
                    (stop.seen?23:0)+(hash&255)*.067f+7*Max(0,14-here);
                if(score>=best)continue;
                best=score;stages[k]=stop;
            }
            used|=1<<(int)stages[k].stop.feature;
        }
        Aim(land,0);
    }
    internal void Aim(WildPlaces land,int side){
        Approach=side;
        Goal=Next.Aim(land,side);
    }
    internal static Vector3 ApproachPoint(WildPlaces land,Scene s,int side){
        float angle=Ceil(side*.5f)*(side%2==1?1:-1)*(s.Large?.319f:PI/3);
        var q=side==0?s.stop.Door:s.where+s.stop.rotation*ForestMesh.Rad(PI*.5f+angle)*(s.Large?5.32f:3.478f);
        q.y=land.atlas.regions[s.stop.island].Surface(q)+1;
        return q;
    }
    internal void CheckPath(WildPlaces land,WalkRoute path){
        if(!path.Searching && !path.Ready && Approach<5)Aim(land,Approach+1);
    }
    internal bool Visit(WildPlaces land,Vector3 p,float t){
        if(!Next.Visit(p,t))return false;
        if(Single)End();
        else if(Stage==Legs-1){
            Next.site.crowned=true;
            completed[Island]++;
            End();
        }else{
            Stage++;Aim(land,0);
        }
        return true;
    }
}

public sealed partial class IslandGame {
    bool WildWalk=>meadow!=null && meadow.wild.circuit.Active(current) && OnTrialShore &&
        !traceReturn && optional<0 && pinned<0 && !ritual.Raising && !ritual.Performing;
    void ChooseWalk(){
        var land=meadow.wild;
        if(land.circuit.Active(current)){
            land.circuit.End();Say(land.circuit.Single?"已收起地点指引":"已收起漫游路线");
        }else if(OnTrialShore){
            pinned=optional=-1;traceReturn=false;
            EndMail();
            land.circuit.Begin(land,current);
            compass=true;journalOpen=false;
            Say("林间漫游    ·    沿光路去"+land.circuit.Next.Name);
        }
    }
    void StepWalk(float dt,int island){
        var land=meadow.wild;
        var walk=land.circuit;
        if(walk.Island<0)return;
        if(!walk.Active(island) || traceReturn || optional>=0 || pinned>=0){walk.End();return;}
        if(!WildWalk || dt<=0 || !walk.Visit(land,p,clock))return;
        bool done=walk.Island<0;
        PlayUiTone(.137f,done?1.31f:.83f+walk.Stage*.086f);
        if(walk.Single){
            Say("到达    ·    "+walk.Next.Name);
            return;
        }
        Say(done?"灯火归来    ·    "+walk.Next.Name+"的灯亮了":
            "林间漫游    "+walk.Stage+" / "+WildCircuit.Legs+"    ·    下一站  "+walk.Next.Name);
    }
    void FieldMap(int id,float alpha,ChartRect page){
        var land=meadow.wild;
        var area=land.areas[id];
        var walk=land.circuit;
        bool local=walk.Active(id);
        for(int k=0;k<(local&&!walk.Single?WildCircuit.Legs-1:1);k++){
            var site=local?(walk.Single?walk.Next:new WildPin(walk.At(k))):new WildPin(area[0]);
            var pin=page.Point(ShoreMap.Pin(site.Point));
            float size=k==0?4.76f:3.1f;
            GlowDot(pin.x,pin.y,size+1.79f,WithAlpha(UiMistDeep,alpha));
            GlowDot(pin.x,pin.y,size,WithAlpha(local&&walk.Single || site.site!=null&&site.site.crowned?UiGold:UiCeladon,alpha));
            if(!site.Seen)GlowDot(pin.x,pin.y,size*.55f,WithAlpha(UiMistDeep,alpha));
        }
    }
    void WalkButton(float alpha,ChartRect page){
        ResidentButton(page,alpha);
        var land=meadow.wild;
        var walk=land.circuit;
        var map=LocalChart(current);
        bool active=walk.Active(current);
        string title=active?(walk.Single?"前往  ":"漫游  "+(walk.Stage+1)+" / "+WildCircuit.Legs+"    ")+walk.Next.Name:
            NameOf(current)+"    ·    足迹  "+map.Visited()+" / "+map.places.Length;
        DrawStyledText(page.Box(19,432,214,28),title,textLeft,14,UiCeladon,.96f*alpha);
        if(ActionButton(page.Box(235,432,114,28),"岛内详图",false,false,alpha,14))OpenField();
        WalkToggle(page.Box(359,432,126,28),alpha);
    }
    void WalkToggle(Rect bounds,float alpha){
        var walk=meadow.wild.circuit;
        bool active=walk.Active(current);
        string label=active?(walk.Single?"结束指引":"结束漫游"):walk.completed[current]>0?"再走一程":"林间漫游";
        if(ActionButton(bounds,label,false,active,alpha,14))ChooseWalk();
    }
}
