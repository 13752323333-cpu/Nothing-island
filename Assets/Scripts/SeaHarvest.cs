using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// A seed number belongs to a sea and a species, independently of the
// currently loaded terrain, the journal pin and the surface herb patches.
public sealed partial class DeepSea {
    internal const int HarvestCount=DewLedger.SeaKinds+DewLedger.SeaChests;
    static readonly Vector2[] Beds={
        new Vector2(5,-38),new Vector2(-15,-33),new Vector2(19,-22),
        new Vector2(-29,8),new Vector2(34,25),new Vector2(-21,51),
        new Vector2(-6,-23),new Vector2(23,56)
    };
    sealed class Harvest {
        internal Transform body,lid,light;
        internal float opening,shine;
        internal Vector3 Reach=>body.position+Vector3.up*1.27f;
    }
    readonly Harvest[] harvest=new Harvest[HarvestCount];
    Transform harvestOwner;
    internal bool HasHarvest=>Active && root && harvestOwner==root;
    internal Vector3 HarvestPoint(int slot)=>harvest[slot].Reach;
    internal static bool ReadyToGather(DewLedger book,int sea,int slot)=>slot<DewLedger.SeaKinds?
        book.seaRegrow[sea*DewLedger.SeaKinds+slot]<=0:!book.SeaOpen(sea,slot-DewLedger.SeaKinds);
    internal static string HarvestName(int slot)=>slot<DewLedger.SeaKinds?
        DewLedger.HerbName(DewLedger.Varieties+slot):slot==DewLedger.SeaKinds?"贝纹宝箱":"深潮宝箱";

    // Use the cooked bed rather than the mathematical height alone. Reject
    // rock overhangs and steep terrain before putting down the hinge.
    Vector3 FindBed(int slot){
        var seed=Beds[slot];
        int mask=1<<IslandContact.Layer;
        for(int n=0;n<180;n++){
            var local=Bottom(seed.x,seed.y);
            if(n>0){
                var drift=Rad(2.39996f*n+.37f*isle)*(1.27f*Sqrt(n));
                local=Bottom(seed.x+drift.x,seed.y+drift.z);
            }
            if(InGarden(local,3))continue;
            if(!Physics.Raycast(Origin+local+Y*2.1f,-Y,out var hit,4.2f,mask,QueryTriggerInteraction.Ignore) ||
                hit.normal.y<(slot<DewLedger.SeaKinds?.78f:.94f))continue;
            if(Physics.CheckCapsule(hit.point+Y*1.31f,hit.point+Y*4.6f,1.23f,mask,QueryTriggerInteraction.Ignore))continue;
            bool crowded=false;
            for(int j=0;j<slot;j++)if((harvest[j].body.position-hit.point).sqrMagnitude<81){crowded=true;break;}
            if(!crowded)return hit.point;
        }
        return Origin+Bottom(seed.x,seed.y);
    }
    static void SeaFlower(ForestMesh mesh,int k){
        var shade=C(DewLedger.SeaColors[k]);
        var stem=Color.Lerp(C(0x156e69),shade,.21f);
        int blades=6+k;
        for(int i=0;i<blades;i++){
            float a=i*2*PI/blades+k;
            var dir=Rad(a);
            var side=Vector3.Cross(Y,dir);
            var tip=dir*(.39f+.11f*Cos(3*a))+Y*(.55f+.25f*Sin(2*a+k)+k*.065f);
            var mid=dir*.36f+Y*(tip.y*.43f);
            var band=side*(.085f+.024f*(k%3));
            mesh.Quad(-Y*.09f,mid-band,tip,mid+band,Color.Lerp(stem,shade,.38f),3);
            mesh.Quad(-Y*.09f,mid+band,tip,mid-band,stem,3);
            mesh.Tube(mid,tip,.019f,.006f,shade,5,4,false);
        }
        for(int i=0;i<3;i++){
            var offset=Rad(i*2.39f+k)*(.18f*i);
            var heart=offset+Y*(1.26f-.24f*i+.14f*Sin(k));
            mesh.Tube(-Y*.13f,heart,.038f,.022f,stem,7,3,false);
            for(int j=0;j<5+k%3;j++){
                var petal=Rad(j*2*PI/(5+k%3)+i);
                var end=heart+petal*(k%2==0?.18f:.106f)+Y*(k%2==0?.067f:.20f);
                mesh.Tube(heart,end,.042f,.081f,shade,6,4,false);
                mesh.Oval(end,new Vector3(.078f,.067f,.078f),shade,4,7,4);
            }
            mesh.Oval(heart+Y*.084f,Vector3.one*.093f,C(0xffefaa),4);
        }
    }
    void PlantHarvest(DewLedger book){
        for(int i=0;i<HarvestCount;i++){
            bool chest=i>=DewLedger.SeaKinds;
            var site=harvest[i]=new Harvest();
            var foot=FindBed(i);
            var baseMesh=new ForestMesh(2483+i+31*isle);
            if(chest)CacheArt.Base(baseMesh,isle,true);else SeaFlower(baseMesh,i);
            var body=site.body=Add(baseMesh,HarvestName(i));
            var toward=Vector3.ProjectOnPlane(Arrival(isle)-foot,Y);
            body.SetPositionAndRotation(foot+Y*(chest?CacheArt.BodyLift-.12f:0),Quaternion.LookRotation(toward));
            Transform Part(ForestMesh m,string label,Vector3 offset){
                var t=Add(m,label);
                t.SetParent(body,false);t.localPosition=offset;
                return t;
            }
            if(chest){
                var cap=new ForestMesh(725+i);
                CacheArt.Lid(cap,isle,true);
                site.lid=Part(cap,"贝纹箱盖",new Vector3(0,.773f-CacheArt.BodyLift,-.458f));
                site.opening=ReadyToGather(book,isle,i)?0:1;
                body.gameObject.layer=IslandContact.Layer;
                var box=body.gameObject.AddComponent<BoxCollider>();
                box.center=Y*.39f;box.size=new Vector3(1.55f,.72f,.96f);
            }
            var motes=new ForestMesh(2070+i);
            Color tint=chest?C(0xffcd57):C(DewLedger.SeaColors[i]);
            for(int j=0;j<6;j++){
                var pt=Rad(j*2.4f)*(.14f+.05f*j)+Y*(.32f*j);
                motes.Oval(pt,Vector3.one*(.085f-j*.009f),tint,4,7,4);
            }
            site.light=Part(motes,"发光浮藻",Y*1.56f);
        }
        harvestOwner=root;
        Physics.SyncTransforms();
    }
    internal void TideHarvest(DewLedger book,float t,float dt){
        if(!HasHarvest)PlantHarvest(book);
        for(int i=0;i<HarvestCount;i++){
            var site=harvest[i];
            bool available=ReadyToGather(book,isle,i);
            if(site.lid){
                site.opening=MoveTowards(site.opening,available?0:1,dt*1.96f);
                site.lid.localRotation=Quaternion.Euler(-103*SmoothStep(0,1,site.opening),0,0);
            }else{
                float left=book.seaRegrow[isle*DewLedger.SeaKinds+i];
                float size=ShoreGrowth.Size(left);
                if(Abs(site.body.localScale.x-size)>.0001f)site.body.localScale=Vector3.one*size;
            }
            site.shine=MoveTowards(site.shine,available?1:0,dt*3.8f);
            if(site.light.gameObject.activeSelf!=(site.shine>0))site.light.gameObject.SetActive(site.shine>0);
            site.light.localScale=Vector3.one*SmoothStep(0,1,site.shine);
            if(site.light.gameObject.activeSelf){
                site.light.localPosition=Y*(1.68f+.19f*Sin(t*1.73f+i));
                site.light.localRotation=Quaternion.Euler(0,t*44+i*51,0);
            }
        }
    }
    internal int ClosestHarvest(DewLedger book,Vector3 feet,out float distance){
        int best=-1;
        distance=float.PositiveInfinity;
        if(!HasHarvest)return best;
        var from=feet+Y*.9f;
        for(int i=0;i<HarvestCount;i++){
            if(!ReadyToGather(book,isle,i))continue;
            var point=HarvestPoint(i);
            float d=(from-point).sqrMagnitude;
            if(d>=distance)continue;
            if(d<=16 && Physics.Linecast(from,point,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
            distance=d;best=i;
        }
        distance=Sqrt(distance);
        return best;
    }
}

public sealed partial class IslandGame {
    int diveTarget=-1;
    float diveGap,diveHudTop;
    bool DivePicking=>deep.Active && DewReady && CanForage && !PackBlocking && !dewOpen &&
        !deep.Story.Reading && !passage.Returning && !sailing;
    void StepSeaHarvest(){
        diveTarget=-1;
        if(!deep.Active || !DewReady)return;
        deep.TideHarvest(dew,clock,Time.deltaTime);
        if(!DivePicking)return;
        diveTarget=deep.ClosestHarvest(dew,p,out diveGap);
        if(diveTarget<0 || diveGap>3.4f || !Input.GetKeyDown(KeyCode.Z))return;
        int i=diveTarget;
        bool chest=i>=DewLedger.SeaKinds;
        string note=DeepSea.HarvestName(i);
        if(chest){
            int amount=dew.OpenSeaChest(deep.Isle,i-DewLedger.SeaKinds);
            if(amount==0){Say("雨露已满，宝箱已保留");return;}
            note+="    雨露 +"+amount;
        }else{
            if(!dew.PickSea(deep.Isle,i)){Say("这种草药已装满");return;}
            note+=" +1    "+TravelerVitals.Benefit(i+DewLedger.Varieties)+"    ·    B 服用";
        }
        dew.Save();deep.TideHarvest(dew,clock,0);
        sound.Reply(chest?IslandSound.Fx.Keys:IslandSound.Fx.Drops,deep.HarvestPoint(i),.43f,16);
        self.Cue(SpiritGestures.Gesture.CatchLight);Ring();Say(note);diveTarget=-1;
    }
    void DrawSeaHarvest(){
        if(!DivePicking || diveTarget<0 || !deep.HasHarvest)return;
        bool close=diveGap<=3.4f;
        if(!close && !HudDetails)return;
        var at=deep.HarvestPoint(diveTarget);
        var tint=diveTarget>=DewLedger.SeaKinds?UiGold:ForestMesh.C(DewLedger.SeaColors[diveTarget]);
        var rect=new Rect(26,diveHudTop,278,HudDetails?56:34);
        Card(rect,.85f,12,UiBorderSoft,UiMistDeep);
        string cue=close?(diveTarget>=DewLedger.SeaKinds?"Z 开启":"Z 采集"):
            (at.y<p.y-2?"下潜":at.y>p.y+3?"上浮":"靠近")+"  "+CeilToInt(diveGap)+" 米";
        DrawStyledText(new Rect(40,rect.y+4,251,24),DeepSea.HarvestName(diveTarget)+"    ·    "+cue,textLeft,16,tint,1);
        if(HudDetails)DrawStyledText(new Rect(40,rect.y+27,251,22),"水深 "+RoundToInt(DeepSea.Depth(at))+" 米    ·    Tab 查看海图",textLeft,13,UiIvory,1);
    }
}
