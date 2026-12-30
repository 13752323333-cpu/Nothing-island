#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;
using static UnityEngine.Mathf;

// Relative pointer in logical HUD units. Never derive the choice from the
// OS cursor, which stays locked while the wheel owns the view.
internal sealed class InkWheel {
    internal const float Rate=.18f,Reach=146;
    internal bool Open {get;private set;}
    internal int Choice {get;private set;}=-1;
    internal Vector2 Aim {get;private set;}
    internal float Age {get;private set;}
    internal float Scale=>Open?Rate:1;
    internal static readonly string[] Sides={"上","右","下","左"};
    internal static readonly Vector2[] Axes={Vector2.up,Vector2.right,Vector2.down,Vector2.left};
    internal void Cancel(){Open=false;Choice=-1;Age=0;Aim=default;}

    internal int Read(bool allowed,bool down,bool held,bool released,Vector2 delta,float realTime){
        if(!allowed){Cancel();return -1;}
        if(down){
            Cancel();Open=true;
            // The mouse moved the camera before the opening press. That
            // movement can never commit a spell on a quick tap.
            delta=default;
        }
        if(!Open)return -1;
        Age+=realTime;
        Aim=Vector2.ClampMagnitude(Aim+delta,Reach);
        float r=Aim.magnitude;
        if(r<(Choice<0?41:30))Choice=-1;
        else{
            int sector=Abs(Aim.x)>Abs(Aim.y)?Aim.x>=0?1:3:Aim.y>=0?0:2;
            if(Choice<0 || Vector2.Dot(Aim,Axes[sector]-Axes[Choice])>.12f*r)Choice=sector;
        }
        if(released || !held){
            int result=released?Choice:-1;
            Cancel();return result;
        }
        return -1;
    }
}

public sealed partial class IslandGame {
    readonly InkWheel wheel=new InkWheel();
    bool wheelFrame,blockHeld,primaryPressed;
    int wheelRelease=-1;
    bool WindowFocused=>
#if VALE_REVIEW
        ReviewControls.Active?ReviewControls.Focused:
#endif
        Application.isFocused;
    bool CanFight=>echoVisit==null && ritual!=null && CanFaceInk && WindowFocused && !ride.Active && !sailing &&
        !WantsCursorFree && !(duel.Active && duel.Retry>0);
    void CancelWheel(){
        wheel.Cancel();wheelRelease=-1;signs.hold.Cancel();trigger.Cancel();
        blockHeld=primaryPressed=false;
    }
    float CombatTime(float dt){
        wheelFrame=wheel.Open;
        bool down=Input.GetMouseButtonDown(1);
        bool allow=dt>0 && CanFight && MouseLookCaptured && mouseLockGrace==0 && !signs.dodge.Active &&
            !Input.GetKey(KeyCode.F) && !Input.GetKeyDown(KeyCode.V) &&
            !Input.GetKey(KeyCode.B) && !Input.GetKeyDown(KeyCode.Escape) &&
            !Input.GetKeyDown(KeyCode.R) && !Input.GetKeyDown(KeyCode.C) &&
            !Input.GetKeyDown(KeyCode.E) && !Input.GetKeyDown(KeyCode.P) &&
            !Input.GetKeyDown(KeyCode.F8) && !Input.GetKeyDown(KeyCode.Tab) && !Input.GetKeyDown(KeyCode.M) &&
            !Input.GetMouseButtonDown(0);
        int last=wheel.Choice;
        Vector2 delta=wheel.Open?new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*12:default;
        wheelRelease=wheel.Read(allow,down,Input.GetMouseButton(1),Input.GetMouseButtonUp(1),delta,
            Min(.08f,Time.unscaledDeltaTime));
        wheelFrame|=wheel.Open;
        if(wheelFrame){
            trigger.Cancel();
            if(!wheel.Open)signs.hold.Cancel();
            else{
                signs.hold.Read(down,true,true,Min(.08f,Time.unscaledDeltaTime));
                if(down)PlayUiTone(.085f,.8f);
                else if(wheel.Choice>=0 && last!=wheel.Choice)PlayUiTone(.069f,1.03f+wheel.Choice*.085f);
            }
        }
        // Only the world advances in slow motion. UI, the pointer, network
        // traffic and the real-time respawn deadline keep their own clocks.
        // The wheel owns its own speed. Never stack an impact on its
        // selection window, a flight, a dive or a dialogue.
        return duel.ContactTime(dt,duel.Active && grounded && !deep.Active && !wheelFrame && CanFight)*wheel.Scale;
    }
    void EndCombatFrame(float dt){
        if(!CanFight && wheel.Open)CancelWheel();
        wheelRelease=-1;
        if(HandsFree)signs.dodge.Tick(dt);
    }
    bool DodgeInput(){
        var dodge=signs.dodge;
        if(!Input.GetKeyDown(KeyCode.V) || dodge.Recovery>0)return dodge.Active;
        var move=new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));
        var dir=Quaternion.Euler(0,yaw,0)*(move.sqrMagnitude<.01f?Vector3.back:move);
        var arts=duel.Active?duel.Arts:signs.Gear;
        if(!dodge.Begin(vitals,arts,dir,p)){
            Say("闪避需要 "+arts.EvadeCost+" 体力    ·    停步恢复或用 F2");
            return false;
        }
        rest=false;opening=0;velocity=Vector3.zero;
        CloseSound(IslandSound.Fx.Swoop,.27f,1.46f);
        return true;
    }
}
