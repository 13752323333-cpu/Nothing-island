using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The lantern and the bronze arc share the same hinge. The crescent has a
// hollow centre. Nothing blocks the opening between its rim and the lantern.
public sealed partial class HiddenCove {
    readonly List<HangingBell> hangers=new List<HangingBell>();
    CapsuleCollider lanternGauge;
    float lastWind=-1;

    void Hang(Vector3 anchor,float drop,float size,bool ring=false){
        if(!lanternGauge){
            var gauge=new GameObject("月门 · 触碰量规").transform;
            gauge.SetParent(root,false);
            lanternGauge=WaterBody.Gauge(gauge);
        }
        bool lamp=size>0;
        var cord=new ForestMesh(351+hangers.Count);
        float radius=ring?1.33f:0;
        var p=-Y*drop;
        var stop=lamp?p+Y*(size*.527f):p;
        float wire=ring?.052f:.03f;
        cord.Tube(Vector3.zero,stop,wire,wire*.84f,Brass,8,6,false);
        cord.Hoop(Vector3.down*.051f,X,Y,.107f,wire*.75f,Brass,6,12);
        if(lamp){
            Lamp(cord,p,size);
            if(ring){
                cord.Hoop(p,X,Y,radius,.086f,Brass,6,42);
                cord.Hoop(p,X,Y,radius+.084f,.021f,Gold,6,42);
                for(int k=0;k<8;k++){
                    float a=k*PI*.25f;
                    var d=X*Cos(a)+Y*Sin(a);
                    cord.Oval(p+d*radius,Vector3.one*.123f,k%2==0?Jade:Gold,6,9,5);
                }
            }
        }else{
            cord.Tube(p,p-Y*.49f,.081f,.16f,Brass,11,6,false);
            cord.Hoop(p-Y*.479f,X,Z,.159f,.016f,Gold,6,18);
            cord.Oval(p-Y*.53f,Vector3.one*.064f,Gold,4);
        }
        var tr=cord.Place(ring?"月门 · 铜月灯":lamp?"柳灯":"月门 · 小铃",paint,Center+anchor,false);
        tr.SetParent(root,true);
        WaterBody.Pill(tr,stop*.5f,wire+.006f,-stop.y+.04f);
        if(lamp){
            WaterBody.Pill(tr,p-Y*.015f*size,.322f*size,1.088f*size);
            WaterBody.Ball(tr,p-Y*(.556f*size),.085f*size);
        }else WaterBody.Pill(tr,p-Y*.291f,.164f,.609f);
        if(ring){
            // Short chord lengths leave the aperture open without clipping
            // through the curved rim between the main points of the rose.
            for(int k=0;k<48;k++){
                float a=k*Tau/48;
                WaterBody.Ball(tr,p+(X*Cos(a)+Y*Sin(a))*radius,.134f);
            }
        }
        hangers.Add(new HangingBell(tr,lanternGauge,drop+Max(.6f,Max(size*.57f,radius)),
            ring?1.42f:lamp?.37f*size:.17f));
    }

    void Sway(float now,Vector3 visitor,Meadow world){
        float dt=lastWind<0?0:Clamp(now-lastWind,0,.071f);
        lastWind=now;
        Vector3? friend=world!=null && world.wake.Guest(out var guest)?guest:null;
        for(int k=0;k<hangers.Count;k++){
            var item=hangers[k];
            var p=item.Point;
            if((p-visitor).sqrMagnitude>78*78 && (!friend.HasValue || (p-friend.Value).sqrMagnitude>78*78))continue;
            float air=1.16f*Sin(now*.96f+3.3f*k)+.48f*Sin(now*1.34f+k);
            if(item.Step(dt,visitor,friend,air))
                world?.Sound?.Reply(IslandSound.Fx.Chimes,p,.162f,22,0,item.Pitch);
        }
    }
}
