using System.Collections.Generic;
using UnityEngine;

// Chart coordinates use the same 500 by 468 page as the journal. All marks
// follow the pilot's nearest wind tile, including on either side of the seam.
internal sealed class CloudChart {
    internal enum Kind { Haven, Bell, Garden, Gate, Home }
    internal struct Mark {
        internal Kind kind;
        internal int index;
        internal Vector2 point;
        internal float radius;
        internal Rect label;
    }
    internal readonly List<Mark> marks=new List<Mark>(20);
    internal readonly List<Vector2> rays=new List<Vector2>(RayVoyage.Count);
    internal readonly List<Vector2> koi=new List<Vector2>(SkyJourney.Gardens);
    static readonly float[] offsets={0,.33f,-.33f,.67f,-.67f,1,-1};
    static readonly Vector2 origin=new Vector2(250,236);
    static readonly Rect compass=new Rect(440,372,44,44);
    static readonly Rect pilot=new Rect(235,221,30,30);
    internal static Vector2 Pin(Vector3 q,Vector3 p)=>origin+new Vector2(q.x-p.x,p.z-q.z)*.56f;

    void Add(Kind kind,int index,Vector2 point,float radius){
        float pad=radius+2;
        if(point.x<pad || point.x>500-pad || point.y<43+pad || point.y>427-pad)return;
        marks.Add(new Mark{kind=kind,index=index,point=point,radius=radius});
    }
    internal static Vector2 Closest(Rect r,Vector2 q)=>Vector2.Max(r.min,Vector2.Min(q,r.max));
    static bool ClearOf(Rect box,Vector2 q,float radius)=>
        (Closest(box,q)-q).sqrMagnitude>=radius*radius;
    bool Clear(Rect box,int self){
        if(box.xMin<8 || box.xMax>492 || box.yMin<45 || box.yMax>425 ||
            box.Overlaps(pilot) || box.Overlaps(compass))return false;
        for(int i=0;i<marks.Count;i++){
            if(i==self)continue;
            Mark m=marks[i];
            if(!ClearOf(box,m.point,m.radius+2) || i<self && box.Overlaps(m.label))return false;
        }
        return true;
    }
    // Reserve all fixed pins first. Try the preferred side before switching
    // sides, so numbers never cover a nearby gate, the pilot or another name.
    Rect Caption(int i){
        Mark m=marks[i];
        bool haven=m.kind==Kind.Haven,home=m.kind==Kind.Home;
        Vector2 size=haven?new Vector2(54,40):m.kind==Kind.Bell?new Vector2(82,22):
            home?new Vector2(62,22):m.kind==Kind.Gate?new Vector2(30,18):new Vector2(44,18);
        Vector2 half=size*.5f;
        var box=new Rect(m.point-half,size);
        if((haven || home) && Clear(box,i))return box;
        bool above=m.kind==Kind.Garden && SkyIslands.Ledges[m.index].z>
            CloudFlight.Harps[CloudFlight.UpperStart+m.index-SkyIslands.HighGardens].z;
        for(float gap=m.radius+3;gap<=m.radius+87;gap+=6){
            Vector2 d=half+Vector2.one*gap;
            foreach(float at in offsets){
                float x=Mathf.Clamp(m.point.x+d.x*at,8+half.x,492-half.x);
                float y=Mathf.Clamp(m.point.y+d.y*at,45+half.y,425-half.y);
                for(int side=1;side>=-1;side-=2){
                    box.center=new Vector2(x,m.point.y+(above?-side:side)*d.y);
                    if(Clear(box,i))return box;
                    box.center=new Vector2(m.point.x+side*d.x,y);
                    if(Clear(box,i))return box;
                }
            }
        }
        return default;
    }
    internal void Plot(Vector3 p,Vector3 home,bool atBell,float clock,SkyCaravan riding=null){
        marks.Clear();rays.Clear();koi.Clear();
        bool high=p.y>282;
        if(!atBell && !high)for(int i=0;i<CloudHavens.Places.Length;i++)
            Add(Kind.Haven,i,Pin(CloudHavens.Center(i,p),p),CloudHavens.Radius[i]*.56f);
        Add(Kind.Bell,0,Pin(RainRitual.Start(p),p),7);
        if(!atBell){
            if(high)for(int i=SkyIslands.HighGardens;i<SkyIslands.Ledges.Length;i++)
                Add(Kind.Garden,i,Pin(SkyIslands.Center(i,p),p),8);
            // Show the first climbing gate on both circuits.
            for(int i=high?CloudFlight.UpperStart:0;i<=(high?CloudFlight.Harps.Length-1:CloudFlight.UpperStart);i++)
                Add(Kind.Gate,i,Pin(CloudFlight.Nearest(CloudFlight.Harps[i],p),p),5);
            Vector2 direction=Pin(home,p)-origin;
            float edge=Mathf.Max(Mathf.Abs(direction.x)/206,Mathf.Abs(direction.y)/168);
            if(edge>.83f)Add(Kind.Home,0,origin+direction/edge,0);
        }
        for(int i=0;i<marks.Count;i++){
            Mark m=marks[i];m.label=Caption(i);marks[i]=m;
        }
        // Place animals last so a moving school never shifts a caption.
        int animals=high?CloudSaddle.Parade:CloudSaddle.Upper;
        if(!atBell)for(int i=0;i<animals;i++){
            if(riding!=null && riding.OnCourse(i)<.98f)continue;
            Vector2 q=Pin(CloudSaddle.Orbit(i,clock,p).center,p);
            if(!Clear(new Rect(q.x-5,q.y-5,10,10),marks.Count))continue;
            if(i<CloudSaddle.Upper){rays.Add(q);continue;}
            bool overlap=false;
            foreach(var point in rays)if((q-point).sqrMagnitude<81)overlap=true;
            foreach(var point in koi)if((q-point).sqrMagnitude<81)overlap=true;
            if(!overlap)koi.Add(q);
        }
    }
}
