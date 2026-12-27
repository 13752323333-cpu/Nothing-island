using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ShoreKin {
    // Reuse the same nine scene renderers. Only the single game of the
    // current island swaps its mesh. A return visit builds nothing again.
    readonly Mesh[] toys=new Mesh[7];
    readonly CabinetWalk cabinet=new CabinetWalk();
    bool closeInstrument;
    // Save the legal path once, in normalised row and column coordinates.
    // As in live play one figure may stand still while its partner moves.
    internal sealed class CabinetWalk {
        readonly Vector4[] path;
        float phase;
        bool looking;
        internal int Count=>path.Length;
        internal CabinetWalk(){
            var play=new BreezeTrial(6,true);
            var states=new System.Collections.Generic.List<Vector4>();
            void Record(){
                int a=play.Left,b=play.Right;
                states.Add(new Vector4(a%4,a/4,3-b%4,b/4)/3);
            }
            Record();
            for(int i=0;i<256 && !play.Done;i++){
                var step=BreezeTrial.NextStep(play.Left,play.Right);
                if(step==BreezeTrial.Move.Undo || step==BreezeTrial.Move.None)break;
                play.Tick(.02f,step);
                Record();
            }
            path=states.ToArray();
        }
        internal void Position(float v){phase=v*(path.Length-1);looking=false;}
        internal Vector4 Follow(float dt,bool solved,bool close){
            if(!solved || (close && !looking))phase=0;
            looking=close;
            if(solved)phase=Min(path.Length-1,phase+dt*2.664f);
            int n=FloorToInt(phase);
            return Vector4.Lerp(path[n],path[Min(n+1,path.Length-1)],SmoothStep(0,1,phase-n));
        }
    }
    Mesh plain,elm,screen;
    bool Toy(int site)=>Island>=0 && site==BreezeTrial.Site(Island);
    internal static bool LivingAt(int island,int site)=>site%3==0 && (island==3 || site!=BreezeTrial.Site(island));
    bool Living(int site)=>LivingAt(Island,site);
    void Exchange(int before,int next){
        void Swap(int site,Mesh shape){
            if(!models[site])return;
            models[site].GetComponent<MeshFilter>().sharedMesh=shape;
            models[site].name=shape.name.StartsWith("逆雨 · ")?shape.name:"逆雨 · "+shape.name;
        }
        int old=BreezeTrial.Site(before);
        if(old>=0 && plain)Swap(old,plain);
        if(before==6 && elm)Swap(8,elm);
        int id=BreezeTrial.Site(next);
        if(id<0)return;
        if(!toys[next])toys[next]=RelicWork.MakeToy(next);
        plain=models[id].GetComponent<MeshFilter>().sharedMesh;
        Swap(id,toys[next]);
        if(next==6){
            elm=models[8].GetComponent<MeshFilter>().sharedMesh;
            if(!screen)screen=RelicWork.ShadeSeat(script);
            Swap(8,screen);
        }
    }
    // Four support heights rather than one assumed floor plane.
    bool RigidFoot=>Island==1 || Island==2 || Island==5;
    void SeatToy(int id){
        if(Island==3)return;
        // The wide frames stand across the contour. Prefer a view facing
        // the path, until doing so would bury the left or right support.
        var frame=models[id];
        var facing=frame.rotation;
        float best=float.PositiveInfinity,yaw=0,rise=0;
        for(int i=-17;i<=17;i++){
            frame.rotation=facing*Quaternion.Euler(0,i*5,0);
            var h=Footing(id);
            float high=Max(Max(h.x,h.y),Max(h.z,h.w));
            float low=Min(Min(h.x,h.y),Min(h.z,h.w));
            float back=IslandContact.Reach(frame.position+Y*1.47f,-frame.forward+Y*.156f,4,.31f);
            float score=Max(high,-low)+.67f*(high-low)+.014f*Abs(i)+(4-back)*.31f;
            if(score>=best)continue;
            best=score;yaw=i*5;
            rise=Clamp(high-.093f,0,.481f);
        }
        frame.rotation=facing*Quaternion.Euler(0,yaw,0);
        if(RigidFoot){
            // Let the stonework or sleepers disappear into the ground.
            // Shearing the four quadrants of a lathed foot opens seams.
            float high=0;
            for(int k=0;k<18;k++){
                var d=ForestMesh.Rad(k*Tau/18);
                var span=Island==2?new Vector3(1.09f,0,.48f):Vector3.one*(Island==5?.885f:.761f);
                var edge=frame.TransformPoint(Vector3.Scale(d,span));
                high=Max(high,IslandContact.Surface(edge,1.34f)-edge.y);
            }
            rise=Min(high+(Island==2?.013f:.036f),.56f);
        }
        frame.position+=Y*rise;
    }
    static Vector2 Footprint(int island)=>island switch{
        0=>new Vector2(.61f,.307f),
        1=>new Vector2(.32f,.212f),
        2=>new Vector2(.665f,.247f),
        4=>new Vector2(1.047f,.276f),
        5=>new Vector2(.419f,.292f),
        6=>new Vector2(1.303f,.219f),
        _=>Vector2.zero
    };
    // Shade the actual terrain around the closest witness. The footprint
    // turns with the trestle or the animal and follows its lowest contact.
    static readonly int Ground=Shader.PropertyToID("_WitnessGround");
    static readonly int FrameAxes=Shader.PropertyToID("_WitnessFrame");
    static readonly int Feet=Shader.PropertyToID("_WitnessFeet");
    void Contact(Vector3 player){
        int site=-1;
        float distance=100;
        for(int k=0;k<9;k++){
            float d=(Sites[k]-player).sqrMagnitude;
            if(d<distance){distance=d;site=k;}
        }
        if(site<0){Shader.SetGlobalVector(Ground,Vector4.zero);return;}
        var tr=models[site];
        float foot=Sites[site].y;
        var basePoint=tr.position;
        Vector2 spot=Vector2.zero;
        float radius=.79f;
        if(Toy(site)){
            if(Island==4 || Island==6 || Island==0)spot=Footprint(Island);
            radius=Island==4 || Island==6?1.42f:Island==2?1.064f:.81f;
        }else if(site==8){
            radius=.966f;spot=new Vector2(.544f,.497f);
        }else if(site==2 || site==5){
            basePoint=tr.TransformPoint(site==2?-.742f:-.823f,0,.063f);
            radius=.686f;
        }else if(Living(site)){
            radius=site==6?.998f:.629f;
        }
        float amount=(1-SmoothStep(0,1,InverseLerp(45,100,distance)))*
            (Living(site)?Lerp(1,.17f,InverseLerp(.03f,1.357f,basePoint.y-foot)):1);
        var f=tr.forward;
        Shader.SetGlobalVector(Ground,new Vector4(basePoint.x,foot,basePoint.z,amount));
        Shader.SetGlobalVector(FrameAxes,new Vector4(f.x,f.z,1/radius,1/Min(.84f,radius*.921f)));
        Shader.SetGlobalVector(Feet,new Vector4(spot.x,spot.y,spot.sqrMagnitude>0?1:0,0));
    }
    RelicView ToyView(int site,bool close){
        var origin=models[site];
        RelicView Frame(Vector3 at,float angle,float slope,float span){
            var f=Front(site);
            var axis=f+Vector3.Cross(Y,f)*angle+Y*slope;
            return new RelicView(origin.TransformPoint(at),axis,Max(1.68f,span*1.21f),span);
        }
        return Island switch{
            0=>close?Frame(new Vector3(.08f,1.488f,.06f),-.38f,.21f,1.943f):
                Frame(Y*1.354f,.133f,.145f,3.713f),
            1=>close?Frame(new Vector3(.21f,1.34f,-.14f),-.249f,.139f,1.778f):
                Frame(Y*1.287f,.147f,.18f,3.481f),
            2=>close?Frame(Y*1.29f-Z*.192f,-.553f,.052f,1.616f):
                Frame(Y*.984f,.502f,.32f,2.812f),
            3=>close?Frame(Y*.756f+Z*.529f,-.273f,.433f,1.461f):
                Frame(Y*1.041f+Z*.117f,.121f,.182f,3.15f),
            4=>close?Frame(Y*1.218f,-.282f,.029f,1.645f):
                Frame(Y*1.338f,.13f,.137f,3.79f),
            5=>close?Frame(Y*1.532f-Z*.293f,-.261f,.104f,1.848f):
                Frame(Y*1.316f,-.133f,.157f,3.653f),
            _=>close?Frame(Y*1.182f-Z*.077f,.032f,.05f,1.979f):
                Frame(Y*1.207f,.234f,.218f,3.392f)
        };
    }
}

public sealed partial class IslandGame {
    bool ReadingToy=>study.Site>=0 && !deep.Active && OnTrialShore && study.Site==BreezeTrial.Site(current);
    string ToyNote(bool detail){
        bool done=rain.Restored(current,study.Site);
        switch(current){
            case 0:return detail?"数数顶上的四只小环。林子里也有四只，大得能让你穿过去。":
                done?"风车转得慢了。小兔终于追上了自己的影子。":"它跑不过风。你愿意替它跑一次吗？";
            case 1:return detail?"金镜后面有齿，转动一面，斜对面的那面也跟着动。两面青镜各管各的。":
                done?"四面镜子都朝着收信的人。信封被太阳晒得暖暖的。":"一封沾了水的信。先把左手边的阳光送到信封上吧。";
            case 2:return detail?"梁下有三根短灯芯。船会走，抛灯的人得往前多想一步。":
                done?"三盏灯都亮了。等船的人把门前的火也拨旺了些。":"水面这么黑。点亮三盏灯，渡船才认得回家的路。";
            case 3:return detail?"篓沿的红线缝了五道。接五朵花吧，墨团留给风去吹。":
                done?"它把篓子举高了一点。五朵花，一朵都没压坏。":"这只小兔，我在雾杉见过。它把铃藏进了花篓下面。";
            case 4:return detail?"左边像钟，中间像雨滴，右边像蜂巢。记住谁先开口，就能唱回来。":
                done?"风停了，三枚铃还轮流向对方点头。":"鸟儿落在了三枚铃上。它飞走以后，树还记得那支歌。";
            case 5:return detail?"只有两颗星接着奇数根线。沿着每根线走一遍，从一颗走到另一颗。":
                done?"它在星与星之间游了很久。海里的那一只，会不会认得它？":"船匠说夜里找不到岸，就抬头看看鲸游向哪里。";
            default:return detail?"两个人面对面，左右正好相反。让其中一个在墙边等一等。":
                done?"隔着一扇门，两盏灯挨得这么近。":"棋匣打开，里面住着两个人。走一步，两边都会响。";
        }
    }
}
