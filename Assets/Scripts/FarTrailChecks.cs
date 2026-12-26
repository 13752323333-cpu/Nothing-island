#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;

// Called from the same motor loop as the story journeys. No warp between
// consecutive junctions. Exercise both directions, including the return leg.
internal static class FarTrailChecks {
    internal static void Circuit(Meadow world,int id,bool clockwise,System.Action<Vector3,string> visit){
        bool cove=id==HiddenCove.Index;
        var land=cove?null:world.chart.islands[id];
        var center=cove?HiddenCove.Center:land.P;
        float radius=cove?HiddenCove.Size:land.s;
        for(int k=0;k<FarTrails.Spokes;k++){
            int arm=clockwise?FarTrails.Spokes-1-k:k;
            var at=center+FarTrails.Point(id,radius,arm);
            at.y=(cove?HiddenCove.Floor(at):land.Floor(at))+1;
            if(at.y< -65 || world.chart.NeedsRescue(at) || world.beacons.Nearby(id,at)==null)
                throw new System.InvalidOperationException("Inaccessible instrument "+id+"/"+arm);
            visit(at,"junction "+arm);
        }
        var home=cove?HiddenCove.Spawn:world.chart.Home(id);
        home.y=(cove?HiddenCove.Floor(home):land.Floor(home))+1;
        visit(home,"outer circuit home");
    }
    internal static void Check(Chart chart,SpiritMotor motor){
        double area=0;
        for(int i=0;i<=HiddenCove.Index;i++)for(int j=0;j<4096;j++){
            float a=PI*j/2048;
            float r=i==HiddenCove.Index?HiddenCove.Coast(a):chart.islands[i].relief.Coast(Cos(a),Sin(a));
            area+=r*r*PI/4096;
        }
        if(area<575000)throw new System.InvalidOperationException("Lost island terrain");
        for(int i=0;i<CloudFlight.Harps.Length;i++){
            var gate=CloudFlight.Harps[i];
            var n=CloudFlight.Normal(i);
            if(!new CloudFlight().Cross(gate-n*8,gate+n*8,.025f) ||
                (i>=CloudFlight.UpperStart && Physics.CheckCapsule(gate-n*11,gate+n*11,1,1<<IslandContact.Layer)))
                throw new System.InvalidOperationException("Obstructed wind harp "+i);
        }
        for(int i=0;i<SkyIslands.Ledges.Length;i++){
            var q=SkyIslands.Ledges[i];
            if(Abs(IslandContact.Surface(q,3)-q.y)>.09f || Abs(motor.Reset(q+Vector3.up*.65f).y-q.y)>.18f)
                throw new System.InvalidOperationException("No landing on garden "+i);
        }
        Debug.Log($"Far trails passed. Seven coasts {area:F0} m2, 70 legs, {SkyIslands.Ledges.Length} garden landings, {CloudFlight.Harps.Length} wind harps.");
    }
}
#endif
