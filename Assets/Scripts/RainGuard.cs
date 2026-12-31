using UnityEngine;
using static UnityEngine.Mathf;

internal static class RainGuard {
    static readonly string[] names={"雾耳 · 墨兔","蚀字 · 双生纸鸢","吞舟 · 提灯鲛","落英 · 镜蝶","焚钟 · 裂岳狻猊","遮星 · 逐岚鸮","守扉 · 双扇门神","缚钟者"};
    static readonly string[] hints={
        "它跳起时会扑出墨刺。看准红光，向侧面闪开，或按住 F 格挡。",
        "两只纸鸢轮流掠过椅背。留意第二发回刺，先击落其中一只。",
        "船底在震。漩涡会记住你的落脚处，闪出湿痕再回身。",
        "两瓣落花护着蝶心。打碎花瓣，留心蝶心张开后的扇状墨刺。",
        "抬爪是震地，低头是冲撞。站在它侧面击穿墨甲。",
        "它把小雀的声音藏在高处。离开俯冲的影子，等它落地。",
        "两扇门交错开合。先破门翼，见到红光时精准格挡，再点左键反击。",
        "七条红绳拴在它的墨翼上。先松开两边，我们一起走到钟下。"
    };
    static readonly string[] quiet={
        "小兔终于抬起耳朵。你刚才听见的，是它的心跳。",
        "椅背上露出两行小字。原来道歉的人也等着一句回信。",
        "它不过也想借一点灯光回家。听，船板上有脚步声了。",
        "她以前也这样接过花。后来，花落在我手上。",
        "两把伞，一把已经撑开了。另一把在等明天。",
        "它一直在学小雀唱歌。你听完了，它就肯把声音还回来。",
        "这一次，门里的人听见你来了。"
    };
    internal static string Name(int i)=>names[i];
    internal static string Tip(int i)=>hints[i];
    internal static string Soothed(int i)=>quiet[i];
}

internal sealed partial class InkDuel {
    internal bool Guardian {get;private set;}
    // Story beasts borrow the wild rig and telegraphed attacks, never its
    // spawn ticket, respawn deadline or three-hour repeatable bounty.
    internal void AwakenGuard(Vector3 player){
        if(!Active || Wild || Guardian)return;
        Guardian=true;
        InkForm form=Chapter switch{2=>InkForm.Reef,4=>InkForm.Crag,5=>InkForm.Gale,_=>InkForm.None};
        if(form!=InkForm.None){
            Threat=new InkThreat(InkWeight.Great,form);
            Count=1;FormBody(player);
            Foes[0].MaxHearts=Foes[0].Hearts=Chapter==2?139:130;
            return;
        }
        Count=Chapter==0?1:Chapter==1?2:3;
        for(int i=0;i<Count;i++){
            var f=Foes[i];
            int health=Chapter switch{
                0=>108,1=>53,3=>i==0?56:26,6=>i==0?64:22,_=>i==0?92:32
            };
            f.MaxHearts=f.Hearts=health;f.Flash=0;f.Charging=f.Twin=false;
            f.Next=2.32f+i*1.43f;f.Lock=previous;f.Position=Perch(i);
        }
    }
    void CounterFlight(int i,Vector3 d,float speed){
        var f=Foes[i];
        bool half=f.Hearts*2<=f.MaxHearts;
        if(Chapter==0 && half){
            f.Next=2.63f;
            echoes?.Start(InkEchoes.Kind.Gale,f.Position,d,life:.76f);
        }
        if(Chapter==1 || Chapter==6){
            f.Twin=!f.Twin;
            if(f.Twin)f.Next=1.65f;
        }
        if(Chapter==3 && i==0 || Chapter==0 && half || Chapter==6 && i==0){
            float turn=Chapter==0?26:15;
            for(int k=-1;k<=1;k+=2)Emit(f.Position,Quaternion.Euler(0,turn*k,0)*d*speed,i,false);
        }
        if(Sky && i==0 && half){
            Emit(f.Position,Quaternion.Euler(0,11,0)*d*speed,i,false);
            Emit(f.Position,Quaternion.Euler(0,-11,0)*d*speed,i,false);
            f.Next=1.94f;
        }
    }
}
