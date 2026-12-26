using UnityEngine;
using static UnityEngine.Mathf;
using Fx=IslandSound.Fx;
using Bed=IslandSound.Bed;

public sealed partial class IslandGame {
    IslandSound sound;
    float musicVolume=1,dropIn=3,wingIn,creatureIn=2,petIn=4,fishIn,leafIn=3;
    float lastWing,lastGuestWing,oldWindow,skyIn;
    bool heldRope;
    bool heardJournal,heardDew,wasRiding,wasSailing,wasResting,wasUnder;
    int heardPage=-1;
    readonly TravelNoise localNoise=new TravelNoise(),guestNoise=new TravelNoise();

    void OpeningSound(TravelerEntrance entrance){
        sound=new IslandSound(transform);
        quiet=PlayerPrefs.GetInt("isle.quiet",0)!=0;
        masterVolume=Clamp01(PlayerPrefs.GetFloat("isle.vol.master",1));
        ambientVolume=Clamp01(PlayerPrefs.GetFloat("isle.vol.ambient",1));
        musicVolume=Clamp01(PlayerPrefs.GetFloat("isle.vol.music",ambientVolume));
        ApplyAudioSettings();
        entrance.SelectionChanged+=male=>CloseSound(Fx.Drops,.28f,male?.91f:1.23f);
        entrance.Confirmed+=()=>CloseSound(Fx.String,.21f);
        StartCoroutine(Clearing());
        System.Collections.IEnumerator Clearing(){
            while(entrance && !enabled){
                float dt=Min(.08f,Time.unscaledDeltaTime);
                sound.Begin(Vector3.zero,dt,ambientVolume,false);
                sound.BedAt(Bed.Boughs,.105f);
                sound.End(dt,0,.32f*musicVolume,0);
                yield return null;
            }
        }
    }
    void CloseSound(Fx effect,float gain,float pitch=1){
        sound?.Play(effect,p,gain,16,.1f,pitch,true);
    }

    // The seven low hanging gardens are fixed. Only the upper seven
    // repeat with the sky tile. Use the same coordinates as their hulls.
    internal static int GardenAt(Vector3 position){
        if(position.y<54)return -1;
        for(int i=0;i<SkyIslands.Ledges.Length;i++){
            var d=position-SkyIslands.Center(i,position);
            float r=SkyIslands.Radii[i]*1.16f+2;
            if(d.y>=-4 && d.y<11 && d.x*d.x+d.z*d.z<r*r)return i;
        }
        return -1;
    }
    internal static int ScoreFor(int seaId,int island,int garden,int cloud,bool bellStage){
        if(seaId>=0)return 26+seaId;
        if(bellStage)return 9;
        if(garden>=0)return 12+garden;
        if(cloud>=0)return 7+cloud;
        return island>=0?island:11;
    }
    // The ground, stair, shelter and foliage share one coastal outline.
    static int RimAt(Chart chart,Vector3 position){
        int i=RimSurface.Near(chart,position,.38f);
        if(i<0 || i+IslandSound.RimStart>=IslandSound.Titles.Length)return -1;
        float height=position.y-chart.rim[i].Surface(position);
        return height< -2.7f || height>19?-1:i;
    }
    void ListenToWorld(float dt,int shore,int cloud,float dive,bool together,bool guestLow){
        float under=deep.Active?1:dive;
        bool page=menu || journalOpen || dewOpen;
        float hush=RainFinale.Hush(ritual);
        float mix=narrator.Mix*(1-hush);
        float gain=ambientVolume*mix*(page?.38f:1)*(1-.68f*forestLife.Calm);
        sound.Begin(view.transform.position,dt,gain,page);
        if(heardJournal!=journalOpen || heardDew!=dewOpen || (dewOpen && heardPage!=dewTab))
            CloseSound(Fx.Paper,.15f);
        heardJournal=journalOpen;heardDew=dewOpen;heardPage=dewTab;

        int garden=GardenAt(p);
        int island=shore>=0?shore:!aloft && !deep.Active && p.y<55?current:-1;
        if(aloft && !ride.Active && cloud<0)cloud=CloudHavens.Nearby(p,8);
        int theme=ScoreFor(deep.Isle,island,garden,cloud,AtBellStage);
        int rim=theme==11?RimAt(meadow.chart,p):-1;
        if(rim>=0)theme=IslandSound.RimStart+rim;
        bool forest=island>=0 && garden<0;
        float speed=Clamp01((travelSpeed+Abs(up))*.035f);
        if(!deep.Active){
            sound.BedAt(Bed.Thermal,(forest?.049f:rim>=0?.10f:.15f)*(1-under)+speed*.28f*(1-under),pitch:.87f+speed*.29f);
            if(rim>=0){
                sound.BedAt(Bed.Crickets,.042f+.039f*Shader.GetGlobalFloat("_Dusk"));
                var isle=meadow.chart.rim[rim];
                Vector3 crown=isle.tree.P;
                float best=float.PositiveInfinity;
                foreach(var tree in isle.grove){
                    var q=tree.prop.P+Vector3.up*(tree.prop.h*5.2f);
                    float distance=(p-q).sqrMagnitude;
                    if(distance<best){best=distance;crown=q;}
                }
                float near=InverseLerp(24,2,Sqrt(best));
                sound.BedAt(Bed.Boughs,.14f*near+.22f*self.leafBrush,pitch:.88f+.035f*isle.season);
                if(!page && near>0 && (leafIn-=dt)<=0){
                    sound.Play(Fx.Leaves,crown,.147f,25,.6f,.91f);
                    leafIn=sound.Range(4.6f,10.4f);
                }
            }
            if(forest || garden>=0 || cloud>=0){
                sound.BedAt(Bed.Boughs,(island==5?.056f:.19f)*(1-under)+.22f*self.leafBrush,
                    pitch:1+(island-3)*.035f+.19f*self.leafBrush);
                float dusk=Shader.GetGlobalFloat("_Dusk");
                if(forest)sound.BedAt(Bed.Crickets,(island==5?.096f:.057f+.046f*dusk)*(1-under));
            }
            ListenToWater(dt,under,cloud);
        }
        sound.BedAt(Bed.Abyss,under*.255f);
        bool still=page || transfer>=0 || ritual.Performing;
        if(!still){
            if(sailing){localNoise.Reset();RowBoat(skiff,true);}
            else localNoise.Move(sound,meadow,p,grounded&&!rest&&!ride.Active,swimming,under>.45f,false);
            if(together && room.Friend.mode!=2)guestNoise.Move(sound,meadow,other,guestLow,false,deep.Active,true);
            else{
                guestNoise.Reset();
                if(together)RowBoat(guestSkiff,false);
            }
            if(wasUnder!=deep.Active)CloseSound(deep.Active?Fx.Bubbles:Fx.Splash,.38f);
            if(wasRiding!=ride.Seated)CloseSound(Fx.Wings,.24f,.68f);
            if(wasSailing!=sailing)CloseSound(Fx.Axle,.15f);
            if(wasResting!=rest)CloseSound(Fx.Cloth,.16f);
            if(heldRope!=ritual.Holding)CloseSound(Fx.Rigging,.095f,1.2f);
            if(self.leafBrush>.11f)sound.Motion(false,Fx.Leaves,p,.09f+.25f*self.leafBrush,15,.34f);
            if(ride.Seated && (wingIn-=dt)<=0){
                wingIn=2.16f;
                CloseSound(Fx.Wings,.155f,.71f);
            }else if(!ride.Active && !rest && !sailing && self.WingPhase<lastWing && !swimming && !grounded){
                CloseSound(Fx.Wings,motor.Wings || aloft?.105f:.048f,1.21f);
            }
            if(together && !guestLow && !deep.Active && !guestNoise.InWater &&
                room.Friend.mode==1 && !room.Friend.hopping && friend.WingPhase<lastGuestWing)
                sound.Motion(true,Fx.Wings,other,.075f,16,.34f,1.14f);
            if(forest && !swimming && (leafIn-=dt)<=0){
                leafIn=sound.Range(4.6f,10.4f);
                var gust=p+Quaternion.Euler(0,sound.Range(0,360),0)*new Vector3(0,4,6);
                if(meadow.canopy.NearestBough(gust,out var branch))
                    sound.Play(Fx.Leaves,branch,.097f,19,.6f,.72f);
            }
            if(p.y>105 && (skyIn-=dt)<=0)ListenToSky(cloud);
            ListenToLife(dt,under);
            meadow.wild.ListenToRim(sound,p,dt);
            memories.NearbySound(sound,p);
        }else{localNoise.Reset();guestNoise.Reset();}
        lastWing=self.WingPhase;lastGuestWing=friend.WingPhase;
        wasUnder=deep.Active;wasRiding=ride.Seated;wasSailing=sailing;wasResting=rest;
        heldRope=ritual.Holding;
        float backing=(page?.69f:1)*(1-.39f*forestLife.Calm)*(1-.1f*under);
        if(trial!=null || duel.Active || study.Showing)backing*=.65f;
        sound.End(dt,theme,.39f*backing*musicVolume*mix,under);
    }

    void RowBoat(DewSkiff boat,bool local){
        if(boat==null || !boat.hull || !boat.hull.gameObject.activeInHierarchy)return;
        if(boat.Splash is Vector3 blade)sound.Motion(!local,Fx.Oar,blade,local?.24f:.178f,18,.36f);
        sound.Play(Fx.Ripple,boat.hull.position,local?.097f:.07f,14,3.27f,.79f);
    }
    void ListenToSky(int cloud){
        skyIn=.22f;
        if(!ride.Active){
            int ray=RayVoyage.Nearest(clock,p,out float distance);
            if(distance<36){
                var frame=RayVoyage.Sample(ray,clock,p);
                sound.Play(Fx.Wings,frame.center,.15f,40,2.44f,.82f/Sqrt(frame.scale));
            }
        }
        if(cloud>=0){
            var q=CloudHavens.Shrine(cloud,p)+Vector3.up*3;
            if(cloud==0)sound.Play(Fx.Chimes,q,.13f,28,7.1f,.84f);
            if(cloud==1)sound.Play(Fx.Leaves,q,.116f,19,3.6f);
            if(cloud==3)sound.Play(Fx.Clock,q,.098f,15,3.25f,.69f);
        }
        foreach(var harp in CloudFlight.Harps){
            var q=CloudFlight.Nearest(harp,p)-Vector3.up*18;
            if((q-p).sqrMagnitude<24*24)sound.Play(Fx.Chimes,q,.084f,26,6.7f,.74f);
        }
    }
    void ListenToWater(float dt,float under,int cloud){
        Vector3 closest=default,stream=default;
        float bank=24,brook=28;
        // Distance to the rim (or the water immediately below us), including
        // vertical distance. Sample the sinuous creek on its actual centreline.
        void Water(IslandPools.Pool lake){
            if(Abs(lake.level-p.y)>28)return;
            float dz=Clamp(p.z-lake.z,-lake.rz,lake.rz);
            float z=dz/lake.rz;
            float x=lake.x+(lake.stream?lake.rx*(.53f*Sin(z*4.8f)+.21f*Sin(z*8.4f)):0);
            var q=new Vector3(x,lake.level,lake.z+dz);
            if(!lake.stream){
                float r=lake.Radius(p.x,p.z);
                q.x=lake.x+(p.x-lake.x)/Max(1,r);
                q.z=lake.z+(p.z-lake.z)/Max(1,r);
            }
            float d=Vector3.Distance(q,p);
            if(lake.stream && d<brook){stream=q;brook=d;}
            else if(!lake.stream && d<bank){bank=d;closest=q;}
        }
        foreach(var lake in meadow.pools.all)Water(lake);
        Water(meadow.pools.secret);
        float above=1-under;
        if(bank<24)sound.BedAt(Bed.Lapping,.215f*above,closest,25);
        if(brook<28)sound.BedAt(Bed.Brook,.235f*above,stream,29);
        if(bank<7 && above>.6f && (dropIn-=dt)<=0){
            dropIn=sound.Range(3.1f,8.7f);
            sound.Play(Fx.Drops,closest+Vector3.right*sound.Range(-3,3),.114f,14,1);
        }
        var falls=meadow.GardenCenter(0)+new Vector3(0,1,4);
        if((falls-p).sqrMagnitude<42*42)sound.BedAt(Bed.Cascade,.275f*above,falls,43);
        var mill=meadow.GardenCenter(1)+new Vector3(1.5f,3.64f,5.32f);
        if((mill-p).sqrMagnitude<22*22){
            sound.Play(Fx.Axle,mill,.13f*above,24,4.5f,.86f);
            sound.Play(Fx.Ripple,mill-Vector3.up*3,.17f*above,19,2.25f,.86f);
        }
        var ship=meadow.GardenCenter(5)+new Vector3(0,4.5f,4.26f);
        if((ship-p).sqrMagnitude<24*24){
            sound.Play(Fx.Rigging,ship,.135f*above,26,6.72f);
            sound.Play(Fx.Axle,ship-Vector3.up*3,.081f*above,18,8.6f,.78f);
        }
        if(cloud==2){
            var spring=CloudHavens.Shrine(2,p);
            sound.BedAt(Bed.Brook,.24f,spring,31);
        }
        float nearest=34;
        Vector3 lip=default;
        for(int i=0;i<SkyIslands.Ledges.Length;i++){
            var q=SkyIslands.Center(i,p);
            float r=SkyIslands.Radii[i];
            if(Abs(p.x-q.x)>r+34 || p.y>q.y+34 || p.y<q.y-156)continue;
            q.x+=Clamp(p.x-q.x,-.32f*r,.32f*r);
            q.z-=r*Lerp(.65f,1.4f,InverseLerp(3,-3,p.y-q.y));
            q.y=Clamp(p.y,q.y-Min(122,q.y+58),q.y);
            float distance=(q-p).magnitude;
            if(distance<nearest){nearest=distance;lip=q;}
        }
        if(nearest<34)sound.BedAt(Bed.Cascade,.255f*above,lip,35,1.12f);
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    sealed class TravelNoise {
        // Only the surface underfoot determines the step. The flight motor's
        // wider branch probe includes side contacts, even on nearby stones.
        static readonly System.Collections.Generic.HashSet<string> Timber=
            new System.Collections.Generic.HashSet<string>(WildPlaces.Refuges,System.StringComparer.Ordinal){
                "RootSpan","Laurel","Maple","Cherry","Fir","Elder","Chimes","林间 · Deadwood","林间 · Sapling",
                "The old banyan","The winter cherry","Aerial roots","Bare limbs over the steps","Three bells in weathered timber",
                "Door in the mist","A closing eye","Two cups beneath a redwood","Tea for two",
                "雾杉 · 树冠小屋","金叶水车","水车轮缘","榕根灯廊","红杉守夜塔","月帆舟",
                "垂柳与悬根","潭边 · 悬窗","煎茶篷","竹风琴","野蜜房","风巢","回风车","窗边的空椅"
            };
        Vector3 previous;
        bool valid,foot,wet;
        public bool InWater=>valid && wet;
        float travelled;
        int drips;
        public void Reset(){valid=false;travelled=0;drips=0;}
        // The edge, worn path and grass use the same coordinates as the
        // rendered outer shore. Bare rock has no leaves to stir in flight.
        static Fx OuterGround(Chart chart,Vector3 point){
            int id=RimSurface.Near(chart,point,.22f);
            if(id<0)return Fx.Rock;
            var island=chart.rim[id];
            var q=point-island.Center;
            if(island.Coast(Atan2(q.z,q.x))-Sqrt(q.x*q.x+q.z*q.z)<1.15f)return Fx.Rock;
            if(island.Wear(point)>.56f)return Fx.Soil;
            return island.season==1 || island.season==3?Fx.Litter:Fx.Grass;
        }
        public void Move(IslandSound audio,Meadow world,Vector3 at,bool ground,bool swim,bool submerged,bool remote){
            var lake=world.pools.At(at);
            bool water=swim || lake!=null && at.y<lake.level+.13f;
            if(remote && water && lake!=null && at.y<lake.level-1)submerged=true;
            var delta=at-previous;
            previous=at;
            float dist=delta.magnitude;
            if(!valid || dist>4){
                valid=true;wet=water;foot=ground;travelled=0;drips=0;return;
            }
            float gain=remote?.67f:1;
            if(water!=wet){
                audio.Motion(remote,water?Fx.Splash:Fx.Ripple,at,.31f*gain,19,.24f);
                drips=water?0:3;
                travelled=0;
            }
            bool land=ground && !foot && !wet && !water;
            wet=water;foot=ground;
            // The default movement is a low hover. The wake brushes grass
            // and skims ponds, but there is no heel impact in mid-air.
            if(!ground && !water && !submerged){
                travelled+=dist;
                if(travelled<2.5f)return;
                travelled=0;
                if(lake!=null && at.y>=lake.level && at.y-lake.level<.95f){
                    audio.Motion(remote,Fx.Ripple,at,.124f*gain,13,.36f,1.19f);
                }else if(Physics.Raycast(at+Vector3.up*.1f,Vector3.down,out var groundHit,1.16f,
                    1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)){
                    string bed=groundHit.collider.name;
                    if(bed.StartsWith("Field",System.StringComparison.Ordinal) || bed==HiddenCove.Name ||
                        IslandGame.GardenAt(at)>=0 || CloudHavens.Nearby(at)>=0){
                        Fx cover;
                        if(bed.StartsWith("FieldFar",System.StringComparison.Ordinal)){
                            cover=OuterGround(world.chart,groundHit.point);
                            if(cover==Fx.Rock || cover==Fx.Soil)return;
                        }else{
                            world.chart.Floor(at,out int index);
                            cover=index==1||index==3?Fx.Litter:Fx.Grass;
                        }
                        audio.Motion(remote,cover,groundHit.point,
                            .102f*gain*InverseLerp(1.16f,.4f,groundHit.distance),13,.22f,1.13f);
                    }
                }
                return;
            }
            travelled+=dist;
            float stride=submerged?3.5f:water?2.28f:1.68f;
            if(!land && travelled<stride)return;
            travelled%=stride;
            if(submerged || water){
                audio.Motion(remote,submerged?Fx.Stroke:Fx.Ripple,at,.22f*gain,17,submerged?.49f:.22f,submerged?.91f:1.13f);
                if(submerged)audio.Motion(remote,Fx.Bubbles,at,.15f*gain,12,2.74f);
                return;
            }
            if(!Physics.Raycast(at+Vector3.up*.3f,Vector3.down,out var hit,.64f,1<<IslandContact.Layer,
                QueryTriggerInteraction.Ignore))return;
            string name=hit.collider.name;
            bool soft=name.StartsWith("Field",System.StringComparison.Ordinal) || name==HiddenCove.Name ||
                name=="The sky gate and hanging gardens" || IslandGame.GardenAt(at)>=0 || CloudHavens.Nearby(at)>=0;
            bool wood=Timber.Contains(name) || TrailShelters.IsDeck(name) ||
                name.Contains("栈桥") || name.Contains("木") ||
                name.Contains("Tree") || name.Contains("Elder") || name.Contains("Deck") || name.Contains("Porch");
            var kind=wood?Fx.Bark:soft?Fx.Grass:Fx.Rock;
            int i=name==HiddenCove.Name?HiddenCove.Index:
                name.Length==6 && name.StartsWith("Field",System.StringComparison.Ordinal)?name[5]-'0':-1;
            if(i>=0 && i<=HiddenCove.Index){
                if(world.trees.paths.Route(i).Wear(hit.point)>.56f)kind=Fx.Soil;
                else if(i==1||i==3)kind=Fx.Litter;
            }
            if(name.StartsWith("FieldFar",System.StringComparison.Ordinal))kind=OuterGround(world.chart,hit.point);
            else if(!soft && !wood){
                int post=System.Array.IndexOf(RimSurface.Names,name);
                if(post>=0 && post%6!=3 && post%6!=4)kind=Fx.Bark;
            }
            if(drips>0)audio.Motion(remote,Fx.Drops,hit.point,.039f*gain*drips--,11,.2f);
            audio.Motion(remote,kind,hit.point,(land?.24f:.138f)*gain,14,.105f,land?.84f:1);
        }
    }
}

internal sealed partial class TrailShelters {
    internal static bool IsDeck(string name)=>System.Array.IndexOf(Titles,name)>=0;
}
