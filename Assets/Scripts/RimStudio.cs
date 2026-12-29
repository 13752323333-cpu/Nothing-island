using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The letters describe details a visitor can actually find on the island.
// Keep the readable silhouettes on both models, and the small reliefs and
// joinery only on the close one. The path crosses the apron at z = 2.78.
internal sealed partial class WaysideCraft {
    const int Pennon=31,LetterWax=32,Firefly=33;
    void Trace(System.Func<float,Vector3> curve,int spans,float r,Color c,int type=Metal){
        int n=fine?spans:Max(3,spans/2);
        var p=new Vector3[n+1];
        var widths=new float[n+1];
        for(int i=0;i<=n;i++){
            p[i]=curve((float)i/n);
            widths[i]=r;
        }
        m.Sweep(p,widths,c,fine?6:4,type,false,0);
    }
    void Medallion(Vector3 q,float r,int rays,Color enamel,Color light,float offset=0){
        float face=.119f*r;
        m.Tube(q-Z*face,q+Z*face,r,r,enamel,fine?16:9,Paint,false);
        if(fine)Ring(q+Z*face,X,Y,r,.091f*r,Gold,Metal,20);
        q+=Z*(face*1.4f);
        for(int j=0;j<rays;j++){
            float a=Tau*j/rays+offset;
            var dir=Axis(a);var wing=Axis(a+PI*.5f);
            m.Quill(q+dir*(r*.13f),q+dir*(r*.872f),wing*(r*.928f/rays),Z*(r*.17f),light,Metal);
        }
        Orb(q+Z*.127f*r,.231f*r,light,Lamp);
    }
    void Moon(Vector3 q,float r,Color c){
        int n=fine?34:14;
        Vector3 At(float t,bool inner){
            float a=Lerp(.839f,2*PI-.327f,t);
            var side=Axis(a);
            var d=Axis(.256f);
            return q+(side+(inner?d*(.493f*Sin(PI*t)):Vector3.zero))*r;
        }
        for(int j=0;j<n;j++){
            float u=(float)j/n,v=(j+1f)/n;
            var a=At(u,false);var b=At(v,false);
            var e=At(u,true);var f=At(v,true);
            var front=Z*(.078f*r);
            void Skin(Vector3 p,Vector3 l,Vector3 w)=>m.Facet(p+front,l+front,w+front,c,Lamp);
            if(j!=n-1)Skin(a,b,f);
            if(j!=0)Skin(a,f,e);
            if(j!=n-1)m.Facet(a-front,b-front,f-front,c,Metal);
            if(j!=0)m.Facet(a-front,f-front,e-front,c,Metal);
            m.Quad(a-front,a+front,b+front,b-front,Gold,Metal);
            m.Quad(e-front,e+front,f+front,f-front,Gold,Metal);
        }
        if(fine)Trace(t=>At(t,false)+Z*r*.079f,n,.029f*r,Cream);
    }

    // Small carvings, suspended from a spar or perched on a threshold.
    void Swift(Vector3 q,float span,Color hue,bool spread){
        var body=V(.176f,.164f,.353f)*span;
        m.Oval(q,body,hue,Paint,fine?11:7,fine?7:4);
        var head=q+V(0,.117f,.247f)*span;
        Orb(head,.169f*span,hue,Paint);
        m.Tube(head+Z*.129f*span,head+V(0,-.013f,.362f)*span,
            .069f*span,.007f*span,Gold,5,Metal,false);
        for(int s=-1;s<=1;s+=2){
            if(fine)Orb(head+V(.116f*s,.049f,.096f)*span,.034f*span,Ink,Glaze);
            var root=q+V(s*.111f,.046f,0)*span;
            var wrist=root+V(s*(spread?.496f:.113f),spread?.312f:.037f,-.113f)*span;
            var tip=root+V(s*(spread?1.06f:.092f),spread?.39f:.009f,-.511f)*span;
            var back=root+V(s*.022f,0,-.236f)*span;
            m.Facet(root,wrist,tip,hue,Paint);
            m.Facet(root,tip,back,accent,Paint);
            if(fine)for(int j=0;j<4;j++)
                m.Quill(Vector3.Lerp(root,wrist,.213f*j+.28f),
                    Vector3.Lerp(back,tip,.197f*j+.368f)-Z*(.121f*span),
                    X*(s*.071f*span),Y*.064f*span,j%2==0?warm:hue,Paint);
            m.Quill(q-Z*.166f*span,q+V(s*.161f,.081f,-.671f)*span,
                X*(.083f*span),Y*.041f*span,hue,Paint);
        }
    }

    void Seal(Vector3 q,int craft){
        var old=q+V(0,-.092f,.267f);
        m.Tube(old-Z*.023f,old+Z*.016f,.049f,.046f,Rose,9,LetterWax,false);
        Ring(old+Z*.014f,X,Y,.048f,.0057f,Gold,Metal,11);
        for(int side=-1;side<=1;side+=2){
            var pin=q+V(side*.379f,0,.223f);
            Timber(pin-Y*.255f,pin+Y*.263f,.019f,Gold,false,1,Metal);
            Orb(pin-Y*.206f,.023f,Gold,Metal);
            var edge=q+V(side*.449f,.216f,.312f);
            Timber(edge,q+V(0,.443f,.305f),.024f,Gold,false,1,Metal);
            var root=q+V(side*.338f,-.315f,.127f);
            Timber(root,root+V(-side*.312f,-.231f,0),.036f,Bark,false);
        }
        Timber(q+V(-.279f,.179f,.24f),q+V(.279f,.179f,.24f),.014f,Gold,false,1,Metal);
        Medallion(q+V(0,.319f,.31f),.071f,craft+4,accent,Cream);
        if(craft==5 && design==2){
            // The feather left with the old letter.
            var a=q+V(-.172f,.129f,.241f);var b=a+V(-.287f,.25f,.157f);
            Timber(a,b,.008f,Gold,false);
            for(int j=0;j<7;j++){
                var p=Vector3.Lerp(a,b,.143f+j*.11f);
                m.Quill(p,p+V(-.132f,.051f,.012f),Y*.027f,Z*.014f,Cream,Paper);
                m.Quill(p,p+V(-.041f,.132f,.021f),X*.024f,Z*.014f,Teal,Paper);
            }
        }
    }
    // A surf watcher, the setting sun and a grove of luminous reeds.
    void LanternHouse(Vector3 foot,Vector3 head){
        var roof=head+Y*1.866f;

        if(fine){
            // A shallow portico and two lamps facing the trail.
            var lintel=foot+Y*1.779f+Z*1.377f;
            for(int i=-1;i<=1;i+=2){
                var pier=lintel+X*i*.61f;
                Timber(pier-Y*1.996f,pier,.087f,Bark);
                Timber(pier-Y*.13f,pier+Y*.073f,.099f,Old,false,1,Metal);
                TiltBox(pier-X*.216f*i+Y*.179f,V(1.054f,.135f,.566f),V(0,0,-23*i),accent,false,Tile);
                Lantern(pier+X*i*.227f-Y*.27f+Z*.136f,.136f,Flame);
                Timber(pier+Z*.128f,pier+X*i*.227f-Y*.061f+Z*.136f,.03f,Gold,false);
            }
            Medallion(lintel+V(0,.142f,.298f),.226f,8,Night,Gold);
        }
        switch(design){
            case 0:{
                var collar=head-Y*.851f;
                for(int i=0;i<7;i++){
                    float a=Tau*i/7;
                    var d=Rad(a);var side=CrossXZ(d);
                    var baseAt=collar+d*.953f;
                    var top=baseAt+d*.479f+Y*.881f;
                    m.Quill(baseAt,top,side*.324f,d*.272f,Cream,Glaze);
                    m.Quill(baseAt+Y*.14f,top+Y*.182f,side*.146f,d*.283f,accent,Tile);
                }
                var pole=head+V(0,3.686f,0);
                Timber(pole-Y*.238f,pole+Y*.434f,.043f,Gold,false);
                Swift(pole+Y*.51f,.74f,Night,true);
                if(fine){
                    var sill=foot+V(-.832f,2.183f,1.062f);
                    BoardBox(sill,V(.419f,.066f,.473f),Bark,false);
                    Swift(sill+V(0,.093f,.121f),.437f,Night,false);
                }
                break;
            }
            case 1:{
                var q=head+V(0,2.57f,-.558f);
                Ring(q,X,Y,1.364f,.099f,Gold);
                Orb(q,.783f,Flame);
                for(int j=0;j<15;j++){
                    float a=j*PI/14;
                    var axis=Axis(a);
                    m.Quill(q+axis*1.196f,q+axis*(j%2==0?2.033f:1.683f),
                        Axis(a+PI/2)*.164f,Z*.117f,j%2==0?Gold:Flame,j%2==0?Metal:Lamp);
                }
                for(int s=-1;s<=1;s+=2){
                    var a=q+X*(s*1.288f);
                    Timber(a-Y*2.597f,a,.067f,Old,false,.617f,Metal);
                    Medallion(a+Z*.113f,.228f,7,accent,Flame);
                }
                break;
            }
            default:{
                for(int i=0;i<9;i++){
                    float a=i*Tau/9;
                    var d=Rad(a);var side=CrossXZ(d);
                    var q=roof+d*1.086f;
                    var tip=roof+d*1.879f+Y*(.793f+.25f*Cos(a*3));
                    m.Quill(roof+d*.27f+Y*1.069f,tip,side*.424f,-Y*.417f,Moss,Tile);
                    Trace(t=>Vector3.Lerp(q,tip,t)-Y*.326f*Sin(t*PI),6,.041f,Gold);
                    Orb(tip,.106f,Aqua,Firefly);
                    if(!fine)continue;
                    var end=q-Y*(.273f+.161f*Sin(i*2.3f))+d*.517f;
                    Timber(tip,end,.018f,Gold,false);
                    Orb(end,.067f,Aqua,Firefly);
                }
                Orb(roof+Y*1.941f,.29f,Aqua,Firefly);
                break;
            }
        }
    }
    static Vector3 CrossXZ(Vector3 dir)=>new Vector3(-dir.z,0,dir.x);

    void Rigging(Vector3 mast,float height){
        // Deck beams sit in the keel being repaired, curved up at the ends.
        Vector3 Chine(float t,float v,int face){
            float q=2*t-1;
            return V(2.743f*q,.032f+v*.566f+.396f*Pow(q,4),face*(.991f+.298f*v)*(1-.683f*q*q)-.037f);
        }
        int steps=fine?18:8;
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<steps;j++){
                float t=(float)j/steps,u=(j+1f)/steps;
                var a=Chine(t,0,s);var b=Chine(u,0,s);
                var c=Chine(u,1,s);var d=Chine(t,1,s);
                if(fine)m.SailPanel(a,b,c,d,accent,Paint);
                else m.Quad(a,b,c,d,accent,Paint);
            }
            Trace(t=>Chine(t,1,s),steps,.069f,Gold);
            if(fine)Trace(t=>Chine(t,.227f,s)+Z*s*.023f,steps,.027f,Cream);
            var tip=Chine(s>0?1:0,1,1);
            Timber(tip-Z*.865f,tip,.114f,Cedar);
            if(fine)Medallion(tip+Z*.067f,.178f,5,Night,Gold);
        }
        var cap=mast+Y*height;
        var lens=mast+Y*(height*.83f)+Z*.399f;
        Lantern(lens,.163f,Flame);
        Timber(lens-Z*.44f,lens+Z*.043f,.037f,Gold,false);
        if(design==0){
            // A swallow and a line of running stitches on the larger sail.
            Swift(cap+Y*.196f,.988f,Cream,true);
            if(!fine)return;
            for(int i=0;i<15;i++){
                Vector3 Thread(float f){
                    float v=.12f+f*.716f;
                    float u=.426f+.188f*Sin(f*6.71f)+.047f*Cos(24.89f*f);
                    return mast+Y*(height*.837f)+V(2.57f*(.062f+u*(.31f+.563f*v)),
                        -v*height*.587f,.498f*Sin(PI*u)*Sin(PI*v)+.193f*v+.036f);
                }
                Timber(Thread(i/15f),Thread((i+.677f)/15),.024f,Rose,false,1,Silk);
            }
            return;
        }
        if(design==1){
            for(int s=-1;s<=1;s+=2){
                Vector3 Tine(float t)=>cap+V(s*1.108f*t,.102f+1.307f*t*t,.16f*t);
                m.StemArc(cap,Tine(.46f),Tine(1),.134f,.035f,Gold,8,Metal);
                for(int j=0;j<3;j++){
                    var q=Tine(.379f+j*.227f);
                    m.StemArc(q-Y*.097f,q+Y*.381f,q+V(-s*.136f,.548f,.057f),
                        .071f,.011f,Cream,6,Glaze);
                }
                var eye=V(s*1.437f,2.611f,.632f);
                if(fine){
                    Ring(eye,X,Y,.243f,.049f,Rope,Fibre,20);
                    Ring(eye+Y*.343f,X,Y,.153f,.047f,Rope,Fibre,18);
                    Cord(eye+Y*.487f,cap,.136f,.032f,Rope);
                    Cord(eye-Y*.234f,V(s*2.086f,1.787f,.661f),.14f,.043f,Rope);
                }
            }
            return;
        }
        var other=cap+V(2.373f,.169f,0);
        Timber(other-Y*(height+.473f),other,.119f,Night,true,.74f);
        var moon=(cap+other)*.5f+V(0,.002f,.317f);
        Moon(moon,.841f,Flame);
        for(int s=-1;s<=1;s+=2){
            var a=s<0?cap:other;
            Orb(a,.139f,Gold,Metal);
            Cord(a,moon+(s<0?-X:Axis(.839f))*.841f,.137f,.025f,Gold);
            if(fine)Chime(a+Y*.017f+Z*.102f,.161f,Gold);
        }
    }

}
