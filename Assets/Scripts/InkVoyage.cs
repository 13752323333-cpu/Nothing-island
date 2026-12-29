using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Mark=WispCanvas.Ink;
using Echo=InkEchoes.Echo;

internal sealed partial class InkPainter {
    void Second(Echo e){
        float u=e.Phase,a=Envelope(u);
        var f=Plane(e.axis);
        var hand=e.at;
        var root=hand-Up*.86f+f*.62f;
        switch(e.sign){
            case Thunder:
                Stamp(hand+Up*.38f,.83f,violet,.74f*a,Mark.Scroll,u*1.5f);
                Rainfall(hand,u,arc,Mark.Spark,20,.081f,1.29f,2.11f,2.33f);
                break;
            case Crane:
                Rainfall(hand,u,white,Mark.Feather,24,.147f,2.49f,1.07f,1.03f);
                break;
            case Tide:
                for(int s=-1;s<=1;s+=2)
                    Rainfall(root+f*(.29f+u*6.8f)+Across(f)*(s*1.83f),u,ice,Mark.Drop,26,.09f,1.87f,2.93f);
                break;
            case Dream:
                Rainfall(root,u,blush,Mark.Star,36,.128f,2.45f,3.59f,2.1f);
                break;
            case InkSigns.Ember:
                Rainfall(root,u,honey,Mark.Feather,36,.164f,1.96f,3.3f,2.16f);
                break;
            case Comet:
                Rainfall(hand,u,violet,Mark.Spark,27,.133f,2.36f,3.71f,2.61f);
                break;
            case Bamboo:
                Rainfall(root,u,jade,Mark.Leaf,25,.18f,1.66f,2.68f,1.44f);
                break;
        }
    }
    void Lightning(Vector3 cloud,Vector3 ground,float phase,float a){
        if((cloud-ground).sqrMagnitude<.01f)return;
        int tick=FloorToInt(phase*7);
        for(int i=0;i<=15;i++){
            float f=i/15f;
            var noise=right*(Noise(i+tick*21)-.5f)+up*(Noise(i*3+9)-.5f);
            nodes[i]=Vector3.Lerp(cloud,ground,f)+noise*(.79f*Sin(f*PI));
        }
        pen.Stroke(nodes,16,.16f,indigo,violet,.91f*a,tick);
        pen.Stroke(nodes,16,.054f,ice,white,a,tick);
        var top=nodes[5];var mid=nodes[9];
        Beam(top,top+right*.91f-Up,up*.26f,.043f,white,violet,a*.8f,5);
        Beam(mid,mid-right*.79f-Up*.41f,-up*.24f,.046f,ice,violet,a*.84f,5);
    }



    void Boon(Vector3 center,InkBlessings status,InkDuel fight){
        if(status.fire>0){
            float a=Min(1,status.fire*3);
            for(int i=0;i<2;i++){
                float b=time*4+i*PI;
                Sweep(center,East,North,.87f,b,2.45f,.08f,sun,honey,a,.13f,.28f,14);
                Flash(center+Rad(b+2.45f)+Up*.28f,.22f,honey,a);
            }
        }
        if(status.leaves>0){
            for(int i=0;i<status.leaves;i++){
                float b=time*1.42f+i*Circle/status.leaves;
                var point=center+Rad(b)*1.17f-Up*.17f;
                var axis=Rad(b+PI*.5f);
                Petal(point,Up*.51f+axis*.39f,Up*.13f,(axis-Up)*.132f,jade,white,Clamp01(status.screen*3),b);
                Stamp(point,.31f,jade,.69f);
            }
        }
        if(status.dream>0 && fight==null)
            for(int j=0;j<3;j++)Stamp(center+Rad(time*2+j*2.09f)*1.25f+Up*.69f,.26f,
                blush,Clamp01(status.dream*3),Mark.Moth,Sin(time+j));
        if(fight==null)return;
        HoldWard(fight,center);
        for(int k=0;k<fight.Petals;k++){
            var offset=Rad(k*Circle/fight.Arts.Petals-time*.77f);
            var at=center+offset*.79f-Up*.38f;
            Stamp(at,fight.Ready?.206f:.137f,honey,.86f,Mark.Petal,time+k);
            if(fight.Ready)Stamp(at,.36f,honey,.45f);
        }
    }
    void Enemy(InkDuel fight){
        for(int k=0;k<fight.Count;k++){
            var shade=fight.Foes[k];
            if(shade.Hearts==0 || !Visible(shade.Position,3))continue;
            var at=shade.Position;
            if(fight.Retry<=0)Omen(fight,k);
            if(fight.Frost>0){
                Rime(at,fight.Frost,k);
                Cold(at,fight.Frost,.84f);
            }
            if(fight.blessings.dream>0){
                for(int j=0;j<5;j++){
                    var q=at+Rad(time*2+Circle*j/5)*1.25f+Up*(.51f*Sin(2*time+j)+.4f);
                    if(j<2 && SolidRoom(155))Moth(q,right,up,.241f,time*11+j,Min(1,fight.blessings.dream*3));
                    else Stamp(q,.28f,j%2==0?pink:violet,Min(1,fight.blessings.dream*3),Mark.Moth,.6f*Sin(j+time*3));
                }
            }
        }
        for(int i=0;i<fight.Sparks.Length;i++){
            ref var shot=ref fight.Sparks[i];
            if(shot.Life<=0 || shot.Cut!=0 || !Visible(shot.At,3))continue;
            if(!shot.Friendly){
                Needle(shot.At,shot.Velocity,4.5f-shot.Life,Clamp01(shot.Life*3),fight.Giant || fight.Mood==InkMood.Grief);
                if(fight.Frost>0)Cold(shot.At,fight.Frost,.42f);
                continue;
            }
            if(!Room(85))break;
            int power=shot.Heavy?Min(7,shot.Power+2):shot.Power>=2?3:1;
            int sign=shot.Returned?InkSigns.Return:shot.Lotus?InkManual.Bloom:shot.Sign;
            Bolt(shot.At,shot.Velocity,sign,power,Max(0,(shot.Returned?3:4.5f)-shot.Life),i,
                shot.Swing && fight.CloseArm?0:fight.Arts.Weapon);
        }
    }
}
