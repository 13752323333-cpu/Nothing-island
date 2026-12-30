#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Vector3;

// Exercise the real hit, guard and recovery paths, independent of the player's save.
public static class InkCadenceChecks {
    static readonly Vector3 p=up*186;
    static void Check(bool ok,string name){
        if(!ok)throw new InvalidOperationException("Cadence: "+name);
    }
    public static void Run(){
        EchoReview.Setup();
        foreach(float dt in new[]{.06f,1f/24,1f/60,1f/120,1f/165}){
            Arrows(dt);
            Danger(dt);
            Recovery(dt);
        }
        Debug.Log("INK cadence passed at five time steps: leading hits, returns, guards, dodges, walls, frost, undertow, healing, surge and retry.");
    }
    static InkDuel Battle(int chapter=InkDuel.Roaming,InkForm form=InkForm.None){
        var book=new DewLedger{dew=999};
        foreach(int id in new[]{InkSigns.Stars,InkSigns.Rain,InkSigns.Frost})
            Check(book.Study(InkManual.Instructor(id),id),"learn");
        var duel=new InkDuel();
        duel.Begin(chapter,p+forward*5,p,forward,new InkArts(book),InkMood.Fear,0,
            form==InkForm.None?default:new InkThreat(InkWeight.Great,form));
        for(int i=0;i<duel.Count;i++){
            if(form==InkForm.None)duel.Foes[i].Next=90;
            duel.Foes[i].MaxHearts=duel.Foes[i].Hearts=80;
        }
        return duel;
    }
    static InkDuel.End Frame(InkDuel d,float dt,bool guard=false,bool slip=false,int sign=0)=>
        d.Step(dt,p,forward,false,guard,false,sign:sign,evading:slip);
    static int Hit(InkDuel d,float dt,bool echo=false,bool reflected=false){
        var shade=d.Foes[0];
        int before=shade.Hearts;
        d.Sparks[0]=new InkDuel.Spark{At=shade.Position,Launch=p,Life=3,Friendly=true,
            Owner=0,Power=1,Satellite=echo,Sign=echo?InkSigns.Stars:0,Returned=reflected};
        Frame(d,dt);
        return before-shade.Hearts;
    }
    static InkDuel.Spark Dart(float gap=0)=>new InkDuel.Spark{
        At=p+up+forward*(InkDuel.HitRadius+gap),Life=2,Owner=0,Power=1,Velocity=back*10};
    static void Fill(InkDuel d){
        d.cadence.Touch(InkCadence.Perfect,false);
        d.cadence.Touch(InkCadence.Perfect,false);
    }
    static void Arrows(float dt){
        var d=Battle();
        Frame(d,dt,sign:InkSigns.Stars);
        Check(d.UsedSign==InkSigns.Stars,"cast stars");
        for(int i=0;i*dt<.9f;i++)Frame(d,dt);
        Check(d.cadence.Beats==1 && d.Foes[0].Hearts<=78,"one beat for several hits");
        Hit(d,dt,true);Hit(d,dt,reflected:true);
        d.Sparks[0]=new InkDuel.Spark{Life=2,At=d.Foes[0].Position,Power=1,Friendly=true,Sign=InkSigns.Return};
        Frame(d,dt);
        Check(d.cadence.Beats==1,"extra shots and reflected giant attacks");
        Hit(d,dt);Hit(d,dt);Hit(d,dt);
        Check(d.cadence.Beats==3 && d.cadence.Switch,"change technique");
        for(int i=0;i*dt<2.05f;i++)Frame(d,dt);
        Check(d.cadence.Beats==0 && !d.cadence.Switch,"expires");
        Fill(d);
        for(int i=0;i*dt<2.12f;i++)Frame(d,dt);
        Check(!d.ReleaseChord(true,p,forward) && d.cadence.Full,"unspent at full life");
        Check(d.ReleaseChord(false,p,forward) && !d.ReleaseChord(false,p,forward),"one surge");
        Check(Hit(d,dt)==2 && Hit(d,dt,true)==1 && Hit(d,dt,reflected:true)==1,"only leading damage");
        Check(d.cadence.Beats==0,"no charging during surge");
        for(int i=0;i*dt<4;i++)Frame(d,dt);
        Check(Hit(d,dt)==1 && d.cadence.Beats==1,"normal hit after surge");
        d.Sparks[0]=Dart();Frame(d,dt);
        Check(d.Wounded && d.cadence.Beats==0,"hurt breaks unfinished phrase");
        d=Battle(0);
        Hit(d,dt);Check(d.cadence.Beats==0,"story unchanged");
        d=Battle(form:InkForm.Crag);
        for(int i=0;i*dt<1.8f;i++)Frame(d,dt);
        while(d.Shell>0 && d.Age<2.8f)Hit(d,dt);
        Check(d.Broken>0,"shell broken");
        Fill(d);Check(d.ReleaseChord(false,p,forward),"surge after break");
        Check(Hit(d,dt)>=4,"broken bonus");
    }
    static void Danger(float dt){
        var d=Battle();
        bool Safe()=>float.IsPositiveInfinity(d.ContactIn(p));
        d.Sparks[0]=Dart(1);
        Check(Mathf.Abs(d.ContactIn(p)-.1f)<.001f && d.CanChime(d.ContactIn(p)),"guard window");
        d.Sparks[0].Velocity=forward*10;Check(Safe(),"leaving");
        d.Sparks[0]=Dart(1);d.Sparks[0].At+=right;Check(Safe(),"wide");
        d.Sparks[0]=Dart(1);d.Sparks[0].Life=.05f;Check(Safe(),"runs out");
        d.Sparks[0]=Dart(4);
        var wall=new GameObject("Guard check"){layer=IslandContact.Layer};
        try{
            wall.transform.position=p+up+forward*2;
            wall.AddComponent<BoxCollider>();Physics.SyncTransforms();
            Check(Safe(),"obstructed");
        }finally{UnityEngine.Object.DestroyImmediate(wall);}
        Check(!Safe() && !d.CanChime(d.ContactIn(p)),"early hint");
        Frame(d,dt,sign:InkSigns.Frost);
        Check(d.Frost>0 && Safe(),"frozen");
        d=Battle();
        d.Sparks[0]=d.Sparks[1]=Dart();Frame(d,dt,true);
        Check(d.Perfect && d.cadence.Beats==2 && !d.CanChime(.1f),"only one precise guard");
        d.Sparks[0]=Dart();Frame(d,dt,true);
        Check(d.Parried && !d.Perfect && d.cadence.Beats==2,"ordinary guard");
        Frame(d,dt,slip:true);Check(d.cadence.Beats==2,"empty dodge");
        d.Sparks[0]=Dart();Frame(d,dt,slip:true);
        Check(d.Evaded && d.cadence.Beats==3,"real dodge");
        d=Battle(form:InkForm.Reef);
        while(d.Forecast.Move!=InkBlow.Undertow && d.Age<14)Frame(d,dt,true);
        Check(d.Forecast.Move==InkBlow.Undertow && d.Foes[0].Charging,"ring charging");
        var center=d.Forecast.To-up;
        Check(float.IsPositiveInfinity(d.ContactIn(center)) &&
              d.ContactIn(center+right*3)>0 && d.ContactIn(center+right*3)<2,"hollow");
    }
    static void Recovery(float dt){
        var d=Battle();
        d.RestoreHearts(1);
        Hit(d,dt);Check(d.cadence.Beats==2,"last heart");
        Hit(d,dt);
        Check(d.ReleaseChord(true,p,forward) && d.Hearts==2 && d.Grace>0 && !d.cadence.Full,"heal");
        d.Sparks[0]=Dart();Frame(d,dt);
        Check(d.Hearts==2 && !d.Wounded,"brief safety");
        for(int i=0;i*dt<.7f;i++)Frame(d,dt);
        d.RestoreHearts(1);Hit(d,dt);
        d.Sparks[0]=Dart();Frame(d,dt);
        float progress=d.Washed;
        Check(progress>0 && progress<1 && d.Retry>0 && d.Retry<1 && d.cadence.Beats==0,"feedback");
        d.ResumeClash();
        Check(d.Washed==progress && d.Retry==0 && d.Grace>2 && d.Hearts==d.Arts.Hearts,"resume");
        d.RestoreHearts(1);d.ResumeClash();Check(d.Hearts==1,"cannot heal at will");
        Fill(d);d.Stop();Check(d.cadence.Beats==0,"end resets");
        d=Battle();
        var state=InkDuel.End.Playing;
        for(int i=0;i*dt<8.2f && state==InkDuel.End.Playing;i++)
            state=d.Step(dt,p,forward,false,false,true);
        Check(state==InkDuel.End.Soothed,"quiet path");
    }
}
#endif
