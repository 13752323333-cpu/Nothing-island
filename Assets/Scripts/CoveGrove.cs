using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The veil hangs from each live twig. The upper part lies almost flat to
// catch light from above. The part beyond the bend falls under its own weight.
// The sprig atlas and contact pivots are shared with the other island trees.
internal sealed partial class ForestMesh {
    // Split the near foliage without changing the order of random samples.
    ForestMesh(System.Random source,Detail quality){rng=source;detail=quality;}
    internal ForestMesh NextBatch()=>new ForestMesh(rng,detail);

    // A flared trunk on a shoulder needs a different base elevation for
    // each rib. Modify the very rings used for the collision mesh, including
    // the split end-cap vertices used for the shading seam.
    internal void WillowTrunk(Vector3 foot,Vector3 bend,Vector3 fork,float scale,Color bark,
            System.Func<Vector3,Vector3> bank){
        const int sides=16;
        int first=p.Count;
        var up=Vector3.up;
        Sweep(new[]{foot-up*.91f,foot-up*.18f,foot+up*.63f,foot+up*(2.8f*scale)-bend*.75f,
                fork-up*1.28f,fork},
            new[]{2.03f*scale,1.81f*scale,1.33f*scale,.93f*scale,.84f*scale,.66f*scale},
            bark,sides,2,true,.119f);
        for(int k=0;k<=sides;k++){
            for(int j=0;j<3;j++){
                int i=first+k+j*(sides+1);
                var q=p[i];float y=bank(q).y;
                q.y=j==0?Min(y-.47f,foot.y-.93f):j==1?y-.073f:Min(foot.y+.95f,Lerp(foot.y,y,.58f)+.79f);
                p[i]=q;
                if(j==0 && k<sides)p[p.Count-2*sides+k]=q;
                if(j>0)colors[i]=Color.Lerp(colors[i],C(0x506039),j==1?.48f:.13f);
            }
        }
    }

    internal void WillowSpray(Vector3 root,Vector3 outward,float reach,float halfWidth,
            float crest,float fall,Color ink,int tile){
        int first=p.Count;
        var side=Vector3.Cross(outward,Vector3.up);
        for(int row=0;row<4;row++){
            float t=row/3f;
            float arch=Sin(PI*t);
            float bend=2*t-t*t;
            var center=root+outward*(reach*bend)+Vector3.up*(crest*arch-fall*t*t);
            var normal=Vector3.up*(reach*(1-t)*2)+outward*(fall*t*2-crest*PI*Cos(PI*t));
            for(int column=0;column<3;column++){
                float h=column-1;
                float dip=halfWidth*h*h*(.113f+.121f*arch);
                var pos=center+side*(h*halfWidth)-Vector3.up*dip;
                var n=(normal+side*(h*halfWidth*.34f)+Vector3.up*.23f).normalized;
                float value=(1.075f+.191f*arch-.204f*t)*(column==1?1:.943f);
                int v=Point(pos,n,ink*value,3);
                // A half-texel inset is not enough at the last foliage mip.
                float u=(tile&1)+.021f+column*.479f;
                float y=((tile>>1)&1)+.987f-.974f*t;
                grain[v]=new Vector2(.5f*u,.5f*y);
                uv[v]=new Vector2(3,4+t);
                if(row==0 || column==0)continue;
                Face(v-4,v-1,v,false);
                Face(v-4,v,v-3,false);
            }
        }
        AttachLeaf(first,root);
    }
}

public sealed partial class HiddenCove {
    static void Leaf(ForestMesh m,Vector3 p,Vector3 length,Vector3 side,Color tint,int type=3){
        m.BankLeaf(p,length,side,tint,type);
    }
    static void Tendril(ForestMesh m,Vector3 top,float length,float width,bool veil=false){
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
            var tint=ink*m.Range(.78f,1.42f);
            if(!veil || k%4==0 || k==n-1)
                Leaf(m,p,(dir*1.24f-Y*2.58f)*span,Vector3.Cross(dir,Y)*span*.33f,tint);
            if(veil && k%6==1){
                var fall=Min(2.71f,length*(1-t)+span);
                m.WillowSpray(p,dir,span*1.49f,span*1.87f,span*.43f,fall,tint,k+(int)top.x);
            }
        }
    }
    void Willows(ForestMesh m,ForestMesh fine,ForestMesh far){
        paint.SetTexture("_WillowSprigs",Resources.Load<Texture2D>("OldElder/Sprigs"));
        var field=root.GetComponent<MeshCollider>();
        Waterline(field);
        Vector3 Bank(Vector3 q){
            if(field.Raycast(new Ray(Center+q+Y*29,-Y),out var ground,62))return ground.point-Center;
            return Ground(q);
        }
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
            m.WillowTrunk(foot,bend,fork,s,trunk,Bank);
            far.StemArc(foot-Y,foot+Y*2.8f*s-bend*.75f,fork+Y*s,1.32f*s,.45f*s,trunk,6,2);
            for(int j=0;j<6;j++){
                var d=Rad(a+j*Tau/6);
                var across=Vector3.Cross(d,Y);
                float length=s*m.Range(2.57f,4.92f);
                var nodes=new Vector3[9];var widths=new float[9];
                nodes[0]=foot+Y*(1.32f*s);widths[0]=.54f*s;
                for(int n=1;n<nodes.Length;n++){
                    float t=n/8f;
                    var point=foot+d*(length*t)+across*(s*.32f*Sin((3.37f+j*.57f)*t));
                    nodes[n]=Bank(point)+Y*s*(.19f+.92f*Pow(1-t,4)-.16f*t-.32f*Pow(t,6));
                    widths[n]=s*(.084f+.54f*Pow(1-t,1.18f));
                }
                m.Sweep(nodes,widths,Color.Lerp(trunk,Lichen,.183f),8,2,true,.105f);
            }
            for(int j=0;j<8;j++){
                var d=Rad(a+j*2.4f);
                var tip=fork+s*(d*m.Range(2.3f,5.96f)+Y*m.Range(1.8f,5.9f));
                var shoulder=Vector3.Lerp(fork,tip,.46f)+d*.88f;
                m.Bough(new[]{fork-Y*.82f,shoulder,tip+Y*.71f,tip},new[]{.43f*s,.29f*s,.12f*s,.052f},trunk,7,2);
                var ink=Color.Lerp(C(0x14564a),C(0x81a74c),m.Range(.04f,.81f));
                far.Tube(fork,tip,.29f*s,.071f*s,trunk,5,2,false);
                for(int q=0;q<8;q++){
                    var fringe=Rad(q*Tau/8+j);
                    float tail=far.Range(2.7f,5.21f);
                    far.WillowSpray(tip,fringe,3.24f*s,2.13f*s,(1.58f+tail*.11f)*s,tail*s,ink*1.08f,q+j);
                }
                for(int n=0;n<4;n++){
                    var limb=Rad(n*2.4f+a+j);
                    var q=tip+limb*(1.51f*s)+Y*m.Range(-.37f,.31f);
                    m.StemArc(tip,tip+limb*s+Y*.71f,q,.086f,.02f,trunk,5,2);
                    var pigment=ink*m.Range(.75f,1.21f);
                    for(int leaf=0;leaf<7;leaf++){
                        float off=leaf*Tau/7;
                        var outward=Rad(a+n*2.4f+j+off);
                        float curl=Sin(n*8+j*.726f+leaf*5.451f);
                        m.WillowSpray(q,outward,(1.94f+curl*.213f)*s,(1.21f+curl*.16f)*s,
                            (.945f+curl*.22f)*s,(1.36f+.36f*Cos(off)+curl*.35f)*s,pigment,leaf+j+n);
                    }
                    for(int b=0;b<3;b++){
                        var outer=Rad(a+n*2.4f+j+(b-1)*.91f);
                        var start=q+outer*1.39f*s;
                        float length=s*m.Range(2.87f,7.03f);
                        if(IslandPaths.Cove.Contains(start+Center,1.3f))
                            length=Min(length,Max(.3f,start.y-Height(start.x,start.z)-3.7f));
                        var branch=b==1?m:fine;
                        branch.StemArc(q,q+outer*.82f*s+Y*.53f*s,start,.043f,.021f,trunk,4,2);
                        Tendril(branch,start,length,s*m.Range(.26f,.49f),true);
                        fine.WillowSpray(start,outer,.92f*s,.975f*s,.43f*s,
                            Min(length*.74f,2.4f*s),ink*1.16f,n+b+j);
                    }
                }
                if(i<11 && j==3)Hang(tip,4.5f*s,.91f);
            }
        }
    }
    // Break the circular fringe into irregular banks with quiet stretches
    // of open water at the landing, the moon gate path and the diving line.
    void Waterline(MeshCollider field){
        var m=new ForestMesh(613);
        var moss=C(0x62833e);var willow=C(0x2d7156);
        var clay=C(0xa78449);var gold=C(0xe2b95e);
        for(int k=0;k<22;k++){
            float angle=Tau*(k+m.Range(-.27f,.27f))/22;
            float exposure=.5f+.5f*Sin(3*angle+.8f*Cos(5*angle));
            if(Abs(Cos(angle))<.2f || exposure<.15f)continue;
            var bank=Rad(angle);var across=Vector3.Cross(bank,Y);
            float breadth=m.Range(.67f,1.26f);
            var center=bank*m.Range(10.69f,11.33f);
            for(int j=0;j<18;j++){
                float run=Sin(j*2.4f)*breadth*1.73f;
                var q=center+across*run+bank*(m.Range(-.67f,.94f)+.31f*Cos(2.7f*run));
                if((q.z<0 && Abs(q.x)<4.25f) || IslandPaths.Cove.Contains(q+Center,.56f))continue;
                if(!field.Raycast(new Ray(q+Center+Y*3,-Y),out var hit,6) || hit.normal.y<.731f)continue;
                var at=hit.point-Center;
                if(at.y<-.47f)continue;
                float size=(.55f+.45f*exposure)*m.Range(.52f,1.04f);
                if(j%5==0){
                    // Stagger the tops. No rigid mesh above the low stones
                    // extends further than the painted surface.
                    float stone=m.Range(.261f,.63f)*size;
                    var hue=Color.Lerp(Slate,Lichen,m.Range(.07f,.69f));
                    m.Oval(at-Y*.037f,new Vector3(stone*1.36f,stone*.62f,stone),hue,1,9,5,true);
                    continue;
                }
                var dye=Color.Lerp(willow,moss,m.Range(.09f,.81f));
                for(int n=0;n<8;n++){
                    var d=Rad(n*2.4f+run);
                    float h=m.Range(.46f,1.34f)*size;
                    var basePoint=at+d*.081f*size-Y*.064f;
                    var tip=d*(h*m.Range(.11f,.59f))+Y*h;
                    m.BankLeaf(basePoint,tip,Vector3.Cross(d,Y)*m.Range(.014f,.046f)*size,
                        Color.Lerp(dye,clay,n==1?.41f:.11f)*m.Range(.71f,1.09f),3,true);
                }
                if(j%4!=1)continue;
                int first=m.VertexCount;
                var lean=bank*.11f+across*m.Range(-.21f,.21f);
                float rise=m.Range(.83f,1.76f)*size;
                var top=at+Y*rise+lean*size;
                m.Tube(at-Y*.063f,top,.014f,.007f,dye,5,3,false);
                var ear=(top-at).normalized;
                m.Tube(top,top+ear*(.176f*size),.031f,.022f,clay,8,3,false);
                m.Tube(top+ear*(.176f*size),top+ear*(.269f*size),.009f,.003f,gold,5,3,false);
                m.RootFrom(first,at,rise+.25f);
            }
        }
        var edge=m.Place("苇间潭 · 水边蒲草和青石",paint,Center,true);
        edge.SetParent(root,true);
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
