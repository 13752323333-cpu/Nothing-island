using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using Ink=WispCanvas.Ink;

internal sealed partial class WindMotes {
    // Draw the leaf, food or breath with the existing depth-tested brush.
    // There are no extra animal objects, inventory items, colliders or drops.
    void DrawDays(AnimalDays life,Vector3 p){
        int left=14;
        var subject=life.portrait;
        if(subject!=null && subject.mood>=0){
            // The combat marker is deliberately generous at a distance.
            // In macro view, keep the stain behind the eyes and muzzle.
            float radius=subject.radius;
            float phase=subject.Pulse;
            var hue=C(InkMood.Hue[subject.mood]);
            var behind=subject.point+lens.forward*(.65f*radius);
            for(int s=-1;s<=1;s+=2){
                float sweep=phase*.74f+s*1.571f;
                brush.Arc(behind,lens.right,lens.up,radius*1.18f,sweep,2.07f,radius*.085f,ash,.73f,phase,16);
                var edge=behind+radius*1.18f*(lens.right*Cos(sweep)+lens.up*Sin(sweep));
                Dot(edge,.14f*radius,hue,.91f,Ink.Drop,sweep);
            }
            return;
        }
        foreach(var day in life.nearby){
            if(subject!=null && subject!=day)continue;
            if(day.kind==AnimalKind.Crab){
                var under=day.point;
                float height=under.y-day.deckHeight;
                if(height>0 && height<day.radius){
                    under.y=day.deckHeight+.0016f;
                    Dot(under,day.radius*1.09f,C(0x181411),.63f,Ink.Shade);
                    Dot(under-day.bearing*(day.radius*.28f),day.radius*.8f,C(0x1a1213),.41f,Ink.Shade);
                }
            }
            if(day.kind==AnimalKind.Firefly || day.mood>=0 || day.task==Habit.Roam)continue;
            var delta=day.point-lens.position;
            if(delta.sqrMagnitude>23*23 || Vector3.Dot(delta,lens.forward)<.089f)continue;
            float visibility=1-InverseLerp(8,20,(day.point-p).magnitude);
            if(visibility<.01f)continue;
            float size=Clamp(day.radius,day.Water?.009f:.036f,.91f);
            float phase=day.Pulse;
            float alpha=visibility*SmoothStep(0,1,Min(day.age,day.duration-day.age)*2.6f);
            if(day.Hungry){
                var at=day.food;
                float bite=1-SmoothStep(0,1,day.meal*.23f)*.85f;
                float food=Min(.127f,.41f*size)*bite;
                if(day.Water){
                    float mote=food*.19f;
                    for(int i=-1;i<=1;i++){
                        var plankton=at+lens.right*(i*mote*2.1f)+lens.up*(mote*Sin(phase*2.32f+i));
                        Dot(plankton,mote,i==0?shell:light,alpha,Ink.Drop,phase+i);
                        Dot(plankton,mote*1.83f,light,alpha*.53f,Ink.Glow);
                    }
                }else if(day.Wing || day.kind==AnimalKind.Chick || day.kind==AnimalKind.Frog){
                    for(int i=-1;i<=1;i++){
                        var seed=at+lens.right*(i*.52f*food)+Y*(food*.19f*Sin(phase*2.32f+i));
                        Dot(seed,food*.63f,i==0?shell:light,alpha,Ink.Seed,phase+i);
                    }
                }else{
                    var root=at-Y*Min(.037f,size*.075f);
                    for(int j=0;j<5;j++){
                        var dir=Rad(day.phase+j*2.4f);
                        var lateral=Vector3.Cross(Y,dir);
                        float height=.71f+.44f*(j%3);
                        var tip=root+food*(dir*(1.94f-height*.84f)+Y*(height+.049f*Sin(phase+j)));
                        var leaf=j%2==0?C(0x7ba846):C(0xb7cb68);
                        brush.Blade(root,tip,lateral*(food*.46f),leaf,alpha);
                    }
                    if(day.kind==AnimalKind.Hedgehog || day.kind==AnimalKind.Fox)
                        Dot(at+Y*(food*.19f),food*.67f,C(0xff7252),alpha,Ink.Drop,.34f);
                }
            }else if(day.task==Habit.Play){
                var loop=Rad(phase*2.45f);
                var at=day.point+(loop+Y*(1.02f+.53f*Sin(phase*3.6f)))*size;
                Dot(at,Min(.177f,.5f*size),day.Water?shell:C(0xffba97),alpha,day.Water?Ink.Star:Ink.Petal,phase*2,.76f);
            }else if(day.rest>.25f){
                float u=Repeat(phase*.39f,1);
                var at=day.point+(Y*(1.34f+u*.83f)+lens.right*(.37f+.19f*Sin(phase*2.7f)))*size;
                Dot(at,(.1f+u*.26f)*size,pale,alpha*.67f*Sin(u*PI),Ink.Bubble,u);
            }
            if(--left==0)break;
        }
    }
}
