using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static IslandPigments;

internal sealed partial class ForestMesh {
    // Coat welds the seam for smooth normals. Split just the texture
    // coordinate at 360 degrees so one panel never spans the whole print.
    internal void Brocade(int type,int rows,int sides,Func<float,float,Vector3> at,Func<float,float,Color> paint){
        int start=ids.Count,first=p.Count;
        Coat(type,rows,sides,at,paint);
        int last=p.Count-2;
        for(int k=first;k<p.Count;k++)
            grain[k]=new Vector2(grain[k].y,grain[k].x);
        for(int j=start;j<ids.Count;j+=3){
            bool seam=false;
            float greatest=0;
            for(int k=0;k<3;k++){
                int idx=ids[j+k];
                if(idx>=last)continue;
                greatest=Max(greatest,grain[idx].x);
                if((idx-first)%sides==sides-1)seam=true;
            }
            for(int k=0;k<3;k++){
                int idx=ids[j+k];
                bool pole=idx>=last;
                if(!pole && (!seam || grain[idx].x>.01f))continue;
                int copy=Point(p[idx],normals[idx],colors[idx],type);
                grain[copy]=new Vector2(pole?greatest:1,grain[idx].y);
                ids[j+k]=copy;
            }
        }
    }
    // Number of ribs/battens can change with detail without ever changing
    // the position or the area of the solid. No degenerate caps at poles.
    internal void SailSolid(Func<float,float,Vector3> at,bool closed,int n,int rows){
        int pitch=closed?n:n+1;
        int begin=p.Count;
        int Node(int j,int i)=>begin+j*pitch+i%pitch;
        for(int j=0;j<=rows;j++)for(int i=0;i<pitch;i++)
            Point(at(i/(float)n,j/(float)rows),Vector3.zero,Color.black,0);
        void Both(int a,int b,int c){
            if(Vector3.Cross(p[b]-p[a],p[c]-p[a]).sqrMagnitude<1e-11f)return;
            Hull(a,b,c);Hull(a,c,b);
        }
        for(int j=0;j<rows;j++)for(int i=0;i<n;i++){
            int a=Node(j,i),b=Node(j,i+1);
            Both(a,b,a+pitch);Both(a+pitch,b,b+pitch);
        }
    }
}

internal sealed partial class SailBarge {
    void Stay(Vector3 a,Vector3 b,float sag=.19f){
        if(!rich){Rod(a,b,.087f,Bark,Cord);return;}
        Chain(t=>Vector3.Lerp(a,b,t)-Y*(4*sag*t*(1-t)),8,.061f,Bark);
        Rod(a,a+(b-a).normalized*.43f,.096f,Brass);
    }
    void Tassel(Vector3 a,float h){
        if(!rich)return;
        Rod(a,a-Y*.423f,.036f,Brass);
        m.Oval(a-Y*.477f,V(.131f,.172f,.131f),Cinnabar,Metal,9,6);
        m.Web(Flag,5,13,(u,v)=>a+V((u-.5f)*(.18f+.16f*v),-.6f-v*(h+.31f*Abs(u-.5f)),
            .146f*v*Sin(v*8)),(u,v)=>v>.94f?Gilt:u<.215f?Patina:Braid);
    }
    void Rig(){
        // Aft of the landing roundel, the windlass is permanently tied to
        // the lower crossbar. The high silk and the spars vary by crossing.
        var heel=V(0,7.526f,Aft);
        Rod(heel-X*4.183f,heel+X*4.183f,.163f,Heartwood,Hull,true);
        Rod(heel-Z*5.72f,heel+Z*4.79f,.158f,Heartwood,Hull,true);
        for(int s=-1;s<=1;s+=2){
            var q=heel+X*s*3.819f;
            for(int j=-1;j<=1;j+=2){
                var a=Side(s,j<0?-8.53f:.661f);
                Stay(a,q,.352f);
                Stay(a,heel+Z*(j<0?-5.54f:4.61f),.143f);
            }
            Tassel(q,1.84f);
            if(rich){
                for(int i=-1;i<=1;i+=2){
                    var a=q+Z*i*.091f;
                    m.Hoop(a,X,Z,.278f,.052f,Gilt,Metal,16);
                }
            }
        }
        switch(kind){
            case 0: // Gourd, with a braided waist.
                Globe(heel+Y*6.94f,V(6.94f,5.86f,6.94f),0);
                Globe(heel+Y*14.93f,V(4.646f,4.756f,4.646f),1);
                m.Hoop(heel+Y*11.387f,X,Z,2.983f,.308f,Braid,Cord,rich?48:16);
                Chain(t=>heel+Y*(19.42f+t*1.884f)+Z*(.982f*Sin(t*3.71f)),8,.224f,Brass,Metal);
                break;
            case 1: // A double row of gauze lanterns.
                for(int s=-1;s<=1;s+=2)
                    Globe(heel+V(s*5.115f,8.57f,0),V(4.87f,7.39f,5.31f),1);
                Rod(heel+V(-5.115f,.923f,0),heel+V(5.115f,.923f,0),.18f,Gilt,Metal,true);
                break;
            case 2: Fans(heel);break;
            case 3: Carp(heel);break;
            case 4:
                Globe(heel+Y*8.84f,V(4.84f,7.829f,4.84f),1);
                for(int j=0;j<8;j++){
                    float phase=Tau*j/8;
                    Petal(heel+Y*1.538f,Rad(phase),Rad(phase+PI*.5f),j%2==0);
                }
                break;
            default:
                for(int j=0;j<2;j++)Kite(heel+V(0,8.51f+j*7.856f,-j*3.751f),j==0?1:.728f);
                break;
        }
    }
    void Globe(Vector3 center,Vector3 shape,int type){
        int ribs=type==0?14:12;
        Vector3 GlobeAt(float u,float t){
            float a=u*Tau;
            float round=Pow(Max(0,Sin(t*PI)),type==0?.562f:.373f);
            float r=round*(1-.015f*Cos(a*ribs));
            return center+Vector3.Scale(shape,Rad(-a)*r+Y*(2*t-1));
        }
        int n=rich?30:9;
        m.Brocade(Silk,n,rich?ribs*6:ribs*2,(t,a)=>GlobeAt(a/Tau,t),
            (t,a)=>Color.Lerp(Paper,Gilt,.19f+.14f*Cos(a*ribs)+.22f*Sin(t*PI)));
        if(rich)m.SailSolid(GlobeAt,true,18,14);
        float radius=shape.x*(type==0?.342f:.47f);
        for(int s=-1;s<=1;s+=2){
            var plug=center+Y*(shape.y-.169f)*s;
            Rod(plug-Y*.253f,plug+Y*.253f,radius,s==1?Brass:Patina,Metal,true);
            m.Hoop(plug+Y*.209f*s,X,Z,radius,.097f,Gilt,Metal,rich?42:14);
        }
        for(int j=0;j<ribs;j++){
            float u=j/(float)ribs;
            if(rich)Chain(t=>GlobeAt(u,Lerp(.019f,.981f,t)),n,.061f,Patina,Cord);
            if(j%3!=0)continue;
            var a=GlobeAt(u,.151f);
            if(center.y<20){
                Stay(V(Sign(a.x)*3.831f,7.54f,Aft),a);
                Tassel(a,2.817f);
            }
        }
        foreach(float t in new[]{.123f,.87f})
            Chain(u=>GlobeAt(u,t),rich?ribs*6:ribs*2,.078f,Braid,Cord);
    }
    void Sheet(Func<float,float,Vector3> at,int n,int rows,Color edge,Color fill,int id=Silk){
        m.Web(id,rich?n:Max(4,n/3),rich?rows:Max(4,rows/3),at,
            (u,t)=>Color.Lerp(edge,fill,Clamp01(Min(Min(u,1-u),Min(t,1-t))*12)));
        if(rich)m.SailSolid(at,false,Max(6,n/2),Max(6,rows/2));
    }
    void Petal(Vector3 start,Vector3 direction,Vector3 across,bool tall){
        Vector3 Bud(float u,float t){
            float v=2*u-1;
            float breadth=.124f+3.07f*Pow(Max(0,Sin(PI*t)),.68f);
            return start+direction*(1.25f+Sqrt(t)*6.69f-.597f*v*v)+Y*(t*(tall?12:9.381f))
                +across*(v*breadth);
        }
        Sheet(Bud,18,18,tall?Gilt:Enamel,tall?Blush:Jade,Lotus);
        if(rich)Chain(t=>Bud(.5f,t)+direction*.035f,20,.058f,Gilt,Metal);
    }
    void Fans(Vector3 foot){
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float u,float v){
                float r=(3.09f+13.78f*v)*(1-.13f*u);
                float a=u*1.221f+.098f;
                return foot+V(s*r*Sin(a),r*Cos(a),-v*2.83f+1.547f*Sin(PI*u)+.123f*Cos(Tau*u*7));
            }
            Sheet(At,42,13,Gilt,Paper);
            for(int j=0;j<=7;j++){
                float t=j/7f;
                var a=At(t,1);
                Rod(foot,At(t,0),.11f,Heartwood,Hull);
                if(rich || j==0 || j==7)Rod(At(t,0),a,.086f,Patina,Hull);
                if(j%3==1)Tassel(a,1.92f);
            }
            Chain(t=>At(t,1),28,.107f,Gilt,Metal);
            Stay(foot+X*s*4,At(1,1));
            Stay(foot-Z*5.415f,At(0,1));
        }
    }
    void Kite(Vector3 center,float f){
        Vector3 At(float u,float t){
            float v=2*u-1;
            float reach=.132f+Pow(Max(0,Sin(t*PI)),.813f)*10.28f*(.55f+.687f*t);
            return center+f*V(reach*v,(t-.5f)*12.81f,3.615f*(1-t)-1.76f*Abs(v));
        }
        Sheet(At,24,24,Patina,Paper);
        for(int j=0;j<=4;j++){
            float u=j*.25f;
            Chain(t=>At(u,t),rich?17:8,.089f,Patina,Hull);
        }
        for(int s=-1;s<=1;s+=2){
            var pin=At(s<0?0:1,.62f);
            Stay(V(s*3.782f,7.546f,Aft),pin);
            Stay(V(0,7.546f,Aft-5.44f),At(.5f,.53f));
            Tassel(pin,4.325f);
        }
        Chain(t=>At(t,.623f),8,.111f,Brass,Metal);
    }
    void Carp(Vector3 foot){
        var c=foot+Y*8.44f;
        Vector3 Body(float u,float t){
            float r=Pow(Max(0,Sin(PI*t)),.554f)*(.612f+1.132f*t);
            return c+V(3.361f*r*Cos(Tau*u),3.987f*r*Sin(Tau*u)+1.61f*t,13.716f*t-7.73f);
        }
        m.Hoop(c+Y*1.589f+Z*5.844f,X,Y,.647f,.141f,Patina,Hull,24);
        m.Brocade(ScaleSilk,rich?32:12,rich?36:14,(t,a)=>Body(a/Tau,t),
            (t,a)=>Color.Lerp(C(0xc45335),Paper,SmoothStep(0,1,-1.48f*Sin(a))));
        if(rich)m.SailSolid(Body,true,18,15);
        for(int s=-1;s<=1;s+=2){
            float u=s==1?0:.5f;
            var q=Body(u,.792f);
            m.Oval(q,V(.566f,1.172f,1.269f),Gilt,Metal,rich?18:8,rich?12:6);
            m.Oval(q+X*s*.376f+Z*.147f,V(.346f,.857f,.781f),Ink,Print,rich?16:8,rich?10:6);
            if(rich)m.Oval(q+X*s*.676f+Z*.315f+Y*.218f,V(.096f,.171f,.158f),Paper,Print,10,6);
            var root=foot+X*s*3.816f;
            Stay(root,Body(u-.109f*s,.692f));Stay(root,Body(u-.118f*s,.232f));
            if(rich){
                Chain(t=>Body(u+s*.171f*Cos(PI*t),.682f-.083f*Sin(PI*t)),14,.059f,Gilt,Metal);
                Chain(t=>c+V(s*(.481f+1.84f*t),1.5f-.58f*t+.337f*Sin(PI*t*1.681f),
                    5.761f+.538f*t+1.54f*Sin(PI*t)),18,.069f,Brass);
            }
            Vector3 Fin(float t,float v){
                return Body(u,.34f+t*.284f)+V(s*(v*5.228f-.31f),v*(1.838f+.87f*Sin(t*PI)),v*(1.06f*t-5.139f));
            }
            Sheet(Fin,14,14,Gilt,Cinnabar,Print);
            Vector3 Tail(float t,float v){
                return c+V(.178f*Cos(t*PI),s*(.091f+t*1.831f+v*(2.378f+2.351f*t)),
                    -6.562f-v*(5.12f+1.55f*t));
            }
            Sheet(Tail,12,12,Gilt,Braid,Print);
            if(rich)for(int j=0;j<5;j++){
                float t=j*.25f;
                Chain(v=>Fin(t,v),6,.051f,Gilt,Metal);
                Chain(v=>Tail(t,v)+X*.037f,6,.06f,Gilt,Metal);
            }
        }
    }
}
