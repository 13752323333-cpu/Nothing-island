using UnityEngine;
using static UnityEngine.Mathf;

// One continuous drop with a curling tip, two ink eddies and a small golden
// seed. This geometry has no collider and is shared by the detached knots.
internal sealed partial class ForestMesh {
    // Folded wet strokes around the seed. The same brush is drawn wide,
    // drooping or tight to the centre according to the host's mood. UV0.y
    // is distance along a stroke and keeps its root still on the body.
    void InkStroke(float turn,float lift,bool echo){
        const int steps=22;
        for(int j=0;j<=steps;j++){
            float u=j/(float)steps;
            float a=turn+3.49f*u;
            var normal=Rad(a);
            var tip=Vector3.up;
            float radius=.47f+u*.66f;
            float h=-.47f+u*lift-.18f*Sin(PI*1.63f*u);
            if(echo){radius+=.058f;h+=.17f*Sin(PI*u);}
            var center=normal*radius+tip*h;
            float w=(echo?.039f:.148f)*(.047f+Pow(Max(0,Sin(PI*u)),.68f));
            int k=p.Count;
            var tilt=(tip*.87f+normal*.31f).normalized;
            for(int i=-1;i<=1;i++){
                var n=(normal+tip*(i*.28f)).normalized;
                var q=center+(i==0?normal*.31f:i*tilt)*w;
                Point(q,n,echo?C(0x9c7cdf):i==0?C(0x39265d):C(0x180f2e),4);
                uv[uv.Count-1]=new Vector2(4,u);
            }
            if(j==0)continue;
            Face(k-3,k-2,k,false);Face(k-2,k+1,k,false);
            Face(k-2,k-1,k+1,false);Face(k-1,k+2,k+1,false);
        }
    }
    internal Mesh InkDrop(){
        const int rows=24,sides=32;
        Vector3 Drop(float t,float a){
            float y=-.75f+2.05f*t;
            float r=Sqrt(Max(0,4*t*(1-t)))*(.95f-.91f*t);
            r*=1+.067f*Sin(a*3-t*9)+.031f*Cos(a*5-t*11);
            float sway=t*t*Sin(t*7.3f-1)*.46f;
            return new Vector3(r*Cos(a)+sway,y,r*Sin(a)+.14f*t*Cos(t*6));
        }
        int start=p.Count;
        for(int j=0;j<=rows;j++){
            float t=j/(float)rows;
            for(int k=0;k<sides;k++){
                float a=k*(2*PI/sides);
                var across=Drop(t,a+.03f)-Drop(t,a-.03f);
                var along=Drop(Min(1,t+.01f),a)-Drop(Max(0,t-.01f),a);
                var normal=j==0?Vector3.down:j==rows?Vector3.up:Vector3.Cross(along,across).normalized;
                int here=Point(Drop(t,a),normal,C(0x201539),0);
                if(j==0)continue;
                int next=start+j*sides+(k+1)%sides;
                if(j>1)Face(here-sides,here,next-sides,false);
                if(j<rows)Face(next-sides,here,next,false);
            }
        }
        for(int k=0;k<3;k++){
            float phase=k*2*PI/3;
            InkStroke(phase-.76f,1.61f-.44f*k,false);
            InkStroke(phase-.84f,1.61f-.44f*k,true);
            Vector3 Curl(float u){
                float angle=phase+5.6f*u;
                float r=.35f+.56f*Sin(u*PI*.81f);
                return new Vector3(r*Cos(angle),-.52f+u*(1.32f+.25f*k)-.24f*Sin(4*u),r*Sin(angle));
            }
            Wire(Curl,.118f,C(0x271343),58,false,.012f);
            Wire(u=>Curl(.2f+u*.78f)+Vector3.up*.033f,.018f,C(0x8871c0),42,false,.01f);
            for(int j=0;j<4;j++){
                float a=phase+j*1.41f;
                float r=.84f+.095f*j;
                var pt=Rad(a)*r+Vector3.up*(.63f*Sin(k*3+j*2)+.22f*j);
                float radius=.064f+.027f*Cos(3*j+k);
                Oval(pt,new Vector3(radius,radius*1.4f,radius),C(0x38275c),3);
            }
        }
        // The seed and its gold leaves face forward. No eyes or animal
        // features on the roaming ink, even when it curls into a spiral.
        Vector3 heart=new Vector3(-.025f,-.115f,.705f);
        Oval(heart,new Vector3(.107f,.164f,.079f),C(0xfff8d1),2,12,8);
        for(int s=-1;s<=1;s+=2){
            Wire(u=>heart+new Vector3(s*(.19f*Sin(u*PI)+.023f),-.29f+u*.65f,-.09f*Sin(u*PI)),
                .031f,C(0xffd68e),36,false,.24f);
            Wire(u=>heart+new Vector3(s*(.06f+.34f*u),-.33f+.24f*u*u,.02f-.092f*u),
                .021f,C(0xffcfa3),26,false,.04f);
        }
        Bead(heart-Vector3.up*.409f,.038f,C(0xffeda8),2);
        var drop=Bake("离身墨 · 回旋");
        var box=drop.bounds;
        // Include the loose tips under the largest angry or grieving bend.
        box.Expand(new Vector3(1.46f,1.84f,1.46f));
        drop.bounds=box;
        return drop;
    }
}
