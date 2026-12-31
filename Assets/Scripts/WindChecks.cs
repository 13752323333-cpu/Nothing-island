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
        var takes=new FengRecordings();
        int count=0;
        foreach(var line in takes.Lines){
            var clip=takes.Find(line);
            Require(clip && clip.channels==1 && clip.length>.25f && clip.frequency>=22050,"invalid line "+line);
            count++;
        }
        Require(!takes.Find(WindLines.FirstCall) && !takes.Find(WindLines.MyName),"voiced thought");
        if(count>0){
            foreach(string line in new[]{WindLines.Rest,WindLines.AskToSit,WindLines.SitTogether})
                Require(takes.Find(line),"missing seated recording "+line);
            Debug.Log("Feng voice bank passed: "+count+" recordings.");
        }
        var seat=new WindStory();
        var seated=new WindStory.Visit{place=1,rest=true};
        var greeting=seat.Step(seated,1.5f,false);
        Require(greeting==WindLines.Arrival[1],"arrival before rest");
        seat.Started(greeting);seat.Finished(greeting);
        Require(seat.Step(seated,2.4f,false)==null,"rest interrupts greeting");
        Require(seat.Step(seated,.3f,false)==WindLines.Rest,"rest cue");
        seat.Started(WindLines.Rest);seat.Finished(WindLines.Rest);
        Require(seat.Step(seated,6,false)==null,"repeated rest");
        for(int i=0;i<WindLines.Arrival.Length;i++){
            int id=WindStory.Place(i<7?i:-1,i>=7 && i<14?i-7:-1,i>=14 && i<=18,i>=14 && i<18?i-14:-1);
            Require(id==i && WindLines.Wander[i].Length>0,"region "+i);
            var path=new WindStory();
            var v=new WindStory.Visit{place=id};
            if(id==0){
                string wake=path.Step(v,.6f,false);
                Require(wake==WindLines.Waking && WindLines.IsThought(wake),"silent awakening");
                path.Started(wake);path.Finished(wake);
            }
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
        Require(all.Count==122 && new FengLetter(false,all.Snapshot).Count==all.Count,"missing object");
        var old=new FengLetter(false,"1|1|"+new string('1',Keepsakes.OriginalCount)+"|0");
        Require(old.Count==108 && !old.Fresh && old.Next==WindLines.Memory,"old 108-object save");
        old.Finish(Keepsakes.VoiceAt(108));old.Finish(Keepsakes.VoiceAt(108));
        Require(new FengLetter(false,old.Snapshot).Count==109,"dock story after upgrade");
        var route=new WindStory();
        var visit=new WindStory.Visit{moving=true};
        string Next(){
            for(int i=0;i<160;i++){
                string line=route.Step(visit,.1f,false);
                if(line!=null)return line;
            }
            throw new InvalidOperationException("No response");
        }
        void Hear(string line){
            if(!route.Letter.Delivered)Require(!line.Contains("铃兰"),"premature name");
            route.Started(line);route.Finished(line);
        }
        Require(Next()==WindLines.Waking,"first thought");
        Hear(WindLines.Waking);
        Hear(Next()); // Feng asks a question
        Require(route.CanCall && route.Call() && !route.Call(),"first bell");
        Hear(WindLines.FirstCall);
        Require(Next()==WindLines.HeardYou,"wind heard the player");
        Hear(WindLines.HeardYou);
        Hear(Next()); // how the islands formed
        Require(!route.Answer() && !route.Letter.TakeName(),"premature answer or name");
        var resumed=new WindStory(false,route.Letter.Snapshot);
        Require(resumed.Step(visit,2,false)==WindLines.Back,"resuming loses identity mystery");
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
        Require(saved.Delivered && !saved.InEnding && saved.Next==null && !saved.Named,"lost reply");
        var unnamed=new WindStory(false,saved.Snapshot);
        Require(unnamed.Step(new WindStory.Visit(),2,false)==WindLines.UnnamedHome,"forced name");
        Require(saved.TakeName() && !saved.TakeName(),"accept name once");
        var named=new WindStory(false,saved.Snapshot);
        Require(named.Step(new WindStory.Visit(),2,false)==WindLines.Home,"lost name");
        string legacy=saved.Snapshot.Substring(0,saved.Snapshot.LastIndexOf('|'));
        Require(new FengLetter(false,legacy).Named,"legacy ending forgot name");
        var shell=new TideMoment(TideMoment.Shell);
        shell.Advance(.1f,2,0,false);
        string before=WindStory.Tide(shell);
        for(int j=0;j<60;j++)shell.Advance(.1f,2,0,false);
        Require(!shell.Revealed && shell.Touch(),"shell needs the traveller");
        shell.Advance(1,2,.8f,false);
        Require(shell.Revealed && before!=null && WindStory.Tide(shell)!=before,"knocking at the shell");
        var key=new TideMoment(TideMoment.Bubbles);
        key.Advance(.1f,2,0,false);
        string locked=WindStory.Tide(key);
        Require(key.Touch() && WindStory.Tide(key)!=locked,"release the key");
        Debug.Log("Narration passed: 20 regions, 122 memories, 16 pairings both ways, saved letter, door, shell and key.");
    }
}
#endif
