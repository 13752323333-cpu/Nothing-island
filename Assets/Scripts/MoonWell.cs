using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    // The dial marks seven mornings. Its moving hand and the first pearl
    // sit on separate transforms so the return from the edge can change both.
    internal static void MoonWell(ForestMesh baseMesh,ForestMesh pearl,ForestMesh dial){
        var m=baseMesh;
        Turning(m,Vector3.zero,1,C(0x315966),Rock,56,(-1,2.55f),(-.044f,2.321f),
            (.077f,2.33f),(.122f,2.269f),(.213f,2.012f),(.365f,1.948f),(.498f,1.93f),(.541f,2.067f),
            (.683f,2.083f),(.71f,1.8f),(.731f,.654f),(.853f,.615f),(.881f,.059f));
        Turning(m,Vector3.zero,1,Teal,Glaze,56,(.129f,2.181f),(.18f,2.106f),(.258f,2.07f),
            (.413f,2.055f),(.532f,2.041f));
        for(int i=0;i<4;i++){
            float r=i==0?2.181f:i==1?2.07f:i==2?2.045f:2.054f;
            float h=i==0?.153f:i==1?.233f:i==2?.508f:.687f;
            Band(m,Y*h,r,i==2?.028f:.043f,i==3?Gold:Brass,i==2?Gilt:Copper,70);
        }
        for(int sign=-1;sign<=1;sign+=2){
            float s=sign;
            Line(m,f=>Rad(f*Tau)*2.066f+Y*(.373f+s*.084f*Sin(Tau*f*14)),
                .015f,.015f,Gold,Gilt,224,5);
        }
        for(int i=0;i<28;i++){
            float a=Tau*(i+.5f)/28;
            var gem=Rad(a)*2.064f+Y*.371f;
            m.Oval(gem,Vector3.one*(i%4==0?.063f:.042f),i%4==0?Pink:Jade,Lining,9,5);
        }
        for(int tier=0;tier<3;tier++){
            bool high=tier==2;
            int count=tier==0?14:7;
            for(int j=0;j<count;j++){
                float a=Tau*(j+.25f+tier*.43f)/count;
                var d=Rad(a);var w=Rad(a+PI/2);
                var root=d*(.59f-.21f*tier)+Y*(.684f+.127f*tier);
                float reach=tier==0?2.256f:tier==1?1.927f:1.412f;
                float apex=(high?2.081f:tier==0?1.072f:1.637f)+.147f*Sin(a*3);
                float width=tier==0?.372f:tier==1?.593f:.491f;
                var tip=d*reach+Y*apex+w*.136f;
                var bend=d*(high?1.717f:tier==0?1.58f:1.657f)+Y*(high?.861f:.734f);
                var ridge=(d*.42f-Y)*(.192f+.025f*tier);
                var from=tier==0?Dark:tier==1?Teal:C(0xb96461);
                var to=tier==0?C(0x49afa1):tier==1?C(0xbaffdc):C(0xffe7c5);
                Leaf(m,root,bend,tip,w*width,ridge,from,to,high?Lining:Glaze,true,16);
                // Fine wire follows the selvedge, with a bead at the curled tip.
                for(int side=-1;side<=1;side+=2){
                    float s=side;
                    Line(m,u=>{
                        var p=Vector3.Lerp(Vector3.Lerp(root,bend,u),Vector3.Lerp(bend,tip,u),u);
                        return p+w*(s*width*Pow(Max(.0001f,Sin(PI*u)),.72f));
                    },.009f,.016f,tier==0?Brass:Gold,Gilt,16,5);
                }
                m.Oval(tip,Vector3.one*(high?.054f:.036f),high?Ivory:Gold,high?Moon:Gilt,8,5);
            }
        }
        for(int i=0;i<14;i++){
            float a=(i+.31f)*Tau/14;
            var d=Rad(a);
            float h=.668f+.305f*Abs(Sin(3*a));
            var p=d*.495f+Y*.821f;
            Vector3 Stamen(float u)=>p+Y*h*u+d*(.402f*u+.238f*Sin(u*PI));
            Line(m,Stamen,.023f,.012f,Brass,Gilt,9);
            m.Oval(Stamen(1),new Vector3(.074f,.123f,.074f),i%2==0?Ivory:Heart,Moon,9,5);
        }
        // Offset the nucleus and stand the gold dial behind the pearl. The
        // pearl catches moving colour at grazing angles through Kiln's nacre.
        pearl.Oval(Vector3.zero,Vector3.one*.93f,C(0xffdfb2),Tomorrow,40,24);
        var up=(Y*.924f+Z*.382f).normalized;
        var normal=Vector3.Cross(X,up);
        var hub=normal*.397f;
        dial.SeaRing(hub,X,up,1.595f,.031f,Brass,Copper,98,7);
        dial.SeaRing(hub,X,up,1.531f,.011f,Gold,Gilt,98,6);
        for(int i=0;i<56;i++){
            float a=i*Tau/56;
            var d=X*Sin(a)+up*Cos(a);
            var across=X*Cos(a)-up*Sin(a);
            var at=hub+d*1.594f;
            if(i%8==0){
                dial.SeaRing(at,across,d,.113f,.019f,Gold,Gilt,18,6);
                dial.Oval(at,Vector3.one*.071f,i==0?Ivory:Jade,Moon,11,7);
                if(i==0){
                    var tip=at+d*.424f;
                    Leaf(dial,at,at+d*.27f,tip,across*.08f,-normal*.047f,Red,Heart,Glaze,true,9);
                }
            }else{
                Rail(dial,at-d*.072f,at+d*(i%4==0?.092f:.027f),.011f,Gold,Gilt,6);
            }
        }
        for(int i=0;i<18;i++){
            float a=i*2.4f;
            var dot=Rad(a)*(1.092f+.04f*i)+Y*(.814f*Sin(4*a));
            dial.Oval(dot,Vector3.one*(i%4==0?.054f:.027f),i%3==0?Jade:Gold,Flame,8,5);
        }
    }
}
