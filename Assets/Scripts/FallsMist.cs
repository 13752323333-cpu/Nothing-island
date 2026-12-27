using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class WildPlaces {
    // The lower fan rises off the pool, the upper one follows the lip of
    // the second fall. Both respond to visitors wading through the curtain.
    void FallsMist(Vector3 eye,Vector3 feet,MeadowWake wake,float t){
        var foot=meadow.GardenCenter(0)+new Vector3(0,.079f,3.77f);
        float d=(foot-eye).sqrMagnitude;
        if(d>71*71)return;
        float visibility=1-SmoothStep(0,1,InverseLerp(34*34,71*71,d));
        var vapor=C(0xc1d5c5);
        var spray=C(0xe7e5cb);
        for(int i=0;i<56;i++){
            bool upper=i%3==0;
            float seed=i*2.399963f;
            float age=Repeat(t*(.549f+.139f*Sin(3*seed))+i*.6181f,1);
            float x=2.58f*Sin(seed);
            var p=foot+new Vector3(x+.317f*age*Cos(seed*3.27f),upper?4.01f:0,
                (upper?1.76f:0)-.064f*x*x+.21f*Cos(seed)-age*(.71f+.584f*Sin(seed*1.71f)));
            var offset=p-wake.Nearest(p,feet,out var heading);
            float gust=1-SmoothStep(0,1,InverseLerp(.23f,5.11f,offset.sqrMagnitude));
            p+=(heading*.782f+offset.normalized*.463f)*gust*Sin(PI*age);
            float size=.354f+age*.794f;
            p.y+=(.52f+.27f*Sin(seed*2.13f)+.53f*gust)*age;
            float alpha=Sin(PI*age)*visibility*(upper?.271f:.323f);
            wind.Mark(p,size,vapor,alpha,Ink.Fog,seed,.81f);
            if(i%2==1)wind.Mark(p,.058f,spray,alpha*.84f,Ink.Drop,seed);
        }
    }
}
