#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// unity run . -- -executeMethod OutfitChecks.Run
// No purchases, PlayerPrefs writes or scene edits in the player's world.
public static class OutfitChecks {
    static void Need(bool ok,string why){
        if(!ok)throw new InvalidOperationException("旅衣 · "+why);
    }
    static DewLedger Copy(DewLedger d)=>DewLedger.Decode(JsonUtility.ToJson(d));
    static void Exchanges(){
        int count=TravelOutfit.All.Length;
        Need(count==IslandFolk.Names.Length+1 && count<=31,"catalog and makers");
        var old=DewLedger.Decode("{\"dew\":23,\"owned\":585,\"worn\":[0,3,6,9]}");
        Need(old.HasOutfit(0) && old.outfits==0 && old.outfit==0 && old.dew==23,"legacy save");
        Need(!old.ChangeOutfit(2) && !old.AcquireOutfit(-1,2) && !old.AcquireOutfit(7,2) &&
            !old.AcquireOutfit(1,-1) && !old.AcquireOutfit(1,count) && !old.AcquireOutfit(2,0),"bounds");
        Need(!old.AcquireOutfit(1,1) && old.AcquireOutfit(0,1) && old.dew==23,"welcome gift");
        Need(old.AcquireOutfit(0,2) && old.dew==11 && !old.AcquireOutfit(1,2),"purchase once");
        Need(old.ChangeOutfit(0) && !old.ChangeOutfit(0) && old.ChangeOutfit(1),"restore");
        var saved=Copy(old);
        Need(saved.dew==11 && saved.outfits==6 && saved.outfit==1 && saved.HasOutfit(2) &&
            saved.owned==old.owned && saved.worn.SequenceEqual(old.worn),"jewellery and save");
        saved.outfit=3;saved.outfits|=1|(1<<21);
        Need(Copy(saved).outfit==0 && Copy(saved).outfits==6,"unknown or locked selection");
        saved.outfits=-1;
        Need(Copy(saved).outfits==0 && Copy(saved).outfit==0,"corrupt ownership cannot unlock everything");
        for(int id=2;id<count;id++){
            int amount=TravelOutfit.All[id].price;
            Need(amount>0,"paid cut");
            for(int who=0;who<count-1;who++){
                var bag=new DewLedger{dew=amount-1};
                Need(!bag.AcquireOutfit(who,id) && bag.outfits==0 && bag.dew==amount-1,"short funds");
                bag.dew++;
                Need(bag.AcquireOutfit(who,id) && bag.outfit==id && bag.dew==0,"exact price");
                bag.dew=99;
                Need(!bag.AcquireOutfit(who,id) && bag.dew==99,"repeat purchase");
            }
            var gift=new DewLedger();
            gift.story[id-1]=DewLedger.Steps(id-1)-1;
            Need(!gift.AcquireOutfit(id-1,id),"story still in progress");
            gift.story[id-1]++;
            gift=Copy(gift);
            gift.dew=90;
            Need(!gift.AcquireOutfit(0,id) && gift.dew==90,"no charge elsewhere for a ready gift");
            gift.dew=0;
            Need(gift.AcquireOutfit(id-1,id) && gift.dew==0 && gift.outfit==id,"story gift");
        }
    }
    // Check the actual deformed vertices against the portrait's view, not
    // the imported bind-pose bounds. The wing tips may extend past a close-up.
    static void Framing(Spirit actor,SkinnedMeshRenderer[] skins){
        var baked=new Mesh();
        var points=new System.Collections.Generic.List<Vector3>();
        try{
            for(int i=0;i<8;i++){
                actor.Put(Vector3.down*40,i*45,0,0,.38f+i*.56f,-40);
                foreach(bool detail in new[]{false,true}){
                    DewPortrait.OutfitFrame(actor,detail,out var center,out var offset);
                    var frame=Matrix4x4.TRS(center+offset,Quaternion.LookRotation(-offset),Vector3.one).inverse;
                    float height=Mathf.Tan(16*Mathf.Deg2Rad);
                    foreach(var skin in skins){
                        if(detail && skin.name!="Top" && skin.name!="Bottom" && skin.name!="Face")continue;
                        if(skin.name=="Wings")continue;
                        skin.BakeMesh(baked,true);
                        baked.GetVertices(points);
                        var convert=frame*skin.localToWorldMatrix;
                        foreach(var p in points){
                            var q=convert.MultiplyPoint3x4(p);
                            if(q.z<=0 || Mathf.Abs(q.y)>=q.z*height || Mathf.Abs(q.x)>=q.z*height*720/816)
                                throw new InvalidOperationException($"Fitting crop: {actor.Male}, {skin.name}, {detail}, {i}, {q}");
                        }
                    }
                }
            }
        }finally{UnityEngine.Object.DestroyImmediate(baked);}
    }
    static void Fit(DewCraft craft,bool male){
        var actor=new Spirit(male);
        try{
            var ledger=new DewLedger{dew=91};
            var dress=new DewDress(true);
            var skins=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var cloth=skins.Where(s=>s.name=="Top" || s.name=="Bottom").ToArray();
            Need(cloth.Length==2 && cloth.All(s=>s.sharedMesh.GetVertexAttributeDimension(VertexAttribute.TexCoord2)==3),
                "rest-space coordinates for both garments");
            var wings=skins.Single(s=>s.name=="Wings");
            var mp=new MaterialPropertyBlock();
            actor.Put(Vector3.zero,14,0,0,.32f,0);
            for(int id=1;id<TravelOutfit.All.Length;id++){
                dress.Pose(actor,craft,ledger,costume:id);
                foreach(var skin in skins){
                    skin.GetPropertyBlock(mp);
                    var cut=mp.GetVector("_SilkCut");
                    Need(cloth.Contains(skin)?cut.x==id && cut.y==(male?1:0):cut.x==0,"dye "+skin.name);
                }
                Need(ledger.dew==91 && ledger.outfits==0 && ledger.outfit==0,"preview is local");
                wings.GetPropertyBlock(mp,0);
                Need(Mathf.Abs(mp.GetColor("_WingDye").a-.69f)<.001f,"matched wing tint");
                var collar=actor.root.Find("旅衣 · "+TravelOutfit.All[id].name);
                Need(collar && collar.gameObject.activeSelf && collar.GetComponent<MeshFilter>().sharedMesh.vertexCount>48,
                    "collar geometry "+id);
                dress.Pose(actor,craft,ledger,preview:6,costume:id);
                Need(!collar.gameObject.activeSelf,"brooch takes precedence");
                dress.Pose(actor,craft,ledger,preview:9,costume:id);
                wings.GetPropertyBlock(mp,0);
                Need(collar.gameObject.activeSelf && Mathf.Abs(mp.GetColor("_WingDye").a-.83f)<.001f,
                    "wing jewellery takes precedence");
            }
            dress.Pose(actor,craft,ledger);
            foreach(var skin in cloth)Need(!skin.HasPropertyBlock(),"original fabric");
            wings.GetPropertyBlock(mp,0);
            Need(mp.isEmpty,"original wings");
            Framing(actor,skins);
        }finally{UnityEngine.Object.DestroyImmediate(actor.root.gameObject);}
    }
    [MenuItem("Kongling/Player/Check travel outfits")]
    public static void Run(){
        Exchanges();
        using var craft=new DewCraft();
        Fit(craft,false);Fit(craft,true);
        var icons=SatchelArt.OutfitIcons();
        try{Need(icons.width==icons.height*TravelOutfit.All.Length,"swatch count");}
        finally{UnityEngine.Object.DestroyImmediate(icons);}
        Debug.Log("PASS travel outfits: seven makers, purchases, gifts, saves and both travelers.");
    }
}
#endif

#if VALE_REVIEW
#if !UNITY_EDITOR
using UnityEngine;
#endif

// Run Review.exe -batchmode -nographics -costumes [-male] after ValePlayCheck.Build.
// The isolated editor can run the same check via ArrivalPreview -costumes.
public sealed partial class IslandGame {
    System.Collections.IEnumerator OutfitVisit(){
        System.Collections.IEnumerator Tap(KeyCode key){
            ReviewControls.Frame(key);
            yield return null;
            ReviewControls.Frame();
            yield return null;
        }
        bool Dressed(int id){
            int pieces=0;
            var block=new MaterialPropertyBlock();
            foreach(var skin in self.root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(skin.name!="Top" && skin.name!="Bottom")continue;
                skin.GetPropertyBlock(block);
                if(block.GetVector("_SilkCut").x!=id)return false;
                pieces++;
            }
            return pieces==2;
        }
        checkingSteps=true;
        try{
            ReviewControls.Frame();
            FieldNeed(!duel.Active && current==0 && villagers?.Actor!=null,"resident and tailor ready");
            for(int i=0;i<16 && !LocalPrompt;i++){
                var at=villagers.Actor.Foot;
                p=motor.Reset(at+Quaternion.Euler(0,45*(i%8),0)*villagers.Actor.Forward*(i<8?1.95f:1.1f));
                var d=at-p;
                face=yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                up=travelSpeed=0;velocity=Vector3.zero;pitch=11;
                for(int wait=0;wait<3;wait++)yield return null;
            }
            FieldNeed(LocalPrompt,"in speaking range");
            villageClick=IslandFolk.Choice.Next;
            yield return null;
            dew.dew=11;
            yield return Tap(KeyCode.I);
            FieldNeed(AtTailor && outfitChoice==1 && fitting!=null && Dressed(0),"gift preview leaves the hero unchanged");
            yield return Tap(KeyCode.K);
            yield return Tap(KeyCode.F);
            yield return Tap(KeyCode.Tab);
            yield return Tap(KeyCode.Return);
            FieldNeed(AtTailor && outfitDetail && compareOutfit && dew.outfit==0 && !CanStudy,"no purchase during comparison");
            yield return Tap(KeyCode.Tab);
            yield return Tap(KeyCode.Return);
            FieldNeed(dew.outfit==1 && Dressed(1) && dew.dew==11,"welcome gift on both pieces");
            yield return Tap(KeyCode.RightArrow);
            yield return Tap(KeyCode.Return);
            FieldNeed(dew.outfit==1 && !dew.HasOutfit(2) && dew.dew==11,"insufficient rain");
            dew.dew=30;
            yield return Tap(KeyCode.Return);
            yield return Tap(KeyCode.Return);
            var saved=DewLedger.Load();
            FieldNeed(saved.outfit==2 && saved.outfits==6 && saved.dew==18 && Dressed(2),"one purchase, one charge and persistent selection");
            yield return Tap(KeyCode.B);
            FieldNeed(!AtTailor && TalkingToLocal && !tradeOpen,"B back to resident");
            yield return Tap(KeyCode.K);
            FieldNeed(CanStudy,"other resident shops still accessible");
            yield return Tap(KeyCode.B);
            villageClick=IslandFolk.Choice.Leave;
            yield return null;
            yield return null;
            FieldNeed(!TalkingToLocal && CanPack,"left the shop");
            yield return Tap(KeyCode.B);
            FieldNeed(packMode==PackMode.Bag,"B opens the satchel");
            yield return Tap(KeyCode.I);
            FieldNeed(packMode==PackMode.Wardrobe && outfitChoice==2,"personal wardrobe");
            yield return Tap(KeyCode.UpArrow);
            yield return Tap(KeyCode.Return);
            FieldNeed(Dressed(0) && DewLedger.Load().outfit==0 && dew.dew==18,"original restored without a charge");
            yield return Tap(KeyCode.RightArrow);
            yield return Tap(KeyCode.Return);
            FieldNeed(Dressed(1) && dew.dew==18,"free re-equip");
            yield return Tap(KeyCode.DownArrow);
            yield return Tap(KeyCode.Return);
            FieldNeed(!PackShowing && requestedOutfit==3 && requestedShore==0 &&
                !dew.HasOutfit(3) && dew.dew==18,"unowned look guides to the local instead of spending rain");
            villageClick=IslandFolk.Choice.Next;
            yield return null;
            yield return Tap(KeyCode.I);
            FieldNeed(AtTailor && outfitChoice==3,"maker remembers the requested outfit");
            yield return Tap(KeyCode.Return);
            saved=DewLedger.Load();
            FieldNeed(Dressed(3) && saved.dew==2 && saved.outfit==3 && saved.outfits==14,
                "second purchase persists and appears on the traveler");
            yield return Tap(KeyCode.Escape);
            FieldNeed(!AtTailor && TalkingToLocal,"Escape closes fitting only");
        }finally{ReviewControls.Stop();checkingSteps=false;}
    }
}
#endif
