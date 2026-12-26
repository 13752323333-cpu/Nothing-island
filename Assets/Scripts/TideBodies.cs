using UnityEngine;

public sealed partial class DeepSea {
    WaterBody afloat,halo;
    CapsuleCollider swimmerGauge;
    Vector3? partner;
    System.Func<float,bool> gate;

    static Quaternion Lid(float open)=>Quaternion.Euler(58*open,0,0);
    static Quaternion LeafTurn(float open)=>Quaternion.Euler(0,-29-61*open,0);
    bool CanSwing(float next)=>afloat.TurnTo(isle==TideMoment.Shell?Lid(next):LeafTurn(next),lastVisitor,partner);

    void BindMotion(){
        gate=null;
        afloat=halo=null;
        if(isle==TideMoment.Whale)return;
        swimmerGauge=WaterBody.Gauge(root);
        foreach(var f in ferryLights)
            f.body=new WaterBody(f.hull,swimmerGauge,2.52f*f.size,IslandContact.MovingLayer);
        float arm=2;
        switch(isle){
            case TideMoment.Door:
                WaterBody.Box(moving,new Vector3(1.68f,2.53f,0),new Vector3(3.358f,4.996f,.41f));
                WaterBody.Box(moving,new Vector3(2.61f,2.61f,-.44f),new Vector3(.84f,.97f,.54f));
                arm=3.5f;
                gate=CanSwing;
                break;
            case TideMoment.Shell:
                // The concave upper valve has its own double-sided shell.
                // A box enclosing the lip would seal the open mouth as well.
                arm=4;
                gate=CanSwing;
                WaterBody.Ball(detail,Vector3.zero,.485f);
                halo=new WaterBody(detail,swimmerGauge,.5f);
                break;
            case TideMoment.Letter:
                WaterBody.Pill(moving,Vector3.down*.2f,.776f,2.61f);
                WaterBody.Pill(moving,Vector3.up*1.34f,.325f,1.54f);
                WaterBody.Box(moving,Vector3.down*1.327f,new Vector3(1.16f,.209f,1.16f));
                break;
            case TideMoment.Ship:
                WaterBody.Pill(moving,Vector3.down*.082f,.639f,1.59f);
                WaterBody.Pill(moving,Vector3.up*.931f,.163f,.991f);
                WaterBody.Pill(moving,Vector3.down*1.1f,.105f,1.089f);
                break;
            case TideMoment.Bubbles:
                WaterBody.Ball(moving,Vector3.up*.598f,.658f);
                WaterBody.Pill(moving,Vector3.down*.756f,.16f,1.833f);
                WaterBody.Box(moving,new Vector3(.292f,-1.26f,0),new Vector3(.591f,.441f,.164f));
                break;
            case TideMoment.Pearl:
                WaterBody.Ball(moving,Vector3.zero,.925f);
                halo=new WaterBody(detail,swimmerGauge,1.89f);
                break;
        }
        afloat=new WaterBody(moving,swimmerGauge,arm);
    }

    static Vector3 LetterEye=>new Vector3(.643f,-1.306f,.466f);
    void TieLetter(Vector3 feet,float dt){
        var knot=moving.TransformPoint(LetterEye+X*.073f);
        var current=(X*.66f-Z*1.17f)*Mathf.Sin(previousTime*.79f);
        letterLine.Step(Origin+letterPin,knot,feet,partner,dt,current-Y*3.18f);
    }
    void MoveFittings(float dt){
        if(afloat==null)return;
        if(isle==TideMoment.Letter || isle==TideMoment.Ship || isle==TideMoment.Bubbles || isle==TideMoment.Pearl){
            bool rising=isle==TideMoment.Bubbles;
            // The key has only a wake left at the very end of its ascent.
            if(rising && Story.Rise>=.992f){
                moving.gameObject.SetActive(false);
                return;
            }
            afloat.Float(lastVisitor,partner,dt,rising?7.4f:2.48f,
                rising?1.34f:isle==TideMoment.Letter?.37f:isle==TideMoment.Pearl?.16f:0);
            if(isle==TideMoment.Letter){
                detail.localPosition=moving.localPosition+moving.localRotation*(-Y*.24f);
                detail.localRotation=moving.localRotation;
                TieLetter(lastVisitor,dt);
            }
        }
        if(halo!=null)halo.Float(lastVisitor,partner,dt,3.8f,0);
    }
}
