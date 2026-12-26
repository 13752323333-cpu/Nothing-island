using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Small public gardens beyond the quays. The original landmarks keep the
// centre line. Each court faces back toward the swimmer, including the one
// on the far side of the tunnel. All coordinates are local to a water cell.
public sealed partial class DeepSea {
    // Canopy, arcade, broken span, west and east terraces, far spring.
    // Staggered deliberately across the contours, away from the dock aprons.
    static readonly (int x,int z,int yaw)[,] Gardens={
        {(-16,-33,0),(41,-43,-60),(-6,-58,15),(-53,16,0),(53,22,0),(42,56,0)},
        {(20,-41,0),(-35,-37,45),(11,-60,-15),(-50,19,0),(54,12,0),(-36,59,-45)},
        {(-21,-29,0),(22,-44,0),(-7,-58,15),(-50,19,30),(56,26,-15),(-33,57,0)},
        {(21,-32,0),(-37,-41,-30),(13,-59,-15),(-49,20,0),(52,18,30),(32,61,-30)},
        {(-15,-32,0),(22,-39,15),(-5,-57,0),(-53,25,0),(56,12,0),(33,60,15)},
        {(21,-47,0),(-22,-47,15),(-14,-66,0),(-56,5,0),(54,3,-15),(-40,57,-35)},
        {(-15,-34,0),(25,-38,15),(12,-59,0),(-50,15,0),(56,20,30),(32,57,0)}
    };
    internal const int GardenCount=6;
    static readonly string[] Pavilions={"弦月亭","藏卷亭","合环亭","浮莲亭","暖芯亭","星轨亭","卷叶亭"};
    static readonly string[] CourtNames={"","三汐拱廊","回潮断桥","西礁残廊","东礁残廊","天井环廊"};
    // One through passage in each pavilion and broken arcade, three in
    // the intact one. The bell and the traversal checks use the same span.
    readonly (int site,Vector3 center)[] windows=new (int,Vector3)[GardenCount+2];
    int windowCount;
    // The outer school approaches on a long curve. Lift its guide path
    // before the roof instead of waiting for the first contact with a finial.
    Vector3 AboveGardens(Vector3 p){
        float floor=p.y;
        for(int i=0;i<windowCount;i++){
            var (site,mid)=windows[i];
            var d=p-mid;d.y=0;
            if(d.sqrMagnitude>18*18)continue;
            float radius=site==0?8:site==5?6:5.6f;
            float top=mid.y+(site==0?13.11f:site==5?6.64f:8.64f);
            floor=Max(floor,Lerp(top,p.y,S(radius,radius+9,d.magnitude)));
        }
        p.y=Min(floor,-3);
        return p;
    }
    string GardenReply(Vector3 player){
        // These are wayfinding bells only. Never return a garden from
        // Nearby(), which also drives the rain ledger and the two echoes.
        for(int j=0;j<windowCount;j++){
            var (site,center)=windows[j];
            if((player+Y-Origin-center).sqrMagnitude>36)continue;
            if(site==ChartTarget)PinGarden(-1);
            string name=GardenName(site)+"    ·    ";
            string DistanceTo(string goal,Vector3 point)=>name+goal+"  "+RoundToInt(Vector3.Distance(player,point))+" m";
            if(!Story.Revealed)return DistanceTo(TideMoment.Titles[isle],Encounter);
            if((Progress&1)==0)return DistanceTo(Sites[isle],Ruin+Y*4);
            if((Progress&2)==0){
                bool far=(player-Passage(1)).sqrMagnitude<(player-Passage(0)).sqrMagnitude;
                return DistanceTo(Caves[isle]+"入口",Passage(far?1:0));
            }
            return name+"回响已齐    B 浮出水面";
        }
        return null;
    }
    Vector3 Garden(int i){
        var a=Gardens[isle,i];
        return new Vector3(a.x,0,a.z);
    }
    Vector3 GardenFront(int i){
        Vector3 q=Garden(i);
        var along=(Z*(i<2?-45:i==5?72:-5)-q).normalized;
        return Quaternion.Euler(0,Gardens[isle,i].yaw,0)*along;
    }
    // Keep both sides of every arch clear of kelp, including both exits.
    bool InGarden(Vector3 q,float extra=0){
        for(int i=0;i<GardenCount;i++){
            var v=Garden(i)-q;
            v.y=0;
            if(v.sqrMagnitude>Square(11+extra))continue;
            if(i==0 || i==5){
                if(v.sqrMagnitude<Square((i==0?6:4.6f)+extra))return true;
            }else{
                Vector3 front=GardenFront(i);
                if(Abs(Vector3.Dot(v,front))<3.6f+extra &&
                   Abs(Vector3.Dot(v,Vector3.Cross(Y,front)))<(i==1?10:7)+extra)return true;
            }
        }
        return false;
        float Square(float x)=>x*x;
    }
    Color Limestone=>Color.Lerp(stone,bone,.48f);
    Color Glaze=>Color.Lerp(tile,green,.47f);
    void SeaGardens(ForestMesh m,ForestMesh bed){
        windowCount=0;
        gardenBells.Clear();
        for(int i=0;i<GardenCount;i++){
            var q=Garden(i);
            var front=GardenFront(i);
            if(i==0 || i==5)Bower(m,bed,q,front,i==5);
            else Arcade(m,bed,q,front,i);
        }
    }

    // Plinths reach below the lowest corner of the actual triangulated
    // sand. A tall slope becomes a retaining wall, never a floating floor.
    Vector3 Plinth(ForestMesh m,ForestMesh bed,Vector3 q,float r,int sides){
        float low=100,high=-100;
        for(int j=0;j<=16;j++){
            var a=q+Rad(j*Tau/16)*(j==16?0:r);
            float h=bed.OnSand(a.x,a.z).y;
            high=Max(h,high);low=Min(h,low);
        }
        var top=q+Y*(high+.38f);
        bed.FootShade(q,r*1.37f);
        m.Tube(q+Y*(low-1.04f),top-Y*.26f,r+.19f,r,stone,sides,2);
        m.Tube(top-Y*.26f,top,r,r*.92f,Limestone,sides,2);
        m.SeaRing(top-Y*.29f,X,Z,r,.055f,SeaBronze,5,sides*2,4);
        if(r>3){
            for(float depth=1.35f;depth<high-low+.4f;depth+=1.2f){
                float width=r+.19f*depth/(high-low+1.16f);
                m.Tube(top-Y*(depth+.16f),top-Y*depth,width+.052f,width+.12f,Glaze,sides,2,false);
            }
            for(int j=0;j<12;j++){
                var d=Rad(j*Tau/12);
                var pos=q+d*(r+.24f);
                var foot=bed.OnSand(pos.x,pos.z);
                if(top.y-foot.y<.91f)continue;
                m.Tube(foot-Y*.57f,top+d*(r-.09f)-Y*.31f,.44f,.27f,Glaze,7,2);
                m.SeaCup(foot+Y*.59f+d*.13f,.67f,j,stone,Color.Lerp(bud,bone,.33f));
                bed.FootShade(foot,1);
            }
        }
        return top;
    }
    void FlutedPier(ForestMesh m,Vector3 foot,Vector3 cap,float r){
        float h=cap.y-foot.y;
        var baseTint=Color.Lerp(stone,Glaze,.29f);
        // The stepped shaft and capital remain one continuous solid.
        var levels=new[]{0,.26f*r,.67f*r,.85f*r,h-.95f*r,h-.67f*r,h-.29f*r,h};
        var radii=new[]{1.44f,1.44f,1.1f,.96f,.78f,1.13f,1.42f,1.42f};
        var nodes=new Vector3[levels.Length];
        for(int j=0;j<levels.Length;j++){
            nodes[j]=foot+Y*levels[j];
            radii[j]*=r;
        }
        m.Sweep(nodes,radii,baseTint,12,2,true,.063f);
        int collar=m.VertexCount;
        m.Tube(foot+Y*r*.73f,foot+Y*r,1.12f*r,1.08f*r,Limestone,10,2,false);
        m.Tube(cap-Y*r*1.38f,cap-Y*r*.94f,.93f*r,.93f*r,Glaze,10,2,false);
        for(int j=0;j<2;j++)
            m.SeaRing(cap-Y*r*(.94f+.44f*j),X,Z,.94f*r,.073f*r,SeaBronze,5,16,4);
        m.FlushInlay(collar);
    }
    // Cantilever the cord past both the capital and the lip of the bell.
    // The oculus bells face outwards and keep the ascent shaft clear.
    void PierChime(ForestMesh m,Vector3 cap,Vector3 outward,float pier,float drop,float r){
        int detail=m.VertexCount;
        var hook=cap+outward*(pier*1.42f+r*1.16f+.09f)-Y*(pier*.15f);
        var knee=cap+outward*(pier*.96f)-Y*(pier*1.17f);
        var elbow=hook-outward*r*.44f;
        m.Tube(cap-Y*pier*.15f,hook,.105f,.071f,SeaBronze,7,5);
        m.Tube(knee-outward*pier*.36f,elbow,.068f,.047f,SeaBronze,6,5);
        m.Oval(hook,new Vector3(.105f,.125f,.105f),Limestone,2,8,4);
        m.FlushInlay(detail);
        Chime(m,hook,drop,r);
    }
    // A porcellaneous bell with an inlaid waist, clapper and glowing pearl.
    void Chime(ForestMesh m,Vector3 hook,float drop,float r){
        int detail=m.VertexCount;
        var at=hook-Y*drop;
        m.Tube(hook,at,.038f,.034f,SeaBronze,5,5,false);
        m.Tube(at,at-Y*r*.67f,.34f*r,.76f*r,Glaze,7,2);
        m.Tube(at-Y*r*.67f,at-Y*r,.76f*r,1.07f*r,Limestone,7,Nacre);
        m.SeaRing(at-Y*r,X,Z,1.07f*r,.084f*r,SeaBronze,5,18,4);
        var pearl=at-Y*r*1.16f;
        guideLights.Add(pearl);
        gardenBells.Add(pearl);
        m.Oval(pearl,new Vector3(.47f,.72f,.47f)*r,light,17,9,5);
        m.FlushInlay(detail);
    }

    void Bower(ForestMesh m,ForestMesh bed,Vector3 q,Vector3 front,bool far){
        int n=far?6:isle==1||isle==4?8:6;
        float s=far?.76f:1;
        var o=Plinth(m,bed,q,s*5.05f,n*2);
        Opening(far?5:0,o+Y*(far?1.92f:2.32f));
        Vector3 across=Vector3.Cross(Y,front);
        Vector3 Ray(float u)=>front*Cos(u*Tau/n)+across*Sin(u*Tau/n);
        var crown=o+Y*(6.5f*s);
        float pitch=isle==4?3.4f:isle==6?2.86f:isle==3?1.58f:2.34f;
        float lift=isle==3?1.38f:isle==1?.36f:.84f;
        for(int j=0;j<n;j++){
            var d=Ray(j+.5f);
            var a=o+d*(3.98f*s);
            FlutedPier(m,a,crown+(a-o),.38f*s);
            // Gold and nacre sit only millimetres above the solid plinth.
            int detail=m.VertexCount;
            Vector3 Inlay(float k,float r)=>o+Ray(j+k)*s*r+Y*.017f;
            for(int flank=-1;flank<=1;flank+=2){
                Vector3 Point(int slice,int edge){
                    float t=slice/6f;
                    return Inlay(flank*(.006f+edge*(.012f+.34f*Sin(t*PI))),.42f+t*2.51f);
                }
                for(int u=0;u<6;u++){
                    var left=Point(u,1);var right=Point(u+1,1);
                    m.Quad(Point(u,0),left,right,Point(u+1,0),
                           Color.Lerp(Glaze,bud,(flank==1?.17f:.28f)+u*.071f),Nacre);
                    var edge=Vector3.Cross(right-left,Y).normalized*.026f*s;
                    m.Quad(left+edge+Y*.005f,right+edge+Y*.005f,right-edge+Y*.005f,left-edge+Y*.005f,SeaBronze,5);
                }
            }
            m.FlushInlay(detail);
            if(far){
                var p=crown+(a-o);
                if(j%2==0)ShellLamp(m,p+Y*.42f,.81f);
                else PierChime(m,p,d,.38f*s,.95f,.39f);
                var next=crown+Ray(j+1.5f)*(3.98f*s);
                Cable(m,p,next,-Y*.66f,.047f,SeaBronze,5,9);
                continue;
            }
            var beam=TileAt(j+.5f,.7f);
            m.Tube(crown+(a-o),beam,.32f*s,.49f*s,Limestone,8,2);
            Chime(m,TileAt(j+.5f,.92f),s*(1.43f+.31f*Cos(3*j)),.43f*s);
            if(j%2==0)ShellLamp(m,a-d*(.96f*s),.53f*s);
        }
        int medallion=m.VertexCount;
        m.SeaRing(o+Y*.016f,X,Z,3.14f*s,.045f*s,SeaBronze,5,48,4);
        m.SeaRing(o+Y*.016f,X,Z,.42f*s,.048f*s,SeaBronze,5,18,4);
        m.FlushInlay(medallion);
        m.SeaRing(crown,X,Z,3.98f*s,.27f*s,Glaze,2,n*4,7);
        if(far){
            // An oculus after the long vault, open all the way to daylight.
            m.SeaRing(crown+Y*.22f,X,Z,3.98f*s,.24f,Limestone,2,36,7);
            m.SeaRing(crown+Y*.39f,X,Z,4.07f*s,.072f,SeaBronze,5,36,5);
            return;
        }
        // Curved radial tiles, raised seams and a scalloped eave. The
        // underside is solid in both directions, like the open vault.
        Vector3 TileAt(float u,float t){
            float fold=.5f-.5f*Cos(u*Tau);
            float r=Lerp(.69f,5.12f+.64f*fold,t);
            float y=pitch*(1-t)*(1-t)+lift*fold*t*t*t+.14f;
            return crown+(Ray(u)*r+Y*y)*s;
        }
        for(int k=0;k<n*6;k++){
            float u=k/6f,v=(k+1)/6f;
            for(int j=0;j<5;j++){
                float a=j*.2f,b=a+.2f;
                Color color=Color.Lerp(Glaze,bud,(j==4?.27f:.08f)+.07f*Cos(k*1.72f));
                m.SailPanel(TileAt(u,a),TileAt(u,b),TileAt(v,b),TileAt(v,a),color,2);
            }
            m.Tube(TileAt(u,1),TileAt(v,1),.112f*s,.112f*s,Limestone,6,2,false);
            if(k%3!=0)continue;
            var ridge=new Vector3[6];var rr=new float[6];
            for(int j=0;j<6;j++){ridge[j]=TileAt(u,j*.2f);rr[j]=(k%6==0?.068f:.106f)*s;}
            m.Sweep(ridge,rr,SeaBronze,5,5);
        }
        var neck=crown+Y*((pitch+.12f)*s);
        m.Tube(neck-Y*.21f*s,neck+Y*.22f*s,.87f*s,.73f*s,Limestone,12,2);
        Chime(m,neck-Y*.16f*s,pitch*s+.31f*s,.73f*s);
        Finial(m,neck+Y*.22f,front,across);
    }
    void Finial(ForestMesh m,Vector3 foot,Vector3 front,Vector3 across){
        var pivot=foot+Y*1.45f;
        if(isle==0 || isle==2 || isle==5){
            // Crescent, intertwined rings, and a tilted celestial meridian.
            m.SeaRing(pivot,across,Y,1.43f,.115f,SeaBronze,5);
            var a=isle==0?pivot+across*.36f:isle==2?pivot+across*.76f:pivot;
            var x=isle==5?(across+front).normalized:across;
            m.SeaRing(a,x,isle==5?(Y+front-across).normalized:Y,isle==0?1.06f:1.38f,.081f,Limestone,Nacre);
            m.Oval(pivot,Vector3.one*.41f,light,17,12,7);
            guideLights.Add(pivot);
        }else if(isle==1 || isle==4){
            // A stepped archive cap or a tall, glazed lantern.
            int layers=isle==4?2:3;
            for(int j=0;j<layers;j++){
                var basePoint=foot+Y*(isle==4?1.43f:.73f)*j;
                float r=1.19f-j*.25f,h=isle==4?1.17f:.47f;
                m.Tube(basePoint,basePoint+Y*h,r*.66f,r*.69f,j==0?light:bone,8,j==0?17:2);
                m.Tube(basePoint+Y*h,basePoint+Y*(h+.26f),r,r*.51f,Glaze,8,2);
                m.SeaRing(basePoint+Y*h,X,Z,r,.074f,SeaBronze,5,16,4);
            }
            guideLights.Add(foot+Y*.34f);
        }else{
            // Opening lotus or a sheaf of long reed leaves.
            for(int j=0;j<7;j++){
                var d=Rad(j*Tau/7);
                var tip=isle==3?Y*1.44f+d*1.76f:Y*(2.74f+.41f*Cos(j*3))+d*.96f;
                Fold(m,foot,tip,d*.51f-Y*.42f,.59f,Glaze,isle==3?bud:green);
            }
            ShellLamp(m,foot,1.43f);
        }
    }
    void Arcade(ForestMesh m,ForestMesh bed,Vector3 q,Vector3 front,int site){
        Vector3 across=Vector3.Cross(Y,front);
        int spans=site==1?3:2;
        float r=site==1?2.95f:2.63f;
        float rise=site==1?3.32f:2.03f;
        var feet=new Vector3[spans+1];
        float level=-100;
        for(int j=0;j<=spans;j++){
            var a=q+across*((2*j-spans)*r);
            feet[j]=Plinth(m,bed,a,1.18f,8);
            level=Max(level,feet[j].y+3.93f);
        }
        // Leave a broken end in the outer reaches. Vary which span is
        // missing without placing any unsupported blocks in the water.
        int broken=site==1?-1:(isle+site)%2*spans;
        Vector3 Cap(int j)=>feet[j]+Y*(level-feet[j].y);
        for(int j=0;j<=spans;j++){
            var a=feet[j];
            var top=j==broken?a+Y*1.52f:Cap(j);
            FlutedPier(m,a,top,.52f);
            if(j==broken)ShellLamp(m,top,.84f);
            else if(site==1 || j==1)PierChime(m,top,front,.52f,.77f,.37f);
        }
        for(int j=0;j<spans;j++){
            var middle=(Cap(j)+Cap(j+1))*.5f;
            Vector3 Arc(float t)=>middle-across*(r*Cos(t*PI))+Y*(rise*Sin(t*PI));
            bool ruin=j==broken || j+1==broken;
            int lo=ruin && j==broken?10:0,hi=ruin && j+1==broken?3:13;
            // The cut faces of consecutive voussoirs share a plane. A
            // projecting central keystone locks each unbroken arch.
            for(int k=lo;k<hi;k++){
                float w=k==6?.57f:.42f,d=k==6?.59f:.45f;
                var tint=k==6?Limestone:Color.Lerp(stone,Limestone,.37f+.23f*Cos(k*3));
                Vector3 Block(int step,float x,float z){
                    float t=(k+step)/13f;
                    var normal=(Y*(r*Sin(t*PI))-across*(rise*Cos(t*PI))).normalized;
                    return Arc(t)+normal*x+front*z;
                }
                for(int sign=-1;sign<=1;sign+=2){
                    float a=sign*w,b=sign*d;
                    m.Quad(Block(0,a,-b),Block(0,a,b),Block(1,a,b),Block(1,a,-b),tint,2,true);
                    m.Quad(Block(0,a,b),Block(0,-a,b),Block(1,-a,b),Block(1,a,b),tint,2,true);
                    // Flush gilding on both faces, following the stone curve.
                    float edge=sign*(d+.012f);
                    m.Quad(Block(0,-.21f,edge),Block(0,-.13f,edge),Block(1,-.13f,edge),
                           Block(1,-.21f,edge),SeaBronze,5);
                }
                if(k==lo || k==6)m.Quad(Block(0,w,d),Block(0,w,-d),Block(0,-w,-d),Block(0,-w,d),tint,2,true);
                if(k==hi-1 || k==6)m.Quad(Block(1,w,d),Block(1,-w,d),Block(1,-w,-d),Block(1,w,-d),tint,2,true);
            }
            if(!ruin){
                var center=middle-Y*1.61f;
                for(int step=-4;step<=4;step++){
                    var p=center+front*step;
                    center.y=Max(center.y,bed.OnSand(p.x,p.z).y+1.53f);
                }
                Opening(site,center,site!=1 || j==1);
                var apex=Arc(.5f);
                if(site!=1 || j==1)ShellLamp(m,apex+Y*.53f,.89f);
                Chime(m,apex-Y*.55f,.47f,.5f);
            }
        }
    }
}

internal sealed partial class ForestMesh {
    // Preserve the explicit hull beneath trim. Fine rings, engraving and
    // cords must not create additional ledges for the swimming capsule.
    internal void FlushInlay(int start)=>Covered(start);
}
