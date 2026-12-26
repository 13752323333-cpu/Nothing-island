using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    // Split the vegetation into patches so rock behind the camera need not draw.
    float StoryMargin=>isle==TideMoment.Whale?18:isle==TideMoment.Ship?10:7.8f;
    void Grow(){
        for(int part=0;part<8;part++){
            var m=new ForestMesh(7238+isle*167+part);
            for(int j=0;j<104;j++){
                var d=Rad((part+m.Range(0,1))*Tau/8);
                var q=d*m.Range(10,89);
                if(Mathf.Abs(q.z+26)<15 && Mathf.Abs(q.x)<StoryMargin)continue;
                if(Mathf.Abs(q.x)<6.75f && q.z> -49 && q.z<19)continue;
                if(q.z>=17 && q.z<73 && Mathf.Abs(q.x-Channel((q.z-18)/54))<15)continue;
                float h=m.Range(1.74f,7.91f);
                Patch(m,Bottom(q.x,q.z)-Y*.35f,h);
            }
            for(int j=0;j<8;j++){
                float t=(part+j/8f)/8f;
                Patch(m,Route(t)+X*(j%2==0?-1:1)*m.Range(4.1f,5.7f)-Y*.32f,m.Range(1.27f,3.87f));
            }
            for(int j=0;j<17;j++){
                float x=(j%2==0?1:-1)*m.Range(5.1f,14.7f);
                float z=-43+(part+m.Range(0,1))*7.51f;
                if(Mathf.Abs(z+26)<15 && Mathf.Abs(x)<StoryMargin)continue;
                Patch(m,Bottom(x,z)-Y*.23f,m.Range(1.4f,5.3f));
            }
            Add(m,"潮间林 "+part);
        }
        var dust=new ForestMesh(973+isle);
        for(int j=0;j<3880;j++){
            var q=new Vector3(dust.Range(-69,69),dust.Range(-78,-7),dust.Range(-68,88));
            if(j<620)q=Route(j/620f)+X*dust.Range(-5,5)+Y*dust.Range(1,8);
            float r=dust.Range(.014f,.078f);
            dust.Oval(q,new Vector3(r,isle==3?r*.49f:r,isle==3?r*2:r),j%4==0?light:bud,7,4,2);
        }
        Add(dust,"浮光");
    }
    void Frond(ForestMesh m,Vector3 o,Vector3 d,float height,float width,Color c,float curve){
        var side=Vector3.Cross(d,Y).normalized;
        var a=o;var b=o;
        for(int k=1;k<=6;k++){
            float f=k/6f;
            var p=o+Y*height*(f-.34f*curve*f*f)+d*height*(f*f*curve+.089f*Sin(5*f));
            var w=side*(width*Sin(f*3.127f)+.01f);
            m.Quad(a,b,p+w,p-w,Color.Lerp(green*.31f,c,f),3);
            a=p-w;b=p+w;
        }
    }
    void Coral(ForestMesh m,Vector3 a,Vector3 d,float r,int n){
        var b=a+d;
        m.Tube(a,b,r,r*.72f,Color.Lerp(bud,stone,n*.21f),5,3,false);
        if(n==0){m.Oval(b,Vector3.one*r*1.43f,light,4,5,3);return;}
        for(int k=-1;k<=1;k+=2)
            Coral(m,b,Quaternion.Euler(m.Range(-25,25),0,k*m.Range(18,46))*d*.75f+Y*d.magnitude*.26f,r*.67f,n-1);
    }
    void Patch(ForestMesh m,Vector3 q,float h){
        float a=m.Range(0,Tau);
        var dir=Rad(a);
        Color leaf=Color.Lerp(green,bud,m.Range(.09f,.61f));
        m.Oval(q,new Vector3(.32f,.21f,.29f)*h,stone*m.Range(.74f,1.49f),0,7,4);
        if(isle==0){
            // Clams and a soft spiral of leaf cups.
            for(int k=0;k<8;k++)Frond(m,q,Rad(k*2.4f+a),h*(k%2==0?.91f:.57f),h*.14f,k%2==0?bud:green,.64f);
            m.Oval(q+Y*h*.59f,Vector3.one*h*.117f,light,4,8,5);
        }else if(isle==1){
            // Amber ladders. The oldest leaves are closest to the bottom.
            var b=q+Y*h*1.19f;
            m.StemArc(q,q+dir*h*.12f+Y*h*.64f,b,h*.045f,.02f,green,5,3);
            for(int k=0;k<13;k++){
                float f=k/14f;
                var p=Vector3.Lerp(q,b,f)+Y*.11f*h;
                var d=dir*(k%2==0?1:-1);var w=Vector3.Cross(d,Y)*h*.086f;
                var tip=p+(d*(.39f-.22f*f)+Y*.22f)*h;
                var mid=(p+tip)*.5f;
                m.Quad(p,mid+w,tip,mid-w,Color.Lerp(green,bud,f),3);
            }
            m.Oval(b,new Vector3(.066f,.16f,.066f)*h,bud,4,6,4);
        }else if(isle==2){
            Coral(m,q,Y*h*.23f+dir*.22f,h*.064f,3);
            for(int k=0;k<4;k++)Frond(m,q,Rad(a+k*1.57f),h*.43f,h*.053f,green,.9f);
        }else if(isle==3){
            // Upswept sea fans release drifting luminous petals.
            var b=q+Y*h*.67f+dir*h*.28f;
            m.StemArc(q,q+Y*h*.61f,b,h*.06f,h*.023f,green,6,3);
            for(int k=0;k<9;k++)Frond(m,b,Rad(a+k*Tau/9),h*m.Range(.29f,.47f),h*.102f,
                Color.Lerp(leaf,bud,m.Range(.42f,1)),1.14f);
            m.Oval(b+Y*h*.1f,Vector3.one*h*.086f,light,4,7,4);
        }else if(isle==4){
            // Connected pairs of lantern kelp.
            for(int k=0;k<2;k++){
                var b=q+Y*h*(.81f+k*.38f)+dir*(k-.5f)*h*.48f;
                m.StemArc(q,b+dir*.44f-Y*h*.6f,b,h*.038f,.034f,green,5,3);
                m.Oval(b,new Vector3(.102f,.166f,.102f)*h,k==1?bud:leaf,k==1?4:3,8,5);
                for(int j=0;j<3;j++)Frond(m,b-Y*h*.23f,Rad(a+j*2.094f),h*.39f,h*.069f,leaf,.59f);
            }
            for(int k=0;k<3;k++)Frond(m,q,Rad(2.1f*k),h*.55f,h*.086f,green,.73f);
        }else if(isle==6){
            for(int k=0;k<7;k++)
                Frond(m,q,Rad(a+k*2.4f),h*m.Range(.98f,2.2f),h*.096f,leaf,.24f);
        }else{
            // A six-point rosette grows a facet along every leaf.
            for(int k=0;k<6;k++){
                var d=Rad(a+Tau*k/6);
                var b=q+(d*.24f+Y*m.Range(.32f,.94f))*h;
                m.Tube(q,b,h*.069f,h*.089f,leaf,4,3,false);
                m.Tube(b,b+(Y+d*.42f)*h*.21f,h*.089f,.004f,k%2==0?light:bud,4,4,false);
            }
        }
    }
}
