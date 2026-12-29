#if UNITY_EDITOR
using UnityEngine;

// Run CloudChartChecks.Run in a clean batch project. Include each landing and
// both repeated wind tiers, since a fixed island can leave the edge of the page.
public static class CloudChartChecks {
    public static void Run(){
        var chart=new CloudChart();
        int views=0,labels=0,leads=0;
        void Check(Vector3 p,bool bell=false){
            chart.Plot(p,Vector3.zero,bell,views*.19f);
            views++;
            for(int i=0;i<chart.marks.Count;i++){
                var m=chart.marks[i];
                Rect r=m.label;
                void Fail(string reason)=>throw new System.InvalidOperationException(
                    "Sky chart "+reason+" at "+p+" for "+m.kind+" "+m.index);
                if(r.width<=0 || r.xMin<8 || r.xMax>492 || r.yMin<45 || r.yMax>425)Fail("outside page");
                for(int j=0;j<chart.marks.Count;j++){
                    if(i==j)continue;
                    var n=chart.marks[j];
                    if(r.Contains(n.point) || r.Overlaps(n.label))Fail("covered pin or caption");
                }
                foreach(var q in chart.koi){
                    if(bell || p.y<=282 || r.Contains(q))Fail("koi outside its layer or over caption");
                    foreach(var ray in chart.rays)if((q-ray).sqrMagnitude<81)Fail("overlapping animal pins");
                }
                foreach(var q in chart.rays)if(r.Contains(q))Fail("ray over caption");
                if(Vector2.Distance(m.point,CloudChart.Closest(r,m.point))>m.radius+6)leads++;
                labels++;
            }
            if(bell && (chart.marks.Count!=1 || chart.marks[0].kind!=CloudChart.Kind.Bell))
                throw new System.InvalidOperationException("Lost bell near the pilot");
        }
        Check(CloudFlight.Arrival);
        Check(RainRitual.Start(CloudFlight.Arrival),true);
        foreach(var p in CloudFlight.Harps)Check(p);
        foreach(var p in CloudHavens.Places)Check(p);
        foreach(var p in SkyIslands.Ledges)Check(p);
        const int half=(int)CloudFlight.Tile/2;
        for(int x=-half;x<=half;x+=6)for(int z=-half;z<=half;z+=6){
            Check(new Vector3(x,211,z));
            Check(new Vector3(x,350,z));
            Check(new Vector3(x+3*CloudFlight.Tile,211,z-3*CloudFlight.Tile));
        }
        Debug.Log("Cloud chart "+views+" views, "+labels+" labels, "+leads+" displaced, no overlap or clipping");
    }
}
#endif
