#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

internal static class WindChecks {
    [MenuItem("Kongling/Check Narration")]
    internal static void Check(){
        void Require(bool ok,string note){
            if(!ok)throw new InvalidOperationException("Narration: "+note);
        }
        for(int i=0;i<WindLines.Arrival.Length;i++){
            int id=WindStory.Place(i<7?i:-1,i>=7 && i<14?i-7:-1,i>=14 && i<=18,i>=14 && i<18?i-14:-1);
            Require(id==i && WindLines.Wander[i].Length>0,"region "+i);
            var path=new WindStory();
            var v=new WindStory.Visit{place=id};
            for(int j=0;j<12;j++)Require(path.Step(v,.1f,false)==null,"short flyover");
            string line=path.Step(v,.2f,false);
            Require(line==WindLines.Arrival[i],"arrival "+i);
            path.Started(line);
            for(int j=0;j<100;j++)Require(path.Step(v,.1f,false)==null,"repeated arrival");
            var away=new WindStory.Visit{place=(id+1)%WindLines.Arrival.Length};
            for(int j=0;j<270;j++)path.Step(away,.1f,true);
            for(int j=0;j<25;j++)path.Step(v,.1f,false);
            Require(path.Step(v,.2f,false)==WindLines.Return[id],"revisit "+id);
        }
        var gaze=new WindStory();
        Require(gaze.Observe("clock",.5f)==null,"brief glance");
        Require(gaze.Observe(null,1)==null && gaze.Observe("clock",.3f)==null,"lost sight");
        Require(gaze.Observe("lamp",.45f)==null && gaze.Observe("lamp",.3f)=="lamp","changed target");
        gaze.Started("lamp");
        gaze.Observe(null,2);
        Require(gaze.Observe("lamp",1)==null && gaze.Observe("clock",1)=="clock","repeat after turning back");
        var route=new WindStory();
        var visit=new WindStory.Visit{moving=true};
        int part=0;
        for(int i=0;i<4200;i++){
            visit.place=i/180%20;
            string line=route.Step(visit,.1f,false);
            if(line==null)continue;
            route.Started(line);
            if(Array.IndexOf(WindLines.Journey,line)>=0){
                Require(line==WindLines.Journey[part],"letter order");
                if(part==0){
                    route.Step(visit,1,true);
                    Require(route.Portable(line),"interrupted letter advanced");
                }
                part++;
            }
            route.Finished(line);
        }
        Require(part==WindLines.Journey.Length,"missing letter");
        var shell=new TideMoment(TideMoment.Shell);
        shell.Advance(.1f,2,0,false);
        string before=WindStory.Tide(shell);
        for(int j=0;j<60;j++)shell.Advance(.1f,2,0,false);
        Require(shell.Revealed && before!=null && WindStory.Tide(shell)!=before,"waiting at the shell");
        var key=new TideMoment(TideMoment.Bubbles);
        key.Advance(.1f,2,0,false);
        string locked=WindStory.Tide(key);
        Require(key.Touch() && WindStory.Tide(key)!=locked,"release the key");
        Debug.Log("Narration passed: 20 regions, ordered letter, shell and key responses.");
    }
}
#endif
