#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Read-only. Can also run from a clean checkout with -executeMethod SoundChecks.Run.
public static class SoundChecks {
    static void Need(bool ok,string message){
        if(!ok)throw new InvalidOperationException("Island sound: "+message);
    }
    public static void Run(){
        var manifest=JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text);
        var rim=manifest.props.Where(a=>a.isle<0 && a.n=="Field1").ToArray();
        var tracks=new HashSet<string>();
        void Route(int index,string expected){
            Need(index>=0 && index<IslandSound.Titles.Length,"unmapped "+expected);
            Need(IslandSound.Titles[index]==expected,"wrong route to "+expected);
            Need(tracks.Add(expected),"duplicate route "+expected);
        }
        string[] homes={"Fir","Birch","Banyan","Cherry","Redwood","Mirage","Cove"};
        string[] sky={"Wind","Petal","Spring","Orbit"};
        Need(manifest.islands.Length+1==homes.Length && HiddenCove.Index==homes.Length-1,"shores");
        Need(CloudHavens.Places.Length==sky.Length,"cloud havens");
        for(int i=0;i<homes.Length;i++){
            Route(IslandGame.ScoreFor(-1,i,-1,-1,false),homes[i]);
            Route(IslandGame.ScoreFor(i,i,-1,-1,false),"Tide"+i);
        }
        Route(IslandGame.ScoreFor(-1,-1,-1,-1,false),"Drift");
        for(int i=0;i<sky.Length;i++)Route(IslandGame.ScoreFor(-1,-1,-1,i,false),sky[i]);
        for(int i=0;i<SkyIslands.Ledges.Length;i++){
            var point=SkyIslands.Ledges[i]+Vector3.up;
            if(i>=SkyIslands.HighGardens)point.x+=2*CloudFlight.HalfSpan;
            int garden=IslandGame.GardenAt(point);
            Route(IslandGame.ScoreFor(-1,-1,garden,-1,false),"G"+i);
        }
        for(int i=0;i<rim.Length;i++){
            // The orbit starts in the east and travels towards positive Z.
            float bearing=Mathf.Atan2(rim[i].z,rim[i].x)*Mathf.Rad2Deg;
            Need(Mathf.Abs(Mathf.DeltaAngle(bearing,360f*i/rim.Length))<5,"outer island order "+i);
            Route(IslandSound.RimStart+i,"Rim"+i);
        }
        Need(tracks.Count==IslandSound.Titles.Length,"unreachable score");
        var loops=new HashSet<string>(Enum.GetNames(typeof(IslandSound.Bed))){"Shower"};
        var kinds=new HashSet<string>(Enum.GetNames(typeof(IslandSound.Fx)));
        var seen=new HashSet<string>();
        var paths=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/Sound"});
        foreach(var id in paths){
            var path=AssetDatabase.GUIDToAssetPath(id);
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Need(clip && clip.samples>0 && clip.frequency==48000,path);
            var settings=((AudioImporter)AssetImporter.GetAtPath(path)).defaultSampleSettings;
            bool score=path.Contains("/Score/"),world=path.Contains("/World/");
            if(score)Need(tracks.Remove(clip.name),path);
            else if(world)Need(loops.Remove(clip.name),path);
            else{
                string key=clip.name.TrimEnd('0','1','2','3','4','5','6','7','8','9');
                Need(path.Contains("/Foley/") && kinds.Contains(key),path);
                seen.Add(key);
            }
            bool stereo=score || world && clip.name!="Lapping" && clip.name!="Brook" && clip.name!="Cascade";
            Need(clip.channels==(stereo?2:1),"channels "+path);
            var type=score?AudioClipLoadType.Streaming:world?AudioClipLoadType.CompressedInMemory:
                AudioClipLoadType.DecompressOnLoad;
            var format=score || world?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
            Need(settings.loadType==type && settings.compressionFormat==format,"import "+path);
        }
        kinds.ExceptWith(seen);
        var missing=tracks.Concat(loops).Concat(kinds).ToArray();
        Need(missing.Length==0,"missing "+string.Join(", ",missing));
        Debug.Log($"Island sound: {paths.Length} clips, {IslandSound.Titles.Length} scores, {seen.Count} foley families.");
    }
}
#endif
