using System;
using UnityEngine;
using static UnityEngine.Mathf;
using I=IslandItems;

internal sealed partial class DewLedger {
    internal const int SeaKinds=6,PlantKinds=Varieties+SeaKinds,SeaChests=2;
    internal static readonly int[] SeaColors={0xff7067,0x8dec75,0x6dccff,0xffb04f,0xbf99ff,0x61f0dc};
    static readonly string[] MarineNames={"赤珊花","流萤藻","蓝星莲","琥珀须","紫月葵","潮汐蕨"};
    internal static string HerbName(int type)=>type<Varieties?Herbs[type]:MarineNames[type-Varieties];
    public int[] seaHerbs=new int[SeaKinds];
    public float[] seaRegrow=new float[7*SeaKinds];
    public int seaOpened;
    void ValidateSeaPlants(){
        Array.Resize(ref seaHerbs,SeaKinds);
        Array.Resize(ref seaRegrow,7*SeaKinds);
        for(int i=0;i<seaHerbs.Length;i++)seaHerbs[i]=Clamp(seaHerbs[i],0,99);
        for(int i=0;i<seaRegrow.Length;i++)if(!(seaRegrow[i]>=0 && seaRegrow[i]<=Regrow))seaRegrow[i]=0;
        seaOpened&=(1<<(7*SeaChests))-1;
    }
    internal int Packed(int type)=>type<Varieties?herbs[type]:seaHerbs[type-Varieties];
    internal bool PickSea(int sea,int kind){
        if((uint)sea>=7 || (uint)kind>=SeaKinds)return false;
        int slot=sea*SeaKinds+kind;
        if(seaRegrow[slot]>0 || seaHerbs[kind]>=99)return false;
        seaRegrow[slot]=Regrow;seaHerbs[kind]++;
        return true;
    }
    internal bool SeaOpen(int sea,int index)=>(seaOpened&(1<<(sea*SeaChests+index)))!=0;
    internal int OpenSeaChest(int sea,int index){
        if((uint)sea>=7 || (uint)index>=SeaChests || SeaOpen(sea,index))return 0;
        int reward=index==0?12:18;
        if(dew>999999-reward)return 0;
        seaOpened|=1<<(sea*SeaChests+index);
        return Grant(reward);
    }
    internal bool Consume(int type,TravelerVitals state,InkDuel duel){
        if((uint)type>=PlantKinds || Packed(type)<=0 || !state.Drink(type,duel,this))return false;
        if(type<Varieties)herbs[type]--;else seaHerbs[type-Varieties]--;
        bag?.Sync(this,false);
        return true;
    }
}

internal sealed partial class InkDuel {
    internal void RestoreHearts(int count){
        if(Active && Retry<=0)Hearts=Clamp(count,1,Arts.Hearts);
    }
}

// Hearts remain the combat model's damage units, including the extra heart
// from an accessory. Carry missing hearts across fights until healed.
internal sealed class TravelerVitals {
    internal const int BloomCost=30;
    internal float energy=100,mana=100;
    float winded,focus,quiet;
    bool spent;
    int wounds;
    internal static readonly (int life,int energy,int mana)[] Remedies={
        (1,0,0),(0,40,0),(0,0,35),(0,24,24),
        (2,0,0),(0,85,0),(0,0,75),(1,50,0),(1,0,45),(0,60,50)
    };
    internal static string Benefit(int type){
        var v=Remedies[type];
        return ((v.life>0?"生命 +"+v.life+"  ":"")+(v.energy>0?"体力 +"+v.energy+"  ":"")+
            (v.mana>0?"法力 +"+v.mana:"")).Trim();
    }
    internal int MaxLife(InkDuel duel,DewLedger ledger)=>duel.Active?duel.Arts.Hearts:new InkArts(ledger).Hearts;
    internal int Life(InkDuel duel,DewLedger ledger)=>duel.Active?duel.Hearts:Max(1,MaxLife(duel,ledger)-wounds);
    internal void Join(InkDuel duel)=>duel.RestoreHearts(duel.Arts.Hearts-wounds);
    internal void Record(InkDuel duel){
        if(duel.Perfect && duel.Arts.Has(5)){
            energy=Min(100,energy+10);
            if(energy>=25)spent=false;
        }
        if(duel.Evaded && duel.Arts.Has(6))mana=Min(100,mana+4);
        wounds=duel.Arts.Hearts-Max(1,duel.Hearts);
        quiet=0;
    }
    internal void Tick(float dt,bool combat,bool rest){
        winded=Max(0,winded-dt);focus=Max(0,focus-dt);
        if(winded==0)energy=Min(100,energy+dt*(rest?36:15));
        if(energy>=25)spent=false;
        if(focus==0)mana=Min(100,mana+dt*(rest?21:6));
        if(!combat && wounds>0){
            quiet+=dt*(rest?5:1);
            if(quiet>=20){wounds--;quiet=0;}
        }
    }
    internal bool Accelerate(bool requested,float dt){
        if(!requested || spent || energy<=0)return false;
        energy=Max(0,energy-dt*9);
        winded=.8f;spent=energy==0;
        return true;
    }
    internal bool PayDodge(int cost){
        if(cost<=0 || energy<cost)return false;
        energy-=cost;winded=Max(winded,.88f);spent=energy<=0;
        return true;
    }
    internal void Mend()=>wounds=Max(0,wounds-1);
    internal bool Pay(int cost){
        if(mana<cost)return false;
        mana-=cost;focus=1.3f;return true;
    }
    internal bool Useful(int type,InkDuel duel,DewLedger ledger){
        if(duel.Active && duel.Retry>0)return false;
        var v=Remedies[type];
        return v.life>0 && Life(duel,ledger)<MaxLife(duel,ledger) ||
            v.energy>0 && energy<100 || v.mana>0 && mana<100;
    }
    internal bool Drink(int type,InkDuel duel,DewLedger ledger){
        if(!Useful(type,duel,ledger))return false;
        var v=Remedies[type];
        if(v.life>0){
            int cap=MaxLife(duel,ledger);
            wounds=Max(0,cap-Life(duel,ledger)-v.life);
            duel.RestoreHearts(cap-wounds);
        }
        energy=Min(100,energy+v.energy);
        if(energy>=25)spent=false;
        mana=Min(100,mana+v.mana);
        return true;
    }
}

public sealed partial class IslandGame {
    readonly TravelerVitals vitals=new TravelerVitals();
    bool CanTakeMedicine(int type)=>vitals.Useful(type,duel,dew);
    string MedicineDescription(int id){
        int type=I.PlantType(id);
        string where=I.Marine(id)?"在海床采集，按 Z 拾取。":"按 U 寻找，也可交付委托。";
        return TravelerVitals.Benefit(type)+"\n持有 "+dew.Packed(type)+" 株    ·    服用消耗一株\n"+where;
    }
    void TakeMedicine(int type){
        int hp=vitals.Life(duel,dew),st=FloorToInt(vitals.energy),mp=FloorToInt(vitals.mana);
        if(!dew.Consume(type,vitals,duel))return;
        int gain=vitals.Life(duel,dew)-hp,wind=FloorToInt(vitals.energy)-st,spell=FloorToInt(vitals.mana)-mp;
        dew.Save();
        CloseSound(IslandSound.Fx.Drops,.28f);
        Say("服用 "+DewLedger.HerbName(type)+(gain>0?"   生命 +"+gain:"")+
            (wind>0?"   体力 +"+wind:"")+(spell>0?"   法力 +"+spell:""));
    }
    static readonly int[] RemedyOrder={0,1,2,4,5,6,3,7,8,9};
    void QuickMedicine(){
        int key=Input.GetKeyDown(KeyCode.F1)?0:Input.GetKeyDown(KeyCode.F2)?1:Input.GetKeyDown(KeyCode.F3)?2:-1;
        if(key<0 || !DewReady || !HandsFree || sailing || duel.Active && duel.Retry>0)return;
        if(key==0?vitals.Life(duel,dew)>=vitals.MaxLife(duel,dew):key==1?vitals.energy>=100:vitals.mana>=100){
            Say("状态已满，未消耗草药");return;
        }
        // Prefer a single-purpose herb over a rarer mixed remedy.
        foreach(int type in RemedyOrder){
            var remedy=TravelerVitals.Remedies[type];
            if((key==0?remedy.life:key==1?remedy.energy:remedy.mana)<=0 || dew.Packed(type)==0)continue;
            TakeMedicine(type);return;
        }
        Say("背包里没有对应的草药");
    }
    const float VitalOffset=80;
    void DrawVitals(){
        if(!DewReady)return;
        var box=new Rect(26,22,248,73);
        Card(box,.88f,13,UiBorderSoft,UiMistDeep);
        void Gauge(int row,string name,string key,float level,int max,int hue){
            float y=box.y+5+row*21;
            Color color=ForestMesh.C(hue);
            DrawStyledText(new Rect(37,y,34,20),name,textLeft,14,UiIvory,1);
            var rail=new Rect(75,y+6,118,8);
            void Bar(Rect r,Color c)=>GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,4);
            Bar(rail,new Color(.02f,.07f,.10f,.87f));
            rail.width*=Clamp01(level/max);
            if(rail.width>.25f)Bar(rail,color);
            DrawStyledText(new Rect(195,y,47,20),row==0?(int)level+"/"+max:FloorToInt(level).ToString(),text,13,color,1);
            DrawStyledText(new Rect(239,y,26,20),key,text,12,UiMuted,.97f);
        }
        Gauge(0,"生命","F1",vitals.Life(duel,dew),vitals.MaxLife(duel,dew),0xff8988);
        Gauge(1,"体力","F2",vitals.energy,100,0x80dfa0);
        Gauge(2,"法力","F3",vitals.mana,100,0x7fcfff);
    }
}
