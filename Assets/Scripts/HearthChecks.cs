#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using Use=HearthMap.Use;

// In batch mode instantiate the real world, capsule and interaction code.
// The dormant test driver never runs Awake, opens a network room or advances
// the player's story. Motion is sampled at low, normal and high frame rates.
public sealed partial class IslandGame {
    public static void CheckBuildingVisits(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run CheckBuildingVisits in a clean batch scene.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var test=new GameObject("Building visit checks");
        test.SetActive(false);
        var g=test.AddComponent<IslandGame>();
        g.meadow=new Meadow();
        g.cove=new HiddenCove(g.meadow.pools,g.meadow.canopy);
        g.motor=new SpiritMotor(new GameObject("Walking test").transform,g.meadow.pools){branches=g.meadow.canopy};
        g.self=new Spirit(g.meadow,false);
        g.hearths=new HearthMap(g.meadow);
        g.dew=new DewLedger();g.craft=new DewCraft();
        int[] types={2,3,7,8,9,3,8,7};
        for(int k=0;k<g.dew.garden.Length;k++){g.dew.garden[k]=types[k%types.Length];g.dew.turn[k]=k%4;}
        Physics.SyncTransforms();
        var former=g.meadow.stories.spots[0]+new Vector3(-14,52,7);
        float before=IslandContact.Surface(former);
        g.craft.BuildHome(g.dew);
        g.hearths.Home(g.craft,g.dew);
        Physics.SyncTransforms();
        var issues=new List<string>();
        if(Abs(before-IslandContact.Surface(former))>.01f || g.craft.terrace.GetComponentInChildren<Collider>(true))
            issues.Add("Unexpected collision from garden furnishings or old platform");
        var arrival=g.craft.Landing;
        if(Abs(IslandContact.Surface(arrival)-arrival.y)>.025f || g.meadow.pools.At(arrival)!=null ||
            Physics.CheckCapsule(arrival+Vector3.up*.54f,arrival+Vector3.up*1.48f,.48f,
                IslandContact.Obstacles,QueryTriggerInteraction.Ignore))issues.Add("Blocked garden arrival");
        for(int k=0;k<DewLedger.Plots;k++){
            var pos=g.craft.FurnishingAt(k).position;
            if(Abs(IslandContact.Surface(pos)-pos.y)>.025f)issues.Add("Floating furniture "+k);
        }
        Debug.Log($"Garden: arrival {arrival:F2}, old site floor {before:F2}, all plots sampled");
        var books=new HashSet<int>();
        var ladders=new HashSet<HearthMap.Ladder>();
        var exhibits=new HashSet<string>();
        var houses=g.hearths.houses.ToArray();
        int seats=0,doors=0,spots=0,boats=0,ledges=0;
        foreach(var h in houses)foreach(var s in h.items){
            if(s.volume>=0)books.Add(s.volume);
            if(s.Stairs)ladders.Add(s.ladder);
            if(s.Sitting)seats++;
            if(s.use==Use.Row && s.Sitting){
                boats++;
                if(h.wild==null || !g.meadow.wild.atlas.regions[h.wild.stop.island].Waterline(h.origin.position))
                    issues.Add("Dry mooring at "+h.origin.position);
            }
            if(s.Sitting && h.wild?.stop.feature==WildAtlas.Feature.Ledge)ledges++;
            var key=HearthMap.Workshop(s);
            if(key!=null && !exhibits.Add(key))issues.Add("Shared workshop save at "+h.name);
            if(s.use==Use.Enter)doors++;
            spots++;
        }
        if(books.Count!=HearthBooks.Shelf.Length || seats<170 || boats<1 || boats+ledges<41 || ladders.Count<14 || doors<66 || exhibits.Count<8)
            issues.Add("Visit coverage fell below the furnished map.");
        foreach(var book in HearthBooks.Shelf)for(int i=0;i<3;i++)
            if(string.IsNullOrWhiteSpace(book.pages[i]) || string.IsNullOrWhiteSpace(book.headings[i]))issues.Add(book.title+" has an empty leaf");
        int angles=0;
        void TryVisit(HearthMap.Spot spot,int hz,Vector3 q,bool fromSide){
            g.EndVisit();
            float dt=1f/hz;
            float floor=IslandContact.Surface(q,fromSide?.64f:.42f);
            if(fromSide){
                if(Abs(floor-q.y)>.6f)return;
                q.y=floor;
                if(Physics.CheckCapsule(q+Vector3.up*.54f,q+Vector3.up*1.374f,.39f,
                    IslandContact.Obstacles,QueryTriggerInteraction.Ignore))return;
            }else if(floor>q.y-1.15f && floor<q.y+.41f)q.y=floor;
            g.p=g.motor.Reset(q+Vector3.up*.046f,false);
            if(fromSide){
                if((g.p-q).sqrMagnitude>.16f)return;
                g.p=g.motor.Displace(Vector3.down*.169f);
                if(Abs(IslandContact.Surface(g.p)-g.p.y)>.22f)return;
            }
            g.grounded=true;
            g.FindOffers();
            void Fail(string reason)=>issues.Add($"{spot.house.name} {spot.verb} from {q:F2} ({hz} Hz) {reason}, ended at {g.p:F2}");
            if(Array.IndexOf(g.offers,spot,0,g.offerCount)<0){
                if(!fromSide)Fail("unreachable");
                return;
            }
            if(fromSide)angles++;
            var footing=AtSeat(spot,g.p)?g.p:spot.at;
            g.BeginVisit(spot);
            float sign=spot.use==Use.Down?-1:1;
            for(int frame=0;frame<hz*9 && g.Visiting && g.houseStep!=VisitStep.Busy;frame++){
                var previous=g.p;
                g.StepVisit(dt,sign);
                // Use the same sliding panels and timing as IslandGame.Update.
                if(spot.house.doors!=null)g.hearths.Doors(g.p,null,dt,null,g.villagers);
                if((g.p-previous).sqrMagnitude>1){Fail("discontinuity");break;}
            }
            var goal=spot.Stairs?(spot.use==Use.Up?spot.ladder.landing:spot.ladder.foot):spot.Passage?spot.goal:footing;
            if(FlatDistance(g.p,goal)>.07f || Abs(g.p.y-goal.y)>.56f ||
                Abs(IslandContact.Surface(g.p)-g.p.y)>.39f || (g.motor.Feet-g.p).sqrMagnitude>.0001f)Fail("missed landing");
            if(spot.Stairs || spot.Passage){
                if(g.Visiting)Fail("blocked passage");
                return;
            }
            if(!g.Visiting || g.houseStep!=VisitStep.Busy){Fail("missed action");return;}
            for(int k=0;k<16;k++)g.StepVisit(.035f,0);
            if(spot.Reading && (!g.readingHere || g.volume!=spot.volume))Fail("wrong book");
            if(!spot.Reading && !spot.Sitting && !spot.Lens && g.houseBeat!=1)Fail("missing first stroke");
            if(spot.Sitting){
                var pose=new BreezeRoom.Pose();
                g.VisitPose(ref pose);
                var hips=new Vector3(pose.x,pose.y,pose.z);
                if(pose.pastime!=(spot.swing?9:spot.use==Use.Row?8:2) || Vector3.Distance(hips,spot.mark)>.15f)
                    Fail("wrong seat or pose");
            }
            if(HearthMap.Workshop(spot)!=null){
                // Rehearse finishing and repeating a craft without writing a save.
                g.hearths.Mount(spot);
                g.hearths.Work(spot,3,1.6f,g.clock,1);
                if(!spot.piece || spot.piece.gameObject.activeSelf)Fail("duplicate display");
            }
            g.readingHere=false; // No save, including bookmark writes.
            g.LeaveSeat();
            for(int k=0;k<16 && g.Visiting;k++)g.StepVisit(.035f,0);
            if(g.Visiting)Fail("unable to stand");
            if(spot.piece && !spot.piece.gameObject.activeSelf)Fail("missing display");
        }
        foreach(var h in houses)foreach(var spot in h.items){
            foreach(int hz in new[]{24,60,120})TryVisit(spot,hz,spot.at,false);
            if(!spot.Passage && !spot.Sitting && !spot.Stairs)continue;
            // A valid prompt from beside a post or a low rail must lead to
            // the same destination as the approach directly in front of it.
            for(int i=0;i<12;i++){
                var offset=ForestMesh.Rad((i+.249f)*PI/6)*(.91f*spot.radius);
                TryVisit(spot,60,spot.at+h.origin.rotation*offset,true);
            }
        }
        if(angles<1300)issues.Add("Too few walkable approaches.");
        Debug.Log($"Building visits: {angles} additional approaches from the sides.");
        g.EndVisit();
        g.hearths.Dispose();g.craft.Dispose();
        if(issues.Count!=0)throw new InvalidOperationException(string.Join("\n",issues));
        Debug.Log($"Building visits: {spots} interactions, {doors} entrances, {seats} seats including {boats} boats, {ladders.Count} ladders, {books.Count} books, {exhibits.Count} displays at 24/60/120 Hz.");
    }
}
#endif
