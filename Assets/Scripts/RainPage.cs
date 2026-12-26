using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Each stroke stores its own distance along the sentence. Reading direction
// survives any frame rate and needs neither a font atlas nor an animator.
internal sealed partial class ForestMesh {
    public void Brush(Vector3 at,float em,float start,float size,params Vector2[] points){
        int n=points.Length;
        float total=0,done=0;
        for(int i=1;i<n;i++)total+=Vector2.Distance(points[i-1],points[i]);
        int first=p.Count;
        for(int i=0;i<n;i++){
            var dir=(points[Min(i+1,n-1)]-points[Max(0,i-1)]).normalized;
            if(i>0)done+=Vector2.Distance(points[i-1],points[i]);
            float u=done/total;
            float width=em*size*(.73f+.22f*Cos(PI*u)+.33f*Sin(PI*2.8f*u));
            if(i==n-1)width*=.37f;
            var extent=new Vector3(dir.y,dir.x,0)*width;
            var middle=at+new Vector3(points[i].x,-points[i].y,0)*em;
            for(int s=-1;s<=1;s+=2){
                int id=Point(middle+extent*s,Vector3.back,Color.white,1);
                uv[id]=new Vector2(1,(start+u)/13);
            }
            if(i==0)continue;
            int k=first+i*2;
            Face(k-2,k-1,k,false);Face(k,k-1,k+1,false);
        }
    }
}

internal static class RainPage {
    static Vector2 B(float x,float y)=>new Vector2(x,y);
    static Vector3 P(float x,float y,float h=0)=>new Vector3(x,y,-h);

    // Sample the same polyline used for the last mesh strip by arc length.
    static readonly Vector2[] last={B(.324f,.884f),B(.472f,.854f),B(.622f,.832f),B(.811f,.816f),B(.939f,.84f)};
    internal static Vector3 AtStroke(float t){
        float length=0;
        for(int i=1;i<last.Length;i++)length+=Vector2.Distance(last[i-1],last[i]);
        float left=Clamp01(t)*length;
        for(int i=1;i<last.Length;i++){
            float part=Vector2.Distance(last[i-1],last[i]);
            if(left<=part || i==last.Length-1){
                var tip=Vector2.Lerp(last[i-1],last[i],left/part);
                return P(.015f+.334f*tip.x,.159f-.334f*tip.y,.008f);
            }
            left-=part;
        }
        return Vector3.zero;
    }

    static void Hand(ForestMesh page){
        const float em=.334f;
        var at=P(-.337f,.163f,.007f);
        int count=0;
        void Mark(float width,params Vector2[] path)=>page.Brush(at,em,count++,width,path);
        // 我
        Mark(.036f,B(.43f,.101f),B(.327f,.148f),B(.204f,.19f),B(.074f,.212f));
        Mark(.033f,B(.04f,.366f),B(.216f,.343f),B(.44f,.308f),B(.725f,.269f),B(.941f,.264f));
        Mark(.042f,B(.275f,.155f),B(.297f,.281f),B(.29f,.524f),B(.284f,.82f),B(.25f,.9f),B(.124f,.802f));
        Mark(.042f,B(.041f,.684f),B(.185f,.62f),B(.357f,.541f),B(.493f,.457f));
        Mark(.042f,B(.526f,.041f),B(.559f,.283f),B(.607f,.532f),B(.69f,.721f),B(.79f,.846f),B(.902f,.903f),B(.939f,.708f));
        Mark(.042f,B(.857f,.4f),B(.76f,.537f),B(.639f,.678f),B(.511f,.783f),B(.374f,.853f));
        Mark(.039f,B(.714f,.067f),B(.79f,.115f),B(.851f,.187f));
        // 在
        at=P(.015f,.159f,.007f);
        Mark(.036f,B(.057f,.302f),B(.265f,.286f),B(.54f,.242f),B(.824f,.222f),B(.887f,.241f));
        Mark(.042f,B(.484f,.04f),B(.427f,.209f),B(.331f,.38f),B(.2f,.537f),B(.031f,.681f));
        Mark(.042f,B(.242f,.477f),B(.232f,.671f),B(.224f,.934f));
        Mark(.037f,B(.385f,.561f),B(.544f,.537f),B(.694f,.517f),B(.841f,.509f));
        Mark(.038f,B(.583f,.343f),B(.612f,.416f),B(.599f,.709f),B(.583f,.855f));
        Mark(.041f,last);
    }

    public static Transform Make(Material paper){
        var m=new ForestMesh(381);
        // Deckle edges and a soft crease rather than a perfectly flat card.
        const int nx=58,ny=34;
        Vector3 Surface(int i,int j){
            float x=(i/(float)nx-.5f)*.951f,y=(j/(float)ny-.5f)*.563f;
            if(i==0||i==nx)x+=.0038f*Sin(j*47.58f);
            if(j==0||j==ny)y+=.0027f*Sin(i*14.18f);
            return P(x,y);
        }
        for(int i=0;i<nx;i++)for(int j=0;j<ny;j++)
            m.Quad(Surface(i,j),Surface(i+1,j),Surface(i+1,j+1),Surface(i,j+1),Color.white,0);
        var cinnabar=C(0xa52d20);
        var old=C(0xb67743);
        void Stripe(float x,float y,float w,float h,Color c,float z=.002f){
            m.Quad(P(x-w,y-h,z),P(x+w,y-h,z),P(x+w,y+h,z),P(x-w,y+h,z),c,2);
        }
        for(int s=-1;s<=1;s+=2){
            Stripe(0,s*.251f,.444f,.0018f,old);
            Stripe(s*.443f,0,.0018f,.251f,old);
            Stripe(0,s*.244f,.438f,.0008f,old);
            Stripe(s*.436f,0,.0008f,.244f,old);
        }
        // A tiny red seal. Inside it the same crooked door from the envelope.
        Stripe(.377f,-.145f,.038f,.051f,cinnabar);
        for(int s=-1;s<=1;s+=2)Stripe(.377f+s*.021f,-.146f,.0026f,.034f,C(0xffc78a),.004f);
        Stripe(.377f,-.115f,.025f,.003f,C(0xffc78a),.004f);
        Stripe(.377f,-.146f,.003f,.032f,C(0xffc78a),.004f);
        // Small hand-painted sprig in the margin.
        for(int i=0;i<7;i++){
            float x=-.426f+.024f*i,y=.022f+.028f*i;
            m.StemArc(P(x,y,.004f),P(x+.004f,y+.03f,.005f),P(x+.024f,y+.028f,.004f),
                .004f,.002f,C(0x536443),5,2);
            var a=P(x+(i%2==0?-.002f:.028f),y-.016f,.006f);
            m.Oval(a,new Vector3(.013f,.017f,.002f),C(0xb6843a),2,11,6);
            m.Oval(a+P(0,.003f,.001f),new Vector3(.011f,.014f,.002f),C(0xffedbc),2,10,5);
        }
        Hand(m);
        var tr=m.Place("信上最后两个字",paper,Vector3.zero,false);
        tr.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return tr;
    }
}
