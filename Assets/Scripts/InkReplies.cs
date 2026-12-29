using UnityEngine;
using static UnityEngine.Mathf;

// A reply is still one press after a precise F guard. Secondary effects
// require the returning blow to actually reach its target.
internal sealed partial class InkDuel {
    internal static string Reply(int weapon)=>weapon switch{
        InkWeapon.Sword=>"松涛   波及五步内其他墨影两层",
        InkWeapon.Fan=>"回岚   清空飞刺并护身一秒",
        InkWeapon.Spear=>"穿山   额外削去四层墨甲",
        InkWeapon.Twins=>"叠燕   四步内合击再伤两层",
        InkWeapon.Hammer=>"裂钟   震断近敌蓄势，额外削两甲",
        InkWeapon.Bow=>"追月   从两侧再射两支月箭",
        InkWeapon.Staff=>"长青   获得一点五秒受击保护",
        _=>"精准格挡后再点左键打出全反击"
    };
    void ReplyHit(ref Spark shot,Vector3 at){
        int weapon=Arts.Weapon;
        if(weapon==0)return;
        var forward=InkReach.Facing(shot.Velocity);
        var side=Vector3.Cross(Vector3.up,forward);
        switch(weapon){
            case InkWeapon.Sword:
            case InkWeapon.Hammer:{
                bool blunt=weapon==InkWeapon.Hammer;
                bool shield=Protected;
                var center=Foes[shot.Owner].Position;
                if(blunt){
                    Scar(2);
                    var foot=center;
                    float y=IslandContact.Surface(center,.25f);
                    foot.y=Abs(y-foot.y)<4?y+.03f:center.y-1.28f;
                    echoes?.Start(InkEchoes.Kind.Quake,foot,forward,0,6,.73f);
                }
                const int mask=1<<IslandContact.Layer;
                for(int i=0;i<Count;i++){
                    if(i==shot.Owner || i==0 && shield)continue;
                    var foe=Foes[i];var dest=foe.Position;
                    if(foe.Hearts<=0 || (dest-center).sqrMagnitude>25 ||
                        Physics.Linecast(center,dest,mask,QueryTriggerInteraction.Ignore) ||
                        Physics.Linecast(dest,center,mask,QueryTriggerInteraction.Ignore))continue;
                    if(blunt)Interrupt(foe);
                    else foe.Hearts=Max(0,foe.Hearts-2);
                    foe.Flash=.28f;
                    echoes?.Start(InkEchoes.Kind.Strike,dest,dest-center,0,2,.48f);
                }
                break;
            }
            case InkWeapon.Spear:Scar(4);break;
            case InkWeapon.Twins:
                if((Foes[shot.Owner].Position-shot.Launch).sqrMagnitude<=16)shot.Power+=2;
                break;
            case InkWeapon.Fan:
                Dissolve(InkSigns.Return);
                RaiseGuard(1);
                break;
            case InkWeapon.Bow:{
                int target=shot.Owner;
                for(int i=-1;i<=1;i+=2){
                    target=NextOpen(target);
                    Emit(shot.Launch,forward*9+side*(i*8)+Vector3.up*5,target,true,1,swing:true);
                }
                break;
            }
            case InkWeapon.Staff:Grace=Max(Grace,1.5f);break;
        }
        var point=weapon is InkWeapon.Staff or InkWeapon.Fan?previous:at;
        echoes?.Start(InkEchoes.Kind.Reply,point,forward,0,weapon,.77f);
    }
}
