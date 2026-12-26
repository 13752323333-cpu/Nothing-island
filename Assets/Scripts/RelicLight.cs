using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    // This lamp was made twice. A frame on the landing, its twin still
    // burning in the stern cabin. Each has three pairs of paper silhouettes.
    internal static void Lantern(ForestMesh m,Vector3 center,float scale){
        Vector3 P(float y)=>center+Y*(y*scale);
        void Rim(float y,float radius,float r,Color tint,int k=Gilt)=>
            Band(m,P(y),radius*scale,r*scale,tint,k,36);
        Turning(m,center,scale,Teal,Glaze,36,(-.871f,0),(-.841f,.173f),(-.807f,.236f),
            (-.713f,.409f),(-.664f,.612f),(-.608f,.622f),(-.572f,.528f),(-.568f,0));
        Turning(m,center,scale,Maple,Timber,36,(.538f,0),(.564f,.587f),(.606f,.594f),(.651f,.417f),(.68f,0));
        Rim(-.834f,.182f,.046f,Brass,Copper);
        Rim(-.747f,.366f,.013f,Gold);Rim(-.639f,.616f,.024f,Gold);
        Rim(-.592f,.586f,.023f,Brass,Copper);Rim(.563f,.587f,.039f,Gold);
        Rim(.633f,.495f,.018f,Gold);
        for(int j=0;j<6;j++){
            float a=j*Tau/6-PI/2;
            var d=Rad(a);var w=Rad(a+PI/2);
            // The creases in the silk carry the wick light right into the hems.
            Vector3 Pane(float u,float v,float away=0){
                float fold=.009f*Cos(Tau*9*u);
                float swell=.055f*Sin(v*PI);
                return P(-.588f+1.181f*v)+scale*(w*((u-.5f)*.58f)+d*(.476f+away+fold+swell));
            }
            m.Enamel(36,8,(u,v)=>Pane(u,v),(u,v)=>{
                float glow=Pow(Max(0,Sin(PI*v)),.68f);
                return Color.Lerp(C(0xc84216),C(0xffba54),glow*(.89f+.11f*Cos(u*Tau*9)));
            },Flame);
            var edge=Rad(a-PI/6);
            Line(m,u=>P(-.62f+1.22f*u)+edge*scale*(.553f+.044f*Sin(PI*u)),
                .036f*scale,.033f*scale,Aged,Copper,11,7);
            Line(m,u=>P(-.62f+1.22f*u)+edge*scale*(.582f+.044f*Sin(PI*u)),
                .012f*scale,.009f*scale,Gold,Gilt,11,5);
            for(int e=0;e<2;e++){
                float y=e==0?.048f:.951f,sign=e==0?1:-1;
                Line(m,u=>Pane(u,y,.011f),.025f*scale,.023f*scale,Red,Timber,9);
                Line(m,u=>Pane(u,y+sign*(.089f*Sin(u*PI)),.021f),
                    .017f*scale,.017f*scale,Gold,Gilt,13);
                for(int n=0;n<3;n++){
                    float x=.25f+.25f*n;
                    m.Oval(Pane(x,y+.039f*sign,.023f),Vector3.one*(.015f*scale),n==1?Jade:Gold,Gilt,7,4);
                }
            }
            // A boat leaving the ferry landing. A tall coat and a short coat,
            // a finger's width apart, are cut from the same dark mulberry bark.
            Vector3 Cut(float x,float v)=>Pane(x,v,.031f);
            var shadow=C(0x532521);
            if(j%3==0){
                for(int k=0;k<2;k++){
                    float x=k==0?.355f:.655f,h=k==0?.67f:.527f,s=k==0?1:.83f;
                    var head=Cut(x,h);
                    m.Oval(head,new Vector3(.062f,.077f,.032f)*(s*scale),shadow,Timber,11,7);
                    m.Oval(head+Y*(.073f*scale*s)-w*(.038f*scale),Vector3.one*(.036f*scale*s),shadow,Timber,8,5);
                    m.Enamel(5,5,(u,v)=>Cut(x+(v-.5f)*s*Lerp(.26f,.121f,u),Lerp(.293f,h-.049f,u)),
                        (u,v)=>shadow,Timber);
                    Line(m,u=>Vector3.Lerp(Cut(x,h-.097f),Cut(.514f,.404f),u),
                        .034f*scale,.017f*scale,shadow,Timber,5);
                    Line(m,u=>Cut(x+(u-.5f)*.229f*s,h-.069f+.009f*Sin(u*PI)),
                        .016f*scale,.011f*scale,k==0?Red:Silk,Braid,5);
                }
            }else{
                float turn=j%3==1?1:-1;
                var moon=Cut(.5f-turn*.173f,.672f);
                m.Oval(moon,Vector3.one*(scale*.049f),Ivory,Moon,9,6);
                m.Facet(Cut(.52f,.337f),Cut(.52f,.717f),Cut(.5f+turn*.317f,.41f),Red,Braid);
                Rail(m,Cut(.486f,.28f),Cut(.486f,.751f),.012f*scale,shadow,Timber,5);
                Rail(m,Cut(.31f,.237f),Cut(.5f-turn*.28f,.178f),.009f*scale,Teal,Glaze,6);
            }
            m.Enamel(12,2,(u,v)=>Cut(.067f+.866f*u,.336f-(.042f+.069f*v)*Sin(u*PI)),(u,v)=>shadow,Timber);
            // Swept and fluted eaves. The last tile rises to meet each finial.
            Vector3 Roof(float t,float v){
                float outer=Pow(Abs(v*2-1),3);
                float angle=a+(v-.5f)*PI/3;
                float r=.111f+.703f*t+outer*.061f*t*t;
                float y=.669f+.394f*Pow(1-t,2)+outer*.174f*t*t+.018f*Cos(5*Tau*v)*t;
                return P(y)+Rad(angle)*(r*scale);
            }
            m.Enamel(8,30,Roof,(u,v)=>Color.Lerp(Dark,Teal,.231f+.487f*u+.217f*Cos(5*Tau*v)),Glaze);
            Line(m,u=>Roof(1,u),.031f*scale,.029f*scale,Brass,Gilt,30);
            Line(m,u=>Roof(u,0),.024f*scale,.035f*scale,Gold,Gilt,11);
            var end=Roof(1,0);
            m.Oval(end+Y*(.035f*scale),new Vector3(.048f,.082f,.048f)*scale,Brass,Gilt,10,6);
            if(j%3!=0){
                var bead=end-Y*(.388f*scale);
                Rail(m,end,bead,.01f*scale,Silk,Braid,5);
                m.Oval(bead,new Vector3(.041f,.086f,.041f)*scale,Jade,Glaze,8,6);
                m.Oval(bead-Y*(.105f*scale),Vector3.one*(.023f*scale),Gold,Gilt,8,5);
            }
        }
        Turning(m,center,scale,Brass,Copper,24,(.984f,.157f),(1.08f,.139f),(1.134f,.187f),
            (1.181f,.158f),(1.256f,.073f),(1.273f,.031f));
        Rim(1.128f,.17f,.025f,Gold);
        m.SeaRing(P(1.334f),X,Y,.114f*scale,.028f*scale,Gold,Gilt,24,6);
        Tassel(m,P(-.812f),.564f*scale,.113f);
    }
}
