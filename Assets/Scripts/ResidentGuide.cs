using UnityEngine;

// A temporary detour. Retain the pinned port and story target, so the
// light returns to its previous task when the traveller meets the local.
public sealed partial class IslandGame {
    int residentTrip=-1,markedPort,markedStory,markedSide;
    bool markedWindow;
    bool CanLocateResident=>villagers!=null && villagers.Actor!=null &&
        villagers.Index==current && OnTrialShore && !ritual.Raising && !ritual.Performing &&
        !study.Showing && !Visiting && !Surfacing;
    bool FindingResident=>residentTrip>=0 && residentTrip==current && CanLocateResident &&
        markedPort==pinned && markedWindow==traceReturn && markedSide==optional &&
        markedStory==landTarget && !WildWalk && !MailRun && compass;

    void SeekResident(){
        if(!CanLocateResident)return;
        if(FindingResident){
            residentTrip=-1;
            Say("收起寻人指引");
        }else{
            EndMail();
            meadow.wild.circuit.End();
            markedPort=pinned;markedWindow=traceReturn;
            markedStory=landTarget;markedSide=optional;
            residentTrip=current;compass=true;
            Say(NameOf(current)+"   ·   沿光路去找"+IslandFolk.Roles[current]+IslandFolk.Names[current]);
        }
        PlayUiTone(.122f,1.13f);
        journalOpen=false;
    }
    void ResidentButton(ChartRect page,float alpha){
        if(!CanLocateResident)return;
        var caption=FindingResident?"F   收起寻人":"F   本岛 · 找"+IslandFolk.Names[current];
        if(ActionButton(page.Box(14,8,146,28),caption,false,FindingResident,alpha,14))SeekResident();
    }
}
