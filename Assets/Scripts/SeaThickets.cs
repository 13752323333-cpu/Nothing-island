using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

public sealed partial class DeepSea {
    // The old foreground grows along the route. Here wider, staggered belts
    // leave channels of sand between tall kelp stands and low coral heads.
    bool OpenSand(Vector3 q,float gap){
        if(q.sqrMagnitude>84*84 || InGarden(q,gap))return false;
        if(q.z<20+gap && q.z> -52-gap && Abs(q.x)<Max(12,StoryMargin)+gap)return false;
        if(q.z>12-gap && q.z<79+gap && Abs(q.x-Channel((q.z-18)/54))<CaveRadius+10+gap)return false;
        for(int j=0;j<2;j++)
            if(Abs(q.x-decks[j].x)<DeckWidth(j)+gap+2 && Abs(q.z-decks[j].z)<DeckDepth(j)+gap+2)return false;
        return true;
    }
    void Thickets(ForestMesh m,ForestMesh bed,int sector,System.Collections.Generic.List<(Vector3 at,float radius)> stamps){
        // Draw together with the eight existing flora sectors. A separate
        // stream keeps garden placement stable if a small frond is changed.
        var plan=new System.Random(8354+isle*107+sector);
        float Jitter()=>(float)plan.NextDouble()-.5f;
        for(int row=0;row<4;row++){
            int count=2+row;
            for(int j=0;j<count;j++){
                float angle=(sector+(j+.5f+Jitter()*.55f)/count)*Tau/8;
                float r=31+row*15.4f+Jitter()*6.14f;
                var q=Rad(angle)*r;
                float scale=1+Jitter()*.66f;
                int species=plan.Next(4);
                if(!OpenSand(q,3.5f*scale))continue;
                // Outer shoals already carry banks of rock and rubble.
                // Surround their edge with grass, not a second boulder.
                bool kelp=species==0 || species==1 && (isle==0||isle==4||isle==6);
                var hold=bed.OnSand(q.x,q.z);
                stamps.Add((hold,scale*2.81f));
                if(kelp){
                    KelpStand(m,bed,q,scale,angle);
                }else if(species==2 || row==3){
                    FanReef(m,hold-Y*.14f,scale,angle);
                }else{
                    for(int k=0;k<3;k++){
                        var a=q+Rad(angle+2.4f*k)*(k==0?0:2*scale);
                        var p=bed.OnSand(a.x,a.z);
                        Shelf(m,p-Y*.21f,scale*(k==0?1.92f:.89f),angle+k);
                    }
                }
                // Meadows follow the prevailing current along the slope.
                // Each tuft has its own contact, not the reef centre height.
                for(int tuft=0;tuft<9;tuft++){
                    float phase=tuft*2.4f+angle;
                    var a=q+scale*(Rad(phase)*m.Range(1.3f,3.6f)+Rad(angle+.46f)*Sin(phase)*1.98f);
                    if(!OpenSand(a,.8f))continue;
                    var p=bed.OnSand(a.x,a.z)-Y*.091f;
                    var tint=Color.Lerp(green,bud,m.Range(.03f,.46f));
                    float h=scale*m.Range(.65f,2.83f);
                    for(int k=0;k<5;k++){
                        var d=Rad(phase+k*2.4f);
                        m.Blade(p,d,h*m.Range(.51f,1.15f),h*m.Range(.046f,.11f),k%2==0?tint:green,.44f);
                    }
                }
            }
        }
        // New growth is concentrated on the outer, broken sides of the
        // buildings. Keep the dais, entrances and swim-through spans clear.
        for(int i=0;i<GardenCount;i++){
            var q=Garden(i);
            int side=FloorToInt(Repeat(Atan2(q.z,q.x),Tau)*8/Tau);
            if(side!=sector)continue;
            var front=GardenFront(i);
            var across=Vector3.Cross(Y,front);
            for(int k=-1;k<=1;k+=2){
                var p=q+across*(k*(i==0?6.73f:i==5?5.34f:i==1?10.41f:7.32f))-front*(k==1?2.2f:.73f);
                var hold=bed.OnSand(p.x,p.z);
                stamps.Add((hold,2.34f));
                if(k==1)FanReef(m,hold-Y*.16f,1.24f,Atan2(p.z,p.x));
                else KelpStand(m,bed,p,.85f,p.z);
            }
        }
    }
    void KelpStand(ForestMesh m,ForestMesh bed,Vector3 q,float scale,float a){
        int stems=isle==6?7:5;
        bool grove=Abs(q.x)>49 || q.z< -58;
        if(grove)stems--;
        float height=scale*(isle==6?10.75f:isle==4?8.63f:7.28f);
        for(int j=0;j<stems;j++){
            var d=Rad(a+j*2.4f);
            var p=q+d*(j==0?0:m.Range(.87f,2.38f)*scale);
            // This also keeps the holdfast of a fringe plant off the steps.
            if(InGarden(p,.12f) || OverDeck(p))continue;
            if(p.z> -43 && p.z< -10 && Abs(p.x)<StoryMargin+1)continue;
            var root=bed.OnSand(p.x,p.z)-Y*.13f;
            var tint=Color.Lerp(green,Color.Lerp(bud,C(0x9ed485),.64f),m.Range(.05f,.57f));
            float h=height*(j==0?1:m.Range(.56f,.92f));
            if(grove && j<2){
                // Lift the canopy into the empty middle water on the outer
                // side of the docks. Leave swimmers a clear surface layer.
                float reach=Min(-root.y-13,(j==0?26:18)*(1+.16f*Sin(a*4+isle)));
                m.GiantKelp(root,d,reach,tint,Color.Lerp(green,bud,.46f));
            }else m.FeatherKelp(root,d,h,tint,Color.Lerp(tint,bone,.28f),isle==6);
            for(int leaf=0;leaf<4;leaf++)
                m.Blade(root,Rad(leaf*1.57f+a),h*.26f,h*.023f,green,.58f);
        }
    }
    void FanReef(ForestMesh m,Vector3 foot,float scale,float a){
        var tint=Color.Lerp(C(ReefTint[isle]),bud,.33f)*.91f;
        var end=Color.Lerp(bone,light,.42f);
        // Curving fans grow from a common stem. Fine polyps branch along
        // the ribs, leaving real holes instead of opaque billboard cards.
        for(int j=0;j<2;j++){
            var plane=Rad(a+(j==0?1.34f:2.61f));
            var normal=Vector3.Cross(plane,Y);
            float size=scale*(j==0?1:.67f);
            var start=foot+Y*(.64f*size)+normal*(.31f*j*size);
            m.Tube(foot,start,.21f*size,.13f*size,Color.Lerp(stone,tint,.6f),6,16,false);
            int count=j==0?4:2;
            for(int rib=-count;rib<=count;rib++){
                float t=rib/(float)count;
                float length=(3.36f+.31f*Sin(4*rib+a))*size;
                Vector3 Axis(float f){
                    float arc=t*(1.37f-.37f*f)+.068f*Sin(6*f+rib+a);
                    return start+length*f*(plane*Sin(arc)+Y*Cos(arc)+normal*(.13f*Sin(3*f+t*4)));
                }
                Vector3 last=start;
                int ring=m.CoralJoint(-1,start,Axis(1f/6)-start,normal,.123f*size,tint*.64f);
                for(int k=1;k<=6;k++){
                    var tip=Axis(k/6f);
                    float r=size*(.125f-.016f*k);
                    var c=Color.Lerp(tint*.65f,tint,k*.16f);
                    ring=m.CoralJoint(ring,tip,tip-last,normal,k==6?0:r,c);
                    if(k>=2){
                        float direction=(k+rib)%2==0?1:-1;
                        var outwards=plane*direction+normal*(.19f*Cos(k+t));
                        var fork=last+length*(outwards*(.115f+.027f*Sin(k+a))+Y*.116f);
                        var shoot=fork+length*(outwards*.041f+Y*(.082f+.062f*Cos(rib+a)));
                        var split=Vector3.Lerp(fork,last,.43f)+length*(Y*.106f-outwards*.046f);
                        var shootAxis=shoot-fork;
                        int baseRing=m.CoralJoint(-1,last,fork-last,normal,.061f*size,c);
                        int joint=m.CoralJoint(baseRing,fork,shoot-last,normal,.041f*size,c);
                        int polyp=m.CoralJoint(joint,shoot,shootAxis,normal,.044f*size,Color.Lerp(c,end,.57f));
                        m.CoralJoint(polyp,shoot+Y*size*.092f,shootAxis,normal,0,end);
                        var budRoot=Vector3.Lerp(fork,last,.43f);
                        int spur=m.CoralJoint(-1,budRoot,split-budRoot,normal,.037f*size,c);
                        m.CoralJoint(spur,split,split-budRoot,normal,0,Color.Lerp(c,end,.48f));
                    }
                    last=tip;
                }
            }
        }
        for(int j=0;j<3;j++){
            var d=Rad(j*2.4f+a);
            m.SeaCup(foot+scale*(Y*(.46f+j*.18f)+d*.36f),(.72f-.13f*j)*scale,
                     a+j,Color.Lerp(stone,tint,.72f),Color.Lerp(tint,bone,.36f));
        }
    }
}

internal sealed partial class ForestMesh {
    // Triangular twigs share rings at their elbows. The first ring is
    // embedded in a parent branch, so only the terminal polyp needs a tip.
    internal int CoralJoint(int prev,Vector3 at,Vector3 along,Vector3 normal,float r,Color tint){
        int start=p.Count;
        if(r==0){
            Point(at,along.normalized,tint,16);
            for(int i=0;i<3;i++)Face(prev+i,prev+(i+1)%3,start,false);
            return start;
        }
        var right=Vector3.Cross(along,normal).normalized;
        var axis=Vector3.Cross(right,along).normalized;
        Point(at+axis*r,axis,tint,16);
        for(int sign=1;sign>=-1;sign-=2){
            var n=-.5f*axis+sign*.8660254f*right;
            Point(at+n*r,n,tint,16);
        }
        if(prev>=0)for(int i=0;i<3;i++){
            int j=(i+1)%3;
            Face(prev+i,prev+j,start+j,false);Face(prev+i,start+j,start+i,false);
        }
        return start;
    }
    // Long stipes carry many short, alternate blades. The floats share
    // the same rooted deformation as their leaves, including at the tip.
    internal void GiantKelp(Vector3 root,Vector3 direction,float height,Color color,Color edge){
        if(height<3)return;
        int first=p.Count;
        float phase=root.x*.34f+root.z*.08f;
        int n=CeilToInt(height/1.53f);
        var nodes=new Vector3[n+1];var sizes=new float[n+1];
        for(int k=0;k<=n;k++){
            float t=k/(float)n;
            float bend=t*(.61f*Sin(11*t+phase)+1.73f);
            nodes[k]=root+Vector3.up*(height*t)+direction*bend+Rad(phase)*(.69f*t*Cos(13*t+phase));
            sizes[k]=.101f-.056f*t;
            if(k==0)continue;
            growth?.Add(nodes[k-1]+bedOffset,nodes[k]+bedOffset,sizes[k]);
            if(t<.15f)continue;
            var d=Rad(phase+k*2.4f);
            float h=(2.68f+.73f*Sin(k*3.45f+phase))*(.66f+.43f*t);
            Blade(nodes[k],d,h,.11f*h,Color.Lerp(color,edge,t*.75f),.73f);
            if(k%3==0 || k==n){
                Oval(nodes[k],new Vector3(.205f,.31f,.205f),edge,3,6,4);
                Blade(nodes[k],-d,h*.87f,.087f*h,edge,.55f);
            }
        }
        Sweep(nodes,sizes,color*.84f,5,3);
        Aquatic(first,root,3);
    }

    // The stipe and paired pinnae share positions and bend weights at the
    // fork. Type 3 already carries both current motion and swimmer contact.
    internal void FeatherKelp(Vector3 root,Vector3 d,float height,Color tint,Color tip,bool reed){
        Vector3 side=Vector3.Cross(Vector3.up,d);
        float phase=.31f*root.x+.49f*root.z;
        Vector3 Mid(float t)=>root+height*t*(Vector3.up+d*(.19f*t+.084f*Sin(6*t+phase))
            +side*(.069f*Cos(8*t+phase)));
        int first=p.Count;
        int LeafVertex(Vector3 pos,Vector3 n,float t,float shade)=>
            Point(pos,n,Color.Lerp(tint,tip,t)*(.58f+.49f*t)*shade,3);
        const int steps=12;
        // A thickened, folded stem reads edge-on from either direction.
        for(int k=0;k<=steps;k++){
            float t=k/(float)steps,w=height*Lerp(.013f,.002f,t);
            var mid=Mid(t);
            for(int j=0;j<4;j++){
                var n=j==0?side:j==1?d:j==2?-side:-d;
                int a=LeafVertex(mid+n*w,n,t,1);
                if(k==0)continue;
                int b=a+(j==3?-3:1);
                Face(a-4,b-4,b,false);Face(a-4,b,a,false);
            }
        }
        for(int k=2;k<=steps;k++){
            float t=k/(float)steps;
            var mid=Mid(t);
            float sign=k%2==0?1:-1;
            var ray=(side*sign+d*(.47f*Sin(k+phase))).normalized;
            var across=Vector3.Cross(ray,Vector3.up);
            float size=height*(.31f-.13f*t+.024f*Cos(phase+k*7));
            var axis=ray*(reed?.48f:.86f)+Vector3.up*(reed?1.22f:.86f);
            var n=Vector3.Cross(across,axis).normalized;
            for(int j=0;j<=5;j++){
                float f=j*.2f;
                float span=size*(reed?.086f:.16f)*(.035f+Sin(PI*f))*(1+.14f*Cos(16*f+phase));
                var center=mid+size*(axis*f+Vector3.up*(.33f*Sin(f*PI))+across*(.22f*f*Sin(6*f+phase+k*.54f)));
                float roll=f*1.47f*Cos(k*5.1f+phase);
                var width=across*Cos(roll)+n*Sin(roll);
                for(int v=-1;v<=1;v++){
                    var pos=center+span*(width*v+n*(v==0?.31f:0));
                    int a=LeafVertex(pos,(n+width*(v*.42f)).normalized,t,v==0?1.09f:.88f);
                    if(j==0 || v==-1)continue;
                    Face(a-4,a-3,a,false);Face(a-4,a,a-1,false);
                }
            }
        }
        Aquatic(first,root,3);
        for(int j=0;j<4;j++)
            growth?.Add(Mid(j*.25f)+bedOffset,Mid((j+1)*.25f)+bedOffset,height*.043f);
    }
}
