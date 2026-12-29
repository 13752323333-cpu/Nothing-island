using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Mark=WispCanvas.Ink;

// The figure around a mask describes its next shot. Use the same lock,
// angle and timer as the red forecast. Frost and sleep pause that clock.
internal sealed partial class InkPainter {
    void Omen(InkDuel fight,int index){
        if(fight.Giant){BeastSigns(fight);return;}
        var foe=fight.Foes[index];
        var center=foe.Position;
        int mood=fight.Wild?fight.Mood:fight.Fan && index==0?InkMood.Anger:InkMood.Fear;
        Color tint=C(InkMood.Hue[mood]);
        if(index==0 && fight.Protected){
            float alpha=SmoothStep(0,1,fight.Age*1.3f)*.69f;
            for(int i=1;i<fight.Count;i++){
                if(fight.Foes[i].Hearts==0)continue;
                var end=fight.Foes[i].Position;
                var mid=(center+end)*.5f;
                Beam(center,end,-Up*.65f,.049f,blush,indigo,alpha,12);
                float v=Repeat(time*.64f+i*.31f,1);
                Stamp(Vector3.Lerp(end,center,v)-Up*(2.6f*v*(1-v)),.133f,honey,alpha,Mark.Spark,time);
                var axis=Across(end-center);
                Ring(center,axis,(Up+Plane(end-center)*.63f).normalized,1.13f,.053f,blush,alpha,26);
                Stamp(mid-Up*.65f,.15f,blush,alpha,Mark.Scroll,time);
            }
            return;
        }
        if(!foe.Charging || fight.Lull>0)return;
        float u=foe.Warning;
        float a=.87f*SmoothStep(0,1,u*4);
        var z=(foe.Lock-center).normalized;
        if(z.sqrMagnitude<.5f)z=North;
        var x=Across(z);var y=Vector3.Cross(z,x);
        var focus=center+z*.25f;
        switch(mood){
            case InkMood.Anger:
                for(int k=-1;k<=1;k++){
                    var ray=Quaternion.AngleAxis(k*InkDuel.FanAngle,Up)*z;
                    var root=center+ray*.54f+x*(k*.39f);
                    var tip=ray*(1.21f+.77f*u*u);
                    Petal(root,tip,-y*.11f,y*.124f,indigo,sun,a,k);
                    Petal(root,tip,y*.062f,x*.105f,pink,honey,a,k);
                    Stamp(root+tip,.25f,sun,a,Mark.Spark,-k*.71f);
                }
                break;
            case InkMood.Alone:
                // Successive half-rings, mirrored between the two masks.
                for(int j=0;j<3;j++){
                    float v=Repeat(2*u+j/3f,1);
                    Sweep(focus,x*(index==0?1:-1),y,.74f+v*.93f,-1.52f,3.04f,
                        .052f,indigo,tint,a*Sin(v*PI),0,0,16);
                }
                break;
            case InkMood.Haste:
                for(int j=0;j<12;j++){
                    float b=Circle*j/12;
                    var n=Polar(x,y,b);
                    Petal(focus+n*.93f,n*(j%3==0?.49f:.28f),z*.061f,
                        Polar(x,y,b+PI*.5f)*.075f,sun,honey,a*(j<=u*12?1:.37f),b,4);
                }
                var hand=Polar(x,y,PI*.5f-Circle*u);
                Beam(focus+hand*.47f,focus+hand*1.43f,Vector3.zero,.093f,honey,white,a);
                break;
            case InkMood.Envy:
                for(int j=-1;j<=1;j+=2){
                    var ridge=focus+x*(j*(1.1f-.22f*u));
                    for(int k=-1;k<=1;k+=2){
                        var point=focus+y*(1.45f*k);
                        Beam(ridge,point,-z*.25f,.063f,j==k?mint:sea,white,a);
                    }
                    Flash(ridge,.32f,mint,a,u*3);
                }
                break;
            case InkMood.Blame:
                for(int j=0;j<3;j++){
                    float v=Repeat(u+j/3f,1);
                    float b=u*3+j*Circle/3;
                    Sweep(focus,x,y,.75f+.57f*(1-v),b,2.85f,.066f,pink,blush,a,0,0,14);
                    Stamp(focus+Polar(x,y,b)*(.75f+.57f*(1-v)),.16f,blush,a,Mark.Scroll,-b);
                }
                break;
            case InkMood.Grief:
                for(int j=0;j<7;j++){
                    float v=Repeat(.381f*j+u*1.43f,1);
                    var drop=center+Rad(2.4f*j)*(1.23f-.22f*u)+Up*(1.31f-v*v*2.66f);
                    Stamp(drop,.142f+.12f*u,ice,a*Sin(v*PI),Mark.Drop,0,1.24f);
                    Beam(drop,drop+Up*(v*.57f),Vector3.zero,.037f,sea,tint,a*Sin(v*PI),4);
                }
                break;
            default:
                for(int j=0;j<8;j++){
                    float b=PI*.25f*j+.34f*u;
                    var radial=Polar(x,y,b);
                    var from=focus+radial*(1.68f-.62f*u+.07f*Sin(28*time+j));
                    Petal(from,-radial*.48f+z*.42f,Up*.024f,Polar(x,y,b+PI*.5f)*.14f,indigo,tint,a,b,5);
                }
                break;
        }
    }
}
