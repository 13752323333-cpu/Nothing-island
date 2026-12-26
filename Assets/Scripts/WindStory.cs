using System.Collections.Generic;
using UnityEngine;

// Only a live observation and one ordered thread of letters. No queue of
// location triggers to play after the player has already gone elsewhere.
internal sealed class WindStory {
    internal const int Sea=7,Haven=14,Sky=18,Crossing=19;
    internal struct Visit {
        public int place;
        public string detail,keepsake;
        public bool moving,rest,swimming,riding,together;
        public int seeds;
    }
    internal static int Place(int shore,int sea,bool aloft,int haven){
        if(sea>=0)return Sea+sea;
        if(aloft)return haven>=0?Haven+haven:Sky;
        return shore>=0?shore:Crossing;
    }
    internal static string Tide(TideMoment m){
        if(m.Id==TideMoment.Bubbles && m.Released && m.Rise<1)
            return "看，钥匙在往上游。原来一直把它留在海底的，是攥紧它的手。";
        if(!m.InReach)return null;
        switch(m.Id){
            case TideMoment.Shell:return m.Opening>.96f?"它开了。原来你们都在等，对方先说一声你好。":
                m.Opening>0?null:"那只小贝壳有点怕我。我们一起，安静地等一等吧。";
            case TideMoment.Letter:return m.Reading?null:"瓶子里还有半封信。剩下的半句，她在心里说了好多遍。";
            case TideMoment.Ship:return "船早就靠不了岸了。可这盏灯，还在替谁守着一个家的方向。";
            case TideMoment.Bubbles:return m.Released?null:"这把钥匙握得太久了。要不要试着，把手张开？";
            case TideMoment.Pearl:return m.Days>0?"你又来了。它把你不在的日子，一天一天，攒成了光。":
                "这颗珠子记住你了。明天再来，它会比今天亮一点。";
            case TideMoment.Whale:return "听，它把那空着的一拍，留给你了。";
            default:return m.Opening>.85f?"门开了。我就在外面，替你守一会儿。":
                m.Opening>0?null:"门只掩了一半。要是还没准备好，我们就在门口站一会儿。";
        }
    }
    internal static string Detail(int place,Vector3 p,Meadow meadow,DeepSea deep){
        if(place>=Sky)return null;
        if(place>=Haven){
            int i=place-Haven;
            return (CloudHavens.Shrine(i,p)-p).sqrMagnitude<=64?WindLines.Shrine[i]:null;
        }
        if(place>=Sea){
            int i=place-Sea;
            string tide=Tide(deep.Story);
            if(tide!=null || deep.Story.InReach)return tide;
            int dock=deep.DockAt(p);
            if(dock>=0)return deep.HarborStory(dock);
            string nearby=deep.Nearby(p);
            return nearby==null?null:nearby==DeepSea.Sites[i]?WindLines.Ruin[i]:WindLines.Cave[i];
        }
        string instrument=meadow.beacons.Nearby(place,p);
        if(instrument!=null)return instrument;
        string field=meadow.wild.Nearby(place,p);
        if(field!=null)return field;
        if(place==HiddenCove.Index)return (p-HiddenCove.Center).sqrMagnitude<144?WindLines.Landmark[place]:null;
        if((p-meadow.stories.spots[place]).sqrMagnitude<81)return WindLines.Landmark[place];
        return (p-TrailShelters.Site(meadow.chart,place)).sqrMagnitude<42?WindLines.Shelter[place]:null;
    }

    internal readonly FengLetter Letter;
    readonly bool firstMorning;
    internal WindStory(bool remember=false,string snapshot=null){
        Letter=new FengLetter(remember,snapshot);
        firstMorning=Letter.Fresh;
    }
    readonly HashSet<string> heard=new HashSet<string>();
    readonly float[] departed=new float[WindLines.Arrival.Length];
    int place=-1,seeds=-1;
    string detail,pickup;
    float here,near,walking,sitting,silence=10,pickupLife;
    float time,callUntil;
    string response;
    bool resurfaced,returning,homeAfterReply;
    internal bool ReadyToAnswer {get;private set;}
    internal bool CanCall=>firstMorning && place==0 && time<callUntil && Letter.Count==0;
    internal bool Call(){
        if(!CanCall)return false;
        callUntil=0;
        return true;
    }
    internal bool Portable(string line)=>line!=null && (line==Letter.Next || line==Letter.Echo);
    internal void Started(string line){heard.Add(line);silence=0;}
    internal void Finished(string line){
        if(line==WindLines.Arrival[0] && firstMorning)callUntil=time+12;
        if(line==WindLines.FirstCall)response=WindLines.HeardYou;
        if(line==WindLines.MyName)response=WindLines.Named;
        if(line==response)response=null;
        if(line==WindLines.AtDoor)ReadyToAnswer=true;
        Letter.Finish(line);
    }
    internal bool Answer(){
        if(!ReadyToAnswer || !Letter.Answer())return false;
        ReadyToAnswer=false;silence=0;
        return true;
    }
    bool New(string line)=>line!=null&&!heard.Contains(line);
    string lookingAt;
    float dwell;
    internal string Observe(string line,float dt){
        if(line!=lookingAt){lookingAt=line;dwell=0;}
        if(Letter.InEnding || !New(line))return null;
        dwell+=dt;
        return dwell>=.7f?line:null;
    }

    // Use local time. Neither a remote host's clock nor shared seed counts
    // should move the listener to a later sentence of the letter.
    internal string Step(Visit v,float dt,bool busy){
        time+=dt;
        if(place!=v.place){
            if(place>=0 && here>=1.35f)departed[place]=time;
            returning=departed[v.place]>0 && time-departed[v.place]>25;
            resurfaced=place==v.place+Sea && v.place<Sea;
            homeAfterReply=v.place==0 && Letter.Delivered && !Letter.InEnding;
            place=v.place;here=walking=near=sitting=0;detail=pickup=null;
            callUntil=0;
            if(response==WindLines.HeardYou)response=null;
        }
        here+=dt;
        bool door=v.detail==WindLines.Landmark[0];
        string local=door && Letter.Delivered?(homeAfterReply?WindLines.QuietDoor:null):v.detail;
        if(local==WindLines.Reflection && Letter.Delivered)local=null;
        if(local!=detail){near=0;detail=local;}
        near+=dt;
        sitting=v.rest?sitting+dt:0;
        if(v.moving && !v.rest)walking+=dt;
        if(v.seeds>seeds && seeds>=0){
            pickup=v.seeds==18?"十八颗光种都亮了。你看，我们走过的路，连起来像一条星河。":
                v.seeds==1?"把这点光收好吧。很久以前，也有人这样替我照过路。":
                v.seeds>=12?"你带着这么多光，远远看去，像一盏会飞的小灯。":
                "又有一点光，认得回家的路了。";
            pickupLife=8;
        }
        seeds=v.seeds;pickupLife-=dt;
        if(busy){silence=0;return null;}
        silence+=dt;
        if(Letter.InEnding)return silence>=2.1f?Letter.Next:null;
        if(response!=null && silence>=1)return response;
        if(place==0 && firstMorning && Letter.Fresh && New(WindLines.Waking) && here>=.55f)
            return WindLines.Waking;
        if(here<1.35f || silence<1.4f)return null;
        if(door && Letter.Waiting){
            if(!ReadyToAnswer && near>1 && silence>2)return WindLines.AtDoor;
            return null;
        }
        if(resurfaced){
            const string back="又听见树叶的声音了。刚才在水底听见的，我们替它收好。";
            if(New(back)){returning=false;return back;}
        }
        if(v.riding){
            const string ray="把手放松一点。云鳐记得每一股上升的风，让它带我们走一段。";
            if(New(ray))return ray;
        }
        if(place>=Sea && place<Haven && near>1.1f && New(detail))return detail;
        string arrival=WindLines.Arrival[place];
        if(place==0){
            if(Letter.Delivered)arrival=homeAfterReply?(Letter.Named?WindLines.Home:WindLines.UnnamedHome):null;
            else if(!firstMorning)arrival=WindLines.Back;
        }
        if(New(arrival))return arrival;
        if(CanCall)return null;
        if(silence<2.6f)return null;
        if(near>1.1f && New(detail))return detail;
        if(v.rest){
            const string rest="嗯，就坐在这儿吧。我也把声音放轻些。";
            return sitting>2.5f && New(rest)?rest:null;
        }
        if(pickupLife>0 && New(pickup))return pickup;
        if(v.swimming && place<Sea){
            const string water="把耳朵贴近水面。你听见了吗？岛的下面，也有风。";
            if(New(water))return water;
        }
        if(returning && here<10 && New(WindLines.Return[place]))return WindLines.Return[place];
        if(silence<(Letter.LateNight?8:4.5f))return null;
        string thread=Letter.Echo??Letter.Next;
        if(thread!=null)return thread;
        if(place==0 && Letter.Waiting && New(WindLines.Reminder))return WindLines.Reminder;
        if(v.together){
            const string pair="我听见两个人的声音了。这段路，可以并肩慢慢走。";
            if(New(pair))return pair;
        }
        if((walking>7 || here>23) && New(WindLines.Wander[place]))return WindLines.Wander[place];
        return null;
    }
}
