using UnityEngine;
using I=IslandItems;

public sealed partial class IslandGame {
    void DrawRanch(PackGeometry.Frame frame){
        Rect Box(float x,float y,float w,float h)=>frame.Box(x,y,w,h);
        Card(Box(144,36,992,648),.98f,16,UiBorderGold);
        PackText(Box(182,57,244,43),"林间牧场",28,UiGold,textLeft);
        PackIcon(SatchelArt.Dew,Box(437,62,31,31));
        PackText(Box(478,57,183,43),"雨露  "+dew.dew,17,UiCeladon,textLeft);
        PackText(Box(629,57,192,43),"家园  "+(privateLand?.animals??0)+" / "+ParcelLand.MaxPets,16,UiCeladon,textLeft);
        if(ActionButton(Box(831,58,129,39),"B   背包")){OpenPack(false);return;}
        if(ActionButton(Box(974,58,126,39),"F6   关闭")){EndPack();return;}
        PackRule(frame,179,113,922);
        PackText(Box(181,119,197,41),"附近  ·  24 米内",16,UiMuted,textLeft);
        PackText(Box(366,119,114,41),"最近距离",16,UiMuted);
        PackText(Box(508,119,182,41),"偏爱的草药  /  库存",16,UiMuted);
        PackText(Box(729,119,163,41),"野外带回",16,UiMuted);
        PackText(Box(909,119,189,41),"永久解锁",16,UiMuted);
        for(int kind=0;kind<5;kind++){
            int id=(int)Piece.Hare+kind,herb=DewLedger.Favorite(kind);
            int qty=dew.Packed(herb);
            int near=wildlife.pasture.Closest(dew,p,kind,out float distance,out bool ink);
            bool following=dew.lured!=0 && (dew.lured&7)==kind;
            bool available=near!=0 && qty>0 && dew.lured==0;
            float y=159+65*kind;
            if(following || kind%2==0)Lacquer(Box(170,y,940,61),WithAlpha(UiJade,following?.17f:.055f),9);
            PackIcon(id,Box(179,y+3,55,55));
            PackText(Box(243,y,130,61),DewLedger.Animals[kind],19,UiIvory,textLeft);
            string status=following?"同行中":near!=0?Mathf.CeilToInt(distance)+" 米":ink?"待净化":"未发现";
            PackText(Box(366,y,114,61),status,16,following || ink?UiGold:near!=0?UiJade:UiMuted);
            PackIcon(I.Herb+herb,Box(508,y+8,45,45));
            PackText(Box(563,y,162,61),DewLedger.Herbs[herb]+"  × "+qty,16,qty>0?UiCeladon:UiMuted,textLeft);
            if(ActionButton(Box(729,y+9,163,43),"引来  ·  1 株",available,false,1,16,available)){
                RanchLure(kind);return;
            }
            string label=dew.Owns(id)?CanPackBuild?"营造放置":"已购入":"购买  "+VillageMarket.Cost(id);
            if(ActionButton(Box(909,y+9,189,43),label)){RanchShop(id);return;}
        }
        PackRule(frame,179,497,922);
        int pen=(int)Piece.Pen;
        PackIcon(pen,Box(179,515,74,74));
        PackText(Box(269,511,370,39),"牧栏  ·  7 × 7",20,UiGold,textLeft);
        PackText(Box(269,552,411,34),dew.lured!=0?"同行的"+DewLedger.Animals[dew.lured&7]+"可直接入栏，无需购买":"牧栏自带两只雪耳兔，关门后可接收新住户",16,UiCeladon,textLeft);
        if(ActionButton(Box(913,525,185,47),dew.Owns(pen)?"建造牧栏":"图纸  "+VillageMarket.Cost(pen))){
            RanchShop(pen);return;
        }
        if(dew.lured!=0){
            if(ActionButton(Box(654,525,89,47),"放归")){ReleaseWild();return;}
            if(ActionButton(Box(754,525,145,47),"送入牧栏",true)){RanchSettle();return;}
        }
        PackRule(frame,179,606,922);
        bool notice=packTip!=null && Time.unscaledTime<packTipEnd;
        string help=!CanPackBuild?"在岛上采集药草，引来一只动物同行。净化雾杉岛后可建造牧栏、安置动物。":
            dew.lured!=0?"走到自家牧栏门口，按 F6 送入牧栏。营造时按 E 开关门、喂食，按 T 跟随或回窝。":
            "带一株喜欢的草药靠近动物，也可用雨露购买。营造时按 E 喂食，按 T 跟随或回窝。";
        PackText(Box(172,615,936,50),notice?packTip:help,16,notice?UiGold:UiMuted);
    }
}
