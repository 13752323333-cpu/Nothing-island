using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    // Split the vegetation into patches so rock behind the camera need not draw.
    float StoryMargin=>isle==TideMoment.Whale?18:isle==TideMoment.Ship?10:7.8f;
    readonly WaterGrass blades=new WaterGrass();
    internal float Resistance(Vector3 feet)=>blades.Resistance(feet-Origin);
    void Grow(ForestMesh bed){
        // Each sector owns its random stream, resistance tiles and stamps.
        // Workers only read the sand surface. Keep the number of live mesh
        // buffers bounded and install them on the main thread in shore order.
        const int sectors=8;
#if UNITY_WEBGL && !UNITY_EDITOR
        int batch=1;
#else
        int batch=Mathf.Clamp(SystemInfo.processorCount/2,1,4);
#endif
        var fields=new ForestMesh[batch];
        var strips=new WaterGrass[batch];
        var stamps=new List<(Vector3 at,float radius)>[batch];
        void Form(int part){
            int cell=part%batch;
            var growth=strips[cell]=new WaterGrass();
            var marks=stamps[cell]=new List<(Vector3,float)>(18);
            var m=new ForestMesh(7238+isle*167+part).InCurrent(growth);
            m.ReserveGrowth();
            for(int j=0;j<86;j++){
                var d=Rad((part+m.Range(0,1))*Tau/8);
                var q=d*m.Range(10,89);
                if(OverDeck(q) || InGarden(q,1))continue;
                if(Mathf.Abs(q.z+26)<15 && Mathf.Abs(q.x)<StoryMargin)continue;
                if(Mathf.Abs(q.x)<6.75f && q.z> -49 && q.z<19)continue;
                if(q.z>=17 && q.z<73 && Mathf.Abs(q.x-Channel((q.z-18)/54))<CaveRadius+8)continue;
                float h=m.Range(1.12f,5.58f);
                var hold=Bottom(q.x,q.z);
                if(hold.y> -2.2f)continue;
                // At depth, light-hungry kelp yields to shorter, sparse growth.
                float size=.39f+.61f*S(-67,-19,hold.y);
                // Outer beds get a smaller, open silhouette. Keep full
                // fronds, tips and coral branches near all three routes.
                if(q.sqrMagnitude>45*45 && Mathf.Abs(q.x)>21)
                    Fringe(m,hold-Y*.16f,h*size);
                else Patch(m,hold-Y*.19f,h*size);
            }
            for(int j=0;j<8;j++){
                float t=(part+j/8f)/8f;
                Patch(m,Route(t)+X*(j%2==0?-1:1)*m.Range(CaveRadius-2.1f,CaveRadius-1.3f)-Y*.19f,m.Range(1.1f,2.43f));
            }
            for(int j=0;j<17;j++){
                float x=(j%2==0?1:-1)*m.Range(5.1f,14.7f);
                float z=-43+(part+m.Range(0,1))*7.51f;
                if(Mathf.Abs(z+26)<15 && Mathf.Abs(x)<StoryMargin)continue;
                if(InGarden(new Vector3(x,0,z),1))continue;
                Patch(m,Bottom(x,z)-Y*.23f,m.Range(1.26f,3.96f));
            }
            // Clonal runners break up the edges of open sand. Use a separate
            // random stream to keep the sparse vegetation out of the route.
            var shoots=new ForestMesh(1789+53*part+isle*83);
            for(int j=0;j<19;j++){
                float z=shoots.Range(-45,14);
                float side=(part%2==0?1:-1);
                float x=side*shoots.Range(3.8f,19.2f);
                if(Mathf.Abs(z+26)<15 && Mathf.Abs(x)<StoryMargin)continue;
                if(InGarden(new Vector3(x,0,z)))continue;
                float scale=shoots.Range(.21f,.79f);
                for(int stem=0;stem<6;stem++){
                    float phase=stem*2.4f+z;
                    var b=Bottom(x+scale*Sin(phase),z+scale*Cos(phase)*2);
                    float h=scale*shoots.Range(.55f,1.21f);
                    var tint=Color.Lerp(green,stone,.26f+Sin(phase)*.21f);
                    for(int k=0;k<3;k++)
                        Frond(m,b-Y*.09f,Rad(k*2.4f+phase),h*(1-k*.14f),.052f*h,tint,.34f);
                }
            }
            int thickets=m.SkinStart;
            Thickets(m,bed,part,marks);
            // Include the rigid fan ribs, cup rims and branch forks on
            // both sides. Flexible kelp remains in the drag field.
            m.SolidSkin(thickets,ForestMesh.Skin.Seabed,.012f);
            fields[cell]=m;
        }
        for(int first=0;first<sectors;first+=batch){
            int end=Mathf.Min(first+batch,sectors);
#if !UNITY_WEBGL || UNITY_EDITOR
            if(end-first>1)System.Threading.Tasks.Parallel.For(first,end,Form);
            else
#endif
                Form(first);
            for(int part=first;part<end;part++){
                int cell=part-first;
                blades.Include(strips[cell]);
                foreach(var mark in stamps[cell])bed.FootShade(mark.at,mark.radius);
                Add(fields[cell],"潮间林 "+part,true);
                fields[cell]=null;
            }
        }
        var dust=new ForestMesh(973+isle);
        for(int j=0;j<1580;j++){
            var q=new Vector3(dust.Range(-69,69),dust.Range(-78,-7),dust.Range(-68,88));
            if(j<284)q=Route(j/284f)+X*dust.Range(-5,5)+Y*dust.Range(1,8);
            float r=dust.Range(.008f,.036f);
            var tint=j%4==0?light:bud;
            // Two crossed motes replace tiny closed spheres.
            var a=Rad(j*2.4f)*r;
            dust.Facet(q-a,q+Y*r,q+a,tint,7);
            dust.Facet(q+X*r,q-Z*r,q-X*r,tint,7);
        }
        Add(dust,"浮光");
    }
    void Frond(ForestMesh m,Vector3 o,Vector3 d,float height,float width,Color c,float curve){
        m.Blade(o,d,height,width,c,curve);
    }
    void Coral(ForestMesh m,Vector3 a,Vector3 d,float r,int n){
        var b=a+d;
        m.Tube(a,b,r,r*.72f,Color.Lerp(bud,stone,n*.21f),5,3,r>=.082f || n>=2 && r>=.053f);
        if(n==0){m.Oval(b,Vector3.one*r*1.21f,Color.Lerp(bud,C(0xe5d1b8),.44f),3,5,3);return;}
        for(int k=-1;k<=1;k+=2)
            Coral(m,b,Quaternion.Euler(m.Range(-25,25),0,k*m.Range(18,46))*d*.75f+Y*d.magnitude*.26f,r*.67f,n-1);
    }
    void Fringe(ForestMesh m,Vector3 q,float h){
        float a=m.Range(0,Tau);
        var tint=Color.Lerp(green,bud,.29f);
        for(int j=0;j<4;j++){
            var d=Rad(a+j*2.4f);
            float size=h*(.68f+.21f*Sin(j*2.4f+a));
            if(isle==6)size*=1.85f;
            Frond(m,q+d*h*.09f,d,size,h*.078f,j%2==0?green:tint,.44f);
        }
        if(isle==2 || isle==3)Coral(m,q,Y*h*.31f+Rad(a)*.19f,h*.049f,1);
    }
    void Patch(ForestMesh m,Vector3 q,float h){
        int first=m.VertexCount;
        Colony(m,q,h);
        // Sea fans and tall rooted amber stalks yield as a single plant.
        if(isle==1 || isle==3 || isle==4)m.Aquatic(first,q,3);
    }
    void Colony(ForestMesh m,Vector3 q,float h){
        float a=m.Range(0,Tau);
        var dir=Rad(a);
        Color leaf=Color.Lerp(green,bud,m.Range(.09f,.61f));
        // Root each clump directly in the sand. Tall reeds frame the outside
        // of the channel, leaving the lanterns visible through the centre.
        if(isle==6)h=Mathf.Min(h,Mathf.Lerp(1.03f,5.58f,S(8,22,Mathf.Abs(q.x-Channel((q.z-18)/54)))));
        if(isle==0){
            // Fluted clam mantle between ribbons of eelgrass.
            for(int k=0;k<8;k++)Frond(m,q,Rad(k*2.4f+a),h*(k%2==0?.91f:.57f),h*.069f,k%2==0?leaf:green,.49f);
            var lip=q+Y*h*.21f;
            for(int j=0;j<12;j++){
                float u=j*Tau/12,v=(j+1)*Tau/12;
                Vector3 Rim(float t)=>lip+(Rad(t)*.185f+Y*(.042f+.034f*Cos(t*6)))*h;
                m.Quad(lip+Rad(u)*h*.049f,lip+Rad(v)*h*.049f,Rim(v),Rim(u),j%2==0?bud:green,3);
            }
        }else if(isle==1){
            // Amber ladders. The oldest leaves are closest to the bottom.
            var b=q+Y*h*1.19f;
            m.StemArc(q,q+dir*h*.12f+Y*h*.64f,b,h*.045f,.02f,green,5,3);
            for(int k=0;k<13;k++){
                float f=k/14f;
                var p=Vector3.Lerp(q,b,f)+Y*.11f*h;
                var d=dir*(k%2==0?1:-1);
                Frond(m,p,d,h*(.42f-.19f*f),.057f*h,Color.Lerp(green,bud,f*.63f),.85f);
            }
            m.Oval(b,new Vector3(.046f,.092f,.046f)*h,bud,3,6,4);
        }else if(isle==2){
            Coral(m,q,Y*h*.23f+dir*.22f,h*.064f,3);
            for(int k=0;k<4;k++)Frond(m,q,Rad(a+k*1.57f),h*.43f,h*.053f,green,.9f);
        }else if(isle==3){
            // A thin branched sea fan grows across the current. Alternate
            // holdfasts carry younger tufts instead of a full colony.
            if(m.Range(0,1)<.39f){
                for(int j=0;j<11;j++)
                    Frond(m,q,Rad(a+j*2.4f),h*m.Range(.23f,.67f),h*.028f,leaf,.65f);
                return;
            }
            var across=Rad(.29f*Sin(q.x*.44f)+.49f*Cos(q.z*.57f));
            var b=q+Y*h*.23f+dir*h*.09f;
            var tip=Color.Lerp(bud,C(0xdcb59d),m.Range(.16f,.83f));
            m.Tube(q-Y*.17f,b,h*.041f,h*.024f,leaf,7,3,h>.96f);
            for(int j=-3;j<=3;j++){
                float u=j*.33f;
                var stem=b;
                float length=h*m.Range(.59f,.91f)*(1-.57f*u*u);
                for(int k=1;k<=5;k++){
                    float f=k*.2f;
                    var node=b+Y*(length*f)+across*(h*(.52f*u*Sin(1.47f*f)+.018f*Sin(k*3+j)))+
                        dir*(.096f*f*f*h);
                    var tint=Color.Lerp(leaf,tip,f);
                    m.Tube(stem,node,h*(.018f-.011f*f),h*(.015f-.012f*f),tint,4,3,false);
                    if(k>1){
                        var twig=stem+Y*(h*.14f)+across*(h*((k%2==0?.071f:-.071f)+u*.047f));
                        m.Tube(stem,twig,.007f*h,.002f*h,tip,4,3,false);
                    }
                    stem=node;
                }
            }
        }else if(isle==4){
            // Connected pairs of lantern kelp.
            for(int k=0;k<2;k++){
                var b=q+Y*h*(.81f+k*.38f)+dir*(k-.5f)*h*.48f;
                m.StemArc(q,b+dir*.44f-Y*h*.6f,b,h*.038f,.034f,green,5,3);
                m.Oval(b,new Vector3(.058f,.107f,.058f)*h,k==1?bud:leaf,3,8,5);
                for(int j=0;j<3;j++)Frond(m,b-Y*h*.23f,Rad(a+j*2.094f),h*.39f,h*.069f,leaf,.59f);
            }
            for(int k=0;k<3;k++)Frond(m,q,Rad(2.1f*k),h*.55f,h*.086f,green,.73f);
        }else if(isle==6){
            for(int k=0;k<7;k++)
                Frond(m,q,Rad(a+k*2.4f),h*m.Range(.98f,2.2f),h*.096f,leaf,.24f);
        }else{
            // Dark water glass sponges. Hollow rims catch the skylight.
            for(int k=0;k<5;k++){
                var d=Rad(a+Tau*k/5);
                var b=q+(d*.23f+Y*m.Range(.31f,.81f))*h;
                float r=h*m.Range(.042f,.088f);

                for(int j=0;j<8;j++){
                    var u=Rad(j*Tau/8);var v=Rad((j+1)*Tau/8);
                    m.SailPanel(q+r*.76f*u,b+r*u,b+r*v,q+r*.76f*v,leaf,3);
                    m.SailPanel(b+r*u,b+r*.74f*u,b+r*.74f*v,b+r*v,bud,3);
                    m.Quad(b+r*.74f*u,b-Y*r*.86f,b-Y*r*.86f+v*r*.14f,b+r*.74f*v,C(0x203a41),0);

                }
            }
        }
    }
}
