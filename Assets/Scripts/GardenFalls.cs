using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WaterGarden {
    void Falls(ForestMesh m,ForestMesh fine){
        // Split basalt ledges, with a recessed basin between two curtains.
        for(int j=-6;j<=6;j++){
            float x=1.18f*j;
            float h=8.4f+2*Cos(j*1.27f)+m.Range(-.48f,1.12f);
            float z=8.28f-.087f*j*j;
            for(int shelf=0;shelf<2;shelf++){
                float top=shelf==0?h:3.07f+1.56f*Abs(j)*.31f;
                float r=m.Range(.91f,1.23f);
                var p=V(x,0,z-1.8f*shelf);
                var b=p+Y*top;
                m.Sweep(new[]{p-Y*4,p+Y*.52f,b-Y*.72f,b-Y*.16f,b},
                    new[]{1.2f*r,r,1.17f*r,1.1f*r,.88f*r},Stone,8,1,true,.138f);
                m.Tube(b-Y*.088f,b+Y*.083f,r*.95f,r*.79f,leaf,9,0,false);
                for(int i=0;i<4;i++){
                    var d=Rad(i*1.57f+.82f);
                    Drop(fine,b+d*r*.81f,m.Range(1.16f,3.53f),leaf*m.Range(.45f,.97f));
                }
            }
        }

        // Weathered shelves project beyond the columns, leaving two deep
        // grottoes beside the water. Vines start on the exposed front lip.
        for(int s=-1;s<=1;s+=2){
            for(int k=0;k<12;k++){
                float u=k/11f;
                float x=s*(3.83f+(k%3)*1.63f+.57f*Sin(k*3.47f));
                float z=2.24f+5.54f*u+.52f*Cos(k*1.34f);
                float h=.38f+8.73f*u+Sin(k*1.47f)*.76f;
                float r=m.Range(1.34f,2.15f);
                var p=V(x,h,z);
                m.Sweep(new[]{p+Z*.49f-Y*1.73f,p-Y*.59f,p,p+Y*.21f},
                    new[]{r*.72f,r,r*.97f,r*.77f},Stone,10,1,false,.22f);
                m.Tube(p+Y*.094f,p+Y*.29f,r*.91f,r*.72f,leaf,11,0,false);
                for(int n=0;n<8;n++){
                    var d=Rad(PI+n*.44f);
                    var start=p+d*(r*.77f)+Y*.23f;
                    var end=p+d*r*1.18f;
                    var side=Vector3.Cross(d,Y);
                    // Two ranks of arched leaves emerge from the ledge. The
                    // upper one turns towards the spray instead of following a
                    // continuous straight shelf along the water.
                    float turn=Sin(k*3.37f+n*4.64f+s*.63f);
                    var blade=end-start+Y*(.073f+.14f*turn);
                    Leaf(m,start,blade+side*(turn*.175f),side*(.125f+.027f*turn),leaf*(.692f+.123f*turn));
                    var bend=(d+side*(.371f+.18f*turn)).normalized;
                    Leaf(m,start,bend*blade.magnitude*.89f-Y*(.278f+.113f*turn),
                        Vector3.Cross(bend,Y)*.119f,leaf*(.516f-.141f*turn));
                    Drop(fine,end,Min(m.Range(.83f,3.24f),h+.34f),leaf*m.Range(.49f,.93f),.129f);
                    for(int l=0;l<5;l++){
                        var dir=Rad(l*2.41f);
                        Leaf(fine,start,dir*(.307f+.142f*Cos(k+l*1.88f))+Y*fine.Range(.227f,.813f),
                            Vector3.Cross(dir,Y)*(.079f+.022f*Sin(l+n*1.6f)),leaf*m.Range(.413f,1.043f));
                    }
                }
            }
        }
        for(int i=-3;i<=3;i++){
            var p=V(i*1.34f,9.54f+.36f*Cos(i*1.17f),8.95f);
            m.Sweep(new[]{p-Y*4,p,p+Y*m.Range(.98f,2.96f)},new[]{1.53f,1.38f,.67f},Stone,9,1);
        }
        for(int i=-2;i<=2;i++){
            float x=i*1.18f,top=9.43f+.54f*Cos(i*1.26f);
            var p=V(x,top,7.36f-.08f*i*i);
            for(int k=0;k<8;k++){
                float w=m.Range(.064f,.112f);
                var b=p+V(.147f*k-.54f,m.Range(-.12f,.12f),m.Range(-.111f,.111f));
                var hit=Spill(m,b,w,8*(i+2)+k);
                for(int bbl=0;bbl<5;bbl++){
                    var q=hit+Rad(k+bbl)*fine.Range(.044f,.83f)-Z*m.Range(.09f,.83f);
                    float radius=fine.Range(.048f,.149f);
                    // Fold an irregular skirt of froth across the impact line.
                    // Smaller beads are thrown out from this same surface.
                    int seed=1+(i+2)*40+k*5+bbl;
                    float stretch=bbl==0?1.42f:.17f;
                    var size=bbl==0?V(stretch,.311f,1.47f):V(stretch,.239f,.193f);
                    fine.Coat(bbl==0?12:11,4,6,(t,a)=>{
                        float r=Sin(PI*t);
                        return q+Vector3.Scale(size,V(Cos(a)*r,-Cos(PI*t),-Sin(a)*r))*radius;
                    },(t,a)=>Color.Lerp(C(0x66988b),C(0xebe6c8),t*.894f),seed);
                }
            }
        }
        var a0=V(-5.8f,7.63f,3);var b0=V(5.8f,7.63f,3);
        foreach(var q in new[]{a0,b0}){
            m.Sweep(new[]{q-Y*10,q-Y*2,q,q+Y*.47f},new[]{.71f,.43f,.51f,.14f},Stone,8,1,true);
            m.Tube(q-Y*.42f,q-Y*.28f,.56f,.56f,Brass,8,6,false);
        }
        Cord(m,a0,b0,1.51f,.048f,Wood);
        for(int k=-2;k<=2;k++){
            float t=.5f+k*.19f;
            Lantern(m,Vector3.Lerp(a0,b0,t)-Y*6.04f*t*(1-t),k==0?.44f:.22f,k==0?.43f:.25f,k==0);
        }
    }
    void Mill(ForestMesh m,ForestMesh fine){
        var center=V(1.5f,3.64f,5.32f);
        var rotor=new ForestMesh(831);
        const int steps=32;
        for(int j=0;j<steps;j++){
            float a=j*Tau/steps;
            var d=V(Cos(a),Sin(a),0);
            var e=V(Cos(a+Tau/steps),Sin(a+Tau/steps),0);
            var t=V(-d.y,d.x,0);
            for(int s=-1;s<=1;s+=2){
                var q=Z*s*.64f;
                rotor.Tube(q+d*3.62f,q+e*3.62f,.167f,.167f,Wood,7,5,false);
                rotor.Tube(q+d*3.28f,q+e*3.28f,.072f,.072f,Brass,5,6,false);
                if(j%2==0){
                    rotor.Tube(q+d*.24f,q+d*3.85f,.166f,.075f,Wood,7,5,false);
                    rotor.Tube(q+d*3.61f,q+d*3.61f+Z*(s*.22f),.084f,.079f,Brass,7,6,false);
                }
            }
            // Slightly scooped buckets with a lip through both rims.
            var v=d*3.26f;var w=d*3.94f+t*.26f;
            rotor.Quad(v-Z*.8f,w-Z*.8f,w+Z*.8f,v+Z*.8f,C(0xa4693d),5);
            rotor.Tube(w-Z*.83f,w+Z*.83f,.055f,.055f,Brass,5,6,false);
        }
        rotor.Tube(-Z*.97f,Z*.97f,.58f,.58f,Wood,16,5,false);
        wheel=rotor.Place("金叶 · 轮叶",paint,origin+center,false);
        // The collision envelope is stationary. Never cook a moving concave mesh.
        var hub=new GameObject("水车轮缘"){layer=IslandContact.Layer};
        hub.transform.SetPositionAndRotation(origin+center,Quaternion.Euler(90,0,0));
        var hull=new ForestMesh(9);
        hull.Tube(-Y*.76f,Y*.76f,3.82f,3.82f,Wood,32,5);
        hub.AddComponent<MeshCollider>().sharedMesh=hull.Bake("Wheel guard",true);
        guard=hub.transform;
        for(int s=-1;s<=1;s+=2){
            var t=center+Z*(s*1.28f);
            for(int k=-1;k<=1;k+=2){
                var a=t+V(k*2.6f,-6,0);
                m.Tube(a,t,.31f,.184f,Wood,9,5);
                m.Tube(t+V(k*1.48f,-3.4f,0),t+V(k*.71f,-1.7f,0),.254f,.19f,Brass,9,6,false);
            }
            m.Box(t-Y*2.18f,V(2.98f,.24f,.33f),Wood,5);
            m.Tube(t-Z*.25f,t+Z*.25f,.47f,.47f,Brass,12,6);
        }
        m.Tube(center-Z*1.87f,center+Z*1.87f,.27f,.27f,Bark,12,5);
        var arm=center-Z*1.81f;
        Lantern(m,arm,.11f,.42f,true);
        for(int j=0;j<=8;j++){
            float x=-8.3f+j*.95f;
            m.Box(V(x,6.72f,7.03f),V(.934f,.24f,1.42f),C(0x89572f),5);
            if(j%4==0){
                m.Tube(V(x,-2,7),V(x,7.3f,7),.31f,.19f,Wood,9,5);
                Lantern(m,V(x,6.62f,6.41f),.37f,.26f);
            }
            Drop(fine,V(x,6.63f,6.31f),fine.Range(.97f,2.3f),leaf);
        }
        // Shingled cover, paired struts, a bleached handrail and iron ties.
        var peak=V(-4.68f,9.18f,7.02f);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<19;j++){
                var p=peak+X*(.44f*j-4.18f);
                var edge=p+V(0,-1.17f,s*1.73f);
                var seam=Vector3.Lerp(p,edge,.62f)-Y*.21f;
                var b=X*.46f;
                var tile=Color.Lerp(C(0x5c3126),C(0xba713e),m.Range(.23f,.84f));
                m.Quad(p,p+b,seam+b,seam,tile,5);
                m.Quad(seam,seam+b,edge+b,edge,tile*.81f,5);
                m.Tube(seam,edge,.039f,.03f,Wood,6,5,false);
                m.Tube(p,seam,.046f,.039f,Wood,6,5,false);
            }
            m.Tube(peak-X*4.2f,peak+X*4.2f,.109f,.109f,Bark,9,5,false);
            for(int j=0;j<3;j++){
                var p=V(-8.3f+j*3.8f,6.7f,7+s*.62f);
                m.Tube(p,p+Y*1.73f,.12f,.126f,Bark,7,5,false);
                m.Tube(p+Y*1.46f,p+Y*1.55f,.154f,.154f,Brass,8,6,false);
                if(j!=2){
                    m.Tube(p+Y*1.61f,p+Y*1.61f+X*3.8f,.118f,.118f,Wood,7,5,false);
                    m.Tube(p+Y*.83f,p+Y*1.61f+X*.98f,.089f,.089f,Wood,6,5,false);
                    m.Tube(p-Y*1.87f,p+X*1.52f,.138f,.128f,Wood,7,5,false);
                    m.Tube(p+X*3.8f-Y*1.87f,p+X*2.28f,.138f,.128f,Wood,7,5,false);
                }
            }
        }
        for(int k=0;k<=1;k++)
            m.Box(V(-4.49f,6.97f,6.39f+1.28f*k),V(8.64f,.47f,.12f),Wood,5);
        for(int k=0;k<8;k++){
            var p=V(-.11f,7.04f,6.39f+k*.13f);
            var q=p+V(.87f,-.51f,-.74f);
            m.Quad(p,p+Z*.14f,q+Z*.14f,q,Color.white,7);
            m.Quad(q,q+Z*.14f,q+V(.34f,-6.76f,-.51f),q+V(.34f,-6.76f,-.66f),Color.white,7);
        }
    }
}
