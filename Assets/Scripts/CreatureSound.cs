using UnityEngine;
using Fx=IslandSound.Fx;
using Feature=WildAtlas.Feature;
using Cover=WildAtlas.Cover;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static Fx Companion(int id)=>id switch {
        0=>Fx.Hare,1=>Fx.Fawn,2=>Fx.Fox,3=>Fx.Finch,4=>Fx.Owl,5=>Fx.Whales,_=>Fx.Bubbles
    };
    static Fx Witness(int id)=>id switch {
        0=>Fx.Hare,3=>Fx.Finch,6=>Fx.Fawn,2=>Fx.Fire,5=>Fx.Chimes,8=>Fx.Axle,_=>Fx.Leaves
    };
    // Each letter advances once. Match sounds to the actions described in
    // the new line, even when the player uses the quest camera instead of F8.
    void LetterSound(int chapter,int step){
        if(step==0){
            var first=chapter switch {
                0=>Fx.Thunder,1=>Fx.Paper,2=>Fx.Ceramic,3=>Fx.Flap,
                4=>Fx.Cloth,5=>Fx.Finch,_=>Fx.Bark
            };
            CloseSound(first,chapter==0?.194f:.155f);
            return;
        }
        switch(chapter){
            case 0:CloseSound(step==2?Fx.Grass:Fx.Hare,.184f);break;
            case 1:
                CloseSound(Fx.Paper,.16f);
                if(step==2)CloseSound(Fx.Soil,.195f,.86f);
                break;
            case 2:
                if(step==2)CloseSound(Fx.Bark,.227f,.72f);
                if(step==3)CloseSound(Fx.Ripple,.215f);
                break;
            case 3:if(step<4)CloseSound(Fx.Flap,.13f);break;
            case 4:if(step==3)CloseSound(Fx.Cloth,.22f,.79f);break;
            case 5:if(step==3)CloseSound(Fx.Whales,.21f,.87f);break;
            case 6:CloseSound(step==7?Fx.Paper:Fx.Shutter,.218f);break;
        }
    }
    void AnswerWitness(int id){
        if(kin==null || id<0 || id>=kin.Sites.Length)return;
        sound?.Reply(Witness(id),kin.Subject(id),.26f,19,.35f);
    }
    bool movedPet,flockNear;
    float oldPetStep,oldOpening,beeIn,brushIn;
    int audibleSea=-1;
    void ListenToLife(float dt,float under){
        if(ritual.AtWindow){
            if(ritual.TurnAge>0 && oldWindow<=0)CloseSound(Fx.Axle,.14f,1.19f);
            oldWindow=ritual.TurnAge;
        }else oldWindow=0;
        if(buddy && buddy.gameObject.activeInHierarchy && petId>=0){
            bool step=pace>.1f && petId<3 && grounded && !swimming;
            if(step && movedPet && stride<oldPetStep)
                sound.Play(petId==1?Fx.Hoof:Fx.Grass,buddy.position,.065f,10,.16f,petId==1?1:1.36f);
            movedPet=step;oldPetStep=stride;
            if((petIn-=dt)<=0){
                petIn=sound.Range(11,22);
                sound.Play(Companion(petId),buddy.position,.13f,12,2);
                if(petId==3 || petId==4)sound.Play(Fx.Flap,buddy.position,.12f,12,.8f);
            }
        }
        if(deep.Active){
            if(audibleSea!=deep.Isle){audibleSea=deep.Isle;oldOpening=fishIn=0;flockNear=false;}
            if((fishIn-=dt)<=0){
                fishIn=.25f;
                bool near=deep.NearSchool(p,out var at);
                if(near && !flockNear)sound.Play(Fx.Shoal,at,.26f,12,1.23f);
                flockNear=near;
                deep.HarborSound(sound,p);
                deep.GardenSound(sound,p,travelSpeed);
            }
            if(Abs(deep.Story.Opening-oldOpening)>.05f){
                var fx=deep.Isle==TideMoment.Shell?Fx.Ceramic:Fx.Axle;
                sound.Play(fx,deep.Encounter,.19f,18,1.58f,.67f);
                oldOpening=deep.Story.Opening;
            }
            deep.ListenToRelic(sound);
            return;
        }
        flockNear=false;audibleSea=-1;
        if(under>.43f){
            sound.Play(Fx.Bubbles,p,.125f,12,4.32f);
            if(current==1)sound.Play(Fx.Clock,Spring(1),.19f,15,1.36f,.72f);
            return;
        }
        if((brushIn-=dt)<=0){
            brushIn=.11f;
            if(travelSpeed>.45f)meadow.wild.BrushSound(sound,meadow.chart,current,p,travelSpeed,false);
            if(paired && friend.root.gameObject.activeInHierarchy && room.Friend.speed>.45f && (p-other).sqrMagnitude<16*16){
                meadow.chart.Floor(other,out int neighbor);
                if(HiddenCove.Above(other))neighbor=HiddenCove.Index;
                meadow.wild.BrushSound(sound,meadow.chart,neighbor,other,room.Friend.speed,true);
            }
        }
        if(current>=0 && dew!=null && grove.Island==current && (beeIn-=dt)<=0){
            beeIn=.55f;
            int slot=grove.Nearest(dew,p);
            if(slot>=0 && dew.shoots[grove.Patch(slot)]<=0){
                sound.Play(Fx.Bee,grove.At(slot)+Vector3.up*.46f,.064f,9,10);
                beeIn=sound.Range(12,22);
            }
        }
        if(current==4)sound.Play(Fx.Fire,meadow.stories.TeaTable+Vector3.up*.51f,.087f,11,2.88f);
        if(kin!=null && kin.Island>=0 && !study.Showing && trial==null)kin.MovingSound(sound,p);
        if(kin!=null && kin.Island>=0 && !study.Showing && trial==null && (creatureIn-=dt)<=0){
            int nearest=-1;
            float best=1;
            for(int i=0;i<9;i++){
                if(i==BreezeTrial.Site(kin.Island))continue;
                float range=i==3?25:i==6?13:i==0?7:i==5?9:4;
                float d=(kin.Sites[i]-p).sqrMagnitude/(range*range);
                if(d<best){best=d;nearest=i;}
            }
            creatureIn=nearest<0?.55f:sound.Range(5.8f,12.6f);
            if(nearest>=0){
                var q=kin.Subject(nearest);
                Fx fx=nearest%3==1?Fx.Leaves:Witness(nearest);
                sound.Play(fx,q,nearest==3?.19f:nearest%3==0?.125f:.069f,nearest==3?28:16,1);
                if(nearest==3)sound.Play(Fx.Flap,q,.09f,12,1.5f);
            }
        }
        if(OnDeck){
            for(int i=0;i<DewLedger.Plots;i++){
                var q=craft.Home+DewCraft.Plot(i);
                if(dew.garden[i]==2)sound.Play(Fx.Bamboo,q+Vector3.up*1.6f,.128f,15,6.3f);
                if(dew.garden[i]==5)sound.Play(Fx.Fire,q+Vector3.up,.06f,9,3.41f);
                if(dew.garden[i]==8)sound.Play(Fx.Axle,q,.075f,10,4.1f);
            }
        }
        if(vista && vista.gameObject.activeInHierarchy){
            if(vistaId==2)sound.Play(Fx.Wings,vista.position,.14f,44,2.68f,.68f);
            if(vistaId==3)sound.Play(Fx.Leaves,vista.position,.18f,27,1.52f);
            if(vistaId==5)sound.Play(Fx.Whales,vista.position,.25f,59,13.6f);
            if(vistaId==6)sound.Play(Fx.Ripple,vista.position,.17f,24,2.23f);
        }
    }
    void TouchTide(){
        Fx effect=deep.Isle switch {
            TideMoment.Shell=>Fx.Ceramic,TideMoment.Letter=>Fx.Paper,TideMoment.Ship=>Fx.Axle,
            TideMoment.Bubbles=>Fx.Keys,TideMoment.Pearl=>Fx.Drops,
            TideMoment.Door=>Fx.Axle,_=>Fx.Bubbles
        };
        sound.Reply(effect,deep.Encounter,.27f,24,.31f,.81f);
    }
}

internal sealed partial class ShoreKin {
    // Track movement of the models themselves. Story waypoints stay fixed
    // when a nervous animal steps aside or its companion returns.
    readonly Vector3[] lastHeard=new Vector3[4];
    internal void MovingSound(IslandSound audio,Vector3 player){
        for(int k=0;k<4;k++){
            if(k==3?Island!=0 || !HasVisit(0):!Living(k*3))continue;
            var animal=k==3?returned[0]:models[k*3];
            if(!animal || !animal.gameObject.activeInHierarchy)continue;
            var pos=animal.position;
            var d=pos-lastHeard[k];
            if(d.sqrMagnitude<.32f*.32f)continue;
            lastHeard[k]=pos;
            if(d.sqrMagnitude>3*3 || (pos-player).sqrMagnitude>13*13)continue;
            if(k==1)audio.Play(Fx.Flap,pos,.095f,14,1.21f);
            else if(k==2)audio.Play(Fx.Hoof,pos,.114f,13,.28f);
            else if(d.y<.06f)audio.Play(Fx.Grass,pos,.088f,12,.25f,1.35f);
        }
    }
}

internal sealed partial class WildPlaces {
    // Called by the same proximity test that opens the flowers, lifts
    // the kites and sets the shelter's props moving for either traveller.
    static void SiteSound(IslandSound audio,Scene s){
        var q=s.where;
        var turn=s.stop.rotation;
        void At(Fx kind,float height,float volume,float pitch=1,float z=0){
            var at=q+turn*new Vector3(0,height,z)*s.stop.size;
            audio.Play(kind,at,volume,s.Large?23:15,.81f,pitch);
        }
        switch(s.stop.feature){
            case Feature.Refuge:
                switch(s.stop.island){
                    case 0:At(Fx.Paper,1.43f,.21f,1,-1);break;
                    case 1:At(Fx.Axle,3.35f,.18f,.72f,1.58f);At(Fx.Soil,1.2f,.066f,1.44f);break;
                    case 2:At(Fx.Cloth,1.44f,.22f);At(Fx.Bark,1,.117f,1.36f);break;
                    case 3:At(Fx.Paper,2.83f,.165f,1.28f);At(Fx.Leaves,2,.1f);break;
                    case 4:At(Fx.Clock,8.81f,.176f,.77f,.9f);break;
                    case 5:At(Fx.Rigging,4,.202f);At(Fx.Axle,1,.11f,.8f);break;
                    case 6:At(Fx.Ripple,1.2f,.155f,.69f);At(Fx.Chimes,2,.107f,.81f);break;
                }
                break;
            case Feature.Nursery:At(Fx.Drops,.54f,.204f);break;
            case Feature.MossLog:At(Fx.Litter,.23f,.11f);break;
            case Feature.Birdhouse:At(Fx.Flap,2.83f,.16f);break;
            case Feature.StoneGate:At(Fx.Leaves,3.52f,.146f,1.14f);break;
            case Feature.Tea:At(Fx.Fire,.52f,.12f);At(Fx.Ceramic,.72f,.117f);break;
            case Feature.Kites:At(Fx.Cloth,4.64f,.167f,.72f);break;
            case Feature.Cairn:At(Fx.Fire,2.34f,.083f);break;
            case Feature.Apiary:At(Fx.Bee,.91f,.12f);break;
            case Feature.Tidal:At(Fx.Ripple,.62f,.13f,.82f);At(Fx.Axle,.74f,.073f);break;
            case Feature.Dial:At(Fx.Clock,1.3f,.128f);break;
            case Feature.MoonBloom:At(Fx.Drops,1.78f,.16f,.78f);break;
            case Feature.Pipes:At(Fx.Bamboo,1.49f,.21f,.9f+s.model%3*.15f);break;
            case Feature.Geode:At(Fx.Ceramic,1.63f,.147f,1.5f);break;
            case Feature.Conch:At(Fx.Ripple,1.13f,.146f,.55f);break;
        }
    }
    int lastFlock=-1;
    float nextField;
    bool leaping,startled;
    Vector3 lastBramble,lastSnail;
    // The outer shores share one flock. Sample the visible bodies after Roam
    // positions them, and forget motion history when they move to a new shore.
    internal void ListenToRim(IslandSound audio,Vector3 feet,float dt){
        if(flockAt<0){lastFlock=-1;return;}
        int island=flockAt;
        bool arrival=island!=lastFlock;
        if(!arrival && (nextField-=dt)>0)return;
        nextField=.09f;
        var rim=atlas.rims[island];
        lastFlock=island;
        int bird=-1;
        float best=26*26;
        for(int i=0;i<5;i++){
            float d=(rimFlock[i].root.position-feet).sqrMagnitude;
            if(d<best){best=d;bird=i;}
        }
        if(bird>=0){
            var q=rimFlock[bird].root.position;
            audio.Play(Fx.Swift,q,.168f,28,7.15f,.93f+bird*.035f);
            if(alarm[bird]>.12f)audio.Play(Fx.Flap,q,.116f,14,1.24f);
        }
        var frog=rimFlock[5].root.position;
        bool air=frog.y>rim.Surface(frog)+.036f;
        if(!arrival && leaping && !air){
            audio.Play(Fx.Grass,frog,.109f,11,.49f,1.32f);
            audio.Play(Fx.Frog,frog,.131f,15,7.8f);
        }
        leaping=air;
        var bramble=rimFlock[6].root.position;
        bool alert=alarm[6]>.16f;
        if(alert && (arrival || !startled))audio.Play(Fx.Nose,bramble,.143f,11,2.4f);
        startled=alert;
        if(!arrival && (bramble-lastBramble).sqrMagnitude>.0016f)
            audio.Play(Fx.Leaves,bramble,.072f,10,.89f,1.31f);
        var snail=rimFlock[7].root.position;
        if(!arrival && (snail-lastSnail).sqrMagnitude>.0001f)
            audio.Play(Fx.Leaves,snail,.026f,6,3.3f,1.38f);
        lastBramble=bramble;lastSnail=snail;
    }
    // Plants are GPU instances. Reuse their existing cells for a cheap
    // near-field query instead of adding thousands of trigger colliders.
    internal void BrushSound(IslandSound audio,Chart chart,int island,Vector3 at,float speed,bool guest){
        int rim=island>=0?-1:RimSurface.Near(chart,at,1.25f);
        if(island<0 && rim<0)return;
        var cells=rim<0?atlas.regions[island].cells:chart.rim[rim].cells;
        float best=1;
        Vector3 source=default;
        Fx material=Fx.Leaves;
        foreach(var cell in cells){
            if(cell.bounds.SqrDistance(at)>16)continue;
            foreach(var plant in cell.plants){
                var k=plant.kind;
                if(k==Cover.Stones || k==Cover.Mushroom)continue;
                bool tall=k==Cover.Hazel || k==Cover.Sapling || k==Cover.Reeds;
                var d=at-plant.foot;
                float scale=Abs(plant.pose.m11);
                if(d.y<-.85f || d.y>(tall?2.35f:.68f)*scale)continue;
                float width=.34f+(tall?.74f:.41f)*scale;
                float rank=(d.x*d.x+d.z*d.z)/(width*width);
                if(rank>=best)continue;
                best=rank;source=plant.foot;
                material=k==Cover.Deadwood?Fx.Twig:k==Cover.Grass?Fx.Grass:Fx.Leaves;
            }
        }
        if(best<1)audio.Motion(guest,material,source,(guest?.67f:1)*(1-.56f*best)*Lerp(.064f,.174f,speed/9),13,.33f);
    }
}

public sealed partial class DeepSea {
    internal float EffectsVolume {get;set;}=1;
    // Phase at the squeeze of the bell, sweep of the tail or downstroke
    // of the wing in ReefStroke.cginc. Family 5 is the little guide fish.
    static readonly (Fx kind,float phase,float gain,float reach,float gap,Vector3 at)[] fins={
        (Fx.Mantle,1.26f,.076f,10,1.12f,new Vector3(0,-.36f,0)),
        (Fx.Dart,2.07f,.093f,11,.97f,new Vector3(0,0,-1)),
        (Fx.Dorsal,1.33f,.061f,10,1.13f,new Vector3(0,.36f,0)),
        (Fx.Ray,4.24f,.151f,15,1.63f,new Vector3(0,0,-.44f)),
        (Fx.Turtle,3.48f,.129f,13,1.08f,new Vector3(0,-.12f,.41f)),
        (Fx.Dart,1.04f,.059f,10,1.16f,new Vector3(0,0,-.5f)),
        (Fx.Reed,2.48f,.091f,11,.87f,new Vector3(0,0,-1.2f))
    };
    readonly float[] lastFin=new float[38];
    float heardTime=-1;
    int tautLines;
    int FirstFry=>isle==TideMoment.Whale?1:26;
    internal void ListenToFins(IslandSound audio,Vector3 feet,bool reset){
        float dt=previousTime-heardTime;
        heardTime=previousTime;
        bool live=!reset && dt>0 && dt<=.32f;
        if(isle==TideMoment.Whale && live){
            TailSound(audio,animals[0],previousTime,dt,false);
            if(Duet && joining>.6f)TailSound(audio,companion,previousTime*1.33f+1.61f,dt*1.33f,true);
        }
        // Remember every stroke even while out of range. A fast school
        // crossing the camera can sound at most once per family per frame.
        void Swish(int from,int to,int family){
            var fin=fins[family];
            int closest=-1;
            float best=fin.reach*fin.reach;
            Vector3 point=default;
            for(int j=from;j<to;j++){
                float phase=Repeat(beat[j]*(family==2?3:1)-fin.phase,Tau);
                bool crossed=phase<lastFin[j];
                lastFin[j]=phase;
                if(!live || !crossed || alarm[j]<.035f)continue;
                var animal=animals[j];
                if(!animal || !animal.gameObject.activeInHierarchy)continue;
                var at=animal.TransformPoint(fin.at);
                float d=(at-feet-Y).sqrMagnitude;
                if(d<best){best=d;closest=j;point=at;}
            }
            if(closest<0)return;
            float strength=.39f+.61f*alarm[closest];
            float size=family==5?1:animals[closest].localScale.x/AdultSize[family];
            audio.Play(fin.kind,point,fin.gain*strength,fin.reach,fin.gap,1.16f-.16f*size);
        }
        if(isle!=TideMoment.Whale)Swish(0,FirstFry,isle);
        Swish(FirstFry,animals.Length,5);
        int pulled=0;
        for(int j=0;j<ferryLights.Count;j++){
            var boat=ferryLights[j];
            if(boat.speed.sqrMagnitude<.0324f)continue;
            int bit=1<<j;
            pulled|=bit;
            if(!live || (tautLines&bit)!=0)continue;
            audio.Play(Fx.Rigging,boat.hull.TransformPoint(boat.eye),.113f,13,.73f,.68f);
            audio.Play(Fx.Ripple,boat.hull.position,.074f,11,.54f,.69f);
        }
        tautLines=pulled;
    }
    static void TailSound(IslandSound audio,Transform whale,float t,float dt,bool calf){
        var rest=ForestMesh.Fluke(1,.6f,.52f);
        // At the fastest part of the downstroke, halfway between the tips.
        if(Repeat(t*1.93f+rest.z*.67f-PI,Tau)>=dt*1.93f)return;
        rest.x=0;
        var at=whale.TransformPoint(WhaleBody.Stroke(rest,t));
        audio.Play(Fx.Fluke,at,calf?.096f:.165f,calf?15:21,0,calf?1.13f:.88f);
    }
    internal void ListenToRelic(IslandSound audio){
        if(!moving || !moving.gameObject.activeInHierarchy)return;
        if(isle==TideMoment.Bubbles && Story.Rise>0 && Story.Rise<1)
            audio.Play(Fx.Bubbles,moving.position,.204f,22,1.24f);
        if(isle==TideMoment.Ship)audio.Play(Fx.Rigging,moving.position,.089f,19,5.46f,.59f);
    }
    // Store local clapper positions while building each arch, including
    // the separate bells on the sides of the two covered passages.
    readonly System.Collections.Generic.List<Vector3> gardenBells=new System.Collections.Generic.List<Vector3>();
    bool BellNear(Vector3 player,float reach,out Vector3 point){
        point=default;
        float best=reach*reach;
        var local=player+Y-Origin;
        foreach(var center in gardenBells){
            float d=(center-local).sqrMagnitude;
            if(d<best){best=d;point=Origin+center;}
        }
        return best<reach*reach;
    }
    internal void GardenSound(IslandSound audio,Vector3 player,float speed){
        if(speed<.5f)return;
        if(BellNear(player,4.6f,out var bell))audio.Play(Fx.Ceramic,bell,.142f,15,3.9f,.58f);
        float bend=Resistance(player);
        if(bend>.14f)audio.Play(Fx.Shoal,player+Y,.155f*bend,12,.64f,.62f);
    }
    internal void AnswerSound(IslandSound audio,Vector3 player){
        if(answering<0){
            string place=Nearby(player);
            if(place==null && BellNear(player,14,out var bell))
                audio.Reply(Fx.Chimes,bell,.215f,25,.6f,.52f);
            else audio.Reply(Fx.Drops,place==Caves[isle]?Pearl:Ruin,.27f,28,.6f,.66f);
            return;
        }
        var fx=isle switch {0=>Fx.Keys,1=>Fx.Paper,2=>Fx.String,3=>Fx.Ripple,
            4=>Fx.Bubbles,5=>Fx.Shoal,_=>Fx.Ceramic};
        audio.Reply(fx,residents[2*answering].position,.3f,26,.51f,.8f);
    }
    internal void HarborSound(IslandSound audio,Vector3 player){
        foreach(var animal in residents){
            if(!animal || (animal.position-player).sqrMagnitude>25)continue;
            audio.Play(isle==0?Fx.Clock:isle==4?Fx.Bubbles:Fx.Shoal,
                animal.position,.113f,14,3.73f,.77f);
            break;
        }
    }
    internal bool NearSchool(Vector3 point,out Vector3 at){
        float best=16;
        at=default;
        for(int j=FirstFry;j<animals.Length;j++){
            var fish=animals[j];
            if(!fish || !fish.gameObject.activeInHierarchy)continue;
            float d=(fish.position-point).sqrMagnitude;
            if(d<best){best=d;at=fish.position;}
        }
        return best<16;
    }
}

// Give each form its material and moving part, including duplicate story
// forms in different chapters. A clock can be heard before it is examined.
internal sealed partial class Keepsakes {
    static Fx MaterialSound(Form form)=>form switch {
        Form.Clock or Form.Compass or Form.Scope=>Fx.Clock,
        Form.Lamp or Form.Candle=>Fx.Fire,
        Form.Chair or Form.Wheel or Form.Boat or Form.Box=>Fx.Axle,
        Form.Cup or Form.Teapot or Form.Glass or Form.Bottle or Form.Mirror=>Fx.Ceramic,
        Form.Key or Form.Cage or Form.Anchor or Form.Locket or Form.Crown=>Fx.Keys,
        Form.Book or Form.Letter or Form.Plane or Form.Ticket=>Fx.Paper,
        Form.Pen=>Fx.Quill,
        Form.Kite or Form.Fan or Form.Umbrella or Form.Mask=>Fx.Cloth,
        Form.Leaf or Form.Flower=>Fx.Leaves,
        Form.Bird=>Fx.Flap,
        Form.Paddle=>Fx.Oar,Form.WateringCan=>Fx.Ripple,
        Form.Chime or Form.Bell=>Fx.Chimes,
        Form.Drum=>Fx.Drum,Form.Star or Form.Moon=>Fx.String,
        Form.Shell=>Fx.Drops,
        _=>Fx.Bark
    };
    internal void Resonate(IslandSound audio){
        if(focus?.view==null)return;
        var form=Stories[focus.index].form;
        audio.Reply(MaterialSound(form),focus.view.Center,.26f,21,.22f);
    }
    internal void NearbySound(IslandSound audio,Vector3 at){
        foreach(var patch in patches){
            if(!patch.visible)continue;
            foreach(var site in patch.sites){
                if(site?.view==null)continue;
                var form=Stories[site.index].form;
                if(form!=Form.Clock && form!=Form.Candle && form!=Form.Chime)continue;
                var point=site.view.Center;
                if((point-at).sqrMagnitude>25)continue;
                if(form==Form.Clock)audio.Play(Fx.Clock,point,.067f,10,1);
                else if(form==Form.Chime)audio.Play(Fx.Chimes,point,.069f,11,8.2f);
                else audio.Play(Fx.Fire,point,.047f,9,2.55f);
            }
        }
    }
}
