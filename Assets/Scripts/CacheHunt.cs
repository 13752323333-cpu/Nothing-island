using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    readonly CacheField caches=new CacheField();
    // A dedicated tab leaves the numbered shortcuts of the other chapters intact.
    const int CachePage=-2;
    int bookIsland,bookBox;
    int newFind=-1;
    float foundAt;
    bool InCacheCountry=>dew!=null && FlightRules.Free(rain) && !deep.Active && !aloft &&
        !ride.Active && !sailing && current>=0 && current<=HiddenCove.Index && !OnDeck;
    bool Seeking=>InCacheCountry && tracking<0 && !WildWalk && !MailRun && !FindingResident &&
        !traceReturn && !GuidedSide && (pinned<0 || pinned==current);
    bool ByCaches=>InCacheCountry && caches.Island==current;
    int NearbyBox=>ByCaches?caches.Nearby(dew,p):-1;
    bool MarkedHere=>ByCaches && dew.cachePin>0 && (dew.cachePin-1)/DewLedger.CacheCount==current;
    bool FollowButterfly=>tracking<0 && flowerGuide>=0 && grove.Island==current &&
        (!Seeking || !ByCaches || !MarkedHere && NearbyBox<0);
    Vector3? OtherScout=>paired?(Vector3?)other:null;
    bool CanUnseal(int slot){
        var chest=caches.boxes[slot];
        return chest.Faces(p) && chest.SwingClear(p) && chest.SwingClear(OtherScout);
    }
    // Z and the visible button use exactly the same target. A click is
    // consumed on the next game step only if the action still matches.
    enum HuntUse { None, Pick, Lead, Turn, Move, Wait, Full, Open }
    (HuntUse use,int shore,int id) pressedHunt,clickedHunt;
    int huntClickFrame=-1,noHuntFrame=-1;
    (HuntUse use,int shore,int id) HuntAction(){
        if(!CanForage || dewOpen || sailing || tracking>=DewLedger.HerbTrail && Within(HerbGoal(tracking)))return default;
        bool full=FreeToVisit;
        if(full && !ByCaches)return default;
        if(!full && (tracking>=0 || grove.Island<0 || grove.Island!=current))return default;
        int slot=full?NearbyBox:-1;
        if(slot>=0){
            if(!caches.boxes[slot].SwingClear(OtherScout))return (HuntUse.Wait,current,slot);
            if(!dew.WalletFits(current,slot))return (HuntUse.Full,current,slot);
            if(!CanUnseal(slot))return (HuntUse.Move,current,slot);
            return (HuntUse.Open,current,slot);
        }
        if(full && (!Seeking || NearSkiff && dew.Finished(2) || caches.ShowingReward(p)))return default;
        int patch=LocalSprig();
        if(patch>=0 && dew.shoots[grove.Patch(patch)]<=0)return (HuntUse.Pick,current,patch);
        if(!full)return default;
        return (MarkedHere?HuntUse.Turn:HuntUse.Lead,current,dew.Suggested(current));
    }
    void MarkCache(int shore,int slot){
        dew.cachePin=shore*DewLedger.CacheCount+slot+1;
        compass=true;
        dew.Save();
    }
    void CollectCache(int slot){
        bool repeat=dew.Spring(current);
        bool guided=Seeking && MarkedHere && dew.Suggested(current)==slot;
        int before=dew.doublePicks;
        int paid=dew.Unseal(current,slot);
        if(paid<=0)return;
        caches.Open(slot,paid);
        // Keep the route moving only on a chosen first survey. Renewals
        // are always optional and a side find never replaces another pin.
        if(guided && !dew.Spring(current))
            dew.cachePin=current*DewLedger.CacheCount+dew.Suggested(current)+1;
        dew.Save();
        self.Cue(SpiritGestures.Gesture.CatchLight);
        sound.Reply(IslandSound.Fx.Keys,caches.boxes[slot].Foot,.51f,17);
        Ring();
        string note=repeat?"回春匣":dew.Spring(current)?
            (dew.Surveyed==35?"七岛寻齐":"本岛寻齐"):dew.Finds(current)+" / 5";
        string gift="";
        if(dew.doublePicks>before){
            gift="    双生露  ·  采药双份剩 "+dew.doublePicks+" 次";
            CloseSound(IslandSound.Fx.Chimes,.32f,1.45f);
        }
        Say(note+"    雨露 +"+paid+gift);
    }
    void PickOrUnseal(bool loose){
        bool click=clickedHunt.use!=HuntUse.None && Time.frameCount-huntClickFrame<=1;
        var intended=clickedHunt;
        clickedHunt=default;
        if(!loose || noHuntFrame==Time.frameCount || !click && !Input.GetKeyDown(KeyCode.Z))return;
        var action=HuntAction();
        if(click && action!=intended)return;
        int slot=action.id;
        switch(action.use){
            case HuntUse.None:
            case HuntUse.Pick:GatherHerbs();break;
            case HuntUse.Wait:Say("等旅伴让开");break;
            case HuntUse.Move:Say("靠近花扣");break;
            case HuntUse.Full:Say("雨露已满  M → 5");break;
            case HuntUse.Open:CollectCache(slot);break;
            case HuntUse.Lead:
            case HuntUse.Turn:
                if(!MarkedHere || dew.Suggested(current)!=slot)MarkCache(current,slot);
                else compass=true;
                TurnToCache(slot);break;
        }
    }
    void CacheTick(float dt,bool loose){
        int region=FlightRules.Free(rain) && !deep.Active && !aloft?grove.Island:-1;
        if(caches.Island!=region)footpath.Invalidate();
        caches.Bind(meadow,craft,dew,region);
        if(caches.Island>=0)caches.Tick(dew,clock,loose?dt:0,p,view.transform.position,OtherScout);
        if(loose && ByCaches){
            int slot=caches.Discover(dew,p,view);
            if(slot>=0){
                newFind=current*DewLedger.CacheCount+slot;
                foundAt=clock;
                dew.Save();
            }
        }
        PickOrUnseal(loose);
    }
    // The path only appears for an explicit pin. Unseen caves lead to
    // an opening, keeping the final steps inside the mountain unmarked.
    bool CacheTrail(out Vector3 dest){
        dest=default;
        if(!Seeking || !MarkedHere || !DewPlaying)return false;
        int slot=dew.Suggested(current);
        var box=caches.boxes[slot];
        bool leaving=caches.ExitStep(p,box.TrailEnd,out dest);
        dest+=Vector3.up;
        if(box.Cave && box.Inside(p))return false;
        return leaving || (dest-p-Vector3.up).sqrMagnitude>2.4f*2.4f;
    }
    bool CacheRouted=>compass && CacheTrail(out var dest) && footpath.For(dest);
    Vector3 HintPoint(int slot,out string hint,out bool leaving){
        var box=caches.boxes[slot];
        leaving=caches.ExitStep(p,box.TrailEnd,out var step);
        if(leaving){hint="出洞";return step;}
        if(box.Cave && (box.Mouth-p).sqrMagnitude>12 && !box.CanSee(p)){
            hint=slot==3?"菌洞":"晶洞";
            return box.Mouth;
        }
        hint=dew.CacheName(current,slot);
        return box.Foot+box.root.forward*1.35f;
    }
    void TurnToCache(int requested=-1){
        int slot=requested<0?NearbyBox:requested;
        if(slot<0)slot=dew.Suggested(current);
        var target=HintPoint(slot,out string hint,out bool leaving);
        bool routed=MarkedHere && slot==dew.Suggested(current) && CacheRouted;
        FaceDewPoint(routed?footpath.Aim:target);
        if(!Seeking || hidden)Say(leaving?hint:hint+"  "+CeilToInt(Vector3.Distance(target,p))+" 米");
    }
    void BeginSearch(){
        if(!FreeToVisit || !dew.CacheAvailable(bookIsland,bookBox))return;
        tracking=-1;holdDew=0;traceReturn=false;residentTrip=pinned=optional=-1;
        EndMail();meadow.wild.circuit.End();
        CloseDew();
        if(current!=bookIsland || deep.Active || aloft || OnDeck)Return(bookIsland);
        MarkCache(bookIsland,bookBox);
        if(ByCaches)TurnToCache(bookBox);
    }
}
