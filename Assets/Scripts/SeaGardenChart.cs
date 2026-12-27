using UnityEngine;

// The prepared centre of each arch is also the position used by the bell
// and the swimming tests. Store feet rather than roof or sand elevation.
public sealed partial class DeepSea {
    internal bool GardenChart {get;set;}
    internal int ChartTarget {get;private set;}=-1;
    internal bool Charting=>Active && ChartTarget>=0;
    readonly Vector3[] pins=new Vector3[GardenCount];
    internal Vector3 GardenPin(int i)=>pins[i]+Origin;
    internal string GardenName(int i)=>i==0?Pavilions[isle]:CourtNames[i];
    internal void PinGarden(int i){
        course.Reset();
        ChartTarget=Active && i!=ChartTarget && i>=0 && i<GardenCount?i:-1;
    }
    void ClearChart(){
        course.Reset();
        ChartTarget=-1;
        GardenChart=false;
    }
    void Opening(int site,Vector3 midpoint,bool pin=true){
        windows[windowCount++]=(site,midpoint);
        if(pin)pins[site]=midpoint-Y*.97f;
    }
}

public sealed partial class IslandGame {
    void ChangeSeaChart(){
        deep.GardenChart=!deep.GardenChart;
        PlayUiTone(.105f,deep.GardenChart?1.25f:.94f);
    }
    void TrackGarden(int i){
        deep.PinGarden(i);
        if(deep.Charting){
            compass=true;
            deep.GuideGarden(p);
        }
        PlayUiTone(.105f,deep.Charting?1.3f:.94f);
    }
    Vector2 ChartPoint(Vector3 q){
        q-=deep.Origin;
        return new Vector2(250+q.x*1.69f,230-q.z*1.69f);
    }
    // Sort on the map rather than the encounter order. The west and east
    // banks can have an unequal number of sites on different islands.
    Rect GardenTag(int site){
        var p=deep.GardenPin(site);
        bool left=p.x<deep.Origin.x;
        int count=0,above=0;
        for(int j=0;j<DeepSea.GardenCount;j++){
            var q=deep.GardenPin(j);
            if((q.x<deep.Origin.x)!=left)continue;
            count++;
            if(q.z>p.z || q.z==p.z && j<site)above++;
        }
        return new Rect(left?11:365,58+306*(above+.5f)/count-25,124,50);
    }
    void ChartStroke(Vector2 a,Vector2 b,Color tint,float alpha,float width=1.5f){
        if(Event.current.type!=EventType.Repaint)return;
        Vector2 d=b-a;
        if(d.sqrMagnitude<1)return;
        var old=GUI.matrix;
        // Rotate in the reference canvas so the pivot follows its scale.
        GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        GUI.DrawTexture(new Rect(0,-width*.5f,d.magnitude,width),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,WithAlpha(tint,alpha),0,0);
        GUI.matrix=old;
    }
    string HarvestPins(ChartRect page,float alpha,bool gardens){
        void Dot(Vector2 q,float r,Color c)=>GlowDot(page.x+q.x,page.y+q.y,r,WithAlpha(c,alpha));
        var baseColor=UiMistDeep;
        string harvestHint=null;
        if(deep.HasHarvest && dew!=null){
            for(int i=0;i<DeepSea.HarvestCount;i++){
                if(!DeepSea.ReadyToGather(dew,deep.Isle,i))continue;
                var q=deep.HarvestPoint(i);
                var pin=ChartPoint(q);
                if(!gardens)pin.y+=4;
                Dot(pin,5.4f,baseColor);
                if(i<DewLedger.SeaKinds){
                    Dot(pin,3.6f,UiCeladon);
                    Dot(pin+new Vector2(2,-2),1.6f,UiIvory);
                }else{
                    Dot(pin,4.7f,UiGold);
                    Dot(pin,2,baseColor);
                }
                if((page.Cursor-pin).sqrMagnitude<8*8)
                    harvestHint=DeepSea.HarvestName(i)+"    ·    水深 "+Mathf.RoundToInt(DeepSea.Depth(q))+" 米    ·    靠近按 Z";
            }
        }
        return harvestHint;
    }
    void DrawSeaGardens(float a,ChartRect page){
        var center=ChartPoint(deep.Origin);
        void Dot(Vector2 q,float r,Color c,float opacity=1)=>GlowDot(page.x+q.x,page.y+q.y,r,WithAlpha(c,opacity*a));
        void Stroke(Vector2 x,Vector2 y,Color c,float opacity)=>ChartStroke(page.Point(x),page.Point(y),c,a*opacity);
        var baseColor=new Color(.053f,.166f,.215f);
        Dot(center,167,UiCeladon,.16f);
        Dot(center,165,baseColor);
        Dot(center,136,UiCeladon,.09f);
        Dot(center,96,UiCeladon,.07f);
        for(int n=0;n<48;n++){
            float angle=n*Mathf.PI/24;
            var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            Stroke(center+axis*163,center+axis*(n%6==0?155:160),UiCeladon,.53f);
        }
        var here=ChartPoint(p);
        var entry=ChartPoint(DeepSea.Arrival(deep.Isle));
        Dot(entry,6,UiIvory,.65f);Dot(entry,3,baseColor);
        for(int j=0;j<=34;j++)Dot(ChartPoint(deep.Passage(j/34f)),2.7f,UiCeladon,.47f);
        var route=deep.Course;
        if(route!=null && route.Ready)
            for(float d=4;d<route.Distance-3;d+=3.9f)
                Dot(ChartPoint(route.Sample(p,d)),1.7f,UiGold,.83f);
        for(int i=0;i<DeepSea.GardenCount;i++){
            var pin=deep.GardenPin(i);
            var mark=ChartPoint(pin);
            var box=GardenTag(i);
            var hit=new Rect(mark.x-10,mark.y-10,20,20);
            var mouse=page.Cursor;
            bool hot=box.Contains(mouse) || hit.Contains(mouse);
            bool active=i==deep.ChartTarget;
            var color=active?UiGold:hot?UiIvory:UiCeladon;
            var from=new Vector2(mark.x<center.x?box.xMax:box.x,box.center.y);
            Stroke(from,mark,color,active?.92f:.44f);
            box.position=page.Point(box.position);
            hit.position=page.Point(hit.position);
            Dot(mark,active?10:7,baseColor);Dot(mark,active?8:5.3f,color);
            Dot(mark,active?4:2.8f,baseColor);
            if(active)Dot(mark,1.95f,UiGold);
            Card(box,(hot||active?.98f:.88f)*a,10,WithAlpha(color,hot||active?.92f:.36f),UiMistDeep);
            DrawStyledText(new Rect(box.x+4,box.y+2,box.width-8,25),(i+1)+"  "+deep.GardenName(i),text,15,color,a);
            DrawStyledText(new Rect(box.x+4,box.y+24,box.width-8,22),"水深 "+Mathf.RoundToInt(DeepSea.Depth(pin))+" m",text,13,UiIvory,a*.84f);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none) | GUI.Button(hit,GUIContent.none,GUIStyle.none))TrackGarden(i);
        }
        string harvestHint=HarvestPins(page,a,true);
        if(paired && DeepSea.Region(other)==deep.Isle)Dot(ChartPoint(other),4,Color.cyan);
        Dot(here,6,baseColor);Dot(here,4.1f,UiGold);
        var heading=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
        Dot(here+heading*9,2.6f,UiIvory);
        string cue=route==null?"点选海庭，或按 1 至 6 标记水下入口":
            PauseWay?"故事进行中    ·    稍后再跟随海庭光路":
            !route.Ready?"先游到开阔水域，光路将自动重算":
            deep.GardenName(deep.ChartTarget)+"   ·   路程 "+Mathf.RoundToInt(route.Distance)+" m    ·    到达后按 E 摇铃";
        LabelColored(page.Box(8,393,484,28),harvestHint??cue,15,deep.Charting?UiGold:UiIvory,a);
        Hairline(page.x+24,page.y+427,452);
        LabelColored(page.Box(10,433,480,26),"青点 草药    ·    金环 宝箱    ·    游近按 Z    ·    再点海庭取消引航",13,UiMuted,a);
    }
}
