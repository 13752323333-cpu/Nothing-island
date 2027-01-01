#if UNITY_EDITOR
using System;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Run with Unity -batchmode -executeMethod WindVisualChecks.Run.
// Exercise live controllers and renderer limits without reading the save.
public static class WindVisualChecks {
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run in batch mode");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var ink=new WindMotes();
        using var kin=new ShoreKin();
        var lens=new GameObject("Shores").AddComponent<Camera>();
        lens.enabled=false;
        lens.nearClipPlane=.06f;
        lens.farClipPlane=1160*IslandRelief.Reach;
        var actor=new Spirit(world);
        Physics.SyncTransforms();
        var tr=lens.transform;
        const float dt=1/30f;
        int frames=0,peak=0;
        float t=0;
        void CountFrame(){
            ink.Validate();
            if(ink.Count>peak)peak=ink.Count;
            frames++;
        }
        var scene=new ShoreVisit();
        var story=new RainStory();
        for(int island=0;island<7;island++){
            story=new RainStory(false,(1<<island)-1);
            kin.Bind(world,island,story);
            for(int i=0;i<9;i++){
                var site=kin.Sites[i];
                var dir=kin.Front(i);
                var p=site+dir*2.17f;
                scene.Reset();
                scene.Step(i,true,true,true,0,island,p-site);
                for(int n=0;n<21;n++){
                    if(scene.Chapter==2)p=site+dir*(2.17f+n*.29f);
                    if(scene.Chapter==4)p=site+dir*(2.17f+4.62f*Sin(PI*n/20f));
                    if(n>0)scene.Step(i,false,true,true,.116f,island,p-site,true);
                    tr.position=p+dir*3.1f+up*2.65f;
                    tr.LookAt(site+up);
                    actor.Put(p,Atan2(-dir.x,-dir.z)*Rad2Deg,0,0,t,p.y);
                    kin.Animate(t,.116f,story,scene,p,actor);
                    ink.Draw(world,kin,story,p,tr,t,.116f,.9f,false,zero,true,true,
                        zero,-1,-1,false,scene,player:actor);
                    if(ink.Count<1)throw new InvalidOperationException("Empty chapter "+island+" "+i);
                    CountFrame();
                    t+=.116f;
                }
            }
            var home=kin.Heart;
            for(int n=0;n<92;n++){
                float age=n*.067f;
                var p=home+forward*1.93f;
                tr.position=p+ForestMesh.Rad(t*.76f)*4+up*2.6f;
                tr.LookAt(home+up);
                kin.Animate(t,.067f,story,new ShoreVisit(),p,actor);
                ink.Draw(world,kin,story,p,tr,t,.067f,.97f,true,p+right*37,true,false,
                    home,island,age,n%3!=1,replyAge:age,player:actor);
                CountFrame();
                t+=.067f;
            }
        }
        var duel=new InkDuel();
        kin.Bind(world,-1,story);
        var start=new Vector3(0,0,8.68f);
        start.y=world.pools.FlightFloor(start);
        tr.position=start-forward*4+up*3;
        tr.LookAt(start+up);
        bool parried=false,hurt=false,soothed=false;
        foreach(int chapter in new[]{2,5,InkDuel.Bell}){
            duel.Begin(chapter,start+forward*2,start,forward);
            for(int k=0;k<320;k++){
                var end=duel.Step(dt,start,forward,k%71==14 && k>136,chapter==2 && k>=106 && k<144,k>=157);
                parried|=duel.Parried;hurt|=duel.Hurt>0;soothed|=end==InkDuel.End.Soothed;
                ink.Draw(world,kin,story,start,tr,t,dt,0,false,zero,true,false,
                    zero,-1,-1,false,fight:duel,player:actor);
                CountFrame();
                t+=dt;
                if(end!=InkDuel.End.Playing)break;
            }
        }
        if(!parried || !hurt || !soothed)throw new InvalidOperationException("Duel feedback coverage");
        duel.Begin(InkDuel.Bell,start,start,forward);
        duel.Step(dt,start,forward,false,true,true);
        for(int i=0;i<duel.Sparks.Length;i++)
            duel.Sparks[i]=new InkDuel.Spark{At=start+right*i*.38f,Life=3,Velocity=forward*7,Owner=i%3,Friendly=i%2==0};
        for(int i=1;i<3;i++){
            duel.Foes[i].Next=.414f;duel.Foes[i].Charging=true;
        }
        ink.Draw(world,kin,story,start,tr,t,dt,0,false,zero,true,false,
            zero,-1,-1,false,fight:duel,player:actor);
        CountFrame();duel.Stop();
        for(int j=1;j<=2;j++){
            story=new RainStory(false,127|(j<<7));
            if(j==2)story.PreviewFootsteps();
            var act=new RainRitual(story);
            if(!act.Replay())throw new InvalidOperationException("Replay");
            var p=RainRitual.Start(zero);
            for(int k=0;k<690 && act.Performing;k++){
                float age=act.PageAge;
                var eye=p-forward*4+up*2;
                var target=p+up;
                float field=58;
                lens.aspect=j==1?4f/3:16f/9;
                RainFinale.Frame(age,p,lens.aspect,ref eye,ref target,ref field);
                lens.fieldOfView=field;
                tr.position=eye;tr.LookAt(target);
                if(RainFinale.Overhead(age)){
                    for(int id=0;id<7;id++){
                        var v=lens.WorldToViewportPoint((id==6?HiddenCove.Center:world.chart.islands[id].P)+up*37);
                        if(v.z<=0 || v.z>=lens.farClipPlane || v.x<.04f || v.x>.96f || v.y<.04f || v.y>.96f)
                            throw new InvalidOperationException("Off-screen shore "+id+" "+v);
                    }
                }
                actor.Put(p,RainFinale.Turn(age),0,0,t,p.y,age,j==2);
                ink.Draw(world,kin,story,p,tr,t,dt,0,false,zero,false,false,
                    zero,-1,-1,false,ritual:act,player:actor);
                CountFrame();
                t+=dt;act.Tick(dt,p,false,false);
            }
            if(act.Performing || story.Ending!=j)throw new InvalidOperationException("Ending state");
        }
        ink.Draw(world,kin,story,start,tr,t,dt,0,false,zero,true,false,zero,-1,-1,false);
        CountFrame();
        if(ink.Count!=0)throw new InvalidOperationException("Stale lights");
        Debug.Log($"Wind visuals passed. 63 sites, 7 restorations, 3 duels and both endings. Frames {frames}, peak quads {peak}");
    }
}

internal sealed partial class RainStory {
    internal void PreviewFootsteps(){
        if(remember)throw new InvalidOperationException("Preview must use a temporary story");
        for(int i=0;i<7;i++)imprints[i]=WindTraceChecks.Walk(i,30);
    }
}

internal sealed partial class WindMotes {
    internal void Validate(){brush.Check();combatInk.Validate();figures.Verify();}
}
#endif
