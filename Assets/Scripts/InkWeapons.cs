using UnityEngine;

// The weapon rack is independent of wardrobe IDs, scroll bindings and plot items.
// Zero is the traveller's own bell light. It can never be sold or lost.
internal sealed partial class DewLedger {
    public int weapons,weapon;
    internal bool OwnWeapon(int id)=>id==0 || id>0 && id<=InkWeapon.Count && (weapons & (1<<id))!=0;
    internal bool EquipWeapon(int id){
        if(!OwnWeapon(id) || id==weapon)return false;
        weapon=id;
        return true;
    }
    internal bool BuyWeapon(int seller,int id){
        if(id<=0 || id>InkWeapon.Count || id!=seller+1 || OwnWeapon(id))return false;
        var cost=InkWeapon.Rack[id].Price;
        if(dew<cost)return false;
        dew-=cost;
        weapons|=1<<id;
        return true;
    }
    void ValidateWeapons(){
        weapons&=(1<<(InkWeapon.Count+1))-2;
        if(!OwnWeapon(weapon))weapon=0;
    }
}

// One rhythm and defensive speciality per island. The close weapons use
// InkReach, while the other three and the unarmed bell use projectiles.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class InkWeapon {
    internal const int Sword=1,Fan=2,Spear=3,Twins=4,Hammer=5,Bow=6,Staff=7,Count=Staff;
    internal readonly string Name,Style,Attack,Block;
    internal readonly int Price,Hue,Counter;
    internal readonly float Tempo,Window,Speed;
    readonly int first,second,third;
    internal int Damage(int beat)=>beat==3?third:beat==2?second:first;
    internal static int Extra(int id,int beat)=>id switch{
        Fan when beat==3=>2,Bow when beat==3=>1,_=>0
    };
    internal string Pattern=>first+" · "+second+" · "+third;
    InkWeapon(string name,string style,int price,int hue,float tempo,float window,int counter,int a,int b,int c,
        float speed,string attack,string block){
        Name=name;Style=style;Price=price;Hue=hue;Tempo=tempo;Window=window;Counter=counter;
        first=a;second=b;third=c;Speed=speed;Attack=attack;Block=block;
    }
    internal static readonly InkWeapon[] Rack={
        new InkWeapon("铃光","徒手",0,0x95eddb,1,.20f,6,1,1,2,29,
            "交替出掌，第三击加重。","抵消来刺，精准格挡凝一瓣莲光。"),
        new InkWeapon("听松","剑",12,0x91ebca,.94f,.25f,7,1,2,2,34,
            "近身横扫一片，第三击打断普通墨影蓄势。","格挡时将墨刺弹回，削去一层墨。"),
        new InkWeapon("寄风","折扇",18,0xfaa7bb,1.08f,.24f,5,1,1,1,26,
            "第三击展开扇面，额外分出两束追击。","首次挡住墨刺时再卷走附近飞刺。"),
        new InkWeapon("分潮","长枪",22,0x83d9ff,1.12f,.18f,8,1,1,4,40,
            "直刺贯穿五步内墨影，收招四伤，善破甲。","精准格挡将原来的墨刺以双倍威力送回。"),
        new InkWeapon("归燕","双刃",24,0xffd194,.74f,.16f,7,1,2,1,36,
            "小步追身，第二击双刃合斩，贴身连攻。","精准格挡后，全反击的收招更快。"),
        new InkWeapon("暮钟","重锤",30,0xff975b,1.46f,.22f,9,2,2,4,24,
            "砸地震伤一片，末击削去七层墨甲。","每次格挡凝一瓣莲光，精准时再凝一瓣。"),
        new InkWeapon("月弦","长弓",28,0xabbdff,1.28f,.17f,8,1,1,2,53,
            "八步外主箭伤害加一，第三击加射月箭。","精准格挡后可多等半秒再接全反击。"),
        new InkWeapon("照竹","灵杖",32,0xc0ef7d,1.07f,.28f,5,1,1,2,30,
            "命中拖慢敌人蓄力，第三击多凝一瓣。","精准格挡恢复一点心光。")
    };
}
