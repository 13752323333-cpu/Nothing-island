using UnityEngine;
using static UnityEngine.Mathf;
using Scene=WildPlaces.Scene;

// A visit has the same owner on the chart, in the forest and on the route.
// An instrument wakes on the ring path, outside the footprint of its plinth.
internal readonly struct WildPin {
    internal readonly Scene site;
    readonly TrailBeacons bells;
    readonly int arm;
    internal WildPin(Scene s){site=s;bells=null;arm=-1;}
    internal WildPin(TrailBeacons poles,int id,int spoke){
        site=null;bells=poles;arm=id*FarTrails.Spokes+spoke;
    }
    internal bool Instrument=>bells!=null;
    internal int Island=>Instrument?arm/FarTrails.Spokes:site.stop.island;
    internal Vector3 Point=>Instrument?bells.Point(arm):site.where;
    internal string Name=>Instrument?bells.Name(arm):site.Name;
    internal bool Seen=>Instrument?bells.Seen(arm):site.seen;
    internal bool Refuge=>site!=null && site.Large;
    internal bool Same(WildPin other)=>site==other.site && bells==other.bells && arm==other.arm;
    internal Vector3 Aim(WildPlaces land,int side){
        if(!Instrument)return WildCircuit.ApproachPoint(land,site,side);
        var coast=land.atlas.regions[Island];
        var v=FarTrails.Point(Island,coast.radius,arm%FarTrails.Spokes);
        var q=coast.origin+v+Vector3.Cross(Vector3.up,v.normalized)*(Ceil(side*.5f)*(side%2==1?1:-1)*.84f);
        q.y=coast.Surface(q)+1;
        return q;
    }
    internal bool Visit(Vector3 p,float t){
        float radius=Instrument?8.99f:Refuge?6.06f:4.521f;
        if((Point-p).sqrMagnitude>=radius*radius)return false;
        if(Instrument)bells.Mark(arm);
        else {site.blessed=t;site.seen=true;}
        return true;
    }
}

// Both journal scales use ShoreMap's real height-shaded tile. Fit the
// irregular coast once, rather than scaling each pin relative to the player.
internal sealed class WildChart {
    internal readonly WildAtlas.Region coast;
    internal readonly WildPin[] places;
    internal readonly Vector2[] dots;
    internal readonly Vector2 center;
    internal readonly float scale;
    internal WildChart(Meadow world,int island){
        coast=world.wild.atlas.regions[island];
        var area=world.wild.areas[island];
        places=new WildPin[area.Length+FarTrails.Spokes];
        dots=new Vector2[places.Length];
        Vector2 lo=Vector2.zero,hi=Vector2.zero;
        for(int k=0;k<512;k++){
            float angle=k*(PI*2/512);
            float x=Cos(angle),z=Sin(angle);
            float r=coast.land==null?HiddenCove.Coast(angle):coast.land.relief.Coast(x,z);
            var pin=new Vector2(x,-z)*r;
            lo=Vector2.Min(lo,pin);hi=Vector2.Max(hi,pin);
        }
        scale=Min(443/(hi.x-lo.x),310/(hi.y-lo.y));
        center=new Vector2(250,211)-(lo+hi)*(.5f*scale);
        for(int i=0;i<dots.Length;i++){
            var place=i<area.Length?new WildPin(area[i]):new WildPin(world.beacons,island,i-area.Length);
            places[i]=place;dots[i]=Project(place.Point);
        }
    }
    internal Vector2 Project(Vector3 pos){
        var d=pos-coast.origin;
        return center+new Vector2(d.x,-d.z)*scale;
    }
    internal int Nearest(Vector2 cursor,bool onlyNew,float radius=float.PositiveInfinity){
        float range=radius*radius;
        int best=-1;
        for(int i=0;i<places.Length;i++){
            if(onlyNew && places[i].Seen)continue;
            float d=(cursor-dots[i]).sqrMagnitude;
            if(d>=range)continue;
            range=d;best=i;
        }
        return best;
    }
    internal int Visited(){
        int n=0;
        foreach(var place in places)if(place.Seen)n++;
        return n;
    }
}

public sealed partial class IslandGame {
    // Map coordinates never include screen or journal offsets. Convert at
    // the drawing boundary so a pin and its hit area always move together.
    readonly struct ChartRect {
        internal readonly float x,y;
        internal ChartRect(float left,float top){x=left;y=top;}
        internal Rect Box(float left,float top,float width,float height)=>new Rect(x+left,y+top,width,height);
        internal Vector2 Point(Vector2 q)=>new Vector2(x+q.x,y+q.y);
        internal Vector2 Cursor=>Event.current.mousePosition-new Vector2(x,y);
    }
    WildChart fieldChart;
    int fieldIsland=-1;
    bool onlyFresh;
    WildChart LocalChart(int id){
        var coast=meadow.wild.atlas.regions[id];
        if(fieldChart==null || fieldChart.coast!=coast)fieldChart=new WildChart(meadow,id);
        return fieldChart;
    }
    bool ReadingField=>fieldIsland>=0 && fieldIsland==current && OnTrialShore && !ritual.Raising;
    void OpenField(){
        fieldIsland=current;
        onlyFresh=false;
    }
    void FollowField(WildPin place){
        if(!ReadingField || current!=place.Island)return;
        pinned=optional=-1;traceReturn=false;compass=true;
        EndMail();
        meadow.wild.circuit.Direct(meadow.wild,place);
        journalOpen=false;
        Say("林间指引    ·    沿光路去"+place.Name);
    }
    void DrawField(float a,ChartRect page){
        var map=LocalChart(current);
        int visited=map.Visited();
        bool all=visited==map.places.Length;
        if(all)onlyFresh=false;
        var walk=meadow.wild.circuit;
        var input=Event.current;
        var here=map.Project(p);
        int pick=map.Nearest(page.Cursor,onlyFresh,10.57f);
        int next=map.Nearest(here,true);
        Color pale=WithAlpha(UiIvory,a),gold=WithAlpha(UiGold,a),sea=WithAlpha(UiCeladon,a),
            ink=WithAlpha(UiMistDeep,a),sky=WithAlpha(new Color(.52f,.87f,1f),a);
        void Dot(Vector2 q,float r,Color color)=>GlowDot(page.x+q.x,page.y+q.y,r,color);
        void Ring(Vector2 q,float r,float width,Color color){
            GUI.DrawTexture(page.Box(q.x-r,q.y-r,2*r,2*r),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,color,width,r);
        }
        void Mark(Vector2 q,float r,Color color,bool seen){
            Dot(q,r+1.35f,ink);Dot(q,r,color);
            if(!seen)Dot(q,r*.57f,ink);
        }
        Card(page.Box(0,0,500,468),.91f*a,16,UiBorderSoft,UiMistDeep);
        if(ActionButton(page.Box(14,8,102,28),"‹  七岛总览",false,false,a,14))fieldIsland=-1;
        Label(page.Box(111,8,218,28),NameOf(current)+"   ·   北 ↑",17,a);
        DrawStyledText(page.Box(318,8,162,28),"本次足迹   "+visited+" / "+map.dots.Length,text,14,UiCeladon,a);
        Hairline(page.x+16,page.y+42,468);
        shores.Draw(map.coast.land,current,page.Point(map.center),false,map.scale,map.coast);
        bool guiding=walk.Active(current);
        if(guiding && footpath.For(walk.Goal) && Event.current.type==EventType.Repaint){
            for(float m=4;m<footpath.Distance;m+=5/map.scale){
                Dot(map.Project(footpath.Sample(p,m)),1.23f,gold);
            }
        }
        // Hit testing uses the same projected points and the same filter
        // as the renderer. Dense groups choose the closest centre.
        for(int i=0;i<map.dots.Length;i++){
            var place=map.places[i];
            if(onlyFresh && place.Seen)continue;
            var q=map.dots[i];
            bool target=guiding && place.Same(walk.Next);
            bool hover=i==pick;
            float size=place.Refuge?6.64f:place.Instrument?5.46f:4.02f;
            if(hover || target)Ring(q,size+4.42f,1.64f,hover?pale:gold);
            Mark(q,size,place.Refuge?gold:place.Instrument?sky:sea,place.Seen);
            if(place.Refuge)Ring(q,9,1,gold);
        }
        if(paired && map.coast.Edge(other)>-2 && Mathf.Abs(p.y-other.y)<70)
            Mark(map.Project(other),4.4f,WithAlpha(new Color(.14f,1,.96f),a),true);
        var facing=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
        Dot(here,6.3f,ink);Dot(here,4.7f,pale);Dot(here,2.2f,ink);Dot(here+facing*8,2.05f,pale);

        Mark(new Vector2(30,382),4.1f,sea,false);
        Mark(new Vector2(114,382),4.1f,sea,true);
        Mark(new Vector2(198,382),5.4f,gold,false);
        Mark(new Vector2(282,382),5.26f,sky,false);
        void Key(float x,string label)=>DrawStyledText(page.Box(x,370,69,24),label,textLeft,13,UiMuted,a);
        Key(41,"未访");Key(125,"已访");Key(210,"地标");Key(294,"机关");
        var bar=page.Box(470-map.scale*20,382,20*map.scale,1.65f);
        GUI.DrawTexture(bar,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,sea,0,0);
        DrawStyledText(page.Box(418-map.scale*20,370,48,24),"20 米",text,12,UiMuted,a);
        Hairline(page.x+16,page.y+397,468);
        string info;
        if(pick>=0){
            var place=map.places[pick];
            int distance=Mathf.RoundToInt((here-map.dots[pick]).magnitude/map.scale);
            info=place.Name+"    ·    "+distance+" 米    ·    "+(place.Seen?"已访":"未访")+"    ·    点击引路";
        }else if(guiding)info=(walk.Single?"正在前往    ":"漫游   "+(walk.Stage+1)+" / "+WildCircuit.Legs+"    ·    ")+walk.Next.Name+"    ·    点选地点可改道";
        else info=all?"这座岛的每一处都留下了足迹    ·    点选地点可重访":"移到标记上查看地点    ·    点击后沿光路前往";
        LabelColored(page.Box(10,400,480,24),info,14,pick>=0?UiGold:UiIvory,a);
        if(ActionButton(page.Box(15,430,138,29),onlyFresh?"显示全部":"只看未访",false,onlyFresh,a,14,!all))onlyFresh=!onlyFresh;
        if(ActionButton(page.Box(163,430,174,29),"前往最近未访",true,false,a,14,next>=0))FollowField(map.places[next]);
        WalkToggle(page.Box(347,430,138,29),a);
        if(journalOpen && pick>=0 && input.type==EventType.MouseDown && input.button==0 && ReadingField){
            input.Use();
            PlayUiTone(.13f,1.2f);
            FollowField(map.places[pick]);
        }
    }
}
