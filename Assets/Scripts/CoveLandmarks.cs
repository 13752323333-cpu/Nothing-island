using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

public sealed partial class HiddenCove {
    // Material indices in VeiledShore: turf, strata, bark, leaves, light,
    // wood, inlay, whitewater, petals and pond leaves.
    static void Lamp(ForestMesh m,Vector3 p,float s){
        m.Oval(p,new Vector3(.24f,.42f,.24f)*s,Gold,4,10,7);
        for(int j=0;j<6;j++){
            var side=Rad(j*Tau/6);
            m.StemArc(p-Y*.39f*s,p+side*.48f*s,p+Y*.39f*s,.031f*s,.02f*s,Brass,4,6);
        }
        m.Tube(p+Y*.34f*s,p+Y*.54f*s,.37f*s,.09f*s,Brass,9,6,false);
        m.Tube(p-Y*.44f*s,p-Y*.31f*s,.12f*s,.3f*s,Brass,9,6,false);
        m.Oval(p-Y*.56f*s,Vector3.one*.073f*s,Gold,4);
        for(int k=0;k<6;k++){
            var d=Rad(Tau*(k+.5f)/6);
            m.Vane(p+(d*.184f-Y*.36f)*s,(d*.134f+Y*.43f)*s,
                Vector3.Cross(d,Y)*(.104f*s),d*(.071f*s),Brass,Gold,6);
        }
        m.Hoop(p+Y*.35f*s,X,Z,.359f*s,.019f*s,Brass,6,24);
    }
    void MoonGate(ForestMesh m){
        var o=new Vector3(0,7.4f,25);
        Vector3 Curve(float a,float r)=>o+(X*Cos(a)+Y*Sin(a))*r;
        // The load-bearing blocks and suspended bronze crescent frame a
        // clear flight opening. Inner grooves follow each voussoir.
        for(int j=0;j<27;j++){
            float a=Tau*(j-6)/30,b=a+Tau/30;
            bool broken=j==1||j==24;
            float outer=(broken?9.25f:10.73f)+m.Range(.1f,1.14f);
            float half=m.Range(1.46f,2.21f);
            var c=Color.Lerp(Slate,C(0x789594),m.Range(.01f,.83f));
            var i=Curve(a,8.08f);var k=Curve(b,8.08f);
            var p=Curve(a,outer);var q=Curve(b,outer);
            var d=Z*half;
            m.Quad(i-d,k-d,q-d,p-d,c,1,true);m.Quad(p+d,q+d,k+d,i+d,c,1,true);
            m.Quad(k-d,i-d,i+d,k+d,c*.82f,1,true);m.Quad(p-d,q-d,q+d,p+d,Sin(a)>.31f?Lichen:c,1,true);
            m.Quad(i-d,p-d,p+d,i+d,c*.79f,1,true);m.Quad(q-d,k-d,k+d,q+d,c*.81f,1,true);
            m.Tube(Curve(a,8.53f)-d,Curve(b,8.53f)-d,.081f,.081f,Brass,6,6,false);
            if(j%3==1){
                float mid=(a+b)/2;
                m.Oval(Curve(mid,9.21f)-d,Vector3.one*.19f,Gold,4);
                m.Hoop(Curve(mid,9.21f)-d,X,Y,.36f,.045f,Brass,6,15);
            }
            if(Sin(a)>.27f && Abs(p.x)>2.3f){
                for(int n=0;n<3;n++)Tendril(m,Vector3.Lerp(p,q,n/3f)-d,m.Range(1.4f,5.7f),.22f);
            }
        }
        for(int s=-1;s<=1;s+=2){
            var q=Ground(o+X*(s*8.94f));
            for(int j=0;j<4;j++)
                m.Box(q+Y*(j*1.02f-.52f),new Vector3(6.25f-j*.68f,1.05f,7.26f-j*.96f),Slate*(.86f+j*.09f),1);
        }
        // Bronze lattice, hanging bells and the old approach stones.
        var inlay=new ForestMesh(718);
        for(int j=0;j<48;j++){
            float a=(j-5)*PI/38,b=a+PI/38;
            var near=Curve(a,7.98f)-Z*.79f;
            var next=Curve(b,7.98f)-Z*.79f;
            inlay.Tube(near,next,.07f,.07f,Brass,6,6,false);
            if(j%2==1){
                var peak=Curve(b,7.61f)-Z*.79f;
                inlay.Tube(near,peak,.028f,.028f,Brass,4,6,false);
                inlay.Tube(peak,Curve(b+PI/38,7.98f)-Z*.79f,.028f,.028f,Brass,4,6,false);
                inlay.Oval(peak,Vector3.one*.062f,Gold,4,6,4);
            }
        }
        for(int s=-1;s<=1;s+=2){
            var p=Ground(o+X*(s*8.94f));
            for(int j=0;j<17;j++){
                var a=Ground(p+X*inlay.Range(-2.93f,2.93f)-Z*inlay.Range(3,4.74f));
                inlay.Oval(a,new Vector3(inlay.Range(.43f,1.28f),inlay.Range(.26f,1.18f),.73f),j%3==0?Jade:Slate,1,9,5);
            }
            for(int j=0;j<3;j++){
                var a=Curve(s>0?.48f+.17f*j:PI-.48f-.17f*j,7.92f);
                var b=a-Y*(1.62f+.34f*j);
                inlay.Tube(a,b,.032f,.032f,Brass,5,6,false);
                if(j==1)Lamp(inlay,b,.91f);
                else{
                    inlay.Tube(b,b-Y*.49f,.081f,.16f,Brass,9,6,false);
                    inlay.Oval(b-Y*.53f,Vector3.one*.064f,Gold,4);
                }
            }
        }
        for(int j=0;j<44;j++){
            float z=13+.87f*(j/2);
            var p=Ground(new Vector3(2.1f*Sin(z*.31f)+(j%2==1?.67f:-.67f),0,z))-.114f*Y;
            inlay.Oval(p,new Vector3(.9f,.16f,.6f),Color.Lerp(Slate,Lichen,inlay.Range(.16f,.67f)),1,9,5);
        }
        var lattice=inlay.Place("月门 · 铜铃和旧路",paint,Center,false);
        lattice.SetParent(root,true);
        var high=o+Y*8;
        m.Tube(high-Y*1.24f,high,.048f,.061f,Brass,6,6,false);
        m.Hoop(high-Y*2.55f,X,Y,1.33f,.086f,Brass,6,38);
        Lamp(m,high-Y*2.55f,1.8f);
    }
    static void Bluffs(ForestMesh m){
        // Vertical, fluted outriders break the outline above and below the shore.
        for(int j=0;j<83;j++){
            float a=j*2.4f;
            if(Cos(a)<-.92f || Sin(a)<-.82f || (Sin(a)>.88f && Abs(Cos(a))<.24f))continue;
            var d=Rad(a);
            float r=m.Range(1.43f,4.09f);
            var p=Ground(d*(Coast(a)-r*.61f));
            float h=m.Range(.8f,6.41f)+5*Max(0,Sin(3*a+.2f));
            var tip=p+Y*h;
            m.Sweep(new[]{p-d*r*1.6f-Y*m.Range(11,23),p-Y*4,p+Y*h*.63f,tip,tip+Y*.44f},
                new[]{r*.19f,r,r*.82f,r*.74f,r*.54f},Slate*m.Range(.83f,1.32f),8,1,true);
            m.Oval(tip+Y*.35f,new Vector3(.75f,.19f,.72f)*r,Lichen,0,10,6);
            if(j%2==0)Tendril(m,tip+d*r*.79f,m.Range(7,15),.34f);
        }
        for(int i=0;i<3;i++){
            float a=2.87f+i*.067f;
            var d=Rad(a);
            var tangent=Vector3.Cross(d,Y);
            float r=Coast(a);
            var lip=Ground(d*r)+Y*.13f;
            for(int j=0;j<4;j++){
                var p=lip+tangent*m.Range(-1.21f,1.21f);
                float w=m.Range(.14f,.53f);
                Vector3 Drop(float t)=>p+d*(8*t+2*t*t)-Y*(t*t*45)+tangent*(.23f*Sin(t*11+j));
                for(int k=0;k<21;k++){
                    var q=Drop(k/21f);var b=Drop((k+1)/21f);
                    m.Quad(q-tangent*w,q+tangent*w,b+tangent*w,b-tangent*w,C(0x95eade),7);
                }
            }
            m.Oval(lip,new Vector3(1.62f,.3f,1.83f),C(0xcffff2),7,12,6);
        }
    }
    static void Jetty(ForestMesh m){
        // Curve in from the southeast bank. Leave the centre clear to dive.
        var facing=new Vector3(.79f,0,-.613f).normalized;
        var side=Vector3.Cross(Y,facing);
        Vector3 Deck(float k)=>facing*(14.7f-k*.48f)+Y*(.93f-.022f*k)+side*(.72f*Sin(k*.19f));
        for(int j=0;j<17;j++){
            var q=Deck(j);
            var w=side*(j>=12?2.19f:1.53f)*m.Range(.93f,1.05f);
            var a=q-w-facing*.229f;var b=q-w+facing*.229f;
            var c=q+w+facing*.229f;var d=q+w-facing*.229f;
            var dy=Y*.176f;
            m.Quad(a,b,c,d,Wood*m.Range(.67f,1.09f),5,true);
            m.Quad(a-dy,a,d,d-dy,Bark,5,true);m.Quad(c-dy,c,b,b-dy,Bark,5,true);
            m.Quad(b-dy,b,a,a-dy,Bark,5,true);m.Quad(d-dy,d,c,c-dy,Bark,5,true);
            foreach(int s in new[]{-1,1})m.Oval(q+w*s*.88f,Vector3.one*.055f,Brass,6,6,4);
        }
        for(int s=-1;s<=1;s+=2){
            var prev=Vector3.zero;
            for(int i=0;i<=4;i++){
                var foot=Deck(i*4)+side*(i>=3?1.91f:1.31f)*s;
                var top=foot+Y*(i==4?1.83f:1.03f);
                m.Tube(Ground(foot)-Y,top,.16f,.125f,Bark,9,5);
                for(int n=0;n<3;n++)m.Hoop(top-Y*(.13f+n*.064f),X,Z,.14f,.035f,Brass,6,12);
                var tie=foot+Y*.79f;
                if(i>0)m.StemArc(prev,(tie+prev)*.5f-Y*.57f,tie,.044f,.044f,Brass,6,6);
                prev=tie;
                if(i==4)Lamp(m,top+Y*.39f,1);
            }
        }
    }
}
