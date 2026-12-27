using System;
using UnityEngine;

// One local receipt for both sides of each exchange. No shared light-seed
// mask, system-clock check or network pose can award/spend this purse.
[Serializable]
internal sealed partial class DewLedger {
    internal const string Key="isle.afterrain.dew.1";
    public const int Plots=8, Sites=18, ChapterGift=24, CircuitGift=12;
    public const float Season=180;
    public int dew, chart, circuit, circuits, album, weather, gathered, attended, harvest, placed, stamps;
    public int active=-1,follow;
    public float elapsed,waterAge;
    public int[] story=new int[7],bond=new int[7],garden=new int[Plots],turn=new int[Plots];
    public int owned;
    public int[] worn={-1,-1,-1,-1};
    public static readonly string[] Titles={"不再害怕雷声","信纸长成了树","渡口重新亮灯","第一次飞翔","明天真的来了","鲸不再独唱","门外的世界"};
    public static readonly string[] Animals={"雪耳兔","林间小鹿","赤尾狐","青羽雀","月眼鸮","小鲸","灯水母"};
    public static readonly string[] Events={"萤火之森","双重彩虹","云鳐过境","樱花风暴","极光之夜","鲸游星海","月光潮汐"};
    public static readonly string[] Furniture={"留白","苔花圃","竹风铃","藤编椅","回信树","花灯笼","兔子窝","小书桌","叶秋千","观星镜","星光伞","相片架"};
    public static readonly int[] Prices={0,0,0,14,18,16,18,24,28,30,32,26};
    public static readonly string[] Clothes={
        "涟漪珠链","绯樱花环","星河手钏","月白花冠","金穗发梳","海棠双枝",
        "薄荷披肩","晚霞披肩","暮蓝星纱","晨雾蝶翼","落英蝶翼","月海蝶翼"
    };
    public static readonly string[] Slots={"手饰","发饰","衣装","翅饰"};
    public static readonly int[] Hues={0x65eed8,0xff82ac,0xaaa0ff,0xfff3cb,0xffbb44,0xff7897,
        0x47c6ad,0xeb6a84,0x6559ac,0x5aedcd,0xfe8eab,0x8b92ff};
    public static int Cost(int id)=>id<12 ? 12+id%3*12+id/3*6 : Prices[id-12];
    public static int Count(int bits){
        int n=0;
        while(bits>0){bits&=bits-1;n++;}
        return n;
    }
    public static int Steps(int i)=>i==3?5:i==6?8:4;
    public bool Finished(int i)=>story[i]>=Steps(i);
    public int Chapters {
        get{int n=0;for(int i=0;i<7;i++)if(Finished(i))n++;return n;}
    }
    public bool Has(int id)=>id>=0 && id<12+Prices.Length && (id>=12 && Cost(id)==0 || (owned&(1<<id))!=0);
    public bool CanCall(int i)=>i>=0 && i<7 && (story[i]>0 || (chart&(3<<(2*i)))!=0);
    public int Level(int i)=>bond[i]>=6?3:bond[i]>=3?2:bond[i]>0?1:0;
    public bool Marked(int id)=>(chart&(1<<id))!=0;
    public static int First(int id)=>id<14 && id%2==0?18:12;
    public bool HasPage(int i)=>(album&(1<<i))!=0;
    public int NextPage {
        get{for(int i=0;i<6;i++)if(!HasPage(i))return i;return 6;}
    }
    public static DewLedger Decode(string json){
        var data=string.IsNullOrEmpty(json)?null:JsonUtility.FromJson<DewLedger>(json);
        if(data==null)return new DewLedger();
        data.Validate();
        return data;
    }
    public static DewLedger Load(){
        try{return Decode(PlayerPrefs.GetString(Key,""));}
        catch(ArgumentException){Debug.LogWarning("雨后手记无法读取，已保留主线存档。");return new DewLedger();}
    }
    public void Save(){
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
    void Validate(){
        void Fit(ref int[] a,int length){
            if(a==null || a.Length!=length)Array.Resize(ref a,length);
        }
        Fit(ref story,7);Fit(ref bond,7);Fit(ref garden,Plots);Fit(ref turn,Plots);
        if(worn==null || worn.Length!=4)worn=new[]{-1,-1,-1,-1};
        chart&=(1<<Sites)-1;circuit&=chart;album&=63;attended&=127;owned&=(1<<(12+Prices.Length))-1;
        if(Count(circuit)>=3)circuit=0;
        for(int i=0;i<7;i++){
            story[i]=Mathf.Clamp(story[i],0,Steps(i));bond[i]=Mathf.Clamp(bond[i],0,6);
        }
        if(story[6]>0 && !Finished(6))story[6]=1+Count(album);
        for(int i=0;i<Plots;i++){
            if(garden[i]<0 || garden[i]>=Prices.Length || !Has(12+garden[i]))garden[i]=0;
            turn[i]&=3;
        }
        for(int i=0;i<4;i++)if(!Has(worn[i]) || worn[i]/3!=i)worn[i]=-1;
        if(!CanCall(active))active=-1;
        ValidateInk();
        ValidateDays();
        ValidateHerbs();
        ValidateCaches();
        if(follow<0 || follow>EndTrail || follow>0 && follow<=7 && Finished(follow-1) ||
           follow==8 && gathered>=3)follow=0;
        if(weather<0 || weather>=7)weather=0;
        gathered=Mathf.Clamp(gathered,0,3);
        if(!(elapsed>=0 && elapsed<Season))elapsed=0;
        if(!(waterAge>=0 && waterAge<=60))waterAge=0;
        harvest=Mathf.Clamp(harvest,0,3);dew=Mathf.Clamp(dew,0,999999);
    }
    int Grant(int value){dew=Mathf.Min(999999,dew+value);return value;}
    // A repeated bell in the same place never completes a route. Any three
    // different sea or sky marks (including first visits) form one circuit.
    public int Explore(int id){
        if(id<0 || id>=Sites || (circuit&(1<<id))!=0)return 0;
        int gift=Marked(id)?0:First(id);
        chart|=1<<id;circuit|=1<<id;
        if(Count(circuit)==3){circuit=0;circuits++;gift+=CircuitGift;}
        return Grant(gift);
    }
    public int Advance(int i,int expected,int photo=-1){
        if(i<0 || i>=7 || story[i]!=expected || Finished(i))return 0;
        if(i==6 && expected>0 && expected<7){
            if(photo<0 || photo>5 || HasPage(photo))return 0;
            album|=1<<photo;
        }
        story[i]++;
        // Keep the chapter gifts usable immediately in the garden.
        if(!Finished(i))return 0;
        int[] gifts={6,4,5,8,10,9,11};
        owned|=1<<(12+gifts[i]);
        return Grant(ChapterGift);
    }
    public bool Purchase(int id){
        if(id<0 || id>=12+Prices.Length || Has(id) || dew<Cost(id))return false;
        dew-=Cost(id);owned|=1<<id;
        return true;
    }
    public bool Wear(int id){
        if(id<0 || id>=12 || !Has(id))return false;
        int slot=id/3;
        worn[slot]=worn[slot]==id?-1:id;
        return true;
    }
    public int Arrange(int plot,int kind,int rotation){
        if(plot<0 || plot>=Plots || kind<0 || kind>=Prices.Length || !Has(12+kind))return -1;
        garden[plot]=kind;turn[plot]=rotation&3;
        if(kind==0 || (placed&(1<<kind))!=0)return 0;
        placed|=1<<kind;
        return Grant(3);
    }
    public int Water(){
        if(Array.IndexOf(garden,1)<0 || harvest>=3 || harvest>0 && waterAge<60)return -1;
        harvest++;waterAge=0;
        return Grant(harvest==3?10:3);
    }
    public bool Call(int i){
        if(!CanCall(i))return false;
        active=active==i?-1:i;return true;
    }
    public int Befriend(){
        if(active<0 || bond[active]>=6 || (stamps&(1<<active))!=0)return -1;
        int old=Level(active);
        bond[active]++;stamps|=1<<active;
        return Grant(Level(active)>old?6:0);
    }
    public void Adventure(){stamps=0;}
    public bool Tick(float dt){
        waterAge=Mathf.Min(60,waterAge+dt);
        elapsed+=dt;
        if(elapsed<Season)return false;
        NextWeather();return true;
    }
    public void NextWeather(){
        weather=(weather+1)%7;gathered=0;elapsed=0;
    }
    public int Gather(){
        if(gathered>=3)return 0;
        if(++gathered<3)return 0;
        int gift=(attended&(1<<weather))==0?16:8;
        attended|=1<<weather;Adventure();
        return Grant(gift);
    }
}
