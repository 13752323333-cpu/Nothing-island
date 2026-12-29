using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;


internal sealed partial class WindMotes {
    // Actual world-space strokes, drawn by the same depth-tested ribbon
    // pass as the returning thorns. No screen-space damage or spawned prefab.
    void WriteSigns(InkSigns hands,Spirit player,InkDuel fight,float t){
        foreach(var bolt in hands.shots){
            if(bolt.time<=0)continue;
            var color=bolt.beat==4?C(0xffae54):bolt.beat==3?C(0xffed98):bolt.sign==0?C(0x86ffef):C(InkSigns.Tints[Min(InkSigns.Count,bolt.sign)]);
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
            var tail=at-bolt.aim*Min(1.9f,.07f+bolt.speed*Max(0,InkSigns.FlightTime-bolt.time));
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
        if(hands.hold.Held){
            float fill=hands.hold.Fill;
            var seed=(player.Palm(0)+player.Palm(1))*.5f+player.root.forward*.15f;
            var gold=C(0xffbb65);
            Dot(seed,.42f+.65f*fill,gold,.80f,Ink.Fog,t);
            Dot(seed,.13f+.22f*fill,light,1,Ink.Star,t*6);
            for(int i=-1;i<=1;i+=2){
                var axis=(lens.up+i*.31f*lens.forward).normalized;
                brush.Arc(seed,lens.right,axis,.62f-.29f*fill,i*t*5,1.2f+4.91f*fill,.048f,gold,.88f,t,26);
            }
            return;
        }
        if(hands.Pulse<=0 || hands.Last>InkSigns.Count)return;
        int id=hands.Last;
        float f=1-Clamp01(hands.Pulse/(id==0?.48f:.79f)),a0=Sin(PI*Pow(f,.72f));
        var hue=id>0?C(InkSigns.Tints[id]):hands.Beat>=3?C(0xffcf74):C(0x85f2ff);
        for(int i=0;i<(id==0?1:2);i++){
            if(id==0 && fight?.Active==true)break;
            var palm=player.Palm(id==0 && hands.Beat==2?1:i);
            Dot(palm,.43f,hue,a0*.83f,Ink.Fog,t);
            Dot(palm,.16f,light,a0,Ink.Star,t);
            brush.Arc(palm,lens.right,lens.up,.119f+.19f*f,(i*2-1)*7*f,5.38f,.038f,hue,.95f*a0,t,18);
        }
        if(id==0 || id==InkSigns.Stars || id>InkManual.Bloom)return;
        if(id==InkSigns.Dew){
            var center=(player.Palm(0)+player.Palm(1))*.5f+Y*(.24f+.6f*f);
            OpenLotus(center,t,f,.41f,hue);
        }
        if(id!=InkSigns.Frost && id!=InkSigns.Return)return;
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
