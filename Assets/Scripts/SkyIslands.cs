using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The outer ridge, high terraces, aqueduct and gate are world geometry.
// Only the architecture contributes to collision. Delicate ornaments are visual.
public sealed class SkyIslands {
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color> colors=new List<Color>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> indices=new List<int>();
    readonly Material mat=new Material(Resources.Load<Shader>("SkyIslands"));
    readonly Material water=new Material(Resources.Load<Shader>("SkyRivers"));
    readonly List<Transform> roots=new List<Transform>();
    readonly Color slate=new Color(.26f,.38f,.46f),jade=new Color(.28f,.64f,.46f),
        stone=new Color(.66f,.72f,.65f),gold=new Color(.94f,.72f,.35f),ice=new Color(.48f,.93f,.89f);
    static Vector3 Up=>Vector3.up;
    static Vector3 Circle(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,float kind=0){
        if(Vector3.Cross(b-a,c-a).sqrMagnitude<.0000001f)return;
        int first=points.Count;
        points.Add(a);points.Add(b);points.Add(c);
        for(int k=0;k<3;k++){colors.Add(tint);uv.Add(new Vector2(kind,0));indices.Add(first+k);}
    }
    void Band(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float kind=0){
        Tri(a,b,c,tint,kind);Tri(a,c,d,tint,kind);
    }
    void Spire(Vector3 a,Vector3 b,float bottom,float top,Color tint,int count=8,float kind=0){
        Vector3 axis=(b-a).normalized;
        Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.95f?Vector3.right:Up).normalized;
        Vector3 v=Vector3.Cross(axis,u);
        Vector3 Dir(float t)=>u*Mathf.Cos(t)+v*Mathf.Sin(t);
        for(int i=0;i<count;i++){
            var d=Dir(i*Mathf.PI*2/count);var e=Dir((i+1)*Mathf.PI*2/count);
            Band(a+bottom*d,a+bottom*e,b+top*e,b+top*d,tint,kind);
            Tri(a,a+bottom*e,a+bottom*d,tint,kind);
            Tri(b,b+top*d,b+top*e,tint,kind);
        }
    }
    // Fine inlays and foliage share a second batch without collision surfaces.
    const float Crystal=1,Peak=3,Marble=4,Brass=5,Moss=6,Basalt=7,Enamel=8,Leaf=9;
    const float Tau=Mathf.PI*2;
    static readonly Vector3 Back=Vector3.back;
    static Vector3 Dial(float a)=>new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
    static float Variation(float x)=>.5f+.5f*Mathf.Sin(x*21.171f+1.2f);
    readonly Color bronze=new Color(.62f,.34f,.143f),lapis=new Color(.072f,.25f,.29f);
    // Sweep a bevelled section between matching frames. Shared corners
    // prevent cracks on the inside of curves, even at shallow camera angles.
    void Sweep(Vector3 a,Vector3 b,Vector3 u,Vector3 v,Vector3 depth,Color c,float kind,int sides=6){
        Vector3 At(Vector3 axis,int k){
            float t=k*Tau/sides;
            return axis*Mathf.Cos(t)+depth*Mathf.Sin(t);
        }
        for(int j=0;j<sides;j++)
            Band(a+At(u,j),a+At(u,j+1),b+At(v,j+1),b+At(v,j),c,kind);
    }
    void Halo(Vector3 p,Vector3 x,Vector3 y,float radius,float width,Color tint,float kind,int n){
        if(n>=16)n+=n/2;
        Vector3 normal=Vector3.Cross(x,y).normalized*width;
        Vector3 Ray(int i)=>x*Mathf.Cos(i*Tau/n)+y*Mathf.Sin(i*Tau/n);
        for(int i=0;i<n;i++){
            var u=Ray(i);var v=Ray(i+1);
            Sweep(p+radius*u,p+radius*v,u*width,v*width,normal,tint,kind,8);
        }
    }
    void Gem(Vector3 p,float r,float lower,float upper,int sides){
        // Narrow girdle, long pavilion, short crown and an offset table.
        Vector3 Facet(int j,float h,float size,float turn=0)=>
            p+Up*h+Circle((j+turn)*Tau/sides)*size*r;
        for(int i=0;i<sides;i++){
            var a=Facet(i,-lower*.1f,.94f);var b=Facet(i+1,-lower*.1f,.94f);
            var c=Facet(i,upper*.11f,1);var d=Facet(i+1,upper*.11f,1);
            var f=Facet(i,upper*.48f,.68f,.5f);var g=Facet(i+1,upper*.48f,.68f,.5f);
            var tint=Color.Lerp(ice,jade,.38f*Variation(i));
            Tri(p-Up*lower,a,b,tint*.78f,Crystal);
            Band(a,c,d,b,tint,Crystal);
            Tri(c,f,d,ice,Crystal);Tri(d,f,g,tint,Crystal);
            Tri(f,p+Up*upper,g,tint,Crystal);
        }
    }
    static readonly Vector3 Axis=new Vector3(3,57,112);
    static bool Broken(int i)=>i==5||i==18||i==19||i==30;
    void Gate(bool trim){
        var center=Axis;
        for(int i=0;i<48;i++){
            float a=i*Tau/48;
            var v=Dial(a);var w=Dial(a+Tau/48);
            var mid=Dial(a+Tau/96);
            var side=Vector3.Cross(Vector3.forward,v);
            var p=center+v*43;
            void Rail(float r,float z,float width,float depth,Color c,float kind,int sides=6){
                var origin=center+Back*z;
                Sweep(origin+r*v,origin+r*w,v*width,w*width,Back*depth,c,kind,sides);
            }
            if(!trim){
                if(!Broken(i)){
                    Rail(43,0,2.33f,2.33f,Color.Lerp(stone,slate,.11f+.29f*Variation(i)),Marble,12);
                    if(Broken((i+1)%48)||Broken((i+47)%48)){
                        var end=Broken((i+1)%48)?w:v;
                        var endPoint=center+end*43;
                        Spire(endPoint-side*.14f,endPoint+side*.14f,2.35f,2.35f,bronze,12,Brass);
                    }
                }
                Rail(38,0,.37f,.45f,gold,Brass);
                if(i%4==0){
                    Spire(p-v*5,p+v*4,1.46f,2.24f,lapis,8,Enamel);
                    Spire(p+v*4,p+v*(i%12==0?15:8),2.18f,.043f,gold,8,Brass);
                    Spire(p+Back*2,p+Back*4,1.56f,.05f,ice,8,Crystal);
                }
                continue;
            }
            if(!Broken(i)){
                // Recessed blue band between two gold mouldings on both faces.
                foreach(int face in new[]{-1,1}){
                    Rail(43,2.26f*face,.74f,.16f,lapis,Enamel);
                    Rail(43,2.425f*face,.074f,.059f,ice,Crystal,4);
                    for(int k=-1;k<=1;k+=2)Rail(43+k*.83f,2.11f*face,.134f,.19f,gold,Brass);
                    var boss=center+mid*43+face*2.42f*Back;
                    Spire(boss-Back*.08f,boss+Back*.08f,.46f,.46f,gold,4,Brass);
                }
                if(i%4!=0)Spire(p-side*.082f,p+side*.082f,2.41f,2.41f,bronze,12,Brass);
            }
            Rail(37.48f,0,.07f,.103f,ice,Crystal,4);
            if(i%4!=0&&!Broken(i)){
                // Curved tracery bridges the two tracks along the inner rim.
                for(int k=-1;k<=1;k+=2){
                    var root=center+mid*38;
                    Vector3 At(float t)=>root+mid*t*2.98f+Vector3.Cross(Back,mid)*(k*1.12f*t*t);
                    for(int j=0;j<3;j++)Sweep(At(j/3f),At((j+1)/3f),side*.115f,side*.115f,Back*.13f,gold,Brass,4);
                }
            }
            if(i%4!=0)continue;
            Halo(p+Back*2.36f,side,v,1.82f,.19f,gold,Brass,16);
            Halo(p-Back*2.31f,side,v,1.82f,.19f,gold,Brass,16);
            Spire(p+v*3.63f,p+v*4.11f,2.34f,2.31f,bronze,8,Brass);
            for(int k=-1;k<=1;k+=2){
                var root=p+k*side*1.55f;
                Spire(root+v*2.7f,root+v*5.51f+k*side*1.12f,.46f,.045f,stone,5,Marble);
            }
        }
        if(!trim){
            Gem(center,4.3f,12,10,10);
            return;
        }
        // Tilted orrery around the heart. Keep the open annulus flyable.
        Vector3 major=new Vector3(.91f,.41f,0).normalized;
        Vector3 minor=Vector3.Cross(major,Back);
        Halo(center,major,(minor*.52f+Back*.85f).normalized,8.24f,.117f,gold,Brass,56);
        Halo(center,major,(minor*.52f+Back*.85f).normalized,8.68f,.048f,ice,Crystal,56);
        Halo(center,Vector3.right,Up,14.3f,.095f,gold,Brass,80);
        for(int k=0;k<12;k++){
            var radial=Dial(k*Tau/12);
            var p=center+radial*14.3f;
            float r=k%3==0?1.05f:.46f;
            Spire(p-radial*r,p+radial*r,.59f*r,.012f,gold,5,Brass);
            Spire(p-radial*r,p-radial*r*2,.59f*r,.015f,ice,5,Crystal);
        }
        Halo(center,Vector3.right,Vector3.forward,4.31f,.122f,gold,Brass,10);
    }

    void Beacon(Vector3 foot,float r,float h,bool trim){
        void Course(float baseY,float high,float a,float b,Color tint,float kind)=>
            Spire(foot+Up*baseY,foot+Up*high,a*r,b*r,tint,10,kind);
        if(!trim){
            Course(-.018f,.036f*r,.155f,.139f,slate,Basalt);
            Course(.036f*r,.082f*r,.135f,.103f,stone,Marble);
            Course(.082f*r,h-.045f*r,.103f,.071f,stone,Marble);
            Course(h-.045f*r,h,.072f,.108f,lapis,Enamel);
            Course(h,h+r*.039f,.111f,.085f,gold,Brass);
            Gem(foot+Up*(h+r*.084f),r*.071f,r*.053f,r*.31f,7);
            return;
        }
        Course(.036f*r,.046f*r,.144f,.144f,gold,Brass);
        Course(.086f*r,.103f*r,.107f,.107f,lapis,Enamel);
        Course(h-.064f*r,h-.049f*r,.077f,.077f,gold,Brass);
        Course(h+.009f*r,h+.018f*r,.109f,.107f,lapis,Enamel);
        Halo(foot+Up*.025f,Vector3.right,Vector3.forward,r*.18f,.062f,gold,Brass,20);
        for(int j=0;j<5;j++){
            var dir=Circle(j*Tau/5+Mathf.PI*.5f);
            var normal=Vector3.Cross(dir,Up);
            var bottom=foot+dir*r*.099f+Up*r*.099f;
            var cap=foot+dir*r*.07f+Up*(h-.051f*r);
            Sweep(bottom,cap,normal*r*.013f,normal*r*.006f,dir*r*.006f,lapis,Enamel,4);
            var toe=foot+dir*r*.095f+Up*h;
            var joint=toe+(dir*.019f+Up*.075f)*r;
            var tip=toe+(Up*.161f-dir*.026f)*r;
            Sweep(toe,joint,normal*r*.027f,normal*r*.018f,dir*r*.013f,bronze,Brass,4);
            Sweep(joint,tip,normal*r*.018f,normal*r*.001f,dir*r*.007f,gold,Brass,4);
        }
        if(h>r){
            for(int k=1;k<4;k++){
                float u=k*.235f,w=.109f-u*.034f;
                Course(h*u,h*u+.024f*r,w,w,bronze,Brass);
                Course(h*u+.006f*r,h*u+.013f*r,w+.002f,w+.002f,gold,Brass);
            }
        }
    }

    void Ivy(Vector3 p,Vector3 outwards,float length,float seed){
        int start=points.Count;
        var across=Vector3.Cross(Up,outwards);
        Vector3 At(float t)=>p+outwards*(.17f+.14f*Mathf.Sin(t*5+seed))+
            across*(.22f*Mathf.Sin(t*7+seed))-Up*(t*length);
        for(int k=0;k<9;k++){
            var a=At(k/9f);var b=At((k+1)/9f);
            Band(a-across*.037f,b-across*.037f,b+across*.037f,a+across*.037f,lapis,Leaf);
            var wing=across*(k%2==0?1:-1);
            var tip=a+wing*(.21f+.38f*Variation(k+seed))+outwards*.16f-Up*.44f;
            var mid=(a+tip)*.5f;
            var tint=Color.Lerp(jade,gold,.44f*Variation(k*4+seed));
            var rib=mid+outwards*.064f;
            Band(a,mid+Up*.18f,rib,mid-Up*.13f,tint*.73f,Leaf);
            Band(tip,mid-Up*.13f,rib,mid+Up*.18f,tint,Leaf);
        }
        BindFoliage(start,p.y,-length);
    }

    void BindFoliage(int start,float root,float height){
        for(int i=start;i<points.Count;i++){
            float t=Mathf.Clamp01((points[i].y-root)/height);
            uv[i]=new Vector2(uv[i].x,t*t);
        }
    }
    void Fern(Vector3 p,float size,float seed){
        int start=points.Count;
        for(int k=0;k<8;k++){
            var d=Circle(k*2.4f+seed);
            var side=Vector3.Cross(d,Up)*size*.17f;
            var tip=p+size*(d*(.43f+.54f*Variation(k))+Up*(.33f+.58f*Variation(seed+k)));
            var mid=(p+tip)*.5f+Up*size*.21f;
            var tint=Color.Lerp(jade,new Color(.71f,.83f,.31f),.24f+.6f*Variation(k+seed));
            var spine=mid+Up*(size*.058f);
            Band(p,mid-side,spine,mid+side,tint*.71f,Leaf);
            Band(tip,mid+side,spine,mid-side,tint,Leaf);
        }
        if(Variation(seed)>.72f){
            var top=p+Up*size;
            Spire(p,top,.025f,.015f,lapis,3,Leaf);
            Gem(top,.114f,.21f,.28f,5);
        }
        BindFoliage(start,p.y,size*.9f);
    }
    // Three folds per petal keep a lit edge in the side view. Bind each
    // blossom to one stem, leaving the stone ring and landing pad clear.
    void Blossom(Vector3 root,Color hue,float seed,int petals){
        float height=.32f+.53f*Variation(seed);
        float size=.096f+.126f*Variation(seed+17);
        Vector3 lean=Circle(seed)*height*.27f;
        var mid=root+Up*(height*.55f)+lean*.21f;
        var heart=root+Up*height+lean;
        int start=points.Count;
        Spire(root,mid,.022f,.015f,jade*.65f,4,Leaf);
        Spire(mid,heart,.015f,.01f,jade,4,Leaf);
        for(int k=0;k<3;k++){
            var n=Circle(seed+k*2.4f);
            var c=Vector3.Lerp(root,mid,.21f+k*.33f);
            var tip=c+(n+Up*(.35f+.27f*k))*(height*.53f);
            var flank=Vector3.Cross(n,Up)*height*.113f;
            var rib=(tip+c)*.5f+Up*.067f;
            Tri(c,rib+flank,tip,jade*.85f,Leaf);
            Tri(c,tip,rib-flank,Color.Lerp(jade,gold,.23f),Leaf);
        }
        var axis=(Up+Circle(seed+.81f)*.72f).normalized;
        var x=Vector3.Cross(axis,Up).normalized;
        var y=Vector3.Cross(axis,x);
        for(int k=0;k<petals;k++){
            float a=k*Tau/petals;
            var dir=(x*Mathf.Cos(a)+y*Mathf.Sin(a))*size;
            var side=Vector3.Cross(axis,dir)*(2.02f/petals);
            var tip=heart+dir*(.91f+.15f*Variation(seed+k))+axis*size*.33f;
            var fold=heart+dir*.55f+axis*size*.13f;
            var rim=Color.Lerp(hue,Color.white,.31f+.25f*Variation(seed-k));
            Band(heart,fold-side,tip-side*.44f,tip,hue,10);
            Band(heart,tip,tip+side*.44f,fold+side,rim,10);
        }
        Spire(heart-axis*.018f,heart+axis*(size*.27f),size*.32f,size*.19f,gold,6,10);
        BindFoliage(start,root.y,height*.79f);
    }
    static Vector3 Base(int i,float seed)=>Circle(i*2.4f+seed)*(.27f+.066f*i);
    static float Height(int i)=>i==0?1.54f:.31f+.047f*i;
    void FlowerBeds(int index,float r,float seed){
        var hue=Accent(index);
        int petals=4+(index-HighGardens)%4;
        for(int j=0;j<6;j++){
            var foot=Base(j,seed)*r;
            // Inset enamel lozenges follow the tapered decagon's apothem.
            for(int k=0;k<10;k++){
                var dir=Circle(k*Tau/10);
                var side=Vector3.Cross(dir,Up)*r*.015f;
                Vector3 Face(float h){
                    float t=Mathf.InverseLerp(.082f,Height(j)-.045f,h);
                    float a=r*Mathf.Lerp(.103f,.071f,t)*Mathf.Cos(Mathf.PI/10);
                    return foot+dir*(a+.012f)+Up*r*h;
                }
                var p=Face(.121f);
                var tip=Face(.2f+.039f*Variation(seed+k));
                var shoulder=Face(.161f);
                Band(p,shoulder+side,tip,shoulder-side,hue,10);
            }
            for(int k=0;k<4;k++){
                float phase=seed+1.58f*k+.43f*j;
                Vector3 bed=foot+Circle(phase)*r*.222f;
                if(bed.magnitude>r*.66f || bed.z<-.51f*r && Mathf.Abs(bed.x)<.42f*r)continue;
                Fern(bed,.56f+.36f*Variation(phase),phase);
                for(int n=0;n<6;n++){
                    var root=bed+Circle(2.4f*n+phase)*(.33f+.073f*n);
                    if(root.sqrMagnitude<2.25f)continue;
                    Blossom(root,Color.Lerp(hue,Color.white,.28f*Variation(phase+n)),phase+n*3.1f,petals);
                }
            }
        }
    }
    static bool Paved(int j,float seed)=>Mathf.Sin(j*Tau/44)>=-.94f && Variation(j+seed)>=.12f;
    void Garden(Vector3 center,float r,float seed,bool trim){
        const int n=52;
        Vector3 At(int j,float size,float h){
            float a=(j%n)*(Tau/n);
            float wave=.075f*Mathf.Sin(a*4+seed)+.062f*Mathf.Sin(9*a-seed)+.041f*Mathf.Cos(15*a+seed);
            return center+Circle(a)*((1+wave)*size*r)+Up*(h*r);
        }
        for(int j=0;j<n;j++){
            var a=At(j,1,0);var b=At(j+1,1,0);
            var radial=(a-center).normalized;
            if(trim){
                if(radial.z<-.88f)continue;
                float t=j+seed;
                if(Variation(t*2)>.41f)Ivy(a,radial,r*(.15f+.34f*Variation(t)),t);
                for(int k=0;k<3;k++)
                    Fern(Vector3.Lerp(center,Vector3.Lerp(a,b,Variation(t+k)),.79f+.205f*Variation(t+6*k)),.34f+1.03f*Variation(k-t),4*t+k);
                continue;
            }
            var c=At(j,.94f,-.13f);var d=At(j+1,.94f,-.13f);
            var e=At(j,.72f,-.47f+.112f*Mathf.Cos(j*1.56f));var f=At(j+1,.72f,-.47f+.112f*Mathf.Cos((j+1)%n*1.56f));
            Tri(center,b,a,jade,Moss);
            Band(a,b,d,c,jade*.81f,Moss);
            Band(c,d,f,e,slate*(.73f+.44f*Variation(j)),Basalt);
            Tri(e,f,center-Up*r*1.31f,slate*.74f,Basalt);
            if(j%3==0)Spire(e-Up*r*(.22f+.37f*Variation(j)),e+Up*r*.12f,.04f,r*.113f,slate*.82f,6,Basalt);
            if(j%2==0&&radial.z>-.88f){
                var toe=At(j,.94f,-.075f);
                Spire(toe,toe+Up*r*(.077f+.067f*Variation(j+seed)),r*.088f,r*.059f,slate,6,Basalt);
            }
        }
        for(int i=0;i<6;i++){
            var foot=center+Base(i,seed)*r;
            float h=r*Height(i);
            Beacon(foot,r,h,trim);
        }
        if(!trim)return;
        // Inlaid stone path interrupted at the spring on the south rim.
        for(int j=0;j<44;j++){
            float u=j*Tau/44,v=u+.136f;
            if(!Paved(j,seed))continue;
            var p=center+Up*.033f;
            Band(p+Circle(u)*r*.713f,p+Circle(v)*r*.713f,p+Circle(v)*r*.803f,p+Circle(u)*r*.803f,
                Color.Lerp(stone,slate,.19f+.53f*Variation(j)),Marble);
        }
    }

    const int steps=64,lanes=20,stride=lanes+1;
    // Share the generated river vertices between rendering, the two
    // travellers' footsteps and the sound of the falling water. No extra
    // colliders: even a shallow sheet must remain walkable.
    readonly Vector3[][] rivers=new Vector3[Radii.Length][];
    static float Column(Vector3[] river,int row,float x){
        float left=river[row].x;
        return lanes*(x-left)/(river[row+lanes].x-left);
    }
    static bool Covers(Vector3 p,Vector3 a,Vector3 b,Vector3 c,int column,int row,bool second){
        var u=b-a;var v=c-a;var q=p-a;
        float det=u.x*v.z-u.z*v.x;
        if(Mathf.Abs(det)<.000001f)return false;
        float s=(q.x*v.z-q.z*v.x)/det,t=(u.x*q.z-u.z*q.x)/det;
        if(s<-.0001f || t<-.0001f || s+t>1.0001f || u.y*s+v.y*t<=q.y)return false;
        // The shader feathers the spring mouth and both banks. Use the
        // middle of the fade so ripples do not retrigger on animated foam.
        float x=(column+s+(second?0:t))/lanes,y=(row+t+(second?s:0))/steps;
        return Mathf.Min(x,1-x)>=.065f && y>=.0305f;
    }
    bool InStream(int i,Vector3 p){
        if(p.y>=.0921f || p.y<-.36f || p.z>-.49f*Radii[i] || Mathf.Abs(p.x)>.45f*Radii[i])return false;
        var river=rivers[i];
        float x=Column(river,0,p.x);
        for(int k=0;k<steps;k++){
            int a=k*stride;
            if(river[a].y<=p.y)break;
            float next=Column(river,a+stride,p.x);
            int first=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(x,next)));
            int last=Mathf.Min(lanes-1,Mathf.FloorToInt(Mathf.Max(x,next)));
            for(int j=first;j<=last;j++){
                int n=a+j;
                if(Covers(p,river[n],river[n+1],river[n+stride+1],j,k,false) ||
                   Covers(p,river[n],river[n+stride+1],river[n+stride],j,k,true))return true;
            }
            x=next;
        }
        return false;
    }
    internal Vector3 WaterPoint(int i,Vector3 at,bool spring){
        var p=Center(i,at);
        var river=rivers[i];
        // Keep the source on the lip when above the falls. Below the lip,
        // follow the same quadratic drop as the curtain.
        float height=Mathf.Min(Ledges[i].y+58,122);
        float fall=Mathf.Sqrt(Mathf.Clamp01((p.y+.092f-at.y)/height));
        float row=(spring?.08f:.18f+.82f*fall)*steps;
        int k=Mathf.Min(steps-1,(int)row);
        Vector3 Sample(int n){
            float x=Mathf.Clamp(Column(river,n,at.x-p.x),1,lanes-1);
            int j=(int)x;
            return Vector3.Lerp(river[n+j],river[n+j+1],x-j);
        }
        return p+Vector3.Lerp(Sample(k*stride),Sample((k+1)*stride),row-k);
    }
    // The flat spring and the inlaid ring are overlay meshes. Keep their
    // gaps, but never override solid pillars that protrude above the water.
    internal IslandSound.Fx Footing(int i,RaycastHit hit){
        if(i<0)return IslandSound.Fx.Rock;
        var d=hit.point-Center(i,hit.point);
        float x=d.x/Radii[i],z=d.z/Radii[i],seed=i*2.14f;
        if(InStream(i,d))return IslandSound.Fx.Ripple;
        if(Mathf.Abs(hit.textureCoord.x-Moss)>.1f)return IslandSound.Fx.Rock;
        float radiusSq=x*x+z*z;
        if(radiusSq>=.711f*.711f && radiusSq<=.803f*.803f){
            float a=Mathf.Repeat(Mathf.Atan2(z,x),Tau);
            int j=Mathf.FloorToInt(a*44/Tau);
            if(a-j*Tau/44<.136f && Paved(j,seed))return IslandSound.Fx.Rock;
        }
        return IslandSound.Fx.Grass;
    }

    void Rivers(Vector3 p,int island){
        // Joined spring, lip and spreading curtains. UVs follow the water
        // rather than the world axes, preserving flow around the bend.
        float r=Radii[island],seed=island*2.14f,altitude=Ledges[island].y;
        var river=rivers[island]=new Vector3[(steps+1)*stride];
        Vector3 At(float x,float t){
            float u=2*x-1;
            float fall=Mathf.Clamp01((t-.18f)/.82f);
            float path=.56f+.84f*(1-Mathf.Exp(-5*t));
            float width=.33f+.06f*Mathf.Sin(seed+t*12)+.14f*fall;
            float warp=.033f*Mathf.Sin(x*15+seed)+.019f*Mathf.Sin(x*29+t*7)+.19f*Mathf.Sin(6*t+seed)*fall;
            float depth=Mathf.Min(altitude+58,122)*fall*fall;
            return new Vector3(r*(width*u+.068f*Mathf.Sin(t*8+seed)*fall),.092f-depth,
                -r*(path+warp*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.3f,t))-.055f*u*u));
        }
        for(int k=0;k<=steps;k++)for(int j=0;j<=lanes;j++)
            river[k*stride+j]=At(j/(float)lanes,k/(float)steps);
        Vector2 UV(int n)=>new Vector2(n%stride/(float)lanes,n/stride/(float)steps);
        void Face(int a,int b,int c){
            int start=uv.Count;
            Tri(p+river[a],p+river[b],p+river[c],ice);
            if(start==uv.Count)return;
            uv[start]=UV(a);uv[start+1]=UV(b);uv[start+2]=UV(c);
        }
        for(int k=0;k<steps;k++)for(int j=0;j<lanes;j++){
            int n=k*stride+j;
            Face(n,n+1,n+stride+1);
            Face(n,n+stride+1,n+stride);
        }
    }
    void Aqueduct(){
        var start=new Vector3(-54,26,-49);
        var along=new Vector3(-.71f,0,-.704f).normalized;
        for(int i=0;i<=6;i++){
            Vector3 p=start+along*(15*i);
            Spire(p-Up*44,p,2.07f,1.47f,slate,10,Basalt);
            Spire(p-Up*12,p-Up*11,2.03f,1.98f,lapis,10,Enamel);
            Spire(p-Up*11,p-Up*10.72f,1.98f,1.91f,gold,10,Brass);
            Spire(p-Up*2.7f,p-Up*1.34f,1.45f,2.6f,bronze,10,Brass);
            Spire(p-Up*1.34f,p,2.46f,2.56f,stone,10,Marble);
            if(i==6||i==3)continue;
            Spire(p,p+along*15,1.56f,1.56f,stone,8,Marble);
            Vector3 Arch(float u)=>p+along*(7.5f+7.5f*Mathf.Cos(u))+Up*(9*Mathf.Sin(u)-10);
            for(int j=0;j<17;j++){
                bool key=j==8;
                float size=key?1.31f:.91f;
                Spire(Arch(j*Mathf.PI/17),Arch((j+1)*Mathf.PI/17),size,size,
                    key?gold:Color.Lerp(stone,slate,Variation(j)*.41f),8,key?Brass:Marble);
            }
        }
    }
    // Wrap two independent ridgelines around the navigation space. Each
    // samples a circle in noise space, so the last strip joins the first.
    void Ridge(int layer){
        const int segments=840,rows=9;
        var grid=new Vector3[segments,rows+1];
        for(int i=0;i<segments;i++){
            var dir=Circle(i*Tau/segments);
            float Noise(float f)=>Mathf.PerlinNoise(38+layer*7+dir.x*f,51+layer*19+dir.z*f);
            float mass=Mathf.Clamp01(.54f*Noise(3)+.9f*Noise(8)+.33f*Noise(23)-.47f);
            float ridge=.77f*Mathf.Pow(mass,1.23f)+.19f*Noise(32)+.058f*Noise(79)+.021f*Noise(146);
            float height=layer==0?-6+211*ridge:55+286*ridge;
            float radius=(layer==0?552:745)*IslandRelief.Reach+90*Noise(5)-46*Noise(27);
            for(int j=0;j<=rows;j++){
                float t=j/(float)rows;
                float drift=(1-t)*(.027f*Noise(11)+.013f*Mathf.Sin(i*.21f));
                float r=radius-(1-t)*(91+51*Noise(15+j*.29f));
                float y=Mathf.Lerp(-135,height,t)+Mathf.Sin(Mathf.PI*t)*47*(Noise(32+j*.41f)-.5f);
                grid[i,j]=Circle(i*Tau/segments+drift)*r+Up*y;
            }
        }
        var tint=layer==0?slate:stone;
        for(int i=0;i<segments;i++)for(int j=0;j<rows;j++){
            int next=(i+1)%segments;
            Band(grid[i,j],grid[next,j],grid[next,j+1],grid[i,j+1],tint,Peak);
        }
    }
    Transform Flush(string name,bool solid,Material surface=null,Transform parent=null){
        var mesh=new Mesh{name=name,indexFormat=points.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        if(!solid){
            // Include the wind, contact displacement and spray at the lip.
            var bounds=mesh.bounds;bounds.Expand(1.4f);mesh.bounds=bounds;
        }
        var obj=new GameObject(name);
        if(parent)obj.transform.SetParent(parent,false);
        else roots.Add(obj.transform);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=surface?surface:mat;
        renderer.shadowCastingMode=solid?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        if(solid){
            obj.layer=IslandContact.Layer;
            obj.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        points.Clear();colors.Clear();uv.Clear();indices.Clear();
        return obj.transform;
    }
    internal const int HighGardens=7;
    internal static readonly float[] Radii={16,21,13,17,25,14,19,22,18,25,20,23,21,26};
    internal static readonly Vector3[] Ledges=Gardens();
    static Vector3[] Gardens(){
        // Raise the low keels clear of the new wooded ridges. Upper gardens
        // sit beside each harp's flight line, leaving the hoop unobstructed.
        var ledges=new Vector3[Radii.Length];
        ledges[0]=new Vector3(-54,63,100);ledges[1]=new Vector3(59,77,117);
        ledges[2]=new Vector3(-82,62,-35);ledges[3]=new Vector3(115,73,-3);
        ledges[4]=new Vector3(-61,79,220);ledges[5]=new Vector3(43,72,-139);
        ledges[6]=new Vector3(225,65,32);
        for(int i=HighGardens;i<ledges.Length;i++){
            int gate=CloudFlight.UpperStart+i-HighGardens;
            var side=Vector3.Cross(Up,CloudFlight.Normal(gate)).normalized;
            ledges[i]=CloudFlight.Harps[gate]+side*(Radii[i]+23)-Up*21;
        }
        return ledges;
    }
    // Only the upper circuit repeats. The gate, aqueduct and low ledges
    // are fixed landmarks in the valley, even when seen from the clouds.
    readonly Transform[] upper=new Transform[Ledges.Length-HighGardens];
    static readonly string[] names={"晨露庭","金穗庭","碧波庭","晚霞庭","星砂庭","紫藤庭","月白庭"};
    static readonly int[] colorsOfDay={0x83efe1,0xffc453,0x65bff9,0xff8967,0xffdf91,0xc88bea,0xc8edff};
    internal static string Name(int i)=>names[i-HighGardens];
    internal static Color Accent(int i)=>ForestMesh.C(colorsOfDay[i-HighGardens]);
    internal bool Ring(Vector3 p,float clock){
        int i=Nearby(p);
        if(i<0)return false;
        var q=p-Center(i,p);
        mat.SetVector("_GardenChime",new Vector4(q.x,i,q.z,clock));
        return true;
    }
    internal static Vector3 Center(int i,Vector3 p)=>i<HighGardens?Ledges[i]:CloudFlight.Nearest(Ledges[i],p);
    internal static int Nearby(Vector3 p,float extra=0){
        if(p.y<260)return -1;
        for(int i=HighGardens;i<Ledges.Length;i++){
            var d=p-Center(i,p);
            float radius=Radii[i]*1.18f+extra;
            if(d.y>=-1 && d.y<=4+extra && d.x*d.x+d.z*d.z<=radius*radius)return i;
        }
        return -1;
    }
    internal void Follow(Vector3 p){
        bool moved=false;
        for(int i=HighGardens;i<Ledges.Length;i++){
            var root=upper[i-HighGardens];
            var center=Center(i,p);
            // No distant high-detail flowers or water beneath the deck.
            // Include the longest veil of spray in the conservative bound.
            var gap=p-center;
            gap.y=Mathf.Max(0,Mathf.Abs(gap.y)-123);
            bool visible=gap.sqrMagnitude<391*391;
            if(visible && root.position!=center){root.position=center;moved=true;}
            if(root.gameObject.activeSelf!=visible){root.gameObject.SetActive(visible);moved=true;}
        }
        if(moved)Physics.SyncTransforms();
    }
    public SkyIslands(){
        var ledges=Ledges;
        var radii=Radii;
        Gate(false);Aqueduct();
        for(int i=0;i<HighGardens;i++)Garden(ledges[i],radii[i],i*2.14f,false);
        Flush("The sky gate and hanging gardens",true);
        Gate(true);
        // Let the camera cull each ledge independently. The solid hull is unchanged.
        Flush("Gate tracery",false);
        for(int i=0;i<HighGardens;i++){
            Garden(ledges[i],radii[i],i*2.14f,true);
            Flush("Garden tracery and ivy "+i,false);
        }
        for(int i=0;i<HighGardens;i++)Rivers(ledges[i],i);
        Flush("Sky rivers",false,water);
        var block=new MaterialPropertyBlock();
        var pillars=new Vector4[6];
        for(int i=HighGardens;i<ledges.Length;i++){
            float r=radii[i],seed=i*2.14f;
            Garden(Vector3.zero,r,seed,false);
            var root=Flush("Upper garden "+i,true);
            upper[i-HighGardens]=root;
            root.position=ledges[i];
            Garden(Vector3.zero,r,seed,true);
            FlowerBeds(i,r,seed);
            var leaves=Flush("Garden tracery and ivy "+i,false,null,root);
            for(int j=0;j<pillars.Length;j++){
                var foot=Base(j,seed)*r;
                pillars[j]=new Vector4(foot.x,foot.z,Height(j)*r,.155f*r);
            }
            block.SetVectorArray("_Pillars",pillars);
            block.SetColor("_BloomTint",Accent(i));
            block.SetFloat("_GardenID",i);
            root.GetComponent<Renderer>().SetPropertyBlock(block);
            leaves.GetComponent<Renderer>().SetPropertyBlock(block);
            Rivers(Vector3.zero,i);
            Flush("Sky river "+i,false,water,root);
        }
        Ridge(0);Ridge(1);
        Flush("Outer peaks",false);
        // No further mesh generation at runtime.
        points.TrimExcess();colors.TrimExcess();uv.TrimExcess();indices.TrimExcess();
    }
    internal void Dispose(){
        foreach(var root in roots)IslandResources.FreeMeshes(root,true);
        roots.Clear();
        IslandResources.Free(mat);IslandResources.Free(water);
    }
}
