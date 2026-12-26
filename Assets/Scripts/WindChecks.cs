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
            for(int j=0;j<40;j++)Require(path.Step(v,.1f,false)==null,"repeated arrival");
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
        foreach(var pair in FengLetter.Pairs){
            for(int order=0;order<2;order++){
                var letter=new FengLetter();
                string first=Keepsakes.VoiceAt(order==0?pair.a:pair.b);
                letter.Finish(first);letter.Finish(first);
                Require(letter.Count==1 && letter.Echo==null,"one half of a memory");
                letter=new FengLetter(false,letter.Snapshot);
                letter.Finish(Keepsakes.VoiceAt(order==0?pair.b:pair.a));
                Require(letter.Count==2 && letter.Echo==pair.line,"paired callback");
                letter.Finish(pair.line);
                Require(new FengLetter(false,letter.Snapshot).Echo==null,"repeated callback");
            }
        }
        var all=new FengLetter();
        for(int i=0;i<Keepsakes.StoryCount;i++)all.Finish(Keepsakes.VoiceAt(i));
        Require(all.Count==108 && new FengLetter(false,all.Snapshot).Count==108,"missing object");
        var route=new WindStory();
        var visit=new WindStory.Visit{moving=true};
        string Next(){
            for(int i=0;i<140;i++){
                string line=route.Step(visit,.1f,false);
                if(line!=null)return line;
            }
            throw new InvalidOperationException("No response");
        }
        void Hear(string line){route.Started(line);route.Finished(line);}
        Hear(Next()); // first shore
        Hear(Next()); // how the islands formed
        Require(!route.Answer(),"premature answer");
        for(int j=0;j<600;j++){
            visit.seeds=18;
            string line=route.Step(visit,.1f,false);
            if(line!=null)Hear(line);
        }
        Require(route.Letter.Count==0 && route.Letter.Next==null,"time or light seeds advanced the story");
        int listened=0;
        foreach(var beat in WindLines.Journey){
            if(beat.stories==0)continue;
            while(listened<beat.stories)Hear(Keepsakes.VoiceAt(listened++));
            string line=Next();
            Require(line==beat.line && route.Portable(line),"letter order");
            route.Started(line);
            Require(new FengLetter(false,route.Letter.Snapshot).Next==line,"interrupted sentence");
            route.Finished(line);
        }
        Require(route.Letter.Waiting && !route.Answer(),"answer before the door");
        visit.detail=WindLines.Landmark[0];
        string question=Next();
        Require(question==WindLines.AtDoor,"missing question");
        Hear(question);
        Require(route.Answer() && !route.Answer(),"one bell only");
        foreach(string answer in WindLines.Ending){
            Require(Next()==answer,"ending order");
            Hear(answer);
        }
        var saved=new FengLetter(false,route.Letter.Snapshot);
        Require(saved.Delivered && !saved.InEnding && saved.Next==null,"lost reply");
        var shell=new TideMoment(TideMoment.Shell);
        shell.Advance(.1f,2,0,false);
        string before=WindStory.Tide(shell);
        for(int j=0;j<60;j++)shell.Advance(.1f,2,0,false);
        Require(shell.Revealed && before!=null && WindStory.Tide(shell)!=before,"waiting at the shell");
        var key=new TideMoment(TideMoment.Bubbles);
        key.Advance(.1f,2,0,false);
        string locked=WindStory.Tide(key);
        Require(key.Touch() && WindStory.Tide(key)!=locked,"release the key");
        Debug.Log("Narration passed: 20 regions, 108 memories, nine pairings both ways, saved letter, door, shell and key.");
    }
}
#endif
