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
        g.craft.BuildHome(g.meadow.stories.spots[0],g.dew);
        g.hearths.Home(g.craft,g.dew);
        Physics.SyncTransforms();
        var issues=new List<string>();
        var books=new HashSet<int>();
        var ladders=new HashSet<HearthMap.Ladder>();
        var houses=g.hearths.houses.ToArray();
        int seats=0,doors=0,spots=0;
        foreach(var h in houses)foreach(var s in h.items){
            if(s.volume>=0)books.Add(s.volume);
            if(s.Stairs)ladders.Add(s.ladder);
            if(s.Sitting)seats++;
            if(s.use==Use.Enter)doors++;
            spots++;
        }
        if(books.Count!=HearthBooks.Shelf.Length || seats<120 || ladders.Count<14 || doors<60)
            issues.Add("Visit coverage fell below the furnished map.");
        foreach(var book in HearthBooks.Shelf)for(int i=0;i<3;i++)
            if(string.IsNullOrWhiteSpace(book.pages[i]) || string.IsNullOrWhiteSpace(book.headings[i]))issues.Add(book.title+" has an empty leaf");
        foreach(int hz in new[]{24,60,120}){
            float dt=1f/hz;
            foreach(var h in houses)foreach(var spot in h.items){
                g.EndVisit();
                var q=spot.at;
                float floor=IslandContact.Surface(q,.42f);
                if(floor>q.y-1.15f && floor<q.y+.41f)q.y=floor;
                g.p=g.motor.Reset(q+Vector3.up*.046f,false);
                g.grounded=true;
                g.FindOffers();
                void Fail(string reason)=>issues.Add($"{h.name} {spot.verb} at {spot.at:F2} ({hz} Hz) {reason}, ended at {g.p:F2}");
                if(Array.IndexOf(g.offers,spot,0,g.offerCount)<0){Fail("unreachable");continue;}
                g.BeginVisit(spot);
                float sign=spot.use==Use.Down?-1:1;
                for(int frame=0;frame<hz*9 && g.Visiting && g.houseStep!=VisitStep.Busy;frame++){
                    var previous=g.p;
                    g.StepVisit(dt,sign);
                    if((g.p-previous).sqrMagnitude>1){Fail("discontinuity");break;}
                }
                var goal=spot.Stairs?(spot.use==Use.Up?spot.ladder.landing:spot.ladder.foot):spot.Passage?spot.goal:spot.at;
                if(FlatDistance(g.p,goal)>.07f || Abs(g.p.y-goal.y)>.56f ||
                    Abs(IslandContact.Surface(g.p)-g.p.y)>.39f || (g.motor.Feet-g.p).sqrMagnitude>.0001f)Fail("missed landing");
                if(spot.Stairs || spot.Passage){
                    if(g.Visiting)Fail("blocked passage");
                    continue;
                }
                if(!g.Visiting || g.houseStep!=VisitStep.Busy){Fail("missed action");continue;}
                for(int k=0;k<16;k++)g.StepVisit(.035f,0);
                if(spot.Reading && (!g.readingHere || g.volume!=spot.volume))Fail("wrong book");
                if(!spot.Reading && !spot.Sitting && !spot.Lens && g.houseBeat!=1)Fail("missing first stroke");
                g.readingHere=false; // No save, including bookmark writes.
                g.LeaveSeat();
                for(int k=0;k<16 && g.Visiting;k++)g.StepVisit(.035f,0);
                if(g.Visiting)Fail("unable to stand");
            }
        }
        g.EndVisit();
        g.hearths.Dispose();g.craft.Dispose();
        if(issues.Count!=0)throw new InvalidOperationException(string.Join("\n",issues));
        Debug.Log($"Building visits: {spots} interactions, {doors} entrances, {seats} seats, {ladders.Count} ladders, {books.Count} books at 24/60/120 Hz.");
    }
}
#endif
