#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Vector3;

internal static class WindTraceChecks {
    static void Need(bool ok,string context){
        if(!ok)throw new InvalidOperationException("Wind footprints: "+context);
    }
    internal static void Run(){
        foreach(int hz in new[]{20,30,60,144})for(int island=0;island<7;island++)Walk(island,hz);
        var path=new WindTrace();
        path.Begin(0,zero);
        for(int j=0;j<150;j++){
            float x=j*.02f;
            Need(!path.Step(right*x,false,false,false,false,.02f),"cannot light the way while moving");
            Need(Mathf.Abs(path.Echo.x-Mathf.Max(0,x-1.45f))<.045f,"time delay "+j);
        }
        Need(path.Step(right*.5f,false,false,false,false,.05f) && path.Light==1,"returning light");
        path.Begin(4,zero);
        for(int j=0;j<1800;j++)Need(!path.Step(right*(j/600f),false,false,false,false,.02f),"long recording");
        Need(Mathf.Abs(path.Echo.x-2.878f)<.04f && WindTrace.Decode(path.Encode())!=null,"bounded playback");
        Need(!path.Step(zero,false,false,false,false,.03f) &&
             !path.Step(left*3,false,false,false,false,.03f),"diameter is not an arc");
        for(int n=0;n<40;n++)path.Step(left*3,true,false,false,true,.05f);
        Need(path.Assisted && path.Encode()=="","help cannot forge a print");
        Need(WindTrace.Decode(new string('!',128))==null && WindTrace.Decode(new string('A',128))==null &&
             WindTrace.Decode("bad")==null,"corrupt print");
        foreach(bool away in new[]{false,true}){
            path.Begin(0,zero);
            var there=away?forward*2:zero;
            for(int j=0;j<300;j++)Need(!path.Step(there,true,false,false,true,.05f),"held on arrival");
            Need(!path.Step(there,true,false,false,false,.05f),"release before help");
            for(int j=0;j<40 && !path.Assisted;j++)path.Step(there,true,false,j==0,true,.05f);
            Need(path.Assisted && path.Light==(away?2:1) && path.Encode()=="","honour the assisted light");
        }
        var scene=new ShoreVisit();
        scene.Step(0,true,true,true,.04f,0);
        scene.Step(0,false,false,false,.06f,0,right*3);
        scene.Reset();
        Need(!scene.Drawing && !scene.Step(0,false,true,true,6,0) && !scene.Active,"cannot carry input across a crossing");
        foreach(bool battle in new[]{true,false}){
            var story=new RainStory(false,15);
            var ritual=new RainRitual(story);
            Need(ritual.Enter(true,false,true),"meet keeper");
            for(int n=0;n<6 && !ritual.AtKeeper;n++)ritual.Tick(.7f,zero,true,false);
            ritual.Tick(.7f,zero,true,true);
            Need(ritual.AtKeeper && !story.CalmBell,"no ambiguous choice");
            ritual.Tick(.7f,zero,!battle,battle);
            Need(ritual.Raising && story.CalmBell!=battle && (battle || story.Keeper==RainStory.Manner.Listen),"keeper choice");
        }
        Debug.Log("Wind footprints passed: 28 walks, delayed replay, both lights, assistance, interruption, saves and keeper choices.");
    }

    internal static Vector3[] Walk(int island,int hz){
        float dt=1f/hz;
        var path=new WindTrace();
        var anchor=new Vector3(2,1,-1);
        path.Begin(island,anchor);
        bool done=false;
        for(int k=0;k<hz*2;k++)Need(!path.Step(anchor,true,true,false,false,dt),"standing still "+island);
        for(int k=1;k<=hz*5 && !done;k++){
            float t=k*dt;
            var at=(island==3?up:right)*(Mathf.Min(1,t)*3);
            if(t>1){
                if(island==1 || island==2 || island==3)at*=Mathf.Clamp01(2.2f-t);
                if(island==4)at=Quaternion.Euler(0,95*(t-1),0)*at;
            }
            bool press=island==2 && k==hz || island==5 && (k==hz || k==3*hz);
            done=path.Step(anchor+at,t>1,t>2,press,press,dt);
            if(island==5 && t<2.98f)Need(!done,"early third beat");
            if(island==6 && t<2.88f)Need(!done,"must turn away");
        }
        Need(done && !path.Assisted && (island!=0 || path.Light==2),"gesture "+island+" at "+hz);
        string packed=path.Encode();
        var shape=WindTrace.Decode(packed);
        Need(shape!=null && shape.Length==32 && shape[0]==zero,"compact print");
        var story=new RainStory(false,island==0?0:1);
        int id=ShoreVisit.Heart(island);
        Need(story.Light(island,2) && story.Help(island,id,path.Light,RainStory.Manner.Listen,path) &&
             story.CanDive(island) && story.Imprint(island)!=null && !story.Help(island,id) &&
             story.Imprint(island)!=null && story.Extras(island)==0,"persistent single reward");
        var old=new RainStory(false,127|(2<<7),memory:2|4|8|(1<<6)|(1<<8));
        int original=old.Memory;
        Need(!story.RecordReturn(island,path) && old.RecordReturn(island,path),"revisit on a cleared coast");
        var first=old.Imprint(island);
        Need(first!=null && !old.RecordReturn(island,path) && first==old.Imprint(island) &&
             old.Memory==original && old.HomeAnswered && old.Ending==2 && old.Extras(island)==8,"preserve the first memory");
        return shape;
    }
}
#endif
