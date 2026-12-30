using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

// A private flight log, never part of a network pose or the frequently saved
// purse. Sample at 20 Hz, thinning in pairs for unusually long flights.
internal sealed class SkyTrace {
    internal readonly struct Pose {
        internal readonly Vector3 point;
        internal readonly Quaternion rotation;
        internal Pose(Vector3 p,Quaternion q){point=p;rotation=q;}
        internal static Pose Between(Pose a,Pose b,float f)=>new Pose(Vector3.Lerp(a.point,b.point,f),
            Quaternion.Slerp(a.rotation,b.rotation,f));
    }
    const int Limit=2048;
    const float Tick=.05f;
    readonly List<Pose> frames=new List<Pose>(256);
    readonly float[] times;
    readonly int route;
    internal readonly bool fish;
    int stride=1;
    float interval=>Tick*stride;
    internal int Count=>frames.Count;
    internal float End=>times[times.Length-1];
    internal float AtGate(int n)=>times[n];
    internal static string Key(int id)=>DewLedger.Key+".draft."+id;

    internal SkyTrace(int route,bool fish){
        this.route=route;this.fish=fish;
        times=new float[SkyJourney.Stops(route)];
    }
    // The first point is the exact swept contact. Keep a continuous local
    // copy of the repeating tile even when the seat wraps across the seam.
    internal void Launch(Vector3 p,Quaternion rotation){
        frames.Add(new Pose(CloudFlight.Nearest(p,CloudFlight.Harps[SkyJourney.Gate(route,0)]),rotation));
    }
    internal void Add(Vector3 a,Vector3 b,Quaternion from,Quaternion to,float t0,float t1,int gate=-1){
        if(Count==0 || t1<=t0)return;
        var start=CloudFlight.Nearest(a,frames[Count-1].point);
        var finish=start+(b-a);
        if(gate>0)times[gate]=t1;
        bool last=gate==times.Length-1;
        // Mono can retain a wider product for 3 * .05 than the same
        // timestamp held in a float. Do not append the finish twice.
        while(Count*interval<t1-.00001f){
            if(Count==Limit){
                for(int i=1;i<Limit/2;i++)frames[i]=frames[2*i];
                frames.RemoveRange(Limit/2,Limit/2);
                stride*=2;
            }
            float f=InverseLerp(t0,t1,Count*interval);
            frames.Add(new Pose(Vector3.Lerp(start,finish,f),Quaternion.Slerp(from,to,f)));
        }
        if(last)frames.Add(new Pose(finish,to));
    }
    float At(int i)=>i==Count-1?End:i*interval;
    internal Pose Sample(float t){
        int i=Clamp(FloorToInt(t/interval),0,Count-2);
        return Pose.Between(frames[i],frames[i+1],InverseLerp(At(i),At(i+1),t));
    }
    // Project onto the *current* leg only. A closed course shares a start
    // and finish, and a shortcut may briefly depart from the recorded line.
    internal bool Compare(Vector3 p,int leg,float time,out float delta){
        float lo=times[leg-1],hi=times[leg];
        int first=Clamp(FloorToInt(lo/interval),0,Count-2);
        int last=Min(Count-1,CeilToInt(hi/interval));
        float gap=32*32,match=lo;
        bool found=false;
        for(int i=first;i<last;i++){
            var a=frames[i].point;
            var d=frames[i+1].point-a;
            if(d.sqrMagnitude<.00001f)continue;
            // A rider can take the long way around a repeating island.
            // Use the local copy at this sample, not just the leg's first point.
            var near=CloudFlight.Nearest(p,a)-a;
            float f=Clamp01(Vector3.Dot(near,d)/d.sqrMagnitude);
            float dist=(near-f*d).sqrMagnitude;
            if(dist>=gap)continue;
            found=true;gap=dist;match=Clamp(Lerp(At(i),At(i+1),f),lo,hi);
        }
        delta=time-match;
        return found;
    }

    // Compact, versioned and bounded. Missing, old or damaged ghosts never
    // change the actual record or delay finishing a route.
    internal string Encode(){
        using var stream=new MemoryStream(32+4*times.Length+Count*16);
        using var writer=new BinaryWriter(stream);
        writer.Write((byte)1);writer.Write((byte)route);writer.Write(fish);
        writer.Write((byte)stride);writer.Write((ushort)Count);
        foreach(float t in times)writer.Write(t);
        foreach(var frame in frames){
            var p=frame.point;var e=frame.rotation.eulerAngles;
            writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);
            writer.Write((ushort)RoundToInt(e.y*65535/360));
            writer.Write((byte)Clamp(RoundToInt(DeltaAngle(0,e.x)*3)+128,0,255));
            writer.Write((byte)Clamp(RoundToInt(DeltaAngle(0,e.z)*3)+128,0,255));
        }
        return Convert.ToBase64String(stream.ToArray());
    }
    internal static SkyTrace Decode(int id,int best,string data){
        if((uint)id>=SkyJourney.Races || best<=0 || string.IsNullOrEmpty(data) || data.Length>45000)return null;
        try{
            using var stream=new MemoryStream(Convert.FromBase64String(data));
            using var reader=new BinaryReader(stream);
            if(reader.ReadByte()!=1 || reader.ReadByte()!=id)return null;
            var trace=new SkyTrace(id,reader.ReadBoolean()){stride=reader.ReadByte()};
            int n=reader.ReadUInt16();
            if(n<2 || n>Limit+1 || !IsPowerOfTwo(trace.stride) || trace.stride>64 ||
                stream.Length!=6+4*trace.times.Length+16*n)return null;
            for(int i=0;i<trace.times.Length;i++){
                float t=reader.ReadSingle();
                if(!(t>=0 && t<3600) || (i==0?t!=0:t<=trace.times[i-1]))return null;
                trace.times[i]=t;
            }
            if(RoundToInt(trace.End*100)!=best || trace.End<=(n-2)*trace.interval ||
                trace.End>(n-1)*trace.interval+.0002f)return null;
            for(int i=0;i<n;i++){
                var p=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                if(!(p.sqrMagnitude<1e11f && p.y>=0 && p.y<=CloudFlight.Ceiling))return null;
                float yaw=reader.ReadUInt16()*(360f/65535);
                var rot=Quaternion.Euler((reader.ReadByte()-128)/3f,yaw,(reader.ReadByte()-128)/3f);
                trace.frames.Add(new Pose(p,rot));
            }
            return trace;
        }catch(FormatException){return null;}
        catch(EndOfStreamException){return null;}
    }
}
