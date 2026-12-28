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
    // Sample in metres, not mesh indices. A visual change to the grass
    // cannot compensate for an impassable slope or a new wall of trees.
    static void CheckDowns(Meadow world,int id){
        var land=world.chart.islands[id];
        int dry=0,field=0,gentle=0,stems=0;
        int span=CeilToInt(land.s*1.24f/4);
        for(int j=-span;j<=span;j++)for(int k=-span;k<=span;k++){
            var q=land.P+new Vector3(k*4,0,j*4);
            if(land.relief.Coast(k,j)-4<4*Sqrt(k*k+j*j) || world.pools.At(q)!=null)continue;
            dry++;
            if(OpenCountry.Glade(land,q)<.5f)continue;
            field++;
            float dx=land.Floor(q+Vector3.right)-land.Floor(q-Vector3.right);
            float dz=land.Floor(q+Vector3.forward)-land.Floor(q-Vector3.forward);
            if(dx*dx+dz*dz<.536f*.536f)gentle++; // 15 degrees over a two metre span
        }
        var roots=new System.Collections.Generic.List<Vector2>();
        foreach(var a in world.chart.props){
            if(a.isle!=id || !(world.trees.Owns(a) || a.n=="Elder") || OpenCountry.Glade(land,a.P)<=.8f)continue;
            var root=new Vector2(a.x,a.z);
            foreach(var other in roots)if((root-other).sqrMagnitude<26*26)
                throw new System.InvalidOperationException("Crowded meadow trees on island "+id);
            roots.Add(root);stems++;
        }
        Debug.Log($"Grassland {id}: {field}/{dry} dry samples, {gentle} below 15 degrees, {stems} interior trees");
        if(dry==0 || field<dry*.45f || gentle<field*.68f || stems*200<field || stems*80>field)
            throw new System.InvalidOperationException("Lost open grassland on island "+id);
    }
    internal static void Check(Meadow world,SpiritMotor motor){
        for(int i=0;i<world.chart.islands.Length;i++)
            if(OpenCountry.HasDowns(i))CheckDowns(world,i);
        var chart=world.chart;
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
            if(i>=SkyIslands.HighGardens)world.sky.Follow(q);
            if(Abs(IslandContact.Surface(q,3)-q.y)>.09f || Abs(motor.Reset(q+Vector3.up*.65f).y-q.y)>.18f)
                throw new System.InvalidOperationException("No landing on garden "+i);
        }
        int repeats=0;
        try{
            foreach(var shift in new[]{Vector3.right-Vector3.forward,Vector3.forward*3-Vector3.right*2,Vector3.zero}){
                for(int i=SkyIslands.HighGardens;i<SkyIslands.Ledges.Length;i++){
                    var q=SkyIslands.Ledges[i]+shift*CloudFlight.Tile;
                    world.sky.Follow(q);
                    int gate=CloudFlight.UpperStart+i-SkyIslands.HighGardens;
                    var ring=CloudFlight.Nearest(CloudFlight.Harps[gate],q);
                    var n=CloudFlight.Normal(gate);
                    if(SkyIslands.Center(i,q)!=q || SkyIslands.Nearby(q)!=i ||
                       Abs(IslandContact.Surface(q,3)-q.y)>.09f ||
                       Abs(motor.Reset(q+Vector3.up*.65f).y-q.y)>.18f ||
                       Physics.CheckCapsule(ring-n*11,ring+n*11,1,1<<IslandContact.Layer) ||
                       !new CloudFlight().Cross(ring+n*8,ring-n*8,.025f))
                        throw new System.InvalidOperationException($"Broken garden route {i} at {q}");
                    if(shift!=Vector3.zero && Abs(IslandContact.Surface(SkyIslands.Ledges[i],3)-q.y)<.09f)
                        throw new System.InvalidOperationException("Stale garden collider "+i);
                    repeats++;
                }
            }
        }finally{world.sky.Follow(Vector3.zero);}
        Debug.Log($"Far trails passed. Seven coasts {area:F0} m2, 70 legs, {SkyIslands.Ledges.Length} garden landings, {repeats} repeated landings, {CloudFlight.Harps.Length} wind harps.");
    }
}
#endif
