using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class InkSigns {
    // Overlay only the arms. Legs, the opposite arm of a normal shot, and
    // the root continue following walking, flight or swimming.
    internal void Pose(int hand,ref float lift,ref float fold,ref float spread,ref float palm,
                       ref float wrist,ref SpiritGestures.Arm fingers){
        if(Pulse<=0 || hand==1 && Last==0)return;
        float u=1-Clamp01(Pulse/(Last==0?.48f:.79f));
        float beat=SmoothStep(0,1,u*5.5f)*(1-SmoothStep(0,1,InverseLerp(.46f,1,u)));
        float reach=SmoothStep(0,1,InverseLerp(.14f,.57f,u));
        float angle=Last switch{Frost=>109,Return=>84,Rain=>99,Dew=>47,Lotus=>60,_=>86};
        float elbow=Last switch{Dew=>67,Lotus=>79,Return=>42,Stars when hand==1=>62,_=>16};
        float gap=Last switch{Frost=>55,Return=>44,Rain=>35,Dew=>5,Lotus=>1,_=>9};
        float cup=Last==Dew || Last==Lotus?1:0;
        float sweep=Last==Return?1:0;
        lift=Lerp(lift,angle-18*(1-reach)+Sin(u*PI)*6,beat);
        fold=Lerp(fold,elbow+22*(1-reach),beat);
        spread=Lerp(spread,gap*(.26f+.74f*reach),beat);
        palm=Lerp(palm,-18+30*cup,beat);
        wrist=Lerp(wrist,8+21*sweep*Cos(u*PI),beat);
        fingers.turn=Lerp(fingers.turn,27+35*cup,beat);
        fingers.across=Lerp(fingers.across,16*cup+24*(1-reach)*sweep,beat);
        fingers.open=Lerp(fingers.open,Last==Stars?.53f:Last==Lotus?.38f:1,beat);
    }
}

internal sealed partial class WindMotes {
    // Actual world-space strokes, drawn by the same depth-tested ribbon
    // pass as the returning thorns. No screen-space damage or spawned prefab.
    void WriteSigns(InkSigns hands,Spirit player,InkDuel fight,float t){
        foreach(var bolt in hands.shots){
            if(bolt.time<=0)continue;
            var color=bolt.sign==0?C(0x86ffef):C(InkSigns.Tints[bolt.sign]);
            var at=bolt.at;
            if(bolt.time<=.17f){
                float u=1-bolt.time/.17f;
                brush.Arc(at,lens.right,lens.up,.08f+.56f*u,t,6.26f,.063f,color,.92f*(1-u),t,21);
                for(int k=0;k<5;k++){
                    float a=1.2566f*k+.31f;
                    Dot(at+(Cos(a)*lens.right+Sin(a)*lens.up)*u*.68f,.124f,color,1-u,Ink.Spark,a);
                }
                continue;
            }
            var tail=at-bolt.aim*Min(1.9f,.07f+29*(1.22f-bolt.time));
            Ray(tail,at,lens.up*.075f,.194f,C(0x4b81fc),color,.96f,t,12);
            Ray(tail,at,-lens.up*.17f,.073f,C(0xffd193),pale,.78f,t,11);
            Dot(at,.59f,color,.88f,Ink.Fog,t);
            Dot(at,.34f,pale,.99f,Ink.Star,t*6);
            Dot(at,.153f,light,1);
        }
        var chest=player.root.position+Y*1.05f;
        if(hands.Warding>0 || hands.Protection>0){
            float alpha=Clamp01(Max(hands.Warding,hands.Protection)*4);
            Color tint=C(InkSigns.Tints[hands.Warding>0?InkSigns.Return:InkSigns.Dew]);
            for(int i=-1;i<=1;i+=2)
                brush.Arc(chest,Vector3.right,(Vector3.forward+.38f*i*Y).normalized,
                    1.14f,t*4*i,5.55f,.073f,tint,.87f*alpha,t+i,35);
        }
        if(hands.Seed>0){
            for(int i=0;i<2;i++)Dot(chest+Rad(t*2+i*PI)*.82f+Y*.14f,.182f,C(0xffd1fa),
                Min(1,hands.Seed*3),Ink.Drop,t+i);
        }
        if(hands.Pulse<=0)return;
        int id=hands.Last;
        float f=1-Clamp01(hands.Pulse/(id==0?.48f:.79f)),a0=Sin(PI*Pow(f,.72f));
        var hue=id>0?C(InkSigns.Tints[id]):C(0x85f2ff);
        for(int i=0;i<(id==0?1:2);i++){
            if(id==0 && fight.Active)break;
            var palm=player.Palm(i);
            Dot(palm,.43f,hue,a0*.83f,Ink.Fog,t);
            Dot(palm,.16f,light,a0,Ink.Star,t);
            brush.Arc(palm,lens.right,lens.up,.119f+.19f*f,(i*2-1)*7*f,5.38f,.038f,hue,.95f*a0,t,18);
        }
        if(id==0 || id==InkSigns.Stars)return;
        if(id==InkSigns.Dew || id==InkSigns.Lotus || id==InkSigns.Rain){
            var center=(player.Palm(0)+player.Palm(1))*.5f+Y*(.24f+.6f*f);
            OpenLotus(center,t,f,id==InkSigns.Rain?.84f:.48f,hue);
        }
        float radius=id==InkSigns.Frost?.29f+3.55f*(1-Pow(1-f,3)):.56f+.91f*f;
        var origin=chest+Y*(f*.65f-.42f);
        for(int s=-1;s<=1;s+=2){
            var axis=(Vector3.forward+s*.22f*Y).normalized;
            brush.Arc(origin,Vector3.right,axis,radius,s*t*2,5.84f,
                id==InkSigns.Frost?.102f:.058f,hue,.91f*a0,t+s,42);
            for(int k=0;k<9;k++){
                float angle=s*2.1f*f+.69813f*k;
                var point=origin+(Vector3.right*Cos(angle)+axis*Sin(angle))*radius;
                Dot(point,.11f+.09f*a0,hue,a0,Ink.Spark,angle);
            }
        }
    }
}
