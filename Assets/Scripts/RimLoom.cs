using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WaysideCraft {
    // A real length of white cloth, little tracks in blue dye and the
    // orange thread woven back into the hem of a new shawl.
    void Loom(){
        var beam=V(0,3.1f,1.174f);
        var peak=V(0,4.594f,1.596f);
        Color indigo=C(0x163859);
        for(int s=-1;s<=1;s+=2){
            var end=beam+X*s*1.86f;
            var finial=V(2.336f*s,3.637f,1.602f);
            var bud=finial+V(s*.591f,.498f,.151f);
            Trace(t=>Vector3.Lerp(peak,finial,t)-Y*Sin(PI*t)*.471f,13,.049f,Gold);
            m.StemArc(finial-Y*.033f,finial+X*s*.596f,bud,.083f,.046f,Gold,6,Metal);
            Timber(bud,bud-Y*.558f,.021f,Old,false);
            Orb(bud-Y*.613f,.087f,warm);
            if(fine){
                m.Quill(bud-Y*.664f,bud-Y*1.071f,X*.121f,Z*.089f,accent,Silk);
                var bracket=end-Y*.142f;
                Timber(bracket,bracket-X*s*.71f+Y*.524f,.063f,Cedar,false);
                Medallion(bracket+Z*.117f,.147f,6,Teal,Gold);
            }
        }
        var shuttle=beam+V(0,.418f,.295f);
        var ground=V(0,.044f,-.226f);
        BoardBox(ground-Y*.121f,V(3.716f,.214f,1.53f),Bark);
        if(fine){
            for(int i=-3;i<=3;i++)
                BoardBox(ground+X*(i*.512f),V(.496f,.067f,1.523f),i%2==0?Oak:Cedar,false);
            for(int i=-1;i<=1;i+=2){
                var frame=V(i*.919f,.767f,-.092f);
                Timber(frame,frame+Y*1.391f,.041f,Old,false);
                Orb(frame+Y*1.421f,.061f,Gold,Metal);
                var bar=V(0,1.364f+.511f*i,-.092f);
                Timber(bar-X*.918f,bar+X*.918f,.059f,Oak,false);
            }
            for(int i=-9;i<=9;i++){
                var q=V(.086f*i,.924f,-.092f);
                Timber(q,q+Y*.957f,.006f,i%4==0?accent:Gold,false,1,Fibre);
            }
            m.Quill(shuttle-X*.992f,shuttle+X*.992f,Y*.179f,Z*.166f,accent,Tile);
            Trace(t=>shuttle+X*(t*1.899f-.952f)+Y*(.14f*Sin(t*PI)),8,.024f,Gold);
        }
        if(design==0){
            var heart=peak+Y*.346f;
            for(int j=0;j<5;j++){
                var axis=Axis(j*Tau/5+.347f);
                var q=heart+axis*.378f;
                m.Oval(q,V(.313f,.349f,.179f),Cream,Paint,fine?12:6,fine?7:5);
                m.Quill(heart,heart+axis*.911f-Z*.048f,Vector3.Cross(axis,Z)*.382f,
                    -Z*.148f,accent,Glaze);
                if(fine)Orb(heart+axis*.264f+Z*.156f,.068f,Gold,Metal);
            }
            Medallion(heart+Z*.243f,.224f,5,Gold,Flame);
            for(int j=-1;j<=1;j+=2){
                var root=peak+X*.289f*j;
                m.Quill(root,root+V(1.079f*j,.23f,0),Y*.248f,Z*.221f,Leaf,Foliage);
            }
            return;
        }
        if(design==1){
            // The wheel turns around the axle in the eaves.
            var center=peak+Y*.029f;
            Timber(center-Z*.431f,center+Z*.214f,.137f,Bark,false);
            Ring(center+Z*.078f,X,Y,.612f,.076f,indigo);
            Ring(center+Z*.081f,X,Y,.856f,.038f,Gold);
            for(int j=0;j<12;j++){
                float a=j*Tau/12;
                var d=Axis(a);
                m.Quill(center+d*.166f+Z*.097f,center+d*.957f+Z*.097f,
                    Axis(a+1.57f)*.143f,Z*.097f,j%3==0?Cream:Teal,Spindle);
            }
            Orb(center+Z*.244f,.122f,Gold,Metal);
            return;
        }
        var spindle=peak+Y*.12f;
        Timber(spindle-X*1.388f,spindle+X*1.388f,.088f,Old);
        for(int j=-1;j<=1;j++){
            var center=spindle+X*j*.811f;
            var r=j==0?.367f:.276f;
            Timber(center-X*.271f,center+X*.271f,r,j==0?Rose:accent,false,1,Fibre);
            for(int s=-1;s<=1;s+=2){
                Ring(center+X*.251f*s,Z,Y,r+.037f,.069f,Gold);
                Timber(center+X*.244f*s,center+X*.312f*s,r+.048f,Oak,false);
            }
            if(fine)for(int i=-2;i<=2;i++)Ring(center+X*i*.079f,Z,Y,r+.004f,
                .019f,i%2==0?ShellPink:Rope,Fibre,15);
        }
        Trace(t=>spindle+V(1.196f*t,-1.371f*t,.364f-.232f*t),11,.026f,Rose,Fibre);
    }
    const int Spindle=34;
    void DyeMark(int roll,System.Func<float,float,Vector3> cloth,Color tone){
        if(design==0 && roll==2)return;
        if(design==1 && (roll==1 || roll==3)){
            for(int j=0;j<5;j++){
                float t=.168f+j*.154f;
                var pad=cloth(.247f*Sin(j*2.713f+roll),t)+Z*.029f;
                m.Oval(pad,V(.054f,.046f,.016f),Cream,Silk,7,4);
                for(int k=-1;k<=1;k++)
                    m.Oval(pad+V(.046f*k,.081f-.018f*Abs(k),.007f),V(.018f,.024f,.011f),Cream,Silk,6,4);
            }
            return;
        }
        if(design==2){
            for(int k=0;k<3;k++){
                float t=.56f+.131f*k;
                int row=roll;
                Trace(u=>cloth(2*u-1,t+.034f*Cos((u+row)*PI*2.49f))+Z*.035f,9,.018f,
                    k==1?C(0xfa6828):Gold,Silk);
            }
            return;
        }
        for(int t=1;t<=3;t++){
            var c=cloth(0,t*.227f)+Z*.041f;
            m.Quill(c-Y*.151f,c+Y*.151f,X*.118f,Z*.031f,tone,Silk);
        }
    }

    void Almanac(Vector3 pivot){
        // Both pivots sit on a carved base. The front mail slot and the
        // approach beside it remain open even on the smallest island.
        var center=pivot-Y*2.841f;
        m.Tube(center-Y*.317f,center+Y*.102f,1.791f,1.674f,Night,18,Rock,fine);
        Ring(center+Y*.106f,X,Z,1.586f,.063f,Gold,Metal,36);
        if(fine){
            for(int j=0;j<24;j++){
                float a=Tau*j/24;
                var dir=Rad(a);var edge=Vector3.Cross(Y,dir);
                var root=center+dir*.896f+Y*.114f;
                m.Quill(root,root+dir*(j%3==0?.601f:.32f),edge*.069f,Y*.061f,
                    j%3==0?Gold:warm,Metal);
            }
        }
        for(int s=-1;s<=1;s+=2){
            var post=pivot+X*s*1.79f;
            Timber(post+Y*.026f-Z*.327f,post+Y*.023f+Z*.43f,.073f,Bark,false);
            Medallion(post+Z*.446f,.166f,6,Night,Gold);
            if(fine){
                for(int j=0;j<4;j++){
                    var step=post-Y*(1.291f+.318f*j);
                    Ring(step,X,Z,.16f,.022f,Gold,Metal,13);
                }
            }
        }
        if(design==0){
            // Eight celestial markers and the guardian light at the centre.
            for(int j=0;j<8;j++){
                float a=PI*(j+.5f)*.25f;
                var edge=Axis(a+PI*.5f);var dir=Axis(a);
                var q=pivot+dir*1.937f;
                m.Quill(q-dir*.424f,q+dir*.69f,edge*.186f,Z*.173f,Gold,Metal);
                Orb(q+Z*.151f,.128f,Flame,Lamp);
                if(fine){
                    for(int side=-1;side<=1;side+=2){
                        var across=edge*side;
                        m.Facet(q+dir*.342f,q+across*.228f,q-dir*.173f,accent,Glaze);
                        m.Quill(q-dir*.422f,q+across*.51f-dir*.284f,
                            dir*.119f,-Z*.142f,Cream,Glaze);
                    }
                }
            }
            Ring(pivot,X,Y,2.281f,.046f,accent,Metal,44);
            return;
        }
        if(design==1){
            // A frozen bowl with an upside-down miniature of the mast.
            var sky=pivot+Y*.147f-Z*.481f;
            for(int i=-2;i<=2;i++){
                float a=i*.652f;
                var dir=Axis(a+PI*.5f);
                var tip=sky+dir*2.716f;
                var stalk=sky+dir*1.414f;
                Timber(stalk,tip,.051f,Cream,false,.614f,Metal);
                for(int s=-1;s<=1;s+=2){
                    var twig=dir*.651f+Axis(a)*s*.673f;
                    m.Quill(stalk+dir*.306f,stalk+dir*.327f+twig,Axis(a)*.102f,Z*.173f,Aqua,Glaze);
                }
                Orb(tip,.09f,Aqua,Firefly);
            }
            var dish=center+Y*.261f;
            Timber(dish-Y*.121f,dish,1.337f,Teal,false,1,Water);
            Ring(dish,X,Z,1.348f,.053f,Cream);
            var hull=dish+V(.713f,.348f,.436f);
            BoardBox(hull,V(.661f,.057f,.216f),Gold,false,Glaze);
            Timber(hull,hull-Y*.319f,.019f,Gold,false);
            m.Facet(hull+Y*.047f,hull-Y*.316f,hull+X*.256f-Y*.044f,Cream,Paper);
            return;
        }
        var tide=center+V(0,.393f,.133f);
        for(int s=-1;s<=1;s+=2){
            Vector3 Wave(float u){
                float a=4.23f*u;
                return tide+V(s*(1.724f+.63f*u+.473f*Sin(a)),1.367f*u-.46f*Cos(a)+.276f,.528f*u);
            }
            Trace(Wave,14,.093f,Teal,Glaze);
            Trace(t=>Wave(t)+V(.102f*s,-.024f,.043f),14,.023f,Cream);
            m.Oval(Wave(1),V(.141f,.236f,.147f),Aqua,Firefly,9,6);
        }
        // The tide is measured in a glass vial, visible from the post.
        var q0=tide+V(.923f,-.027f,1.061f);
        Timber(q0-Y*.296f,q0,.318f,Old,true,.911f);
        m.Oval(q0+Y*.276f,V(.243f,.293f,.241f),Aqua,Glaze,fine?13:7,fine?9:5);
        Timber(q0+Y*.501f,q0+Y*.761f,.093f,Teal,false,.835f,Glaze);
        Ring(q0+Y*.348f,X,Z,.241f,.012f,Cream,Water);
        Timber(q0+Y*.748f,q0+Y*.861f,.081f,Cedar,false);
        Ring(q0+Y*.742f,X,Z,.088f,.027f,Gold);
    }
}
