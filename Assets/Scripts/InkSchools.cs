using UnityEngine;
using static UnityEngine.Mathf;
using static InkSigns;

// Only owned, worn items count. The ward, the extra pressure and the
// efficiency never add a key, active spell or unlock to the saved wheel.
internal readonly partial struct InkArts {
    internal int Pieces(int school){
        if((uint)school>=3)return 0;
        return DewLedger.Count(worn&(0x249<<school));
    }
    internal static string School(int item)=>(item%3) switch{0=>"破阵",1=>"守心",_=>"星海"};
    internal string SetHint(int item){
        int count=Pieces(item%3);
        string line=(item%3) switch{
            0=>"两件  三响再削两甲    ·    四件  三响再伤一层",
            1=>"两件  精准格挡缓敌    ·    四件  全反击命中回一心",
            _=>"两件  卷轴少耗 2 法力    ·    四件  冷却再减 1 秒"
        };
        return School(item)+"   "+count+" / 4     "+line;
    }
    internal string Schools{
        get{
            string result="";
            for(int i=0;i<3;i++){
                int n=Pieces(i);
                if(n>=2)result+=(result.Length==0?"   ":" · ")+School(i)+" × "+n;
            }
            return result;
        }
    }
    internal InkTechnique Stats(int id){
        var action=Technique(id);
        if(action==null || Pieces(2)<2)return action;
        return action.Thrifty(Pieces(2)==4);
    }
}
internal static class InkRoles {
    internal static string Function(int id)=>id switch{
        Stars=>"双发追击",Rain=>"群体散射",Crane=>"分路追踪",Comet=>"持续追击",
        Frost=>"冻结碎甲",Dream=>"群体沉睡",Thunder=>"单体破甲",Tide=>"清刺破甲",
        Return=>"反射飞刺",Bamboo=>"抵挡伤害",Dew=>"恢复保护",Lotus=>"积攒莲光",
        InkSigns.Ember=>"强化普攻",InkManual.Bloom=>"群体收招",_=>""
    };
}
