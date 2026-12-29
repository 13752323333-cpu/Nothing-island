using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class AnimalDay {
    internal string Nature=>trait switch{
        0=>"馋嘴，容易饿",1=>"爱打盹",2=>"总想找伴玩",_=>"爱四处张望"
    };
    internal string Rhythm=>nocturnal?"入夜活跃":"白天活跃";
    internal string Food=>kind switch{
        AnimalKind.Hare or AnimalKind.Deer=>"嫩叶",
        AnimalKind.Fox or AnimalKind.Hedgehog=>"林莓",
        AnimalKind.Chick or AnimalKind.Finch=>"草籽",
        AnimalKind.Owl or AnimalKind.Swift or AnimalKind.Frog=>"飞虫",
        AnimalKind.Snail=>"苔芽",AnimalKind.Firefly=>"花蜜",
        AnimalKind.Crab=>"海藻",AnimalKind.Turtle=>"海草",AnimalKind.Whale=>"浮游生物",
        AnimalKind.Seahorse or AnimalKind.SeaDragon=>"糠虾",AnimalKind.Moray=>"小虾",
        AnimalKind.Puffer=>"贝肉",AnimalKind.Octopus=>"小甲壳类",AnimalKind.SeaAngel=>"翼足螺",
        AnimalKind.Ray or AnimalKind.Koi=>point.y>45?"云絮":"浮游生物",
        _=>"浮游生物"
    };
    internal bool Water=>kind==AnimalKind.Whale || kind==AnimalKind.Jelly || kind==AnimalKind.Fish ||
        kind==AnimalKind.Koi || kind==AnimalKind.Ray || kind>=AnimalKind.SeaAngel;
    internal bool Wing=>kind==AnimalKind.Finch || kind==AnimalKind.Owl || kind==AnimalKind.Swift ||
        kind==AnimalKind.Firefly;
    string Playmate=>other?.name==name || string.IsNullOrEmpty(other?.name)?"同伴":other.name;
    internal string Action(){
        if(relief>.15f)return "轻轻抖了抖，放松下来";
        if(mood>=0)return mood switch{
            InkMood.Fear=>"受了惊，正躲着你发抖",
            InkMood.Anger=>"一阵阵向前冲，又退回去",
            InkMood.Alone=>other==null?"慢慢向你靠近":"想靠在"+Playmate+"身旁",
            InkMood.Haste=>"来回折返，吃两口就停下",
            InkMood.Envy=>other==null?"围着你打转":"绕着"+Playmate+"打转",
            InkMood.Blame=>"低下头，悄悄转开身子",
            _=>"沉着身子，动得很慢"
        };
        if(Hungry)return (Dining?kind==AnimalKind.Firefly?"正在吸食":Wing?"正在啄食":Water?"正在吞食":"正在吃":"正在寻找")+Food;
        if(task==Habit.Rest)return kind switch{
            AnimalKind.Snail=>"缩回壳里歇一会儿",
            AnimalKind.Crab=>"收拢双螯，躲在壳边休息",
            AnimalKind.Firefly=>"放慢振翅，灯光忽明忽暗",
            AnimalKind.SeaAngel=>"缓缓扇动侧足，随波漂流",
            AnimalKind.Octopus=>"放松腕足，慢慢漂着",
            AnimalKind.SeaDragon=>"顺着水流，轻轻摆动叶片",
            AnimalKind.Seahorse=>"竖着身子，轻轻随水摇晃",
            AnimalKind.Hedgehog or AnimalKind.Hare or AnimalKind.Fox=>"蜷起身体打盹",
            AnimalKind.Swift=>"展开翅膀，顺风滑翔",
            _=>Water?"在水流里慢慢休息":"闭上眼睛，小睡一会儿"
        };
        if(task==Habit.Play)return other!=null?"在逗"+Playmate+"一起玩":Water?"追着光点兜圈":"在追风里的花瓣";
        return kind==AnimalKind.Crab?"沿着栈桥慢慢挪步":Water?"慢悠悠地巡游":Wing?"四下张望":"在附近闲逛";
    }
}

public sealed partial class IslandGame {
    readonly List<AnimalDay> subjects=new List<AnimalDay>(32);
    AnimalDay watched;
    int watchingFrame=-1,subjectKey;
    static readonly int AnimalPortrait=Shader.PropertyToID("_AnimalPortrait");
    float noticeAt,watchHint;
    bool SawAnimal=>wildlife!=null && !PackBlocking && CanForage && !dewOpen && !hidden && !sailing && !menu &&
        !journalOpen && !deep.ReadingPage && offerCount<=1 && houseGuide==null;
    bool VisibleAnimal(AnimalDay a,out float score){
        score=0;
        var at=view.WorldToViewportPoint(a.point);
        if(at.z<.32f || at.x<.026f || at.x>.974f || at.y<.044f || at.y>.963f)return false;
        float d=(a.point-p).sqrMagnitude;
        bool light=a.kind==AnimalKind.Firefly;
        if(d>(light?8*8:a.radius>1?42*42:24*24))return false;
        score=Abs(at.x-.5f)*1.53f+Abs(at.y-.5f)+.014f*Sqrt(d)+(light?.35f:0);
        return !Physics.Linecast(view.transform.position,a.point+Vector3.up*(a.radius*.25f),
            1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
    }
    bool FollowingAnimal=>watched!=null && (SawAnimal || takingPhoto) && Input.GetKey(KeyCode.O);
    float zoom,angleY,angleX,closeUp;
    Vector3 restEye,subjectAt;
    // Start a little to one side of the muzzle. Check both flanks and
    // a higher viewpoint once, before handing the orbit to the player.
    static float PortraitRoom(AnimalDay animal,Vector3 direction,float reach,float padding){
        // The observation focus may be inside a whale. Casting through its
        // own flippers would make the camera bounce on every downstroke.
        if(animal.kind!=AnimalKind.Whale)return IslandContact.Reach(animal.point,direction,reach,padding);
        return Physics.SphereCast(animal.point,padding,direction,out var hit,reach,1<<IslandContact.Layer,
            QueryTriggerInteraction.Ignore)?Max(0,hit.distance-.035f):reach;
    }
    static float LensReach(float radius){
        // A whale fills the lens from much closer than five body radii.
        // Staying inside the cave avoids shooting through the floor and sky.
        return Max(radius<.03f?.188f:.39f,radius*Lerp(5.49f,2.72f,InverseLerp(.91f,4.12f,radius)));
    }
    void StartPortrait(AnimalDay a,Vector3 eye){
        var from=eye-a.point;
        float yaw=Atan2(from.x,from.z)*Rad2Deg;
        angleY=yaw;
        angleX=Clamp(Asin(Clamp(from.normalized.y,-1,1))*Rad2Deg,13,32);
        if(a.bearing.x*a.bearing.x+a.bearing.z*a.bearing.z<.01f)return;
        float front=Atan2(a.bearing.x,a.bearing.z)*Rad2Deg;
        float arm=LensReach(a.radius),best=-10;
        float pitch=a.kind switch{
            AnimalKind.Crab=>36,AnimalKind.FlyingFish=>31,AnimalKind.SeaAngel=>9,
            AnimalKind.Moray or AnimalKind.SeaDragon=>14,_=>angleX
        };
        float side=a.kind switch{
            AnimalKind.Crab=>48,AnimalKind.SeaAngel=>18,
            AnimalKind.Moray or AnimalKind.SeaDragon=>76,_=>a.Water?68:53
        };
        for(int i=0;i<4;i++){
            float turn=front+((i&1)==0?1:-1)*side;
            float rise=i<2?pitch:Max(37,pitch+15);
            var ray=Quaternion.Euler(-rise,turn,0)*Vector3.forward;
            float room=PortraitRoom(a,ray,arm,Min(.113f,a.radius*.49f));
            float score=room/arm-Abs(DeltaAngle(yaw,turn))*.00135f-(i>=2?.14f:0);
            if(score>best){angleY=turn;angleX=rise;best=score;}
        }
    }
    void WatchLens(float dt){
        if(!Input.GetKey(KeyCode.O) || !(SawAnimal || takingPhoto && watched!=null)){
            watched=null;zoom=0;return;
        }
        if(watched!=null && watched.key!=subjectKey)watched=null;
        var prior=watched;
        if(watched==null || watched.shown<wildlife.Frame-1 || (watched.point-p).sqrMagnitude>44*44 ||
            Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.Comma))ChooseSubject();
        if(watched==null){zoom=0;return;}
        var a=watched;
        Vector3 normalEye=view.transform.position;
        var centre=subjectAt=a.point;
        if(prior!=a){
            subjectKey=a.key;
            StartPortrait(a,normalEye);
            restEye=centre;zoom=closeUp=0;
        }
        if(MouseLookReady || !MouseLookCaptured && (Input.GetMouseButton(0) || Input.GetMouseButton(1))){
            angleY+=Input.GetAxisRaw("Mouse X")*mouseSensitivity*3.4f;
            angleX-=Input.GetAxisRaw("Mouse Y")*mouseSensitivity*2.3f*(invertY?-1:1);
        }
        angleY+=Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*dt*83;
        angleX=Clamp(angleX+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*dt*59,deep.Active?-62:-21,68);
        closeUp=Clamp(closeUp+Input.mouseScrollDelta.y*.092f,-.61f,.57f);
        zoom=MoveTowards(zoom,1,dt*3.29f);
        float weight=SmoothStep(0,1,zoom);
        bool macro=a.radius<.03f;
        float radius=Max(macro?.011f:.036f,a.radius);
        var behind=Quaternion.Euler(-angleX,angleY,0)*Vector3.forward;
        restEye=Vector3.Lerp(restEye,centre,1-Exp(-dt*12));
        var track=centre+Vector3.ClampMagnitude(restEye-centre,radius*.24f);
        float reach=LensReach(radius);
        float free=PortraitRoom(a,behind,reach,Min(.113f,radius*.49f));
        if(free<Min(reach*.6f,Max(.137f,radius*1.76f))){
            // A high bank between lens and subject can hide a small animal.
            // The original line of sight is preferable to shooting through it.
            var safe=(normalEye-centre).normalized;
            float room=PortraitRoom(a,safe,reach,Min(.09f,radius*.49f));
            if(room>free){behind=safe;free=room;}
        }
        float arm=Max(.18f,Min(reach,free-.04f));
        var eye=centre+Vector3.Slerp(normalEye-centre,behind*arm,weight);
        var look=track-eye;
        if(look.sqrMagnitude<.001f)return;
        var portrait=Quaternion.LookRotation(look);
        float framing=Lerp(1.68f,1.29f,InverseLerp(.36f,2.49f,radius));
        float target=Clamp(2*Atan2(radius*(framing-closeUp),look.magnitude)*Rad2Deg,macro?5:9,69);
        var forward=Quaternion.Slerp(view.transform.rotation,portrait,weight);
        view.transform.SetPositionAndRotation(eye,forward);
        view.fieldOfView=Lerp(view.fieldOfView,target,weight);
    }
    // Forest cells and the moving schools step after the visibility pass.
    // Carry the final camera by this frame's motion, including for a tiny
    // bird crossing a narrow field of view. Discard island changes.
    void FinishWatch(){
        if(wildlife!=null)wildlife.portrait=null;
        Shader.SetGlobalVector(AnimalPortrait,Vector4.zero);
        if(watched==null || watched.shown!=wildlife.Frame || zoom<=0)return;
        var step=watched.point-subjectAt;
        if(step.sqrMagnitude>9){watched=null;zoom=0;return;}
        float amount=SmoothStep(0,1,zoom);
        view.transform.position+=step*amount;
        restEye+=step;
        if(zoom>.61f){
            wildlife.portrait=watched;
            var q=watched.point;
            Shader.SetGlobalVector(AnimalPortrait,new Vector4(q.x,q.y,q.z,Max(.012f,watched.radius)));
        }
    }
    // A portrait must survive an obscured or unpresented swap chain.
    // Render exactly the observation lens, before IMGUI, on the shutter
    // frame, and restore both targets even if reading the pixels fails.
    Texture2D AnimalPhoto(){
        var active=RenderTexture.active;
        var screen=view.targetTexture;
        int w=Screen.width,h=Screen.height;
        var shot=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.Default,Clamp(QualitySettings.antiAliasing,1,4));
        Texture2D pixels=null;
        try{
            view.targetTexture=shot;
            view.Render();
            RenderTexture.active=shot;
            pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);
            pixels.Apply(false);
            return pixels;
        }catch{
            if(pixels)Destroy(pixels);
            throw;
        }finally{
            view.targetTexture=screen;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(shot);
        }
    }
    void ChooseSubject(){
        if(watchingFrame==Time.frameCount)return;
        watchingFrame=Time.frameCount;
        // Cycle the original group even when a close shot now excludes
        // the other animals. A recycled light cell is a different subject.
        int current=subjects.IndexOf(watched);
        if(current>=0 && subjects.Count>1){
            int dir=Input.GetKeyDown(KeyCode.Comma)?-1:1;
            for(int i=1;i<subjects.Count;i++){
                var next=subjects[(current+subjects.Count+dir*i)%subjects.Count];
                if(next.shown<wildlife.Frame-1 || (next.point-p).sqrMagnitude>44*44)continue;
                if(Physics.Linecast(p+Vector3.up*1.2f,next.point,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
                watched=next;return;
            }
        }
        float rank=float.PositiveInfinity;
        AnimalDay best=null;
        subjects.Clear();
        foreach(var a in wildlife.LastFrame){
            if(!VisibleAnimal(a,out var score))continue;
            subjects.Add(a);
            if(score<rank){best=a;rank=score;}
        }
        int at=subjects.IndexOf(watched);
        if(at<0)watched=best;
        else if(Input.GetKeyDown(KeyCode.Period))watched=subjects[(at+1)%subjects.Count];
        else if(Input.GetKeyDown(KeyCode.Comma))watched=subjects[(at+subjects.Count-1)%subjects.Count];
    }
    // Observation temporarily clears the ordinary compass and interaction
    // prompts. Let go and play continues with the same controls and camera.
    bool Observe(float w,float h){
        if(!SawAnimal || !Input.GetKey(KeyCode.O))return false;
        watchHint=0;noticeAt=Time.unscaledTime+64;
        var a=watched;
        if(a==null){
            var hint=new Rect(w*.5f-148,h-89,296,40);
            Pill(hint,.86f);Label(hint,"慢慢靠近，把小动物放在视野里",16);
            return true;
        }
        var at=view.WorldToViewportPoint(a.point);
        var box=new Rect(at.x>.59f?32:w-356,46,324,234);
        bool ink=a.mood>=0;
        Color accent=ink?Color.Lerp(ForestMesh.C(InkMood.Hue[a.mood]),UiIvory,.37f):UiGold;
        float px=at.x*w,py=(1-at.y)*h;
        float radius=Clamp(a.radius*.86f*h/(at.z*Tan(view.fieldOfView*.5f*Deg2Rad)),17,h*.41f);
        float tip=Clamp(py-radius-12,18,h-18);
        if(zoom<1){
            GlowDot(px,tip,9,WithAlpha(accent,.34f));
            GlowDot(px,tip,4,accent);
        }
        Card(box,.935f,17,UiBorderGold,UiMistDeep);
        float x=box.x+22,y=box.y+13;
        InkFlower(x+13,y+17,14,accent,1);
        DewText(x+37,y,153,a.name,21,UiIvory);
        LabelColored(new Rect(x+182,y,98,32),ink?InkMood.Names[a.mood]+"之墨":
            a.Hungry?"觅食":a.task==Habit.Rest?"休息":a.task==Habit.Play?"玩耍":"散步",16,accent,1,text);
        DewText(x,y+33,282,a.Rhythm+"   ·   "+a.Nature,15,UiCeladon);
        Hairline(x,y+70,280);
        DewText(x,y+82,284,a.Action(),17,UiIvory);
        for(int i=0;i<3;i++){
            float dx=x+i*98;
            DewText(dx,y+119,80,i==0?"饱腹":i==1?"精力":"玩心",14,UiCeladon);
            ProgressBar(new Rect(dx,y+151,81,5),i==0?1-a.hunger:i==1?1-a.sleep:a.interest,
                i==0?UiGold:i==1?UiJade:UiCoral);
        }
        Hairline(x,y+173,280);
        DewText(x,y+181,284,subjects.Count>1?"逗号 / 句号换一只    ·    松开 O 收起":"松开 O 结束观察",14,UiMuted);
        var controls=new Rect(w*.5f-178,h-74,356,37);
        Pill(controls,.84f);
        Label(controls,MouseLookCaptured?"移动鼠标环视    ·    滚轮调远近    ·    F8 拍照":
            "拖动环视     ·     滚轮调远近     ·     F8 拍照",15);
        return true;
    }
    void ObservationHint(float w,float h){
        if(!SawAnimal || duel.Active || watchHint==0 && Time.unscaledTime<noticeAt)return;
        if(Time.unscaledTime>=noticeAt){
            noticeAt=Time.unscaledTime+.77f;
            foreach(var a in wildlife.nearby){
                if(a.kind==AnimalKind.Firefly || (a.point-p).sqrMagnitude>52 || !VisibleAnimal(a,out _))continue;
                watchHint=Time.unscaledTime+4.2f;
                noticeAt=Time.unscaledTime+80;
                break;
            }
        }
        if(watchHint<=Time.unscaledTime){watchHint=0;return;}
        // The right-hand spell list starts 301 units above the bottom.
        var hint=new Rect(w-216,h-349,190,36);
        Pill(hint,.87f);
        Label(hint,"按住 O  观察小动物",15);
    }
}
