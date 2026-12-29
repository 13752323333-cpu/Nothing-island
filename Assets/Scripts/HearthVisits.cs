using UnityEngine;
using static UnityEngine.Mathf;
using Use=HearthMap.Use;
using Spot=HearthMap.Spot;
using Fx=IslandSound.Fx;

public sealed partial class IslandGame {
    HearthMap hearths;
    enum VisitStep { Approach,Walk,Climb,Cross,Busy,Stand }
    enum VisitKey { None,Use,Next,Previous,Done,Action,Cycle,Auto,Up,Down }
    VisitStep houseStep;
    VisitKey houseKey;
    readonly Spot[] offers=new Spot[16];
    int offerCount,offerSlot,houseBeat,housePage,volume=-1,footfall;
    Spot houseSpot,offer,houseGuide;
    float travelWait,visitAge,visitBlend,visitPhase,autoClimb,heldPage,turnInk,guideUntil,actionTime;
    float lensZoom,visitGoalYaw;
    bool readingHere,freeHands,readBack,lookAround;
    Vector3 visitGoal;
    bool Visiting=>houseSpot!=null;
    bool CanVisit=>hearths!=null && !menu && !journalOpen && !dewOpen && !sailing && !aloft &&
        !deep.Active && !swimming && CanOpenJournal && !ritual.Raising && !ritual.Talking &&
        !study.Showing && !duel.Active && !ride.Active && !visitShore.Active && !Surfacing &&
        passage.Cover<.01f && !uiWantReturn && !uiWantCross;
    static float DirectionOf(Vector3 direction)=>Atan2(direction.x,direction.z)*Rad2Deg;
    static float FlatDistance(Vector3 a,Vector3 b){
        float x=a.x-b.x,z=a.z-b.z;
        return x*x+z*z;
    }
    // A visitor can already be standing on the thwart or in the tea tent.
    // Keep the capsule on that footing instead of walking out to sit back down.
    static bool AtSeat(Spot s,Vector3 feet)=>s.Sitting &&
        FlatDistance(feet,s.mark)<.36f && Abs(feet.y-s.mark.y)<.67f;
    readonly RaycastHit[] aisleHits=new RaycastHit[8];
    bool AisleOpen(Vector3 from,Spot spot){
        const int mask=1<<IslandContact.Layer;
        var to=spot.at;
        // Probe both directions. A few of the canvas and wooden walls
        // have only one front face. A table top must not hide its own book.
        var a=from+Vector3.up*1.15f;
        var b=to+Vector3.up*1.15f;
        if(Physics.Linecast(a,b,mask,QueryTriggerInteraction.Ignore) ||
           Physics.Linecast(b,a,mask,QueryTriggerInteraction.Ignore))return false;
        if(!spot.Passage && !spot.Stairs && !spot.Sitting)return true;
        // A knee-high gunwale, tea bench or narrow doorpost can leave the
        // sight line clear. Check the walking corridor from the known free
        // side too, in case the player starts flush against the furniture.
        var delta=to-from;
        var length=delta.magnitude;
        var heading=delta/length;
        bool Blocked(Vector3 feet,Vector3 direction){
            int n=Physics.CapsuleCastNonAlloc(feet+Vector3.up*.593f,feet+Vector3.up*1.43f,.51f,
                direction,aisleHits,length-.035f,mask,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var hit=aisleHits[i];
                if(hit.normal.y<.608f && Vector3.Dot(direction,hit.normal)<-.016f)return true;
            }
            return false;
        }
        return !Blocked(from,heading) && !Blocked(to,-heading);
    }
    void FindOffers(){
        if(OnDeck)hearths.Home(craft,dew);
        hearths.Keepsake(kin);
        int n=0,keep=-1,best=-1;
        float nearest=float.MaxValue;
        guideNear=false;
        foreach(var h in hearths.houses){
            float range=(h.center-p).sqrMagnitude;
            if(h.landmark && range<42*42 && h.origin && h.origin.gameObject.activeInHierarchy)guideNear=true;
            if(range>h.reach || !h.origin || !h.origin.gameObject.activeInHierarchy)continue;
            foreach(var s in h.items){
                if(s.Sitting && villagers!=null && villagers.BedTaken(h))continue;
                var d=p-s.at;
                bool onSeat=AtSeat(s,p);
                float dist=onSeat?0:d.x*d.x+d.z*d.z;
                if(!onSeat && (dist>s.radius*s.radius || d.y<-.64f || d.y>1.65f))continue;
                if(s.Passage && Vector3.Dot(p-s.mark,s.front)>.12f)continue;
                if(s.Stairs && Vector3.Dot(d,s.front)>(s.use==Use.Up?.37f:1.1f))continue;
                if(dist>.065f && !AisleOpen(p,s))continue;
                if(n==offers.Length)break;
                float rank=dist+.19f*Abs(d.y)+(s.use==Use.Leave?.57f:s.Stairs?-.29f:0);
                if(s==offer)keep=n;
                if(rank<nearest){nearest=rank;best=n;}
                offers[n++]=s;
            }
        }
        if(keep<0 || clock>heldPage && FlatDistance(p,offer.at)>nearest+.21f)keep=best;
        offerSlot=Max(0,keep);
        offerCount=n;offer=keep>=0?offers[keep]:null;
        if(offer!=null && offer.house==houseGuide?.house)houseGuide=null;
    }
    readonly Spot[] directions=new Spot[6];
    int choiceCount,choiceIndex;
    bool guideNear;
    void GuideHome(){
        choiceCount=choiceIndex=0;
        foreach(var h in hearths.houses){
            if(!h.landmark || !h.origin || !h.origin.gameObject.activeInHierarchy || h.items.Count==0)continue;
            if(h.shelter>=0 && !rain.Open(h.shelter))continue;
            if(!FlightRules.Free(rain) && h.wild!=null && (h.wild.post>=0 || !rain.Open(h.wild.stop.island)))continue;
            foreach(var s in h.items){
                if(s!=h.items[0] && s.use!=Use.Up)continue;
                if(s.use==Use.Up && s.ladder.foot.y>h.center.y+2)continue;
                float gap=(s.at-p).sqrMagnitude;
                if(!FlightRules.Free(rain) && gap>310*310)continue;
                int k=0;
                while(k<choiceCount && (directions[k].at-p).sqrMagnitude<gap)k++;
                if(k>=directions.Length)continue;
                choiceCount=Min(directions.Length,choiceCount+1);
                for(int i=choiceCount-1;i>k;i--)directions[i]=directions[i-1];
                directions[k]=s;
            }
        }
        if(choiceCount==0){Say("靠近岛上的屋檐，就能找到歇脚处。");return;}
        PointToDoor(0);
    }
    void PointToDoor(int n){
        choiceIndex=n%choiceCount;
        houseGuide=directions[choiceIndex];guideUntil=clock+38;
        PlayUiTone(.093f,1.14f);
    }
    bool VisitInput(float dt){
        var click=houseKey;houseKey=VisitKey.None;
        bool use=click==VisitKey.Use || Input.GetKeyDown(KeyCode.I);
        if(!Visiting){
            if(!CanVisit || takingPhoto){offer=houseGuide=null;offerCount=0;return false;}
            if(clock>guideUntil)houseGuide=null;
            FindOffers();
            if(offerCount==0 && houseGuide!=null && (click==VisitKey.Cycle || Input.GetKeyDown(KeyCode.O)))
                PointToDoor(choiceIndex+1);
            if(offerCount>1 && (click==VisitKey.Cycle || Input.GetKeyDown(KeyCode.O))){
                offerSlot=(offerSlot+1)%offerCount;
                offer=offers[offerSlot];heldPage=clock+3;
                PlayUiTone(.088f,.96f);
            }
            if(!use){
                if(!Input.GetKeyDown(KeyCode.Home) || ByRainBell || !NearGround)return false;
                // Preserve Home for resting on the ground where there is no seat.
                Spot seat=null;
                for(int i=0;i<offerCount;i++)if(offers[i].Sitting &&
                    (seat==null || FlatDistance(offers[i].at,p)<FlatDistance(seat.at,p)))seat=offers[i];
                if(seat==null)return false;
                BeginVisit(seat);return true;
            }
            if(offer==null){if(houseGuide!=null)houseGuide=null;else GuideHome();return false;}
            BeginVisit(offer);
            return true;
        }
        if(!CanVisit){EndVisit();return false;}
        if(Input.GetKeyDown(KeyCode.R)){Return(home);return true;}
        if(!takingPhoto && Input.GetKeyDown(KeyCode.F8))StartCoroutine(Photo());
        if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
        bool cancel=click==VisitKey.Done || Input.GetKeyDown(KeyCode.Escape);
        bool action=click==VisitKey.Action || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        bool move=Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
        if(!move)freeHands=true;
        turnInk=Max(0,turnInk-dt);
        if(readingHere){
            if(cancel || use || Input.GetKeyDown(KeyCode.F)){
                CloseVolume();
                if(houseSpot.Reading)LeaveSeat();
                return true;
            }
            if(!hidden){
                if(action || click==VisitKey.Next || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))TurnVolume(1);
                if(click==VisitKey.Previous || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))TurnVolume(-1);
            }
        }else if(houseStep!=VisitStep.Stand){
            if(cancel || use || Input.GetKeyDown(KeyCode.F) ||
                (houseStep==VisitStep.Busy && !houseSpot.Lens && !houseSpot.swing && freeHands && move)){
                LeaveSeat();return true;
            }
            if(houseStep==VisitStep.Busy){
                if(action && houseSpot.Sitting && houseSpot.volume>=0)OpenVolume(houseSpot.volume);
                else if(action && houseSpot.use==Use.Row && visitAge-actionTime>1.15f){
                    actionTime=visitAge;
                    CloseSound(Fx.Oar,.21f,.98f+.036f*Sin(clock));
                }
                else if(action && !houseSpot.Sitting && !houseSpot.Lens)WorkStroke();
                if(houseSpot.Lens)lensZoom=Clamp(lensZoom-Input.mouseScrollDelta.y*3-
                    Axis(KeyCode.W,KeyCode.S)*30*dt,15,51);
            }
            if(houseStep==VisitStep.Climb && (action || click==VisitKey.Auto))
                autoClimb=autoClimb!=0?0:houseSpot.use==Use.Up?1:-1;
        }
        if((!readingHere || hidden) && (houseStep==VisitStep.Busy || houseStep==VisitStep.Climb)){
            if(Input.GetMouseButton(1) || (Input.GetMouseButton(0) && click==VisitKey.None)){
                lookAround=true;
                yaw+=Input.GetAxisRaw("Mouse X")*3.1f*mouseSensitivity;
                pitch-=Input.GetAxisRaw("Mouse Y")*2.2f*mouseSensitivity*(invertY?-1:1);
            }
            int x=Axis(KeyCode.RightArrow,KeyCode.LeftArrow),z=Axis(KeyCode.DownArrow,KeyCode.UpArrow);
            if(houseSpot.Lens)x+=Axis(KeyCode.D,KeyCode.A);
            if(x!=0 || z!=0)lookAround=true;
            yaw=(yaw+x*dt*81)%360;
            pitch=Clamp(pitch+z*dt*53,houseSpot.Lens?-57:-19,58);
        }
        int climb=Axis(KeyCode.W,KeyCode.S);
        if(click==VisitKey.Up)autoClimb=1;
        else if(click==VisitKey.Down)autoClimb=-1;
        else if(climb!=0)autoClimb=0;
        StepVisit(dt,climb!=0?climb:autoClimb);
        return true;
    }
    void BeginVisit(Spot s){
        houseSpot=s;houseGuide=offer=null;offerCount=offerSlot=0;
        houseBeat=0;actionTime=-2;visitAge=travelWait=visitPhase=visitBlend=autoClimb=0;
        lookAround=freeHands=readingHere=false;volume=-1;turnInk=0;
        houseStep=VisitStep.Approach;
        uiClickE=uiClickF=false;
        velocity=Vector3.zero;travelSpeed=opening=up=0;rest=false;
        motor.pilot=Vector3.zero;flight.Reset();lowView=default;
        visitGoal=s.at;
        if(s.swing){swingAngle=0;swingVelocity=.39f;}
        if(s.Passage){
            // Approach perpendicular to the sill, even from the side.
            float along=Max(0,Vector3.Dot(p-s.at,s.front));
            visitGoal+=along*s.front;
        }else if(AtSeat(s,p)){
            visitGoal=p;
        }else if(!s.Stairs && !s.Sitting){
            // Work where the player actually stopped if a solid counter
            // occupies the nominal point on a steep or scaled foundation.
            visitGoal=p;
            visitGoal.y=s.at.y;
        }
        bool slope=s.Passage && s.house.wild!=null && !s.house.wild.Large;
        float land=IslandContact.Surface(visitGoal,slope?1.08f:.58f);
        if(!s.Stairs && land>visitGoal.y-1.14f && land<visitGoal.y+(slope?1.02f:.46f))visitGoal.y=land;
        visitGoal+=Vector3.up*.038f;
        visitGoalYaw=DirectionOf(s.front);
        lensZoom=32;
        if(s.house.wild!=null && !s.Lens)s.house.wild.blessed=clock;
    }
    bool VisitMove(float dt,float speed){
        var delta=visitGoal-p;
        bool atFoot=houseStep==VisitStep.Approach && houseSpot.use==Use.Up;
        if(delta.sqrMagnitude<.005f || (!houseSpot.Stairs || atFoot) && FlatDistance(visitGoal,p)<.014f &&
           Abs(delta.y)<.23f && Abs(IslandContact.Surface(p)-p.y)<.19f){travelWait=0;return true;}
        var prior=p;
        p=motor.Displace(Vector3.ClampMagnitude(delta,dt*speed));
        if((p-visitGoal).sqrMagnitude>=delta.sqrMagnitude-.00002f)travelWait+=dt;
        else travelWait=0;
        if(travelWait>.44f){
            EndVisit();Say("这里有些挤，往旁边挪一步再试。");
        }else if(!houseSpot.Stairs && (p-prior).sqrMagnitude>.0004f){
            travelSpeed=Min(speed,Vector3.Distance(prior,p)/Max(.001f,dt));
        }
        return false;
    }
    void StepVisit(float dt,float climb){
        var s=houseSpot;
        var l=s.ladder;
        visitAge+=dt;
        if(s.swing && houseStep!=VisitStep.Approach)PumpSwing(dt,climb);
        float turn=DirectionOf(s.Stairs || s.Sitting || s.Passage?s.front:s.mark-p);
        face=MoveTowardsAngle(face,turn,dt*469);
        if(!lookAround){
            yaw=LerpAngle(yaw,visitGoalYaw,1-Exp(-dt*6.9f));
            pitch=Lerp(pitch,s.Lens?-3:s.Stairs?3:s.use==Use.Row?18:9,1-Exp(-dt*6));
        }
        switch(houseStep){
            case VisitStep.Approach:
                if(!VisitMove(dt,3.76f))return;
                travelSpeed=0;visitAge=0;
                if(s.Passage){
                    houseStep=VisitStep.Walk;
                    visitGoal=s.goal+Vector3.up*.046f;
                    CloseSound(Fx.Bark,.16f,.87f);
                }else if(s.Stairs){
                    grounded=false;
                    houseStep=s.use==Use.Up?VisitStep.Climb:VisitStep.Cross;
                    visitGoal=l.lip+Vector3.up*.06f;
                    footfall=s.use==Use.Up?0:l.steps;
                    CloseSound(Fx.Rigging,.118f);
                }else{
                    houseStep=VisitStep.Busy;
                    grounded=true;
                    if(s.Sitting){
                        bool lowRoof=s.house.wild?.stop.feature==WildAtlas.Feature.Tea;
                        visitGoalYaw=turn+(lowRoof?186:s.use==Use.Row?222:Vector3.Dot(s.front,s.house.origin.right)>.1f?217:143);
                    }
                    else if(!s.Lens)visitGoalYaw=turn+52;
                    if(s.Reading)OpenVolume(s.volume);
                    else if(s.Sitting)CloseSound(Fx.Cloth,.18f);
                    else if(s.Lens)CloseSound(Fx.Clock,.14f);
                    else WorkStroke();
                }
                return;
            case VisitStep.Walk:
                if(s.house.wild!=null && !s.house.wild.Large){
                    float soil=IslandContact.Surface(Vector3.MoveTowards(p,s.goal,.34f),.69f);
                    if(Abs(soil-p.y)<.74f)visitGoal.y=soil+.085f;
                }
                if(VisitMove(dt,3.48f))EndVisit();
                return;
            case VisitStep.Cross:
                visitBlend=MoveTowards(visitBlend,0,dt*3.11f);
                if(!VisitMove(dt,2.83f))return;
                if(visitGoal==l.lip+Vector3.up*.06f){
                    houseStep=VisitStep.Climb;visitAge=0;
                }else EndVisit();
                return;
            case VisitStep.Climb:
                visitBlend=MoveTowards(visitBlend,1,dt*2.68f);
                if(Abs(climb)<.01f)return;
                // Scale the cadence to the real spacing of the rungs.
                float pace=Max(l.Height/6.1f,Clamp(l.Rise*2.32f,.68f,.897f));
                float y=Clamp(p.y+climb*dt*pace,l.foot.y+.035f,l.lip.y+.06f);
                visitGoal=new Vector3(l.foot.x,y,l.foot.z);
                float old=p.y;
                p=motor.Displace(visitGoal-p);
                if(Abs(p.y-y)>.003f && Abs(p.y-old)<.001f)travelWait+=dt;else travelWait=0;
                if(travelWait>.34f){EndVisit();Say("梯上有遮挡，松手回到风里。");return;}
                float rung=(p.y-l.foot.y)/l.Rise;
                visitPhase=Repeat(rung*.5f,1);
                int step=RoundToInt(rung);
                if(step!=footfall){
                    footfall=step;
                    CloseSound(Fx.Bark,.112f,.79f+.086f*(step%4));
                }
                if(climb>0 && p.y>=l.lip.y+.015f){
                    visitGoal=l.landing+Vector3.up*.055f;
                    houseStep=VisitStep.Cross;autoClimb=0;
                }else if(climb<0 && p.y<=l.foot.y+.165f)EndVisit();
                return;
            case VisitStep.Busy:
                visitBlend=MoveTowards(visitBlend,1,dt*(s.Sitting?1.89f:2.25f));
                if(s.use==Use.Row)visitPhase=Clamp01((visitAge-actionTime)/1.15f);
                if(!s.Sitting && !s.Reading && !s.Lens)WorkStep(dt);
                return;
            case VisitStep.Stand:
                visitBlend=MoveTowards(visitBlend,0,dt*2.48f);
                if(visitBlend==0)EndVisit();
                break;
        }
    }
    void LeaveSeat(){
        if(visitBlend>.001f && !houseSpot.Stairs){
            houseStep=VisitStep.Stand;CloseSound(Fx.Cloth,.126f,1.07f);
        }else EndVisit();
    }
    void EndVisit(){
        if(readingHere)CloseVolume();
        if(Visiting){
            if(houseSpot.swing){
                houseSpot.swing.localRotation=Quaternion.identity;
                houseSpot.mark=houseSpot.swing.TransformPoint(Vector3.down*2.037f);
            }
            var floor=IslandContact.Surface(p);
            if(floor>-90 && p.y-floor<.23f && p.y-floor>-.06f)p=motor.Displace(Vector3.down*.25f);
            grounded=Abs(IslandContact.Surface(p)-p.y)<.14f;
            travelSpeed=up=0;rest=false;lowView=default;
        }
        houseSpot=offer=houseGuide=null;offerCount=0;visitBlend=0;
        houseKey=VisitKey.None;
        hearths?.ClearAction();
    }
}
