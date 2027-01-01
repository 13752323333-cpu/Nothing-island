using UnityEngine;
using static UnityEngine.Mathf;

// Two clocks share the same stroke. Feng follows the player's actual movement
// after a delay, including stops and changes of height. Only the finished shape
// is kept. Neither the live samples nor any positions are sent to a peer.
internal sealed class WindTrace {
    const float Delay=1.45f;
    const int Capacity=192;
    readonly Vector3[] points=new Vector3[Capacity];
    readonly float[] times=new float[Capacity];
    int count;
    float age,peak,wait,assist;
    Vector3 far,axis;
    internal Vector3 Start=>points[0];
    internal Vector3 Echo {get;private set;}
    internal Vector3 Tip=>points[count-1];
    internal int Phase {get;private set;}
    internal int Light {get;private set;}
    internal float Progress {get;private set;}
    internal bool HelpAvailable=>age>=10;
    internal bool Assisted=>assist>=1;
    bool canHelp;
    int AssistedLight {
        get{
            var d=Tip-Start;
            return d.x*d.x+d.z*d.z<1.21f?1:2;
        }
    }
    string Assistance=>island!=0?"请风帮忙":AssistedLight==1?"陪小兔":"照亮归路";
    internal bool Pulse {get;private set;}
    internal static string Title(int i)=>i switch {
        0=>"让出一条路",1=>"在半路相遇",2=>"留一盏灯",3=>"接住落花",
        4=>"画出明天的伞",5=>"空着的第三拍",_=>"留给它的安静"
    };
    internal static string Lesson(int i)=>i switch {
        0=>"走几步，停下等风。折回起点也可以。",
        1=>"走出一段，再沿着光线迎向风。",
        2=>"带灯走一段，按 E 留灯，独自折返。",
        3=>"按空格飞起，再下降迎接上升的风。",
        4=>"从起点拉出伞骨，再绕起点走四分之一圈。",
        5=>"边走边听。等风学会第二声，按 E 回答。",
        _=>"离开空椅子，背对它停下，让风替你守门。"
    };
    internal static string Reply(int i,int light)=>i switch {
        0=>ShoreVoice.Heard(0,0,light),
        1=>"你往回走的时候，空着的那半行，刚好容得下我们两个。",
        2=>"灯还在那儿呢。这回，换它目送你回家。",
        3=>"花朝下落，风往上吹。你们在半空里碰了一下。",
        4=>"你撑开了第一把伞。明天我也带一把。",
        5=>"第一声是你，第二声是我。刚才那一下，小雀也跟上了。",
        _=>"你转过身以后，椅子轻轻响了一下。我们就站在这里吧。"
    };
    internal void Begin(int chapter,Vector3 at){
        island=chapter;
        age=peak=wait=assist=Progress=0;
        Light=Phase=0;Pulse=canHelp=false;count=1;
        times[0]=0;points[0]=Echo=far=at;axis=default;
    }
    void Record(Vector3 at){
        // Compress the old half before touching the live playback window.
        if(count==Capacity){
            for(int j=1;j<=48;j++){points[j]=points[2*j];times[j]=times[2*j];}
            System.Array.Copy(points,97,points,49,count-97);
            System.Array.Copy(times,97,times,49,count-97);
            count-=48;
        }
        if(count>1 && age-times[count-2]<.04f)count--;
        points[count]=at;times[count++]=age;
        float before=age-Delay;
        int k=count-1;
        while(k>0 && times[k-1]>before)k--;
        Echo=k==0?Start:Vector3.Lerp(points[k-1],points[k],InverseLerp(times[k-1],times[k],before));
    }
    internal Vector3 Sample(float fraction){
        float index=Clamp01(fraction)*(count-1);
        int k=(int)index;
        return Vector3.Lerp(points[k],points[Min(k+1,count-1)],index-k);
    }
    int island;
    internal string Hint {
        get{
            string hint=island switch {
                0=>Phase==0?"走几步，风会沿着你的脚印追来": "停下等风，照亮归路    ·    或折回金点陪小兔",
                1=>Phase==0?"往前走，把半句话写在地上":"沿光线折返，迎面接住风",
                2=>Phase==0?"带着灯走几步":Phase==1?"E   放下灯，交给风":"独自回到金色起点",
                3=>Phase==0?"空格   带着花飞高一点":"Shift   降下来，接住上升的风",
                4=>Phase==0?"走几步，撑开伞骨":"绕金点走四分之一圈，撑开伞面",
                5=>Phase==0?"往前走，让风听见第一声":Phase==1?"听，风在学你的脚步":"E   接上第三声",
                _=>Phase==0?"走出几步，给它留一点空间":"背对空椅子停下，等风追上来"
            };
            return HelpAvailable?hint+(canHelp?"    ·    长按 E ":"    ·    松开再长按 E ")+Assistance:hint;
        }
    }
    internal bool Step(Vector3 at,bool still,bool away,bool press,bool held,float dt){
        Pulse=false;
        if(dt<=0)return false;
        int i=island;
        age+=dt;
        Record(at);
        var delta=at-Start;
        delta.y=0;
        float reach=delta.magnitude;
        float distance=i==3?at.y-Start.y:reach;
        if(distance>peak)peak=distance;
        float span=i==3?1.4f:2.6f;
        if(Phase==0 && peak>=span){
            Phase=1;Pulse=true;axis=delta.normalized;
        }
        if(HelpAvailable && !held)canHelp=true;
        if(canHelp && held && !press){
            assist=Min(1,assist+dt/1.8f);
            Progress=assist;
            if(Assisted){if(i==0)Light=AssistedLight;return true;}
            return false;
        }
        assist=0;
        Progress=.45f*Clamp01(peak/span);
        if(Phase==0)return false;
        float gap=Vector3.Distance(Echo,at);
        switch(i){
            case 0:
                if(reach<1.1f){Light=1;return true;}
                wait=still && reach>=1.1f?wait+dt:0;
                Progress+=.55f*Clamp01(wait/Delay);
                if(wait<.88f || gap>.68f)return false;
                Light=2;return true;
            case 1:
                // Catch a reflection on the way back. A slow walker may let
                // it pass and meet it at the starting dot instead.
                Progress+=.55f*Clamp01((peak-reach)/peak);
                return peak-reach>.9f && (gap<1.12f || reach<.76f);
            case 2:
                if(Phase==1){
                    if(press && reach>=1.6f){Phase=2;far=Echo=at;Pulse=true;}
                    else if(reach<1.6f){peak=0;Phase=0;}
                    return false;
                }
                Echo=far;
                Progress+=.55f*(1-Clamp01(reach/Max(1,(far-Start).magnitude)));
                return reach<1.24f;
            case 3:
                Progress+=.55f*Clamp01((peak-distance)/peak);
                return peak-distance>.68f && (Abs(Echo.y-at.y)<.81f || distance<.34f);
            case 4:
                if(reach<1){Phase=0;peak=0;return false;}
                float arc=Vector3.Angle(axis,delta);
                Progress+=.55f*Clamp01(arc/82);
                return arc>=82;
            case 5:
                if(Phase==1 && (Echo-Start).sqrMagnitude>1){
                    Phase=2;Pulse=true;return false;
                }
                if(Phase==2)Progress=.84f;
                return Phase==2 && press;
            default:
                wait=away && still && reach>1.6f?wait+dt:0;
                Progress+=.55f*Clamp01(wait/Delay);
                return wait>.94f && gap<.72f;
        }
    }
    // Resample by arc length so a long pause never erases the shape. Quantize
    // relative positions to a unit sphere, independent of world scale.
    internal const int Knots=32;
    internal string Encode(){
        float length=0,radius=0;
        for(int k=1;k<count;k++){
            length+=Vector3.Distance(points[k-1],points[k]);
            radius=Max(radius,Vector3.Distance(Start,points[k]));
        }
        if(radius<.45f || Assisted)return "";
        byte Pack(float v)=>(byte)Clamp(RoundToInt(v*126/radius)+128,2,254);
        var bytes=new byte[Knots*3];
        int n=1;
        float walked=0;
        for(int j=0;j<Knots;j++){
            float s=j*length/(Knots-1);
            float part=Vector3.Distance(points[n-1],points[n]);
            while(walked+part<s && n<count-1){
                walked+=part;n++;
                part=Vector3.Distance(points[n-1],points[n]);
            }
            var d=Vector3.Lerp(points[n-1],points[n],InverseLerp(walked,walked+part,s))-Start;
            bytes[j*3]=Pack(d.x);bytes[j*3+1]=Pack(d.y);bytes[j*3+2]=Pack(d.z);
        }
        return System.Convert.ToBase64String(bytes);
    }
    internal static Vector3[] Decode(string value){
        if(value==null || value.Length!=Knots*4)return null;
        byte[] data;
        try{data=System.Convert.FromBase64String(value);}
        catch(System.FormatException){return null;}
        if(data.Length!=Knots*3)return null;
        var result=new Vector3[Knots];
        float max=0;
        for(int k=0;k<Knots;k++){
            var v=new Vector3(data[3*k]-128,data[3*k+1]-128,data[3*k+2]-128)/126f;
            if(v.sqrMagnitude>1.03f)return null;
            max=Max(max,v.sqrMagnitude);result[k]=v;
        }
        return max>.1f && result[0]==Vector3.zero?result:null;
    }
}

internal sealed partial class RainStory {
    const string TraceKey="isle.windprint.1.";
    readonly Vector3[][] imprints=new Vector3[7][];
    internal bool HasFootsteps {
        get{
            for(int i=0;i<7;i++)if(Free(i) && imprints[i]!=null)return true;
            return false;
        }
    }
    internal Vector3[] Imprint(int i)=>(uint)i<7?imprints[i]:null;
    // Returning travellers may fill a blank page. Never replace the first
    // drawing, reroll a choice, or claim the shore gift a second time.
    internal bool RecordReturn(int i,WindTrace trace){
        if(!Free(i) || Imprint(i)!=null || trace==null || trace.Assisted)return false;
        RememberStroke(i,trace);
        if(remember)PlayerPrefs.Save();
        return Imprint(i)!=null;
    }
    void RememberStroke(int i,WindTrace trace){
        string packed=trace?.Encode()??"";
        imprints[i]=WindTrace.Decode(packed);
        if(remember)PlayerPrefs.SetString(TraceKey+i,packed);
    }
}
