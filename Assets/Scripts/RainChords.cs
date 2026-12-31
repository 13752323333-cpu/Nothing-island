using UnityEngine;

internal sealed partial class RainStory {
    const string LandKey="isle.rain.bells.1",WaterKey="isle.rain.reefs.1";
    internal int Bells {get;private set;}
    internal int Pillars {get;private set;}
    internal int Chord(int i,bool sea=false)=>(uint)i>=7?0:((sea?Pillars:Bells)>>(3*i))&7;
    internal int Notes(int i,bool sea=false)=>DewLedger.Count(Chord(i,sea));
    internal bool StageReady(int i)=>Open(i) && Chord(i)==7 && (i!=0 || Restored(i,BreezeTrial.Site(i)));
    internal bool Light(int i,int slot,bool sea=false){
        if((uint)slot>=3 || !LocalGoal(i) || sea && !CanDive(i))return false;
        int bit=1<<(i*3+slot);
        if(((sea?Pillars:Bells)&bit)!=0)return false;
        if(sea)Pillars|=bit;
        else Bells|=bit;
        if(remember){PlayerPrefs.SetInt(sea?WaterKey:LandKey,sea?Pillars:Bells);PlayerPrefs.Save();}
        return true;
    }
    void ReadChords(int anchors,int underwater){
        int a=remember?PlayerPrefs.GetInt(LandKey,-1):anchors;
        int b=remember?PlayerPrefs.GetInt(WaterKey,0):underwater;
        // Before this feature both pivotal encounters opened a pool. Never
        // re-seal an old spring or convert a finished island's optional visits.
        for(int i=0;i<7;i++)if(Open(i)){
            int bits=7<<(3*i);
            bool old=a==-1 && Restored(i,ShoreVisit.Heart(i)) && Restored(i,BreezeTrial.Site(i));
            Bells|=Free(i) || old?bits:Mathf.Max(0,a)&bits;
            if(CanDive(i))Pillars|=Free(i)?bits:Mathf.Max(0,b)&bits;
        }
    }
}
