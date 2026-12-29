using UnityEngine;

public sealed partial class IslandGame {
    // A world click may reach IMGUI after Update. If the window consumed
    // MouseDown to regain focus, honour the unclaimed press on the next tick.
    struct LookCapture {
        bool queued;
        int retries;
        internal bool Wanted { get; private set; }
        internal void Request(){
            queued=false;
            Wanted=true;
            retries=6;
        }
        internal void CancelClick()=>queued=false;
        internal void Suspend(){
            queued=false;
            retries=0;
        }
        internal bool Step(bool focused,bool blocked,bool wasFree,bool locked,bool pressed){
            if(!focused){this=default;return false;}
            if(blocked){Suspend();return false;}
            if(!locked && (queued || (wasFree && Wanted)))Request();
            queued=!locked && pressed && retries==0;
            if(locked)retries=0;
            else if(retries>0)retries--;
            else Wanted=false;
            return Wanted;
        }
    }

    LookCapture lookCapture;
    bool lastCursorFree;
    int mouseLockGrace;
    bool MouseLookCaptured=>
#if VALE_REVIEW
        ReviewControls.Active?ReviewControls.Focused:
#endif
        Cursor.lockState==CursorLockMode.Locked;
    bool MouseLookReady=>!wheelFrame && MouseLookCaptured && mouseLockGrace==0 && Application.isFocused && !WantsCursorFree;
    bool MouseLooking=>MouseLookReady &&
        (Mathf.Abs(Input.GetAxisRaw("Mouse X"))>.02f || Mathf.Abs(Input.GetAxisRaw("Mouse Y"))>.02f);

    void LockMouseLook(){
        if(!MouseLookCaptured){
            Cursor.lockState=CursorLockMode.Locked;
            if(MouseLookCaptured)Cursor.visible=false;
            // Ignore the recenter delta, including on the first frame back from Alt.
            mouseLockGrace=2;
            trigger.Cancel();
        }
    }
    void UnlockMouseLook(){
        if(Cursor.lockState!=CursorLockMode.None)Cursor.lockState=CursorLockMode.None;
        if(!Cursor.visible)Cursor.visible=true;
        mouseLockGrace=0;
        CancelWheel();
    }
    void ReleaseMouseLook(){
        lastCursorFree=false;
        lookCapture=default;
        UnlockMouseLook();
    }
    void OnDisable()=>ReleaseMouseLook();
    void StepCursorCapture(){
#if VALE_REVIEW
        // A background review player must never take the desktop pointer.
        if(ReviewControls.Active){
            mouseLockGrace=0;
            if(WantsCursorFree || !ReviewControls.Focused)CancelWheel();
            return;
        }
#endif
        if(mouseLockGrace>0)mouseLockGrace--;
        bool blocked=WantsCursorFree;
        bool down=Input.GetMouseButtonDown(0) && new Rect(0,0,Screen.width,Screen.height).Contains(Input.mousePosition);
        if(lookCapture.Step(Application.isFocused,blocked,lastCursorFree,MouseLookCaptured,down))
            LockMouseLook();
        else UnlockMouseLook();
        lastCursorFree=blocked;
    }
    // A key can open a panel after the input step. Make the pointer available
    // to that panel before it draws, and discard any pending world click.
    void LateUpdate(){
        if(ritual==null || lastCursorFree || !WantsCursorFree)return;
        lastCursorFree=true;
        lookCapture.Suspend();
        UnlockMouseLook();
    }
    static bool FocusClick(EventType type,int button,int hot,bool blocked)=>
        !blocked && type==EventType.MouseDown && button==0 && hot==0;
    void FocusWorld(){
        var ev=Event.current;
        if(ev.rawType!=EventType.MouseDown || ev.button!=0)return;
        lookCapture.CancelClick();
        if(!FocusClick(ev.type,ev.button,GUIUtility.hotControl,
            MouseLookCaptured || !Application.isFocused || WantsCursorFree))return;
        lookCapture.Request();
        LockMouseLook();
        ev.Use();
    }
}
