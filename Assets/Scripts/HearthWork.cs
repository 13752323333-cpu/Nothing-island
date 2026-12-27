using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Fx=IslandSound.Fx;
using Use=HearthMap.Use;

// Three tactile beats per object, at the player's pace. These local tasks
// never award quest items, complete mail, or advance the rain story.
public sealed partial class IslandGame {
    readonly struct CraftStep {
        internal readonly string name,second,last,answer;
        internal readonly Fx fx;
        internal CraftStep(string a,string b,string c,string end,Fx voice){
            name=a;second=b;last=c;answer=end;fx=voice;
        }
    }
    static CraftStep TaskAt(Use use)=>use switch {
        Use.Tea=>new CraftStep("温盏","注水","捧杯轻啜","一点茶香，留在了袖口。",Fx.Ceramic),
        Use.Chimes=>new CraftStep("轻碰瓷铃","摇动铃舌","放开丝绳","最远的那一枚，也跟着响了。",Fx.Chimes),
        Use.Stoke=>new CraftStep("拨开余烬","添一块柴","伸手烤暖","炉火把指尖照得透亮。",Fx.Fire),
        Use.Grind=>new CraftStep("倾入麦粒","推动石磨","接住新粉","磨下的第一捧面，闻起来像晒过的被子。",Fx.Axle),
        Use.Weave=>new CraftStep("挑开经线","穿梭引纬","合拢新纹","织出了三道浪，最后一道有白色的边。",Fx.Cloth),
        Use.Write=>new CraftStep("蘸墨","写下心愿","系到檐下","「等风小一点，我们再走一段。」",Fx.Quill),
        Use.Rig=>new CraftStep("挽起绳圈","拉紧绳索","打一个结","绳结贴紧木头，桅杆轻轻响了一声。",Fx.Rigging),
        Use.Play=>new CraftStep("试一个音","接住回声","应和尾音","海面替你把最后一个音拖得很长。",Fx.Reed),
        Use.Light=>new CraftStep("拭去雾气","转动灯罩","照向海面","一线金光落在归航的方向。",Fx.Clock),
        Use.Print=>new CraftStep("蘸上靛蓝","压下花版","揭开棉布","一朵蓝花在手心里盛开了。",Fx.Cloth),
        Use.Chart=>new CraftStep("寻找指针","对准刻线","松开铜环","影尖正落在那粒小小的星上。",Fx.Clock),
        Use.Clay=>new CraftStep("转坯","刷一层釉","取出小陶罐","釉面映出了你的眉毛。",Fx.Ceramic),
        Use.Birds=>new CraftStep("拣净谷壳","撒下谷粒","退后等一等","一声短啼。有人来吃早饭了。",Fx.Finch),
        Use.Honey=>new CraftStep("听蜂鸣","轻提蜜勺","收好蜜滴","浅金色的一滴，带着整片坡地的花香。",Fx.Bee),
        _=>new CraftStep("松开线轴","放一段线","收紧风筝线","线绷直了，指尖也能摸到风。",Fx.String)
    };
    void WorkStroke(){
        if(houseBeat>0 && visitAge-actionTime<.34f)return;
        houseBeat=houseBeat%3+1;actionTime=visitAge;
        var s=houseSpot;
        if(s.house.wild!=null){
            var scene=s.house.wild;
            scene.blessed=clock;scene.response=1;
            scene.turn=Repeat(scene.turn+.45f,PI*2);
        }
        if(s.use==Use.Chimes && s.house.shelter>=0)meadow.stories.shelters.Call(s.house.shelter,p,clock);
        var fx=TaskAt(s.use).fx;
        if(s.use==Use.Tea && houseBeat==2)fx=Fx.Ripple;
        else if(s.use==Use.Write && houseBeat==3)fx=Fx.Paper;
        else if(s.use==Use.Birds && houseBeat<3)fx=Fx.Litter;
        else if(s.use==Use.Stoke && houseBeat==2)fx=Fx.Bark;
        CloseSound(fx,.224f,.823f+.109f*houseBeat);
        self.Cue(houseBeat==3?SpiritGestures.Gesture.Wonder:SpiritGestures.Gesture.CatchLight);
        if(houseBeat==3)hearths.FinishCraft(s);
    }
    void WorkStep(float dt){
        var t=visitAge-actionTime;
        if(houseSpot.use==Use.Tea)
            visitPhase=houseBeat==3?SmoothStep(0,1,Clamp01(t*1.89f))*SmoothStep(1,0,Clamp01((t-1.36f)*1.64f)):0;
        else visitPhase=SmoothStep(0,1,Clamp01(t*4.3f))*SmoothStep(1,0,Clamp01((t-.21f)*2.1f));
        hearths.Work(houseSpot,houseBeat,t,clock,visitBlend);
    }
}

internal sealed partial class HearthMap {
    readonly Transform[] effects=new Transform[(int)Use.Kite+1];
    Transform active,display;
    internal void ClearAction(){
        if(active)active.gameObject.SetActive(false);
        if(display)display.gameObject.SetActive(true);
        active=display=null;
    }
    // Stable site IDs, independent of generation order or the language of the sign.
    // The movable bamboo curtain and temporary story props never own a display.
    internal static string Workshop(Spot s){
        var scene=s.house.wild;
        if(scene==null)return null;
        switch(s.use){
            case Use.Weave:return "isle.hearth.work.1.loom";
            case Use.Write:return "isle.hearth.work.1.letter";
            case Use.Print:case Use.Clay:return "isle.hearth.work.1.rim."+scene.post;
            default:return null;
        }
    }
    void RestoreCrafts(){
        foreach(var h in houses)foreach(var s in h.items){
            var key=Workshop(s);
            if(key!=null && PlayerPrefs.GetInt(key,0)!=0)Mount(s);
        }
    }
    internal void FinishCraft(Spot s){
        if(s.piece)return;
        var key=Workshop(s);
        if(key==null)return;
        Mount(s);
        PlayerPrefs.SetInt(key,1);
        PlayerPrefs.Save();
    }
    internal void Mount(Spot s){
        if(s.piece)return;
        var h=s.house;
        var template=Effect(s.use);
        var t=s.piece=Object.Instantiate(template,joinery,false);
        t.name=h.name+" · "+s.verb;
        Vector3 q;
        float size;
        var face=Quaternion.Euler(0,180,0);
        var m=new ForestMesh(973);
        switch(s.use){
            case Use.Weave:
                q=V(0,1.547f,-.889f);
                face=Quaternion.Euler(13,180,0);
                size=1.64f;
                break;
            case Use.Write:
                q=V(.504f,2.438f,-2.137f);size=.86f;
                for(int k=-1;k<=1;k+=2)
                    m.Tube(q+V(.252f*k,.212f,0),V(.504f,3.404f,-2.322f),.013f,.015f,Cord,6,0,false);
                break;
            case Use.Print:
                q=V(0,2.25f,-.559f);size=1.02f;
                face*=Quaternion.Euler(0,0,90);
                for(int k=-1;k<=1;k+=2)
                    m.Tube(q+V(.212f*k,.38f,0),V(.212f*k,2.988f,-.976f),.016f,.016f,Brass,6,0,false);
                break;
            case Use.Clay:
                q=V(1.237f,2.461f,-.394f);size=1.05f;
                m.Box(q-Y*.054f,V(1.641f,.108f,.71f),Board,8,false);
                break;
            default:throw new System.ArgumentOutOfRangeException(nameof(s));
        }
        if(s.use!=Use.Weave)Build(m,h.name+" · 托架",h.center,h.origin.rotation,false).localScale=h.origin.lossyScale;
        t.SetPositionAndRotation(h.At(q),h.origin.rotation*face);
        t.localScale=h.origin.lossyScale*size;
        t.gameObject.SetActive(true);
    }
    Transform Effect(Use use){
        if(effects[(int)use])return effects[(int)use];
        var m=new ForestMesh(1893+(int)use*41);
        var linen=C(0xffeaca);
        var rust=C(0xc3432d);
        var blue=C(0x346894);
        switch(use){
            case Use.Grind:case Use.Birds:case Use.Tea:case Use.Stoke:case Use.Honey:
                for(int i=0;i<15;i++){
                    var q=Rad(i*2.4f)*(.025f+.016f*i)+Y*m.Range(0,.41f);
                    var tint=use==Use.Tea?linen:use==Use.Stoke?C(0xff8335):Brass;
                    m.Oval(q,V(.022f,.038f,.023f),tint,use==Use.Grind || use==Use.Birds?0:3,6,4);
                }
                break;
            case Use.Weave:case Use.Print:case Use.Write:
                bool paper=use==Use.Write,print=use==Use.Print;
                m.Box(Vector3.zero,V(.76f,.51f,.027f),paper?linen:print?blue:Ink,9,false);
                if(paper){
                    for(int j=-2;j<=2;j++)
                        for(int k=0;k<5;k++)m.Box(V(.098f*j,.177f-k*.067f,-.017f),V(m.Range(.022f,.048f),.034f,.009f),Beam,9,false);
                    m.Box(V(-.315f,-.15f,-.018f),V(.078f,.078f,.012f),rust,9,false);
                }else{
                    for(int k=-1;k<=1;k++){
                        for(int i=0;i<13;i++){
                            var a=V(-.35f+i*.056f,.123f*k+.046f*Sin(i*.89f+k),-.023f);
                            if(print)a=V(k*.224f+Cos(i*.485f)*.081f,Sin(i*.485f)*.118f,-.021f);
                            m.Oval(a,V(.038f,.027f,.014f),k==0?Cord:linen,9,7,4);
                        }
                    }
                }
                break;
            case Use.Clay:
                for(int j=0;j<9;j++){
                    float R(int k)=>.13f+.093f*Sin(k*.608f);
                    m.Tube(Y*(j*.051f),Y*((j+1)*.051f),R(j),R(j+1),j==2 || j==7?Brass:C(0x73b4a2),15,7,false);
                }
                m.Hoop(Y*.45f,X,Z,.084f,.013f,Ink,7,22);
                break;
            case Use.Rig:case Use.Kite:
                for(int k=0;k<5;k++)m.Hoop(Y*(.034f*k),X,Z,.27f-.012f*k,.018f,Cord,0,21);
                m.Tube(X*.23f+Y*.143f,X*.4f-Y*.262f,.019f,.017f,Board,7,0,false);
                break;
            case Use.Light:
                m.Tube(Vector3.zero,-Z*4.5f,.184f,.045f,C(0xffce70),9,3,false);
                m.Oval(Vector3.zero,Vector3.one*.31f,C(0xffe182),3);
                break;
            default:
                for(int k=0;k<3;k++)m.Hoop(Vector3.zero,X,k==0?Y:k==1?Z:(Z+Y).normalized,.211f+.085f*k,.013f,k==1?Cord:Brass,3,25);
                m.Oval(Y*.361f,Vector3.one*.05f,linen,3);
                break;
        }
        var model=Build(m,"手作 · "+use,Vector3.zero,Quaternion.identity,false);
        model.gameObject.SetActive(false);
        return effects[(int)use]=model;
    }
    internal void Work(Spot spot,int beat,float age,float clock,float blend){
        var use=spot.use;
        if(!active){
            active=Effect(use);
            active.gameObject.SetActive(true);
        }
        var rot=Quaternion.LookRotation(spot.front);
        Vector3 q=spot.mark;
        float s=SmoothStep(0,1,Clamp01(age*4));
        float pulse=Sin(s*PI);
        float size=blend*(.51f+beat*.16f);
        switch(use){
            case Use.Stoke:case Use.Tea:case Use.Honey:
                q+=Y*(.06f+Repeat(age*.63f,.78f))-spot.front*.19f;
                size*=Sin(PI*Repeat(age*.63f/.78f,1));rot*=Quaternion.Euler(0,clock*41,0);
                break;
            case Use.Birds:case Use.Grind:
                q+=Y*(.29f-.475f*s)-spot.front*.28f;
                size*=1-s*.56f;break;
            case Use.Print:case Use.Write:case Use.Weave:
                q+=Y*(.185f+.38f*s)-spot.front*.347f;
                if(use==Use.Write && beat==3)q+=Y*Min(1.08f,age*.76f);
                rot*=Quaternion.Euler(67*(1-s),9*Sin(clock),3*Cos(2*clock));break;
            case Use.Light:
                rot*=Quaternion.Euler(-8,clock*46,0);
                size*=beat==3?1:.19f;break;
            case Use.Clay:
                q+=Y*.097f-spot.front*.183f;rot*=Quaternion.Euler(0,clock*87,0);break;
            case Use.Rig:case Use.Kite:
                q+=Y*(.22f*pulse+.02f)-spot.front*.38f;
                rot*=Quaternion.Euler(32,clock*51,19*Sin(clock*3));break;
            default:
                q+=Y*.14f-spot.front*.364f;
                rot*=Quaternion.Euler(17,age*62,clock*32);size*=.74f+.31f*pulse;break;
        }
        var scale=Vector3.one*Max(.001f,size);
        if(spot.piece){
            if(!display){
                display=spot.piece;
                display.gameObject.SetActive(false);
            }
            if(beat==3){
                float settle=SmoothStep(0,1,Clamp01((age-.41f)*1.25f));
                q=Vector3.Lerp(q,display.position,settle)+Y*(.193f*Sin(PI*settle));
                rot=Quaternion.Slerp(rot,display.rotation,settle);
                scale=Vector3.Lerp(scale,display.localScale,settle);
            }
        }
        active.SetPositionAndRotation(q,rot);
        active.localScale=scale;
    }
}
