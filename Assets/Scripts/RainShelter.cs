using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    // The ferrule leans in a bronze shoe set through the stone. Keep
    // its socket coaxial with the shaft even when the canopy is tilted.
    static void UmbrellaStand(ForestMesh m,Vector3 floor,Vector3 center,Vector3 up,Vector3 side,Vector3 outward){
        var heel=center-up*((center.y-floor.y)/up.y);
        var collar=heel+up*.345f;
        Turning(m,heel,1,C(0x385358),Rock,22,(-.066f,.342f),(.036f,.326f),(.072f,.287f),
            (.078f,.239f),(.104f,.226f),(.148f,.166f));
        Band(m,heel+Y*.073f,.274f,.012f,Aged,Copper,32);
        m.Tube(heel+up*.062f,collar,.128f,.082f,Teal,16,Copper,false);
        for(int j=0;j<3;j++){
            var at=collar-up*(j*.036f);
            m.SeaRing(at,side,outward,.081f+.005f*j,j==0?.017f:.009f,j==1?Teal:Brass,Copper,20,6);
        }
        for(int j=0;j<7;j++){
            var d=Rad(j*Tau/7);
            var at=heel+d*.223f+Y*.102f;
            Line(m,u=>Vector3.Lerp(at,collar-up*.084f,u)+d*(.036f*Sin(u*PI)),.023f,.012f,
                j==2?Teal:Aged,Copper,8,5);
            m.Oval(at,new Vector3(.031f,.021f,.031f),Brass,Gilt,7,4);
        }
        // One fine line of salt along the tread, worn away under the soles.
        for(int s=-1;s<=1;s+=2){
            var corner=floor+Z*1.247f+X*(s*1.201f);
            Rail(m,corner-Z*2.49f,corner,.012f,C(0x73644b),Copper,6);
            Rail(m,corner,corner-X*(s*1.201f),.012f,C(0x73644b),Copper,6);
            for(int j=0;j<4;j++){
                var pt=corner-X*(s*.123f*j);
                var radius=.043f+.015f*Sin(5*j+s);
                m.SeaRing(pt,X,Z,radius,.011f,C(0x8ca9a1),Rock,11,5);
                m.Oval(pt,X*radius+Y*.012f+Z*radius,C(0x546d62),Rock,8,4);
            }
        }
    }

    // A child's oil-paper umbrella is still open. Whoever came back took
    // their wet shoes off here. No actor or collider stands in the doorway.
    internal static void RainShelter(ForestMesh m,Vector3 floor){
        // Set the soles on a single sill, with its skirt embedded in the sand.
        m.Box(floor-Y*.066f,new Vector3(2.68f,.556f,2.78f),C(0x435962),Rock,false);
        floor+=Y*.212f;
        Rail(m,floor-X*1.265f-Z*1.256f,floor+X*1.265f-Z*1.256f,.021f,Brass,Copper,8);
        var center=floor+X*.391f+Z*.094f+Y*1.72f;
        var up=(Y+.31f*X-.372f*Z).normalized;
        var side=Vector3.Cross(up,Z).normalized;
        var outwards=Vector3.Cross(side,up);
        Vector3 cap=center+up*.673f;
        const int ribs=16;
        Vector3 Spoke(float a)=>side*Cos(a)+outwards*Sin(a);
        Vector3 Panel(float t,float v){
            float a=Tau*v;
            float seam=Cos(ribs*a);
            return cap+(Spoke(a)*(1.191f+.041f*seam))*t-up*t*(.213f+.467f*t+.036f*seam);
        }
        m.Enamel(11,ribs*8,Panel,(t,v)=>{
            float red=Pow(Abs(t-.54f)*1.71f,1.34f);
            return Color.Lerp(C(0xff8754),C(0x961329),Clamp01(red+.119f*Cos(Tau*v*ribs)));
        },Paper,true);
        UmbrellaStand(m,floor,center,up,side,outwards);
        Rail(m,center-up*1.967f,cap+up*.187f,.042f,Maple,Timber,12);
        m.Oval(cap+up*.112f,Vector3.one*.091f,Brass,Gilt,10,7);
        for(int j=0;j<ribs;j++){
            float v=(float)j/ribs;
            Line(m,t=>Panel(t,v),.013f,.019f,Aged,Copper,12);
            Rail(m,center-up*.337f,Panel(.649f,v),.018f,Brass,Timber,6);
            m.Oval(Panel(1,v),Vector3.one*.035f,Gold,Gilt,8,5);
            float h=(j+.5f)/ribs;
            var seed=Panel(.806f,h);
            var along=Spoke(h*Tau);var tangent=Spoke(h*Tau+PI*.5f);
            Leaf(m,seed,seed+up*.132f-along*.078f,seed+up*.184f-along*.22f,tangent*.083f,up*.017f,Gold,Ivory,Paper);
        }
        Line(m,u=>Panel(.916f,u),.019f,.019f,Gold,Gilt,128,5);
        Line(m,u=>Panel(1,u),.027f,.027f,Red,Braid,128);
        Tassel(m,Panel(1,.5f),.453f,-.172f);
        for(int j=0;j<2;j++){
            float s=j==1?.663f:1;
            var pair=floor-X*(.779f-.819f*j)-Z*(.746f+.187f*j);
            for(int i=-1;i<=1;i+=2){
                var p=pair+X*(i*.183f*s)+Y*(.133f*s);
                m.Oval(p-Y*(.134f*s),new Vector3(.178f,.01f,.337f)*s,C(0x19212a),Rock,15,6);
                m.Oval(p-Y*(.073f*s),new Vector3(.151f,.082f,.321f)*s,Bark,Timber,13,7);
                m.Oval(p-Z*.035f*s,new Vector3(.144f,.136f,.286f)*s,j==0?Teal:Red,Braid,13,8);
                m.Oval(p+Y*.074f*s+Z*.116f*s,new Vector3(.116f,.073f,.139f)*s,Black,Timber,13,7);
                m.SeaRing(p+Y*.113f*s+Z*.09f*s,X,Z*1.34f,.098f*s,.017f*s,Gold,Gilt,21,5);
                m.Oval(p-Z*.231f*s+Y*.087f*s,Vector3.one*(.042f*s),Ivory,Moon,8,5);
            }
        }
    }
}
