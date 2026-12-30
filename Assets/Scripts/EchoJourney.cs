using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static EchoPassage;

public sealed partial class IslandGame {
    // A visit never overwrites the main motor, guide destination, story,
    // respawn point, camera orbit or the coordinates sent to a friend.
    sealed class EchoVisit {
        internal EchoPassage plan;
        internal EchoGrotto cave;
        internal EchoPilot pilot;
        internal float veil,age,noticeUntil;
        internal bool returning,press,leave;
        internal string note;
        internal Vector3 position;
        internal Quaternion rotation;
        internal CameraClearFlags sky;
        internal Color background;
        internal float far,lens;
        internal bool clouds;
        internal void Tell(string s){note=s;noticeUntil=age+2.54f;}
    }
    [NonSerialized] EchoVisit echoVisit;
    [NonSerialized] int echoTicket;

    bool CanDescend=>DewReady && FreeToVisit && ByCaches && !dewOpen && !PackBlocking &&
        !swimming && !rest && !caches.Animating && !uiWantCross && !uiWantReturn;
    int VaultDoor(){
        if(!CanDescend)return -1;
        for(int slot=3;slot<5;slot++){
            if((dew.foundBoxes[current]&(1<<slot))==0 || dew.CacheAvailable(current,slot))continue;
            var box=caches.boxes[slot];
            if(!box.Inside(p))continue;
            var q=box.root.InverseTransformPoint(p);
            if(q.z>.57f && q.z<5.46f && Abs(q.x)<2.22f && Abs(q.y)<2.1f)return Id(current,slot);
        }
        return -1;
    }
    void RequestEcho(int id){
        if(echoVisit!=null || (uint)id>=EchoPassage.Count || !DewReady ||
            (dew.foundBoxes[id/2]&(1<<(3+id%2)))==0)return;
        if(dewOpen)CloseDew();
        echoTicket=id+1;
    }
    void StartEcho(int id,long cycle){
        echoVisit=new EchoVisit{
            plan=new EchoPassage(id,cycle,dew.VaultClear(id),dew.VaultCount>0 || dew.SkyRaces>0),position=view.transform.position,rotation=view.transform.rotation,
            sky=view.clearFlags,background=view.backgroundColor,far=view.farClipPlane,
            lens=view.fieldOfView,clouds=sea && sea.enabled
        };
        uiClickE=uiClickF=uiWantCross=uiWantReturn=false;
        echoTicket=0;
        holdDew=up=travelSpeed=0;velocity=Vector3.zero;
        trigger.Cancel();
    }
    void BuildEcho(EchoVisit v){
        v.cave=new EchoGrotto(v.plan);
        v.pilot=new EchoPilot(v.cave,meadow.pools);
        view.clearFlags=CameraClearFlags.SolidColor;
        view.backgroundColor=new Color(.036f,.092f,.13f);
        view.farClipPlane=205;
        if(sea)sea.enabled=false;
        v.pilot.Compose(view,self,clock,0);
        dress.Pose(self,craft,dew);
    }
    void UnloadEcho(EchoVisit v){
        v.cave?.Dispose();
        v.cave=null;
        v.pilot=null;
        view.clearFlags=v.sky;view.backgroundColor=v.background;
        view.farClipPlane=v.far;view.fieldOfView=v.lens;
        view.transform.SetPositionAndRotation(v.position,v.rotation);
        if(sea)sea.enabled=v.clouds;
        Shader.SetGlobalVector("_Traveller",p);
        self.Put(p,face,0,grounded?0:1,clock,IslandContact.Surface(p),onFoot:grounded);
        dress.Pose(self,craft,dew);
        boom=0;lowView=default;
        trigger.Cancel();
    }
    void EchoUse(EchoVisit v){
        var route=v.plan;
        var result=route.Attune(v.pilot.Local,dew);
        if(result==Result.Distant){v.Tell("靠近亮起的灯环，再按 E");return;}
        if(result==Result.Listen){
            v.Tell("数一数环里的光籽，寻找"+Stars(route.Wanted(route.Stage))+"灯");
            return;
        }
        if(result==Result.Full){v.Tell("雨露已满，留出空间后再来取花心");return;}
        if(result==Result.Bloom){
            dew.Save();
            v.Tell(dew.VaultCount==1 && route.Award>=FirstGift && dew.SkyRaces==0?
                "花心已绽放    ·    雨露 +"+route.Award+"    ·    各洞口风环已开启":
                route.Award>0?"花心已绽放    ·    雨露 +"+route.Award:"花心已绽放");
        }else{
            v.Tell(route.Stage==Chambers?"三盏灯已亮，顺着溪流唤醒花心":Hall(route.Stage-1)+"已点亮    ·    沿光纹前往"+Hall(route.Stage));
        }
        self.Cue(SpiritGestures.Gesture.CatchLight);
        sound.Reply(IslandSound.Fx.Keys,v.pilot.motor.Feet,.42f,12);
    }
    void FlyEcho(EchoVisit v,float dt){
        var pilot=v.pilot;
        bool active=v.veil<=0 && !v.returning;
        if(active && (v.leave || Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Escape))){
            v.returning=true;
            return;
        }
        var move=Vector3.zero;
        float vertical=0;
        if(active){
            if(MouseLookReady){
                pilot.yaw+=Input.GetAxisRaw("Mouse X")*2.45f*mouseSensitivity;
                pilot.pitch-=Input.GetAxisRaw("Mouse Y")*1.85f*mouseSensitivity*(invertY?-1:1);
            }
            pilot.yaw=(pilot.yaw+Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*dt*91)%360;
            pilot.pitch=Clamp(pilot.pitch+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*dt*60,-46,61);
            var local=new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));
            float pace=pilot.Pace(Input.GetKey(KeyCode.Q));
            move=Quaternion.Euler(0,pilot.yaw,0)*Vector3.ClampMagnitude(local,1)*pace;
            vertical=Axis(KeyCode.Space,KeyCode.LeftShift);
            if(!v.plan.Done && (v.press || Input.GetKeyDown(KeyCode.E)))EchoUse(v);
            if(Input.GetKeyDown(KeyCode.F8) && !takingPhoto)StartCoroutine(Photo());
        }
        v.press=false;
        bool gliding=pilot.Drifting;
        pilot.Move(move,vertical,dt,active && Input.GetKey(KeyCode.F));
        if(!gliding && pilot.Drifting)CloseSound(IslandSound.Fx.Chimes,.28f,1.35f);
        v.cave.Step(v.age,dt);
        pilot.Compose(view,self,clock,dt);
        dress.Pose(self,craft,dew);
    }

    bool StepEcho(float dt){
        if(echoVisit==null){
            int requested=echoTicket-1;
            echoTicket=0;
            if(requested<0 && Input.GetKeyDown(KeyCode.E))requested=VaultDoor();
            if(requested<0)return false;
            if(!CanDescend){
                Say("请先回到岸上的空地，再进入洞窟");
                return false;
            }
            StartEcho(requested,EchoPassage.Now);
        }
        var v=echoVisit;
        // An excursion is local. Keep the link alive at the real doorway,
        // without streaming distant instance coordinates into the shared world.
        room.Tick(new BreezeRoom.Pose{x=p.x,y=p.y,z=p.z,yaw=face,time=clock,
            mode=2,call=calls,male=self.Male,hasDay=true,village=villageTime},Time.realtimeSinceStartupAsDouble);
        StepUI(Min(.1f,Time.unscaledDeltaTime));
        StepCursorCapture();
        bool shore=v.cave==null;
        v.veil=MoveTowards(v.veil,shore!=v.returning?1:0,dt*3.15f);
        if(shore){
            if(v.returning && v.veil<=0){echoVisit=null;return true;}
            if(!v.returning && v.veil>=1){
                try{BuildEcho(v);}
                catch(Exception ex){
                    Debug.LogException(ex);
                    UnloadEcho(v);v.returning=true;
                    Say("洞口暂时无法通过，已回到岛上");
                }
            }
            if(v.cave==null)meadow.Step(clock,view.transform,p,0,current);
        }else if(v.returning && v.veil>=1){
            UnloadEcho(v);
            meadow.Step(clock,view.transform,p,0,current);
        }else{
            v.age+=dt;FlyEcho(v,dt);
        }
        return true;
    }
}
