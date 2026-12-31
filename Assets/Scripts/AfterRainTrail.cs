using UnityEngine;

public sealed partial class IslandGame {
    // Mission numbers 0..6 are chapters, 7 is the current event, 8..25
    // are sea and sky landmarks, then seven orders and local or outer herb hints.
    const int WeatherTrail=7,ChartTrail=8;
    enum DewAct { Talk, Wait, Mark, Plant, Home, Flight, Photo, Sail, Sing, Gather, Pick, Offer }
    readonly struct DewGoal {
        public readonly int shore,site;
        public readonly DewAct act;
        public readonly Vector3 at;
        public readonly float radius;
        public readonly string prompt;
        public bool Sky=>site>=14 || act==DewAct.Flight;
        public bool Below=>site>=0 && site<14 || act==DewAct.Sing;
        public DewGoal(int island,Vector3 point,string label,DewAct verb=DewAct.Talk,float distance=4.5f,int mark=-1){
            shore=island;act=verb;at=point;radius=distance;site=mark;prompt=label;
        }
    }
    static readonly string[] DewEnding={
        "两只小兔把窝里的干草分了一半给你。","第一片新叶上，写着你的名字。",
        "灯影推开了水。守灯人把船桨递给你。","最后那只小鸟飞过了你，在花树上等你。",
        "两把旧伞的影子里，多出了一片星空。","这次，第一声还没有落下，远方就答了。",
        "六张风景摊在桌上。第七张，画的是开着的门。"
    };
    static readonly string[] LightPrompt={"靠近光滴 · 1 / 3","靠近光滴 · 2 / 3","靠近光滴 · 3 / 3","已集齐光滴"};
    static readonly string[] WindPrompt={"","飞过风弦门 · 1 / 3","飞过风弦门 · 2 / 3","飞过风弦门 · 3 / 3"};
    static readonly string[][] DewLetters={
        new[]{"雷还在响。两对耳朵都朝林子里转了转。","小兔挪过来一点，把一根干草放进你掌心。","它们趴在干草上。现在，可以一起听雨了。"},
        new[]{"信上少了一角。水底的书库还替它留着一页。","一张纸游出了书架。它在你手里慢慢扎根。","树梢的第一片叶子，还留着铅笔的味道。"},
        new[]{"船还在。桥下那枚灯芯，或许也还在。","灯芯在水里燃起来了。把它带回榕树的潭边。","船底碰了一下石头。划向对岸的灯吧。"},
        new[]{"三只雏鸟把你的影子认作了翅膀。","有一只，已经敢往下看了。","第二只追上来了。","最小的那只绕了个弯，飞到了你前面。"},
        new[]{"有人在伞下等一场从海底升起的星雨。","珍珠里留着一粒星光。它想见见真正的星星。","星光落满你的袖口。回到约好的地方吧。"},
        new[]{"小雀一直唱到喉咙发哑。还有谁在听呢？","星盘慢慢转动。顺着波纹去找沉默的鲸。","水里响起第二个声音。别急，等它唱完。"},
        new[]{"你能把门外的风景，带给我看看吗？","画框里有风穿过林子。","还闻得到纸上的青草香。","渡口的小船也进了画。","一片花瓣粘在了画角。","伞沿上，一颗星星没有熄。","六片风景都在了。回到藏潮岛吧。"}
    };
    static string DewSiteName(int id)=>id>=14?CloudHavens.Names[id-14]:id%2==0?DeepSea.Sites[id/2]:DeepSea.Caves[id/2];
    DewGoal MarkGoal(int id){
        if(id>=14)return new DewGoal(-1,CloudHavens.Shrine(id-14,p),"E 摇铃 · "+DewSiteName(id),DewAct.Mark,8,id);
        bool ruins=id%2==0;
        return new DewGoal(id/2,ruins?deep.Ruin+Vector3.up*4:deep.Pearl,"E 摇铃 · "+DewSiteName(id),
            DewAct.Mark,ruins?Mathf.Sqrt(134):Mathf.Sqrt(72),id);
    }
    Vector3 WeatherCentre(){
        int i=dew.weather;
        return i==2?CloudHavens.Center(0,p)+Vector3.up*11:
            i==5?DeepSea.Arrival(5)+Vector3.forward*7-Vector3.up*4:
            i==6?HiddenCove.Center+Vector3.up*2.2f:kin.Sites[1]+Vector3.up*3.5f;
    }
    DewGoal WeatherGoal(){
        int i=dew.weather;
        var q=WeatherCentre()+ForestMesh.Rad(2.0944f*dew.gathered+1.16f)*(i==2?11:5.3f);
        q.y+=.45f*Mathf.Sin(clock*1.5f);
        return new DewGoal(i==2?-1:i,q,LightPrompt[dew.gathered],DewAct.Gather,i==2?4:2.8f,
            i==2?14:i==5?10:-1);
    }
    DewGoal TaskGoal(int index){
        if(index>=DewLedger.HerbTrail)return HerbGoal(index);
        if(index>=ChartTrail)return MarkGoal(index-ChartTrail);
        if(index==WeatherTrail)return WeatherGoal();
        int step=dew.story[index];
        if(step==0)return new DewGoal(index,kin.Heart,"E 听听雨后的心愿");
        switch(index){
            case 0:
                if(step==1)return new DewGoal(0,kin.Sites[6],"停下，按住 E 陪小兔等一等",DewAct.Wait);
                if(step==2)return new DewGoal(0,craft.Home+craft.OnGrass(Vector3.right*2.9f),"E 在花园里铺干草",DewAct.Home,3);
                return new DewGoal(0,kin.Heart,"E 带两只小兔回家");
            case 1:
                if(step==1)return MarkGoal(2);
                if(step==2)return new DewGoal(1,kin.Sites[1],"按住 E 种下信纸",DewAct.Plant);
                return new DewGoal(1,kin.Heart,"E 读读新长出的第一封信");
            case 2:
                if(step==1)return MarkGoal(4);
                if(step==2)return new DewGoal(2,SkiffDock,"E 装上灯芯，登船",DewAct.Sail,4);
                return new DewGoal(2,sailing?SkiffFinish:SkiffDock,sailing?"WASD 划向对岸花灯":"E 回到小船上",DewAct.Sail,sailing?1.65f:4);
            case 3:
                if(step==4)return MarkGoal(15);
                var ring=CloudFlight.Nearest(CloudFlight.Harps[step==1?0:step==2?1:9],p);
                return new DewGoal(-1,ring,WindPrompt[step],DewAct.Flight,CloudFlight.Radius);
            case 4:
                if(step==1)return MarkGoal(9);
                if(step==2)return MarkGoal(17);
                return new DewGoal(4,kin.Heart,"E 把星光抖落在伞上");
            case 5:
                if(step==1)return MarkGoal(10);
                if(step==2)return new DewGoal(5,deep.Active?deep.Encounter:default,"按住 E 听完鲸歌",DewAct.Sing,13);
                return new DewGoal(5,DeepSea.Arrival(5),"E 在入口回应远方的鲸",DewAct.Sing,6);
            default:
                if(step==7)return new DewGoal(6,kin.Heart,"E 把六张画交给门里的人");
                int next=dew.NextPage;
                return new DewGoal(next,kin.Heart,"E 拍下这里的风景 · "+step+" / 6",DewAct.Photo,6);
        }
    }
    bool InDewRegion(DewGoal goal){
        if(goal.Below)return deep.Isle==goal.shore;
        if(goal.Sky)return aloft;
        if(goal.act==DewAct.Home)return !deep.Active && !aloft;
        return !deep.Active && !aloft && kin.Island==goal.shore && current==goal.shore;
    }
    bool Within(DewGoal goal)=>goal.act==DewAct.Mark?NearbyMark()==goal.site:
        InDewRegion(goal) && (p-goal.at).sqrMagnitude<goal.radius*goal.radius;
    string RegionName(DewGoal g)=>g.act==DewAct.Home?"林间花园":g.Sky?"风眠云海":g.Below?DeepSea.Names[g.shore]:NameOf(g.shore);
    string TravelHint(DewGoal g,out Vector3 point){
        point=g.at;
        if(g.act==DewAct.Home && !OnDeck)return "Y 前往林间花园";
        if(InDewRegion(g))return g.prompt;
        if(!rain.Wander && (g.act==DewAct.Pick || g.act==DewAct.Offer)){
            point=p;
            return "回到"+NameOf(g.shore)+"再寻访";
        }
        if(g.Below && current==g.shore && !aloft && !deep.Active){
            point=Spring(g.shore,inlet:true);return "潭口按住 Shift 下潜";
        }
        point=p;
        return "Y 循风去"+(g.Sky?"云海":NameOf(g.shore));
    }
    void TurnToDew(){
        var g=TaskGoal(tracking);
        if(g.act==DewAct.Home && !OnDeck){GoTerrace();return;}
        TravelHint(g,out var point);
        if(point==p && !InDewRegion(g)){
            if(tracking>=DewLedger.HerbTrail)TrackHerb(tracking);
            else FollowDew(tracking);
            return;
        }
        FaceDewPoint(point);
    }
    void FaceDewPoint(Vector3 point){
        var delta=point-p;
        float horizontal=new Vector2(delta.x,delta.z).magnitude;
        if(horizontal>.45f)yaw=face=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
        pitch=Mathf.Clamp(-Mathf.Atan2(delta.y,horizontal)*Mathf.Rad2Deg+6,deep.Active?-58:-21,58);
        opening=travelSpeed=0;velocity=Vector3.zero;PlayUiTone(.11f);
    }
    void FollowDew(int task,bool travel=true){
        if(!FreeToVisit || sailing || task<0 || task>=ChartTrail+DewLedger.Sites ||
           task==WeatherTrail && dew.gathered==3 || task<7 && dew.Finished(task))return;
        var goal=TaskGoal(task);
        tracking=task;holdDew=0;dew.Save();
        traceReturn=compass=false;pinned=optional=-1;
        CloseDew();
        if(!travel)return;
        if(goal.act==DewAct.Home){GoTerrace();return;}
        if(goal.Sky && !aloft){
            if(!FlightRules.Free(rain)){Say("净化红杉岛，开启风眠云海");return;}
            Return(home);EnterSky(true);
        }
        else if(!goal.Sky && !InDewRegion(goal) && (current!=goal.shore || deep.Active || aloft || kin.Island!=goal.shore))Return(goal.shore);
        Say(RegionName(goal)+"    ·    "+goal.prompt);
    }
    void FinishStep(int i){
        int step=dew.story[i];
        if(dew.Finished(i))return;
        int grant=dew.Advance(i,step,i==6?dew.NextPage:-1);
        LetterSound(i,step);
        dew.Adventure();

        if(i==5 && step==2)deep.WelcomeAnswer();
        if(dew.Finished(i)){
            tracking=-1;
            Say(DewEnding[i]+"    雨露 +"+grant);
        }else{
            Say(DewLetters[i][step]);
            if(i==2 && step==2)BoardSkiff();
        }
        holdDew=0;dew.Save();Ring();self.Cue(SpiritGestures.Gesture.CatchLight);
    }
    void Survey(int id){
        int before=dew.circuit;
        int gift=dew.Explore(id);
        bool fresh=before!=dew.circuit;
        bool story=tracking>=0 && tracking<7 && TaskGoal(tracking).act==DewAct.Mark && TaskGoal(tracking).site==id;
        if(fresh){
            dew.Adventure();
            Say(DewSiteName(id)+(dew.circuit==0?"  ·  巡游完成":"  ·  巡游 "+DewLedger.Count(dew.circuit)+" / 3")+
                (gift>0?"    雨露 +"+gift:""));
        }
        bool arrived=tracking==id+ChartTrail;
        if(arrived)tracking=-1;
        if(story){
            FinishStep(tracking);
            if(gift>0)Say(toast+"   探索 +"+gift);
        }else if(fresh || arrived)dew.Save();
    }
    // Listen on the same E press as an ordinary echo. The deep cells, the
    // replay bell and the shrines keep their native voices and interactions.
    int NearbyMark(){
        if(deep.Active){
            string key=deep.Nearby(p);
            return key==null?-1:deep.Isle*2+(key==DeepSea.Caves[deep.Isle]?1:0);
        }
        if(!aloft)return -1;
        int i=CloudHavens.Nearby(p);
        return i>=0 && (p-CloudHavens.Shrine(i,p)).sqrMagnitude<64?14+i:-1;
    }
    void StepDewGoal(float dt,bool press,bool held){
        if(tracking<0 || tracking>=DewLedger.HerbTrail)return;
        var g=TaskGoal(tracking);
        if(!Within(g)){holdDew=0;return;}
        if(g.act==DewAct.Gather || g.act==DewAct.Mark || g.act==DewAct.Flight)return;
        if(g.act==DewAct.Sail && dew.story[2]==3){
            if(sailing)FinishStep(2);else if(press)BoardSkiff();
            return;
        }
        bool slow=g.act==DewAct.Wait || g.act==DewAct.Plant || g.act==DewAct.Sing && dew.story[5]==2;
        if(slow){
            if(!held || g.act==DewAct.Wait && travelSpeed>.5f){holdDew=0;return;}
            holdDew=Mathf.Min(1,holdDew+dt/(g.act==DewAct.Sing?3:2));
            if(holdDew<1)return;
        }else if(!press)return;
        if(g.act==DewAct.Photo){
            ReadFrames();
            bool saved=landscapes.Frame(g.shore,view);
            craft.Photos(landscapes);
            FinishStep(tracking);
            if(!saved)Say("相片未能写入磁盘，来信进度已保留。");
        }else FinishStep(tracking);
    }
}
