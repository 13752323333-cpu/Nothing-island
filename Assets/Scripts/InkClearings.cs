using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class DewLedger {
    // Saved alongside the wave. Do not populate a second time after loading,
    // travelling or clearing all but the original shoreline residents.
    public bool pastureSurveyed;
    internal bool NeedsPasture=>!pastureSurveyed && inkLives.Count!=0;

    internal bool SpreadInk(Meadow world){
        if(!NeedsPasture)return false;
        StartInk();
        pastureSurveyed=true;
        int initial=inkLives.Count;
        int turn=unchecked((int)(nextInkUtc/InkPeriod));
        for(int i=0;i<initial;i++){
            var mark=inkLives[i];
            if(mark.Island>HiddenCove.Index)continue;
            // A save upgraded mid-wave keeps islands already cleared quiet.
            bool repeat=false;
            for(int j=0;j<i;j++)if(inkLives[j].Island==mark.Island)repeat=true;
            if(!repeat)MarkClearings(world,mark,turn);
        }
        return true;
    }

    // Three pairs per island. Pick the near pair first so a new arrival
    // can see the ink before entering its eight metre alarm radius.
    void MarkClearings(Meadow world,InkFate mark,int turn){
        int island=mark.Island;
        var start=WildPasture.Origin(world,island);
        var used=new Vector3[6];
        int count=0;
        int stride=1+(int)(Roll(250+island,turn)%6);
        float angle=(Roll(300+island,turn)%360)*Deg2Rad;
        bool Spot(int x,int z,out int key,out Vector3 point){
            key=WildPasture.Identity(island,x,z,inkSeed);
            point=default;
            if(key==lured || Housed(key) || StainOf(key)>=0 ||
                !WildPasture.Locate(world,key,out point))return false;
            if((point-start).sqrMagnitude<12*12 || HearthMap.LotDistance(island,point.x,point.z)<10)return false;
            for(int n=0;n<count;n++)if((point-used[n]).sqrMagnitude<32*32)return false;
            return true;
        }
        for(int ring=0;ring<3;ring++){
            int before=count;
            // Bound the search even on a steep shore or a heavily built island.
            for(int j=0;j<40;j++){
                float a=angle+2.4f*(j+ring);
                float radius=ring==0?1+j%3*.35f:ring==1?3.6f+j%4*.41f:5.7f+j%5*.48f;
                if(j>=24)radius=2.3f+j%6*.54f;
                int x=RoundToInt(Cos(a)*radius),z=RoundToInt(Sin(a)*radius);
                if(!Spot(x,z,out int one,out var front))continue;
                int dir=(int)(Roll(one,turn)%4);
                for(int k=0;k<4;k++){
                    int d=(dir+k)%4;
                    if(!Spot(x+(d==0?1:d==2?-1:0),z+(d==1?1:d==3?-1:0),out int two,out var flank))continue;
                    float distance=(front-flank).sqrMagnitude;
                    if(distance<9*9 || distance>23*23)continue;
                    Stain(one,(mark.mood+(count+1)*stride)%7);
                    Stain(two,(mark.mood+(count+2)*stride)%7);
                    used[count++]=front;used[count++]=flank;
                    break;
                }
                if(count>before)break;
            }
        }
    }
}
