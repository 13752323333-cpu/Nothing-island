using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    readonly CacheField caches=new CacheField();
    // A dedicated tab leaves the numbered shortcuts of the other chapters intact.
    const int CachePage=-2;
    int bookIsland,bookBox,unsealing=-1;
    float unsealTime;
    int newFind=-1;
    float foundAt;
    bool InCacheCountry=>dew!=null && FlightRules.Free(rain) && !deep.Active && !aloft &&
        !ride.Active && !sailing && current>=0 && current<=HiddenCove.Index && !OnDeck;
    bool Seeking=>InCacheCountry && tracking<0 && !WildWalk && !MailRun &&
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
    void DropCatch(){unsealing=-1;unsealTime=0;}
    void CollectCache(int slot){
        bool repeat=dew.Spring(current);
        int paid=dew.Unseal(current,slot);
        if(paid<=0)return;
        DropCatch();
        caches.Open(slot);
        dew.Save();
        self.Cue(SpiritGestures.Gesture.CatchLight);
        sound.Reply(IslandSound.Fx.Keys,caches.boxes[slot].Foot,.51f,17);
        Ring();
        string note=repeat?"回春匣  ·  新花开在了别处":dew.Spring(current)?
            (dew.Surveyed==35?"七岛寻珍  35 / 35   ·   回春匣已开放":"本岛寻齐  ·  含齐集奖 8") :
            DewLedger.CacheTitles[slot]+"    "+dew.Finds(current)+" / 5";
        Say(note+"    雨露 +"+paid+(dew.Surveyed==1?"    ·    M 再按 5 去工坊":""));
    }
    // The initial press owns a single interaction. Passing another flower,
    // walking away or switching panels while holding Z cannot spend herbs.
    void PickOrUnseal(float dt,bool loose){
        int slot=loose?NearbyBox:-1;
        if(slot<0 || slot!=unsealing || !Input.GetKey(KeyCode.Z))DropCatch();
        if(!loose)return;
        if(Input.GetKeyDown(KeyCode.Z)){
            if(slot<0 || tracking>=DewLedger.HerbTrail && Within(HerbGoal(tracking))){
                GatherHerbs();return;
            }
            if(!CanUnseal(slot)){
                Say(caches.boxes[slot].SwingClear(OtherScout)?"站到花扣正前方，给箱盖留点空隙":"等旅伴让开箱盖");return;
            }
            if(!dew.WalletFits(current,slot)){Say("雨露快装满了，按 M 去工坊兑换");return;}
            int missing=dew.MissingHerb(current,slot);
            if(missing>=0){
                Say("花锁还缺"+DewLedger.Herbs[missing]+"    ·    "+(Seeking?"Y 寻药":"U 花草笺"));
                if(Seeking){dew.cachePin=current*DewLedger.CacheCount+slot+1;dew.Save();}
                return;
            }
            if(!dew.NeedsHerbs(current,slot)){CollectCache(slot);return;}
            unsealing=slot;
        }
        if(unsealing<0)return;
        if(!CanUnseal(slot)){DropCatch();return;}
        unsealTime+=Min(dt,.08f);
        if(unsealTime>=.62f)CollectCache(slot);
    }
    void CacheTick(float dt,bool loose){
        int region=FlightRules.Free(rain) && !deep.Active && !aloft?current:-1;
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
        PickOrUnseal(dt,loose);
    }
    int MissingPatch(int shore,int slot){
        int need=dew.MissingHerb(shore,slot);
        return need<0 || grove.Island!=shore?-1:grove.Nearest(dew,p,need);
    }
    // The path only appears for an explicit pin. Unseen caves lead to
    // an opening, keeping the final steps inside the mountain unmarked.
    bool CacheTrail(out Vector3 dest){
        dest=default;
        if(!Seeking || !MarkedHere || !DewPlaying)return false;
        int slot=dew.Suggested(current);
        int patch=MissingPatch(current,slot);
        var box=caches.boxes[slot];
        bool leaving=caches.ExitStep(p,patch>=0?grove.At(patch):box.TrailEnd,out dest);
        dest+=Vector3.up;
        if(patch<0 && box.Cave && box.Inside(p))return false;
        return leaving || (dest-p-Vector3.up).sqrMagnitude>2.4f*2.4f;
    }
    bool CacheRouted=>compass && CacheTrail(out var dest) && footpath.For(dest);
    Vector3 HintPoint(int slot,out string hint,out bool leaving){
        int patch=MissingPatch(current,slot);
        var box=caches.boxes[slot];
        leaving=caches.ExitStep(p,patch>=0?grove.At(patch):box.TrailEnd,out var step);
        if(leaving){hint="先走出洞口";return step;}
        if(patch>=0){
            int species=DewLedger.Species(patch);
            float left=dew.shoots[grove.Patch(patch)];
            hint=DewLedger.Herbs[species]+(left>0?" · "+CeilToInt(left)+" 秒":" · Z 采摘");
            return grove.At(patch);
        }
        if(box.Cave && (box.Mouth-p).sqrMagnitude>12 && !box.CanSee(p)){
            hint=slot==3?"找发光菌旁的洞口":"找晶簇旁的洞口";
            return box.Mouth;
        }
        hint=dew.CacheName(current,slot);
        return box.Foot+box.root.forward*1.35f;
    }
    void TurnToCache(int requested=-1){
        int slot=requested<0?NearbyBox:requested;
        if(slot<0)slot=dew.Suggested(current);
        else if(dew.MissingHerb(current,slot)>=0){
            int id=current*DewLedger.CacheCount+slot+1;
            if(dew.cachePin!=id){dew.cachePin=id;dew.Save();}
        }
        var target=HintPoint(slot,out string hint,out bool leaving);
        bool routed=MarkedHere && slot==dew.Suggested(current) && CacheRouted;
        FaceDewPoint(routed?footpath.Aim:target);
        Say(leaving?hint:hint+"    ·    约 "+CeilToInt(routed?footpath.Distance:Vector3.Distance(target,p))+" 米");
    }
    void BeginSearch(){
        if(!FreeToVisit || !dew.CacheAvailable(bookIsland,bookBox))return;
        tracking=-1;holdDew=0;traceReturn=compass=false;pinned=optional=-1;
        EndMail();meadow.wild.circuit.End();
        dew.cachePin=bookIsland*DewLedger.CacheCount+bookBox+1;
        dew.Save();CloseDew();
        if(current!=bookIsland || deep.Active || aloft || OnDeck)Return(bookIsland);
        if(ByCaches)TurnToCache(bookBox);
        else Say(NameOf(bookIsland)+"    ·    Y 朝向寻珍线索");
    }
}
