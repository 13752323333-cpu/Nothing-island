using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The seven lobes, petals and seams are registered to the same angle. The
// inside returns to the suspension shaft so a flight under the lip sees a vault.
internal sealed partial class ForestMesh {
    // Seven continuous watercourses, rendered together with the glow around
    // the glass. The vertex program anchors the top row even in a gust.
    public void RainCourse(Vector3 tip,Vector3 outward,int index,Color color){
        const int rows=52;
        int start=p.Count;
        var side=Vector3.Cross(outward,Vector3.up);
        for(int j=0;j<=rows;j++){
            float u=j/(float)rows;
            var center=tip-Vector3.up*(u*34)+outward*(u*u*10)
                +side*(u*3*Sin(u*7+index));
            for(int s=0;s<=1;s++){
                int k=Point(center,side,color,index);
                uv[k]=new Vector2(2*s-1,u);
                grain[k]=new Vector2(index,0);
            }
            if(j==0)continue;
            int a=start+j*2;
            Face(a-2,a-1,a,false);Face(a,a-1,a+1,false);
        }
    }
    public void RainGlint(Vector3 center,float radius,int index,Color color){
        int start=p.Count;
        for(int i=0;i<4;i++){
            int k=Point(center,Vector3.up,color,index);
            uv[k]=new Vector2((i&1)*2-1,(i/2)*2-1);
            grain[k]=new Vector2(index,radius);
        }
        Face(start,start+1,start+2,false);Face(start+2,start+1,start+3,false);
    }
    public void CastBell(Color bronze,Color gold){
        const int sides=168;
        const float step=PI*2/sides;
        // radius, height, amplitude of the rolled lip, gilding on the next band
        (float r,float h,float fold,bool gold)[] profile={
            (.38f,10.87f,0,false),(1.33f,10.74f,0,false),(2.05f,10.46f,0,true),
            (2.24f,10.29f,0,false),(2.55f,9.96f,0,false),(2.88f,9.53f,0,true),
            (3.01f,9.43f,0,false),(3.14f,9.18f,0,false),(3.34f,8.56f,0,true),
            (3.39f,8.47f,0,false),(3.42f,8.17f,0,false),(3.5f,7.19f,0,false),
            (3.58f,6.16f,0,false),(3.67f,5.56f,0,true),(3.71f,5.46f,0,false),
            (3.81f,5.09f,.06f,false),(4.03f,4.47f,.21f,false),(4.22f,4.13f,.4f,false),
            (4.65f,3.65f,.68f,false),(5.17f,3.29f,.93f,true),(5.52f,3.18f,1,true),
            (5.64f,3.1f,1,false),(5.68f,2.79f,1,true),(5.68f,2.62f,1,true),
            (5.58f,2.53f,1,false),(5.32f,2.55f,1,true),(5.19f,2.65f,1,false),
            (5.13f,2.91f,.93f,false),(4.53f,3.25f,.71f,false),(3.76f,4.04f,.3f,false),
            (3.38f,5.02f,.08f,true),(3.28f,5.14f,0,false),(2.95f,8.37f,0,false),
            (2.33f,9.23f,0,false),(1.36f,9.79f,0,true),(.16f,9.83f,0,false)
        };
        Vector3 Surface(int j,float a){
            var q=profile[j];
            float wave=q.fold*Cos(a*7);
            return Rad(a-PI*.5f)*(q.r+.3f*wave)+Vector3.up*(q.h-.39f*wave);
        }
        for(int j=0;j<profile.Length-1;j++){
            int start=p.Count;
            bool gilt=profile[j].gold;
            Color metal=(gilt?gold:bronze)*(j>=25?.57f:j==21?.61f:1);
            for(int i=0;i<sides;i++){
                float a=i*step;
                for(int row=0;row<2;row++){
                    int k=j+row;
                    int lo=Max(0,k-1),hi=Min(k+1,profile.Length-1);
                    if(k==20 || k==21 || k==23 || k==25 || k==26){lo=j;hi=j+1;}
                    var tangent=Surface(k,a+.001f)-Surface(k,a-.001f);
                    var down=Surface(hi,a)-Surface(lo,a);
                    var normal=FacetNormal(tangent,down);
                    Point(Surface(k,a),normal,metal,gilt?1:0);
                }
                int a0=start+i*2,b0=start+((i+1)%sides)*2;
                Face(a0,b0,b0+1,false);Face(a0,b0+1,a0+1,false);
            }
        }
    }
}

internal sealed partial class RainBell {
    static readonly Color OldGold=C(0xb1753e),Jade=C(0x124343),Leaf=C(0xfadd92);
    // Taper continuous chased lines rather than joining cylinders at every bend.
    static void Stroke(ForestMesh m,int count,System.Func<float,Vector3> point,float width,float end,
                       Color color,int type=1,int sides=6){
        var path=new Vector3[count+1];var r=new float[count+1];
        for(int i=0;i<=count;i++){
            float u=(float)i/count;
            path[i]=point(u);r[i]=Lerp(width,end,u);
        }
        m.Sweep(path,r,color,sides,type,false,0);
    }
    static void Cast(ForestMesh body,ForestMesh relief,ForestMesh sky,ForestMesh streams){
        body.CastBell(Verdigris,Brass);
        body.Oval(Y*PivotHeight,new Vector3(.311f,.227f,.311f),OldGold,1,18,11);
        void Rim(float y,float radius,float width,Color c)=>
            body.SeaRing(Y*y,X,Z,radius,width,c,1,98,8);
        Rim(10.67f,1.60f,.095f,Brass);
        Rim(9.48f,2.98f,.095f,OldGold);
        Rim(8.51f,3.40f,.087f,Brass);
        Rim(8.29f,3.43f,.041f,Leaf);
        Rim(5.59f,3.68f,.054f,Leaf);
        Rim(5.39f,3.76f,.086f,OldGold);
        Rim(5.12f,3.84f,.052f,Brass);
        Rim(5.21f,3.27f,.088f,Brass);
        body.Tube(Y*10.6f,Y*12.27f,.99f,.44f,OldGold,21,1,false);
        body.SeaRing(Y*13.58f,X,Y,1.58f,.19f,Brass,1,64,10);
        body.SeaRing(Y*13.58f,X,Y,1.29f,.041f,Leaf,1,56,7);
        for(int j=0;j<7;j++){
            float a=Tau*j/7-PI*.5f;
            var d=Rad(a);
            var across=Vector3.Cross(d,Y);
            var tint=C(Pigment(j));
            // A folded lily, on a dark recessed boss with a hammered gold rim.
            var boss=d*3.61f+Y*6.96f;
            body.SeaRing(boss,across,Y,1.085f,.058f,OldGold,1,48,7);
            body.SeaRing(boss+d*.045f,across,Y,.974f,.028f,Leaf,1,42,6);
            body.SeaRing(boss+d*.18f,across,Y,.31f,.079f,Brass,1,32,7);
            body.Oval(boss+d*.23f,Vector3.one*.267f,tint,4+j,14,10);
            for(int i=0;i<12;i++){
                float b=i*Tau/12;
                var ray=across*Cos(b)+Y*Sin(b);
                var side=across*Sin(b)-Y*Cos(b);
                var start=boss+ray*.27f+d*.162f;
                bool tall=i%2==0;
                body.Vane(start,ray*(tall?.79f:.58f)-d*.21f,side*.173f,d*.133f,
                    tall?OldGold:Jade,tall?Leaf:Verdigris,1);
                if(tall)relief.Vane(start+d*.023f,ray*.606f-d*.12f,side*.065f,d*.11f,Brass,tint,4+j);
                relief.Oval(boss+ray*1.096f+d*.054f,Vector3.one*.055f,Leaf,1,6,4);
            }
            // The lower scroll splits into two curling shoots on the skirt.
            for(int s=-1;s<=1;s+=2){
                Vector3 Curl(float u){
                    float angle=5.35f*u-1.57f,r=.44f*(1-.73f*u);
                    float y=4.31f+Sin(angle)*r;
                    return Rad(a+s*(.152f+Cos(angle)*r*.24f))*(4.28f-(y-4.31f)*.86f)+Y*y;
                }
                Stroke(relief,17,Curl,.064f,.029f,Brass);
                relief.Oval(Curl(1),Vector3.one*.085f,Leaf,1,7,5);
                Stroke(relief,18,u=>Rad(a+s*(.318f-.115f*Sin(PI*u)))*
                    (3.47f+.23f*u)+Y*(8.32f-2.76f*u),.026f,.042f,Brass);
                Stroke(relief,16,u=>Rad(a+s*.407f)*(3.42f+.1f*u+.17f*u*u)+Y*(8.45f-u*2.87f),
                    .052f,.085f,OldGold);
                Stroke(relief,14,u=>Rad(a+s*(.165f*Sin(u*PI)))*(3.61f+.98f*u+.94f*u*u)
                    +Y*(5.48f-u*2.72f+.31f*Sin(u*PI)),.072f,.025f,Brass);
                for(int r=0;r<4;r++){
                    var pin=Rad(a+s*.35f)*(3.54f+r*.055f)+Y*(7.92f-r*.66f);
                    relief.Oval(pin,Vector3.one*.10f,Brass,1,7,5);
                }
            }
            body.Vane(d*3.73f+Y*5.26f,d*1.83f-Y*2.5f,across*.38f,-d*.17f,OldGold,Leaf,1);
            body.Vane(d*3.88f+Y*5.14f,d*1.53f-Y*2.17f,across*.23f,-d*.12f,Jade,Verdigris,0);
            for(int k=0;k<3;k++){
                float b=a+(k-1)*.298f;
                var leaf=Rad(b);
                body.Vane(leaf*1.21f+Y*10.84f,leaf*1.83f-Y*1.39f,Vector3.Cross(leaf,Y)*.41f,
                    leaf*.14f+Y*.18f,OldGold,k==1?Leaf:Brass,1);
            }
            // Keep the approach between two arms. Nothing hangs through the
            // player's head when the left-handed loop reaches the upper stop.
            var outward=Rad(a+PI/7);
            var edge=Vector3.Cross(outward,Y);
            float rise=.68f*Cos(2*a);
            Vector3 Arm(float u)=>Y*(10.91f+.32f*u+(2.61f+rise)*Sin(PI*u*.92f))
                +outward*(.54f+8.35f*u);
            Stroke(body,23,Arm,.328f,.077f,OldGold,1,10);
            Stroke(body,22,u=>Arm(u)+Y*(.317f-.24f*u),.056f,.028f,Leaf);
            Stroke(body,16,u=>Arm(.25f+.73f*u)-Y*(1.14f*Sin(PI*u)),.138f,.036f,Brass);
            for(int i=0;i<5;i++){
                float u=.48f+.083f*i;
                var at=Arm(u);
                body.Vane(at,outward*(1.58f-.18f*i)+Y*(.38f+.14f*i),Y*.27f,
                    -Y*.18f+edge*.19f,Verdigris,Leaf,1);
            }
            var hook=Arm(1);
            body.Hoop(hook,outward,Y,.23f,.055f,Brass,1,20);
            var tip=hook-Y*(2.33f+.86f*Cos(4*a));
            body.Tube(hook,tip,.027f,.036f,Brass,6,1,false);
            Pendant(body,tip,edge,outward,j);
            streams.RainCourse(tip-Y*2.65f,outward,j,tint);
            streams.RainGlint(tip-Y*1.06f,2.04f,j,tint);
            streams.RainGlint(boss+d*.44f,1.34f,j,tint);
            streams.RainGlint(tip-Y*2.68f,.69f,j,Leaf);
            for(int k=0;k<11;k++){
                var place=outward*sky.Range(6.3f,12)+edge*sky.Range(-1.9f,1.9f);
                sky.RainDrop(place+Y*sky.Range(-14,13),new Vector3(.024f,sky.Range(.14f,.39f),.024f),tint,11);
            }
        }
        streams.RainGlint(Y*.25f,4.5f,7,C(0xffcd77));
    }
    static void Pendant(ForestMesh m,Vector3 tip,Vector3 across,Vector3 normal,int id){
        var color=C(Pigment(id));
        m.Oval(tip,Vector3.one*.156f,Brass,1,10,7);
        m.Oval(tip-Y*1.06f,new Vector3(.475f,.844f,.475f),color,4+id,13,10);
        for(int i=0;i<4;i++){
            var side=i<2?across:normal;
            side*=i%2==0?1:-1;
            Stroke(m,14,u=>tip-Y*(2.17f*u)+side*(.596f*Sin(PI*u)+.092f*Sin(Tau*u)),
                .071f,.033f,Brass);
            m.Vane(tip,-Y*.696f+side*.45f,Vector3.Cross(side,Y)*.19f,side*.135f,OldGold,Leaf,1);
        }
        m.SeaRing(tip-Y*1.11f,X,Z,.586f,.03f,Brass,1,29,6);
        m.Tube(tip-Y*2.14f,tip-Y*2.5f,.131f,.063f,Brass,8,1,false);
        m.Oval(tip-Y*2.63f,new Vector3(.102f,.172f,.102f),color,4+id,8,6);
    }
    static void Tie(ForestMesh rope,ForestMesh bell,ForestMesh twin){
        bell.Tube(Y*StrikerArm,Y*.29f,.139f,.281f,OldGold,12,1,false);
        bell.Oval(Y*.25f,new Vector3(.82f,1.12f,.82f),C(0xffdb93),2,20,13);
        twin.Oval(Y*.27f-X*1.38f,new Vector3(.43f,.66f,.43f),C(0x9bf9fa),2,16,8);
        Stroke(twin,19,u=>Y*Lerp(1.57f,.88f,u)-X*(1.38f*u)+Y*(.245f*Sin(PI*u)),.082f,.045f,OldGold);
        twin.SeaRing(Y*.84f-X*1.38f,X,Z,.206f,.058f,Brass,1);
        bell.SeaRing(Y*1.37f,X,Z,.36f,.11f,Brass,1);
        for(int i=0;i<12;i++){
            var d=Rad(i*Tau/12);
            bell.Vane(Y*1.36f+d*.31f,-Y*.93f+d*.55f,Vector3.Cross(d,Y)*.2f,
                d*.14f,OldGold,Brass,1);
        }
        // The bindings turn with the striker. They must never be stretched
        // with the thread's Z scale as the traveller lifts the free end.
        for(int j=0;j<4;j++){
            float y=j*.155f-.204f;
            bell.SeaRing(Y*y,X,Z,.842f-.113f*(y-.25f)*(y-.25f),.081f,
                j==2?Brass:Silk,j==2?1:3,48,9);
        }



        rope.SeaRing(Vector3.zero,X,Y,1.81f,.102f,Silk,3,96,9);
        for(int j=0;j<3;j++){
            Stroke(rope,288,u=>{
                float a=Tau*u,f=Tau*(16*u+j/3f);
                return (X*Cos(a)+Y*Sin(a))*(1.81f+.084f*Sin(f))+Z*(.084f*Cos(f));
            },.059f,.059f,j==2?C(0xe14524):Silk,3);
        }
        for(int s=-1;s<=1;s+=2){
            for(int k=0;k<5;k++){
                float a=PI*.5f+s*(.64f+k*.051f);
                rope.SeaRing((X*Cos(a)+Y*Sin(a))*1.81f,X*Cos(a)+Y*Sin(a),Z,.152f,.039f,
                    k%2==0?Brass:OldGold,1,18,6);
            }
            Stroke(rope,46,u=>{
                float a=Tau*u;
                return new Vector3(s*(1-Cos(a))*.86f,Sin(a)*(.26f-.25f*Cos(a))-1.88f,
                    .24f*Sin(a)+.13f*Cos(a)*s);
            },.121f,.11f,Silk,3,9);
            Vector3 Cord(float u)=>Y*(-1.81f-.376f*u+.37f*Sin(PI*u))+X*(s*(.26f+1.36f*Sin(1.74f*u)))+
                Z*(.32f*Sin(4.38f*u));
            Stroke(rope,27,Cord,.13f,.071f,Silk,3,8);
            var tassel=Cord(1);
            rope.Oval(tassel,new Vector3(.155f,.224f,.155f),Brass,1,11,8);
            rope.SeaRing(tassel,X,Z,.146f,.039f,OldGold,1,20,6);
            for(int k=0;k<9;k++){
                var d=Rad(Tau*k/9);
                Stroke(rope,8,u=>tassel+d*(.043f+.098f*u)+X*(s*.105f*Sin(3*u))-
                    Y*(.105f+u*(.339f+.055f*Sin(k))),.049f,.014f,k==0?Brass:Silk,k==0?1:3,5);
            }
        }
        rope.Oval(-Y*1.82f,new Vector3(.42f,.33f,.34f),Silk,3,16,10);
        rope.Hoop(-Y*1.82f-Z*.29f,X,Y,.214f,.044f,Brass,1,32);
        rope.Oval(-Y*1.82f-Z*.34f,new Vector3(.172f,.172f,.09f),C(0xffde89),2,13,8);
    }
}
