using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Echo=InkEchoes.Echo;

internal sealed partial class InkPainter {
    // Flight and impact inherit the cast's material and silhouette. Each
    // travelling fish has a solid head, hinged tail and two steering fins.
    void Darter(Vector3 p,Vector3 x,Vector3 y,Vector3 f,float age,bool cool){
        if(!SolidRoom(96))return;
        Color body=cool?sea:sun,edge=cool?floe:pollen;
        float flick=Sin(age*31f);
        var spine=p-f*.19f;
        Pearl(spine,x*.131f,f*.305f,y*.125f,body,edge,1,7,5,Finish.Skin);
        var tail=spine-f*.26f+x*(flick*.083f);
        for(int k=-1;k<=1;k+=2){
            var left=x*k;
            Fold(tail,-f*.61f+left*.22f+x*(.15f*flick),left*.112f,
                y*.12f-x*.11f*flick,body,edge,.91f,k,Finish.Silk,5);
            Fold(spine+left*.09f,left*.22f-f*.24f,(left+f)*.062f,y*.071f,body,white,.91f,k,Finish.Silk,4);
        }
        Jewel(p-f*.065f,p+f*.23f,.084f,edge,white,.96f,age*6,.51f,5);
    }

    // The first instant is bright. Solid fragments then carry the motion
    // outwards, leaving the enemy's center open for the next warning.
    void ImpactShape(Echo e){
        float u=e.Phase,a=Fade(u,.32f);
        if(a<.01f)return;
        var at=e.at;
        Burst(e);
        if(e.sign==Thunder){Stormfall(at,u,a);return;}
        bool wave=e.sign==Tide,star=e.sign==Comet,scroll=e.sign==Crane;
        bool rose=e.sign==Rain,lotus=e.sign==InkManual.Bloom;
        bool fire=e.sign==InkSigns.Ember || e.sign==0 && e.power==6;
        bool riposte=e.sign==0 && e.power==7;
        if(!wave && !star && !scroll && !rose && !lotus && !fire && !riposte &&
            e.sign!=Stars && e.sign!=Return)return;
        var f=e.axis;
        var x=Across(f);var y=Vector3.Cross(f,x);
        float r=Rise(u);
        int n=lotus?12:star?10:scroll?7:9;
        float size=lotus || fire || riposte?1.45f:wave?1.26f:1;
        float turn=.57f*e.serial;
        for(int i=0;i<n;i++){
            float seed=Noise(i+e.serial);
            float theta=i*Circle/n+turn+seed*.26f;
            var radial=Polar(x,y,theta);
            var tangent=Vector3.Cross(f,radial);
            float reach=(.53f+.93f*seed)*r*size;
            var drift=radial*reach+f*((Noise(i+20)-.5f)*r*1.48f);
            var center=at+drift+Up*((.43f+seed*.34f)*u-1.11f*u*u);
            var roll=Polar(tangent,f,seed*3+u*(4.2f+seed*4));
            if(rose || lotus){
                // Cupped petals twist on their own axes as they float down.
                var span=(radial*.59f+Up*(.72f-1.13f*u)+tangent*.42f)*(.41f+seed*.35f);
                Fold(center-span*.46f,span,roll*(.116f+.12f*seed),Vector3.Cross(span,roll)*.22f,
                    rose?peony:goldLeaf,rose?sakura:pollen,a,seed,Finish.Silk,6,.32f,.37f);
                if(i%2==0)Jewel(center,center+Up*.19f,.051f,honey,white,a,theta,.38f,4);
            }else if(scroll){
                // A scored strip of paper tumbles around its mountain fold.
                var edge=roll*(.078f+.071f*seed);
                var along=radial*(.19f+.16f*seed);
                var crease=Vector3.Cross(roll,radial)*.091f;
                var top=center+along;
                var bottom=center-along;
                var middle=center+crease;
                Face(bottom-edge,bottom+edge,middle+edge,middle-edge,sakura,white,a,Finish.Paper);
                Face(middle-edge,middle+edge,top+edge,top-edge,white,pollen,a,Finish.Paper);
                Fold(center+edge,-radial*.25f-f*.32f,roll*.098f,Up*.096f,peony,sun,a,seed,Finish.Silk,4);
            }else if(star || riposte){
                float dist=(i%2==0?.59f:.33f)*size;
                var ray=(radial+roll*.33f)*dist;
                Jewel(center-ray*.34f,center+ray,.08f+seed*.08f,
                    riposte?lagoon:indigo,riposte?pollen:floe,a,theta+u*7,.37f,5);
                var chip=center+roll*.28f-ray*.36f;
                Jewel(chip-radial*.15f,chip+radial*.13f,.066f,riposte?honey:violet,white,a,theta,.4f,4);
            }else if(fire){
                var feather=radial*(.59f+.44f*r)+Up*(.26f+r*.47f);
                var root=center-radial*.41f+Up*(u*u*1.36f);
                Fold(root,feather,tangent*.24f,roll*.19f,sun,honey,a,i,Finish.Fire,8);
                Fold(root,feather*.73f,tangent*.14f,roll*.113f,peony,pollen,a,i,Finish.Silk,5);
            }else if(wave){
                var d=Rad(theta);
                var drop=at+d*r*(1.14f+.53f*seed)+Up*(u*(2+seed*2.7f)-u*u*4.21f);
                var tilt=(d+Up*(2.11f-4*u)).normalized;
                Pearl(drop,Across(d)*.116f,tilt*.218f,Vector3.Cross(tilt,Across(d))*.11f,sea,floe,a,6,4);
                Fold(drop,-tilt*.73f,Across(d)*.117f,Up*.15f,ice,blue,.77f*a,seed,Finish.Wind,4);
            }else{
                bool wind=e.sign==Return;
                var span=radial*(.48f+.21f*seed)+tangent*(wind?.66f:.22f);
                var color=wind?jade:i%2==0?sun:blue;
                Fold(center-span*.54f,span,roll*.17f,tangent*.27f,color,wind?mint:pollen,a,i,Finish.Silk,5);
                Jewel(center+roll*.12f,center+roll*.13f+span*.35f,.085f,color,white,a,theta,.5f,4);
            }
        }
    }
}
