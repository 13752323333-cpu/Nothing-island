using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Buoyant paper lanterns tethered at the keel. Each one is a single
// collision shape. A hand can move it, but never separate lamp and hull.
public sealed partial class DeepSea {
    sealed class FerryLight {
        internal Transform hull;
        internal Vector3 berth,pin,eye;
        internal Quaternion turn;
        internal WaterBody body;
        internal MooringLine line;
        internal float seed,size;
        internal Vector3 drift,speed;
    }
    readonly System.Collections.Generic.List<FerryLight> ferryLights=new System.Collections.Generic.List<FerryLight>(14);

    void TieSkiff(ForestMesh baseMesh,Vector3 foot,Vector3 center,float size,float yaw){
        int j=ferryLights.Count;
        var pin=foot+Y*.27f;
        baseMesh.Tube(foot-Y*.62f,foot+Y*.12f,.433f,.294f,stone,8,2);
        baseMesh.Tube(foot+Y*.077f,pin,.21f,.099f,SeaBronze,8,5);
        baseMesh.SeaRing(pin,X,Y,.124f,.036f,SeaBronze,5,16,5);
        var shape=new ForestMesh(1947+j).TrackHulls();
        var turn=Quaternion.Euler(0,yaw,0);
        var eye=-Y*(.493f*size);
        Skiff(shape,center,size);
        shape.SeaRing(eye,X,Y,.102f*size,.024f*size,SeaBronze,5,14,5);
        shape.SolidSkin(0,ForestMesh.Skin.Structure,.041f);
        var hull=Add(shape,"系舟 · 灯盏 "+j,true);
        hull.SetLocalPositionAndRotation(center,turn);
        ferryLights.Add(new FerryLight {
            hull=hull,turn=turn,berth=center,pin=pin+Y*.108f,eye=eye-Y*(.096f*size),
            line=new MooringLine(root,mat,RelicWork.Braid,C(0xc6915c),.024f*size,.073f),
            seed=j*2.4f,size=size
        });
    }

    void DriftLights(float t,float dt,Vector3 p){
        foreach(var f in ferryLights){
            bool reset=dt<0;
            float wave=t*.83f+f.seed;
            var flow=new Vector3(.114f*Sin(wave),.092f*Cos(wave*1.3f),.087f*Cos(wave));
            var berth=Origin+f.berth;
            bool Near(Vector3 feet)=>(feet-berth).sqrMagnitude<81;
            bool near=Near(p) || (partner.HasValue && Near(partner.Value));
            if(!reset && !near && (berth-p).sqrMagnitude>42*42)continue;
            // Buoyancy tensions the line. The visitor displaces the water
            // around the paper, which settles after the swimmer moves away.
            if(reset){f.drift=f.speed=Vector3.zero;}
            else if(near || f.drift.sqrMagnitude>.00001f){
                var sideways=Vector3.zero;
                void Press(Vector3 feet){
                    var away=f.hull.position-feet;
                    away.y-=Clamp(away.y,.36f,1.62f);
                    var local=Quaternion.Inverse(f.hull.rotation)*away;
                    local.x*=.66f;
                    float weight=1-InverseLerp(f.size*.66f+.39f,f.size*1.32f+.94f,local.magnitude);
                    away.y*=.36f;
                    sideways+=weight*away.normalized;
                }
                Press(p);if(partner.HasValue)Press(partner.Value);
                float h=Min(.08f,dt);
                f.speed+=(sideways*6.2f-f.drift*13.1f-f.speed*5.8f)*h;
                f.drift=Vector3.ClampMagnitude(f.drift+f.speed*h,.361f);
            }else f.drift=f.speed=Vector3.zero;
            var turn=f.turn*Quaternion.Euler(2.9f*Sin(wave*1.28f),5.2f*Cos(wave*.87f),3.4f*Cos(wave));
            f.hull.SetPositionAndRotation(berth+flow+f.drift,turn);
            if(reset || !near)f.body.Reset();
            else f.body.Float(p,partner,dt,1.53f,.206f);
            var lineStart=Origin+f.pin;
            f.line.Step(lineStart,f.hull.TransformPoint(f.eye),p,partner,dt,X*(.53f*Sin(wave))+Z*.43f+Y*.74f);

        }
    }
}
