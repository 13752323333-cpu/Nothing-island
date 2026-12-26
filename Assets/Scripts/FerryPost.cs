using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    internal static void FerryPost(ForestMesh m,bool bell,Font script){
        var axis=-X*(bell?.823f:.742f)+Z*.063f;
        float y=bell?2.505f:2.376f;
        var stone=C(0x496563);
        Turning(m,axis,1,stone,Rock,14,(-.26f,.189f),(.023f,.246f),(.147f,.254f),(.19f,.209f),
            (.213f,.132f),(.328f,.142f),(.397f,.184f),(.411f,.167f),(.43f,.047f));
        Band(m,axis+Y*.159f,.231f,.022f,Brass,Copper,16);
        Turning(m,axis,1,Wood,Timber,15,(.291f,.114f),(.481f,.111f),(.575f,.071f),
            (1.537f,.088f),(y-.12f,.097f),(y+.106f,.078f),(y+.178f,.103f),(y+.216f,.027f));
        for(int k=0;k<3;k++){
            var at=axis+Y*(.493f+k*.804f);
            Band(m,at,.104f,.025f,Aged,Copper,16);
            Band(m,at+Y*.048f,.096f,.009f,Gold,Gilt,16);
        }
        // A mortised, slightly bowed beam. The tips curl over the shore.
        Vector3 Beam(float u)=>X*(1.666f*u-1.077f)+Y*(y-.05f*Sin(PI*u)+.108f*Pow(u,4))+Z*.046f;
        Line(m,Beam,.094f,.058f,Bark,Timber,21,11);
        Line(m,u=>Beam(u)+Y*.076f,.024f,.019f,Maple,Timber,21);
        m.Oval(Beam(1),new Vector3(.084f,.091f,.094f),Gold,Gilt,12,7);
        for(int i=0;i<6;i++){
            var p=Beam(.085f+i*.027f);
            m.SeaRing(p,Y,Z,.105f,.018f,i%2==0?Red:Silk,Braid,14,5);
        }
        Line(m,t=>axis+Y*(y-.801f+.763f*t)+X*(.636f*t*t),.066f,.053f,Maple,Timber,15,8);
        var knot=axis+Y*(y-.052f)-Z*.161f;
        m.Oval(knot,new Vector3(.121f,.131f,.044f),Teal,Glaze,12,7);
        Seal(m,knot-Z*.046f,X,Y,.114f,Gold);
        // Little gold leaves inlaid along the beam identify the matching pair.
        for(int j=0;j<5;j++){
            float t=.691f+j*.061f;
            var p=Beam(t)+Y*.062f;
            var tip=p+X*.156f+Y*(.139f+.062f*Sin(j*1.37f));
            Leaf(m,p,tip-X*.118f,tip,Z*.067f,Y*.032f,Teal,Jade,Glaze,true,8);
        }
        var hook=Beam(.65f);
        var end=(bell?2.036f:2.158f)*Y;
        Cord(m,hook,end,.004f,.021f,Red);
        m.SeaRing(hook,Y,Z,.112f,.021f,Gold,Gilt,19,6);
        int pivot=m.Mark;
        if(bell)WindBell(m,script);
        else Lantern(m,Y*1.327f,.617f);
        m.Weight(pivot,bell?2:1);
    }
    static void WindBell(ForestMesh m,Font script){
        var top=Y*1.909f;
        m.SeaRing(top+Y*.064f,X,Y,.091f,.018f,Gold,Gilt,21);
        m.Oval(top,new Vector3(.172f,.141f,.172f),Teal,Glaze,16,9);
        // The round cap reads differently from the six-sided lantern.
        Turning(m,Vector3.zero,1,Aged,Copper,42,(1.583f,.453f),(1.563f,.53f),
            (1.619f,.574f),(1.657f,.52f),(1.681f,.393f),(1.739f,.309f),
            (1.832f,.28f),(1.909f,.164f),(1.927f,.04f));
        Band(m,Y*1.599f,.556f,.029f,Gold);
        Band(m,Y*1.694f,.371f,.019f,Teal,Glaze);
        Band(m,Y*1.834f,.271f,.023f,Gold);
        for(int j=0;j<14;j++){
            var d=Rad(j*Tau/14);
            var cross=Rad(j*Tau/14+PI/2);
            Leaf(m,Y*1.854f+d*.237f,Y*1.698f+d*.369f,Y*1.632f+d*.529f,
                cross*.077f,d*.033f+Y*.043f,Dark,Jade,Glaze,true,11);
        }
        // The two short pipes stand at the front, leaving the votive slip free.
        for(int j=0;j<7;j++){
            float a=(j+.5f)*Tau/7-PI/2;
            var q=Rad(a)*.451f;
            float h=1.412f;
            float length=.348f+.44f*(.56f+.44f*Sin(a))+.096f*Sin(7*a+.433f*j);
            var lip=q+Y*(h-length);
            var start=q+Y*h;
            Rail(m,q+Y*1.61f,start,.011f,Red,Braid,6);
            m.Oval(start+Y*.052f,new Vector3(.028f,.041f,.028f),Jade,Lining,8,6);
            Turning(m,lip,1,j%2==0?Brass:Teal,j%2==0?Copper:Glaze,14,
                (length-.019f,.011f),(length,.046f),(length-.047f,.069f),(length-.084f,.057f),
                (.151f,.059f),(.084f,.093f),(.013f,.104f),(.004f,.082f),(.089f,.064f));
            Band(m,lip+Y*.151f,.059f,.008f,Brass,Gilt,16);
            Band(m,lip+Y*.026f,.103f,.011f,Gold,Gilt,16);
            var toe=lip-Y*.051f;
            Rail(m,lip+Y*.131f,toe,.011f,Bark,Timber,6);
            m.Oval(toe,Vector3.one*.041f,Ivory,Moon,9,6);
        }
        Rail(m,Y*1.805f,Y*.989f,.025f,Red,Braid,7);
        m.Oval(Y*1.27f,new Vector3(.186f,.106f,.186f),Jade,Glaze,12,7);
        Band(m,Y*1.261f,.179f,.019f,Gold,Gilt,24);
        // The old promise hangs just below the clapper.
        Vector3 tag=Y*.819f-Z*.249f;
        Cord(m,Y*1.181f,tag+Y*.301f,.012f,.017f,Silk);
        m.Box(tag,new Vector3(.231f,.646f,.048f),Bark,Timber,false);
        Inscribe(m,script,BellLine,tag+Y*.151f-Z*.026f,X,Y,.141f,Bark,true);
        for(int j=-1;j<=1;j+=2){
            float dir=j;
            Rail(m,tag+X*(dir*.108f)-Z*.027f-Y*.316f,tag+X*(dir*.108f)-Z*.027f+Y*.316f,.008f,Gold,Gilt,5);
        }
        m.Oval(tag+Y*.264f-Z*.027f,Vector3.one*.021f,Gold,Gilt,8,5);
        Tassel(m,tag-Y*.287f,.204f,-.211f);
    }
}
