using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Echo=InkEchoes.Echo;
using Mark=WispCanvas.Ink;

internal sealed partial class InkPainter {
    // Both players share one bounded mesh. All shapes are reconstructed
    // from simulation age and cast positions, including slow motion.
    const int FaceBudget=8192;
    readonly WispCanvas prism=new WispCanvas("风 · 灵形",FaceBudget,"SpellPrism");
    internal int Faces=>prism.Count;
    bool SolidRoom(int n)=>Faces+n<=FaceBudget;
    // A projected clearing follows each living mask and the three thorns
    // closest to the player. No allocations or extra renderer per target.
    readonly Vector4[] sight=new Vector4[6];
    readonly float[] nearest=new float[3];
    readonly int sightId=Shader.PropertyToID("_InkSight");
    void KeepSight(InkDuel fight,Vector3 player){
        System.Array.Clear(sight,0,sight.Length);
        if(fight!=null && fight.Active){
            int live=0;
            for(int i=0;i<fight.Count;i++){
                var mask=fight.Foes[i];
                if(mask.Hearts<=0)continue;
                var at=mask.Position-eye;
                sight[live++]=new Vector4(at.x,at.y,at.z,.57f+.34f*mask.Warning);
            }
            for(int i=0;i<nearest.Length;i++)nearest[i]=14*14;
            foreach(var dart in fight.Sparks){
                if(dart.Life<=0 || dart.Friendly)continue;
                var gap=player+Up-dart.At;
                float r=gap.sqrMagnitude;
                if(r>=nearest[2] || Vector3.Dot(gap,dart.Velocity)<0)continue;
                int i=2;
                while(i>0 && r<nearest[i-1]){
                    nearest[i]=nearest[i-1];
                    sight[3+i]=sight[2+i];i--;
                }
                nearest[i]=r;
                var at=dart.At-eye;
                sight[3+i]=new Vector4(at.x,at.y,at.z,.95f);
            }
        }
        prism.Vectors(sightId,sight);
    }
    enum Finish { Gem,Water,Silk,Fire,Skin,Wind,Dew,Mist,Wash,Paper,Flame,Smoke,Foam,Basalt,Slice,Glow,Lacquer,Glacier,Hoarfrost,Wings }
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color start,Color end,float alpha,Finish kind,
        float u=0,float salt=0,float x0=0,float x1=1,float y0=0,float y1=1){
        if(alpha<.004f || Faces>=FaceBudget)return;
        prism.Sheet(a,b,c,d,start,end,alpha,new Vector4((float)kind,u,salt,0),x0,x1,y0,y1);
    }

    void Cloud(Vector3 p,Vector3 x,Vector3 y,Color from,Color to,float opacity,float u,float seed,Finish type=Finish.Mist){
        Face(p-x-y,p+x-y,p+x+y,p-x+y,from,to,opacity,type,u,seed);
    }
    // A six-sided waist and asymmetric cap give the crystal a distinct
    // profile from above as well as at ground level.
    void Jewel(Vector3 root,Vector3 tip,float width,Color from,Color to,float opacity,
        float angle=0,float split=.63f,int n=6,Finish finish=Finish.Gem){
        var delta=tip-root;
        if(width<.002f || delta.sqrMagnitude<1e-5f || opacity<.01f)return;
        var axis=delta.normalized;
        var x=Across(axis);var y=Vector3.Cross(x,axis);
        var middle=root+delta*split;
        var midColor=Color.Lerp(from,to,.54f);
        Vector3 old=Polar(x,y,angle)*width;
        for(int i=1;i<=n;i++){
            float b=angle+i*Circle/n;
            var next=Polar(x,y,b)*width;
            var lo=middle+old;var hi=middle+next;
            Face(root,root,hi,lo,from,midColor,opacity,finish,0,b);
            Face(lo,hi,tip,tip,midColor,to,opacity,finish,0,b+.5f);
            old=next;
        }
    }
    // A cupped lobe is two curved faces sharing a folded ridge. Width
    // and bow are independent, so the same topology can unfurl or flap.
    void Fold(Vector3 root,Vector3 span,Vector3 half,Vector3 bow,Color from,Color to,float opacity,float seed,
        Finish type=Finish.Silk,int steps=6,float ridge=.29f,float tip=0){
        if(opacity<.01f)return;
        var raised=Vector3.Cross(half,span).normalized*(half.magnitude*ridge);
        Vector3 left=root,mid=root,rightEdge=root;
        Color color=from;
        for(int i=1;i<=steps;i++){
            float t=(float)i/steps;
            float w=4*t*(1-t);
            var center=root+span*t+bow*w;
            var offset=half*(Sqrt(w)*(.62f+.72f*t)+t*t*t*tip);
            var l=center-offset;var r=center+offset;var m=center+raised*w;
            var c=Color.Lerp(from,to,t);
            float before=(i-1f)/steps;
            Face(left,mid,m,l,color,c,opacity,type,0,seed,0,.5f,before,t);
            Face(mid,rightEdge,r,m,color,c,opacity,type,0,seed,.5f,1,before,t);
            left=l;mid=m;rightEdge=r;color=c;
        }
    }
    // Lower hemisphere and upper dome share a waist. Stretch along y
    // for drops. The shaded lower edge keeps the form readable in sun.
    void Pearl(Vector3 p,Vector3 x,Vector3 y,Vector3 z,Color from,Color to,float opacity,int n=8,int bands=5,
        Finish finish=Finish.Dew){
        if(opacity<.01f)return;
        Vector3 before=-y;float baseR=0;
        for(int j=1;j<=bands;j++){
            float q=j/(float)bands;
            float phi=PI*(q-.5f);
            var center=y*Sin(phi);
            float r=Max(0,Cos(phi));
            var a=Color.Lerp(from,to,(j-1f)/bands);
            var b=Color.Lerp(from,to,q);
            var old=x;
            for(int i=1;i<=n;i++){
                var d=Polar(x,z,Circle*i/n);
                Face(p+before+old*baseR,p+before+d*baseR,p+center+d*r,p+center+old*r,
                    a,b,opacity,finish,0,0,(i-1f)/n,i/(float)n,(j-1f)/bands,q);
                old=d;
            }
            before=center;baseR=r;
        }
    }

    void Manifest(Echo e){
        float u=e.Phase,a=Envelope(u,.076f,.53f);
        if(a<.01f)return;
        var f=Plane(e.axis);var x=Across(f);
        var floor=e.at-Up*.86f+f*.46f;
        BlossomMist(e,e.at,x,f,a);
        switch(e.sign){
            case Stars:Pisces(e.at+f*.39f,x,f,u,a);break;
            case Return:Zephyr(e.at,u,a);break;
            case Frost:IceGarden(floor,x,f,u,a);break;
            case Rain:SpringRain(e.at+f*.39f,x,f,u,a);break;
            case Dew:DewGarden(floor,u,a);break;
            case Lotus:Unfurl(e.at+f*.79f+Up*(.25f+u*.43f),u,.94f,a,false,blush);break;
            case InkManual.Bloom:
                Unfurl(floor-Up*.19f,u,2.04f,a,true,e.power switch{1=>mint,2=>blush,3=>violet,_=>honey});
                break;
            case Thunder:ChargeStorm(e.at,x,f,u,a);break;
            case Crane:Migration(e.at,x,f,u,a);break;
            case Tide:Surf(floor,x,f,u,a);break;
            case Dream:DreamFlight(e.at,x,f,u,a);break;
            case InkSigns.Ember:Phoenix(e.at+f*.38f,x,f,u,a);break;
            case Comet:MeteorShower(e.at,x,f,u,a);break;
            case Bamboo:BambooGate(floor,x,f,u,a);break;
        }
    }
}
