using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

public sealed partial class HiddenCove {
    static void Leaf(ForestMesh m,Vector3 p,Vector3 length,Vector3 side,Color tint,int type=3){
        m.BankLeaf(p,length,side,tint,type);
    }
    static void Tendril(ForestMesh m,Vector3 top,float length,float width){
        var d=Rad(top.x+top.z);
        var b=top+d*.24f-Y*length*.4f;
        var c=top-d*.27f-Y*length;
        var ink=Color.Lerp(Jade,Lichen,m.Range(.1f,.91f));
        m.Sweep(new[]{top,b,c},new[]{.032f,.021f,.008f},ink*.71f,4,3);
        int n=Clamp((int)(length*2.8f),6,26);
        for(int k=0;k<n;k++){
            float t=(float)k/n;
            var p=t<.4f?Vector3.Lerp(top,b,t/.4f):Vector3.Lerp(b,c,(t-.4f)/.6f);
            var dir=Rad(k*2.4f+top.z);
            var span=width*(1-.51f*t);
            Leaf(m,p,(dir*1.39f-Y*2.77f)*span,Vector3.Cross(dir,Y)*span*.42f,ink*m.Range(.78f,1.42f));
        }
    }
    static void Willows(ForestMesh m,ForestMesh fine,ForestMesh far){
        for(int i=0;i<68;i++){
            float a=i*2.39996f+.24f;
            float r=i<11?m.Range(21,29):i<35?Coast(a)/IslandRelief.Reach*m.Range(.67f,.93f):Coast(a)*m.Range(.54f,.93f);
            var foot=Ground(Rad(a)*r);
            if((foot.z<0&&Abs(foot.x)<12) || (foot.z>8&&Abs(foot.x)<14))continue;
            if(foot.x>8&&foot.z<0&&Abs(foot.z+.76f*foot.x)<5.5f)continue;
            if(IslandPaths.Cove.Contains(foot+Center,1.55f))continue;
            float s=m.Range(.58f,1.13f)*(i==1||i==3?1.37f:1);
            var bend=Rad(a+2.4f)*s;
            var fork=foot+Y*6.1f*s+bend*1.6f;
            var trunk=Color.Lerp(Bark,C(0x393841),m.Range(.11f,.78f));
            m.Sweep(new[]{foot-Y*1.65f,foot+Y*.45f,foot+Y*2.8f*s-bend*.75f,fork-Y*1.28f,fork},
                new[]{2.13f*s,1.34f*s,.93f*s,.84f*s,.66f*s},trunk,13,2,true,.129f);
            far.StemArc(foot-Y,foot+Y*2.8f*s-bend*.75f,fork+Y*s,1.32f*s,.45f*s,trunk,6,2);
            for(int j=0;j<6;j++){
                var d=Rad(a+j*Tau/6);
                var end=Ground(foot+d*s*m.Range(2.57f,4.92f));
                var elbow=Ground(foot+d*1.55f*s)+Y*.31f;
                m.Sweep(new[]{foot+Y*1.82f,elbow,end-Y*.2f},new[]{.67f*s,.47f*s,.09f*s},trunk,7,2,true);
            }
            for(int j=0;j<8;j++){
                var d=Rad(a+j*2.4f);
                var tip=fork+s*(d*m.Range(2.3f,5.96f)+Y*m.Range(1.8f,5.9f));
                var shoulder=Vector3.Lerp(fork,tip,.46f)+d*.88f;
                m.Bough(new[]{fork-Y*.82f,shoulder,tip+Y*.71f,tip},new[]{.43f*s,.29f*s,.12f*s,.052f},trunk,7,2);
                var ink=Color.Lerp(C(0x14564a),C(0x81a74c),m.Range(.04f,.81f));
                far.Oval(tip,new Vector3(2.86f,1.37f,2.71f)*s,ink,3,7,4);
                far.Tube(fork,tip,.29f*s,.071f*s,trunk,5,2,false);
                for(int q=0;q<6;q++){
                    var fringe=Rad(q*1.0472f+j);
                    var start=tip+fringe*2.47f*s;
                    var side=Vector3.Cross(fringe,Y)*s;
                    far.Facet(start-side,start+side,start-Y*s*far.Range(2.4f,5.83f),ink,3);
                }
                for(int n=0;n<4;n++){
                    var limb=Rad(n*2.4f+a+j);
                    var q=tip+limb*(1.51f*s)+Y*m.Range(-.37f,.31f);
                    m.StemArc(tip,tip+limb*s+Y*.71f,q,.086f,.02f,trunk,5,2);
                    m.Oval(q,new Vector3(1.82f,.96f,1.74f)*s,ink*m.Range(.75f,1.21f),3,8,5);
                    for(int b=0;b<3;b++){
                        var outer=Rad(a+n*2.4f+j+(b-1)*.91f);
                        var start=q+outer*1.39f*s;
                        float length=s*m.Range(2.87f,7.03f);
                        if(IslandPaths.Cove.Contains(start+Center,1.3f))
                            length=Min(length,Max(.3f,start.y-Height(start.x,start.z)-3.7f));
                        Tendril(b==1?m:fine,start,length,s*m.Range(.26f,.49f));
                        for(int k=0;k<4;k++){
                            var v=Rad(2.4f*k);
                            Leaf(fine,q+outer*s*.84f+Y*.5f*s,(v*1.57f-Y*.93f)*s,
                                 Vector3.Cross(v,Y)*(.41f*s),ink*1.35f);
                        }
                    }
                }
                if(i<11 && j==3){
                    var end=tip-Y*4.5f*s;
                    m.Tube(tip,end,.035f,.023f,Brass,5,6,false);
                    Lamp(m,end,.91f);
                }
            }
        }
    }
    static void Understory(ForestMesh m,MeshCollider field){
        for(int i=0;i<1520;i++){
            float a=i*2.39996f;
            float r=m.Range(11.4f,Coast(a)-1);
            var p=Ground(Rad(a)*r);
            if(p.z<0&&Abs(p.x)<2.1f || IslandPaths.Cove.Contains(p+Center))continue;
            if(Abs(r-15.8f)<1.25f && i%7!=0)continue;
            if(!field.Raycast(new Ray(Center+p+Y*8,-Y),out var hit,17) || hit.normal.y<.51f)continue;
            p=hit.point-Center;
            float h=m.Range(.34f,1.01f)*(r<13?1.18f:1);
            var tint=Color.Lerp(C(0x197461),C(0xaeb95e),m.Range(0,.92f));
            if(i%13==0){
                int start=m.VertexCount;
                for(int j=0;j<4;j++){
                    var d=Rad(a+j*1.57f);var span=Vector3.Cross(d,Y);
                    var previous=p-Y*.042f;
                    for(int k=1;k<=9;k++){
                        float u=k/9f;
                        var q=p+h*(d*1.27f*u+Y*Sin(u*2.61f)*.76f);
                        var half=span*(.013f*(1-.73f*u)*h);
                        m.Quad(previous-half,previous+half,q+half,q-half,tint*.67f,3);
                        previous=q;
                        for(int s=-1;s<=1;s+=2)Leaf(m,q,(d*.26f+span*(s*.37f*(1-.84f*u)))*h,d*(h*.056f),tint);
                    }
                }
                m.RootFrom(start,p,.84f*h);
            }else for(int j=0;j<7;j++){
                var d=Rad(a+j*2.4f);
                m.BankLeaf(p-Y*.061f,(d*m.Range(.23f,.79f)+Y*m.Range(.48f,1.25f))*h,
                    Vector3.Cross(d,Y)*.092f*h,tint,3,true);
            }
            if(i%16==0){
                int start=m.VertexCount;
                var q=p+Y*h*1.33f;
                m.Tube(p,q,.027f,.012f,Jade,4,3,false);
                m.Oval(q,new Vector3(.085f,.19f,.085f),Gold,4,6,4);
                for(int j=0;j<5;j++){
                    var d=Rad(j*Tau/5);
                    Leaf(m,q,(d+Y)*.17f,Vector3.Cross(d,Y)*.093f,C(0xffebc0),8);
                }
                m.RootFrom(start,p,1.33f*h);
            }
            if(i%8==0)m.Oval(p,new Vector3(.71f,.42f,.54f)*h,Slate,1,8,5);
        }
        // Warm pollen hovers just above the willow roots.
        for(int i=0;i<92;i++){
            var q=Ground(Rad(i*2.4f)*m.Range(11,32))+Y*m.Range(.39f,5.7f);
            m.Oval(q,Vector3.one*m.Range(.014f,.047f),Gold,10,5,3);
        }
        for(int i=0;i<87;i++){
            float a=i*2.4f;
            if(Sin(a)<-.77f)continue;
            var p=Rad(a)*m.Range(7.4f,10.82f)+Y*.068f;
            float r=m.Range(.17f,.61f);
            m.LilyPad(p,r,Jade*m.Range(.86f,1.2f),a);
            if(i%6!=0)continue;
            for(int j=0;j<14;j++){
                var d=Rad(j*2.4f);
                Leaf(m,p+Y*.032f,d*r*.74f+Y*r*(.37f+.039f*j),Vector3.Cross(d,Y)*.22f*r,
                     Color.Lerp(C(0xec939c),C(0xfff2c9),j/14f),9);
            }
            m.Oval(p+Y*r*.63f,Vector3.one*r*.21f,Gold,9);
        }
    }
}
