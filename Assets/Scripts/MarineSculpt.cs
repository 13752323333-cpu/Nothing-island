using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    // Static silhouettes, trim and light share the same local frame.
    // SolidSkin includes the small hard fittings after the big stones.
    const int PearlSilk=18,GlassShard=19;
    void Spire(ForestMesh m,Vector3 foot,Vector3 axis,float width,Color tint,bool glass,bool solid){
        var top=foot+axis;
        var shoulder=foot+axis*.78f;
        var flank=Vector3.Cross(axis.normalized,Z).normalized;
        int n=glass?6:8;
        Vector3 Edge(int i,bool high){
            i%=n;
            float a=i*Tau/n;
            float cut=high?.82f+.12f*Sin(i*5+foot.x):1.15f;
            return (high?shoulder:foot)+(flank*Cos(a)+Z*(Sin(a)*.72f))*width*cut+
                   (high?Y*width*(.39f*Cos(a)+.12f*Sin(3*a)):Vector3.zero);
        }
        int kind=glass?GlassShard:2;
        for(int j=0;j<n;j++){
            var a=Edge(j,false);var b=Edge(j+1,false);
            var c=Edge(j+1,true);var d=Edge(j,true);
            var tone=tint*(.77f+.22f*Cos(j*2+foot.x));
            m.Quad(a,b,c,d,tone,kind,solid);
            m.Facet(c,d,top,Color.Lerp(tone,glass?light:bud,.31f),kind,solid);
            m.Facet(b,a,foot,tone,kind,solid);
            if(j%3==1 || (glass && j%2==0)){
                var line=Vector3.Lerp(a,d,.14f);
                m.Tube(line,d,width*.024f,.025f,glass?light:SeaBronze,4,glass?4:5,false);
                m.Tube(d,top,.031f,.012f,light,4,4,false);
            }
        }
    }
    // Smooth shared normals along the vein and the rolled margin.
    void Fold(ForestMesh m,Vector3 root,Vector3 span,Vector3 bow,float width,
              Color start,Color end,bool veins=false){
        var across=Vector3.Cross(span,bow).normalized;
        Vector3 Leaf(float t,float u){
            float r=width*Mathf.Pow(Mathf.Max(.0001f,Sin(t*3.14159f)),.69f)*(.78f+.42f*t);
            float curl=.38f+.106f*Sin(16*t+root.x+u)+.075f*Sin(u*9+4*t);
            var mid=root+span*t+bow*(4*t*(1-t));
            return mid+r*(across*u-bow.normalized*(u*u*curl));
        }
        m.Pleat(Leaf,start,end,PearlSilk);
        for(int j=0;j<14;j++){
            float t=j/14f,u=(j+1)/14f;
            var a=Leaf(t,0);var b=Leaf(u,0);
            for(int s=-1;s<=1;s+=2){
                if(veins && j%2==0 && j>0){
                    var ridge=Leaf(u,s*.52f)-Z*.026f;
                    m.Tube(a,ridge,.023f,.018f,end,4,5,false);
                    m.Tube(ridge,Leaf(u+.044f,s*.91f),.021f,.008f,end,4,5,false);
                }
                if(j>=8 && !veins)m.Tube(Leaf(t,s),Leaf(u,s),.018f,.014f,end,4,4,false);
            }
            m.Tube(a,b,.029f,.024f,veins?bud:end,4,veins?5:4,false);
        }
    }
    // Shared sections along a tensioned line keep the silhouette smooth.
    void Cable(ForestMesh m,Vector3 a,Vector3 b,Vector3 sag,float r,Color c,int kind,int steps=12){
        var nodes=new Vector3[steps+1];
        var radii=new float[steps+1];
        for(int j=0;j<=steps;j++){
            float t=j/(float)steps;
            nodes[j]=Vector3.Lerp(a,b,t)+sag*(4*t*(1-t));
            radii[j]=r;
        }
        m.Sweep(nodes,radii,c,5,kind,false,0);
    }
    void Scroll(ForestMesh m,Vector3 a,float size,float angle){
        var d=X*Cos(angle)+Y*Sin(angle);var up=Y*Cos(angle)-X*Sin(angle);
        Vector3 P(float u,float v)=>a+(d*u+up*v+Z*(.26f*Sin(2.6f*v)+u*.28f))*size;
        for(int j=0;j<6;j++){
            float v=j/3f-1;
            m.Quad(P(-.66f,v),P(.66f,v),P(.66f,v+.33333f),P(-.66f,v+.33333f),C(0xffdb94),PearlSilk);
            if(j<1||j>4)continue;
            var x=P(-.48f,v)-Z*.018f;
            var y=P(j==1?.13f:.46f,v)-Z*.018f;
            m.Tube(x,y,.028f*size,.018f*size,C(0x986146),4,5,false);
        }
    }
    void WishLamp(ForestMesh m,Vector3 p,float r,bool hanging=false,Vector3 offset=default){
        RegisterLamp(p+offset,r);
        var cap=SeaBronze;
        var a=p-Y*(r*1.1f);var b=p+Y*(r*1.1f);
        m.Tube(a,b,r,r,light,8,17,false);
        m.Tube(a-Y*r*.18f,a,r*1.15f,r*1.16f,cap,8,5,false);
        m.Tube(b,b+Y*r*.31f,r*1.25f,r*.44f,cap,8,5,false);
        for(int k=0;k<8;k++){
            var d=Rad(k*Tau/8)*r;
            m.Tube(a+d,b+d,r*.046f,r*.046f,cap,4,5,false);
        }
        m.SeaRing(p+Y*r*.824f,X,Z,r,.041f*r,cap,5,16,5);
        m.SeaRing(p-Y*r*.824f,X,Z,r,.041f*r,cap,5,16,5);
        if(!hanging)return;
        for(int j=-1;j<=1;j++){
            var knot=a+X*(j*r*.31f)-Y*r*.138f;
            m.Tube(knot,knot-Y*r*(j==0?1.14f:.74f),.069f*r,.046f*r,bud,5,4,false);
        }
    }
    // Broken, individually seated flagstones. The crest under the echo is
    // held at its original height, including when approached from behind.
    void Landing(ForestMesh m,Vector3 o,bool cavern){
        int count=cavern?2:4;
        float w=cavern?1.13f:1.43f;
        for(int k=-count;k<=count;k++){
            float f=Mathf.Abs(k)/(float)count;
            float h=(cavern?.61f:.76f)-.48f*f*f;
            float depth=(cavern?5.1f:10.2f)*(1-.35f*f*f)+.46f*Cos(k*3+isle);
            var top=o+X*(k*w)+Y*h+Z*(.43f*Sin(k*5+isle));
            var tint=Color.Lerp(stone,C(0xb4a684),.4f+.21f*Sin(isle+k*7));
            m.Box(top-Y*.68f,new Vector3(w-.034f,1.36f,depth),tint,2);
            for(int side=-1;side<=1;side+=2){
                var rim=top+Z*side*(depth*.5f-.22f);
                m.Box(rim,new Vector3(w-.086f,.034f,.13f),SeaBronze,5,false);
                var step=rim+Z*.79f*side-Y*.41f;
                m.Box(step,new Vector3(w-.065f,.24f,1.02f),tint*.86f,2);
            }
        }
    }
}

internal sealed partial class ForestMesh {
    public void Pleat(System.Func<float,float,Vector3> sample,Color root,Color tip,int kind){
        const int cols=8,rows=14;
        for(int j=0;j<=rows;j++){
            float t=j/(float)rows;
            for(int k=0;k<=cols;k++){
                float u=k*2f/cols-1;
                var tangent=sample(Mathf.Min(1,t+.014f),u)-sample(Mathf.Max(0,t-.014f),u);
                float f=Mathf.Clamp(t,.02f,.98f);
                var cross=sample(f,u+.031f)-sample(f,u-.031f);
                var normal=Vector3.Cross(tangent,cross).normalized;
                var tint=Color.Lerp(root,tip,t)*(.93f+.07f*Mathf.Cos(u*9+t*4));
                int i=Point(sample(t,u),normal,tint,kind);
                if(j==0 || k==0)continue;
                Face(i-cols-2,i-1,i,false);
                Face(i-cols-2,i,i-cols-1,false);
            }
        }
    }
}
