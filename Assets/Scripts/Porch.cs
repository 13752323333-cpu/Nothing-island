using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The house and the door in the reed bed were made from the same mould.
// Keep the original jambs, sill contact and navigation hull.
internal static partial class RelicWork {
    internal static void Porch(ForestMesh m){
        void Slat(float x,float y,float z,float w,float h,float d,Color c,int mark=Timber)=>
            m.Box(new Vector3(x,y,z),new Vector3(w,h,d),c,mark,false);

        // A course of curved rain tiles, lifted corners and capped barrels.
        Vector3 Eave(float x,float along){
            float lip=Abs(along);
            return new Vector3(x,2.932f+.123f*Pow(Abs(x)*.803f,4)-.247f*lip-.044f*Sin(lip*PI),along*.569f);
        }
        const int rows=15;
        for(int face=-1;face<=1;face+=2){
            m.Enamel(36,7,(u,v)=>Eave(Lerp(-1.274f,1.274f,u),v*face),
                (u,v)=>Color.Lerp(Dark,Teal,v),Glaze);
            var across=face<0?Z:-Z;
            Line(m,u=>Eave(Lerp(-1.284f,1.284f,u),face)-Y*.033f,.046f,.046f,Wood,Timber,36,8);
            Line(m,u=>Eave(Lerp(-1.284f,1.284f,u),face)-Y*.043f-across*.047f,.009f,.009f,Aged,Gilt,36);
            for(int j=0;j<rows;j++){
                float x=(j-7)*.176f;
                m.Enamel(8,8,(u,v)=>Eave(x+.048f*Cos(v*PI),face*u)+Y*(.013f+.062f*Sin(v*PI)),
                    (u,v)=>Color.Lerp(Dark,Jade,.19f+.23f*Sin(PI*v)),Glaze);
                var end=Eave(x,face)-across*.009f;
                m.Oval(end,new Vector3(.055f,.054f,.02f),Teal,Glaze,9,6);
                m.SeaRing(end-across*.012f,X,Y,.047f,.005f,Brass,Gilt,14,4);
                var bud=end-across*.021f;
                m.Oval(bud,new Vector3(.017f,.017f,.006f),j%2==0?Brass:Jade,Glaze,8,4);
            }
        }
        Line(m,u=>Eave(Lerp(-1.314f,1.314f,u),0)+Y*.041f,.07f,.07f,Dark,Glaze,30,9);
        for(int s=-1;s<=1;s+=2){
            var end=Eave(s*1.296f,0);
            Line(m,u=>end+X*(s*.17f*Sin(PI*.95f*u))+Y*(.036f+.221f*u),
                .076f,.012f,Teal,Glaze,12,7);
            m.Oval(end+Y*.254f,Vector3.one*.031f,Gold,Gilt,9,6);
            // Deep russet jambs and mortised brackets behind the lintel.
            float x=.779f*s;
            Slat(x,1.275f,-.124f,.121f,2.5f,.084f,Wood);
            Slat(x,1.286f,-.174f,.066f,2.14f,.022f,Bark);
            Slat(x-.057f*s,1.286f,-.16f,.011f,2.13f,.016f,Aged,Gilt);
            Slat(x,.147f,-.017f,.245f,.265f,.424f,Ash,Rock);
            for(int j=0;j<3;j++){
                float width=.198f+.076f*j;
                Slat(x,.265f+.036f*j,-.041f,.247f-.033f*j,.036f,.359f-.056f*j,j==1?Brass:Teal);
                Slat(x,2.395f+j*.092f,.006f,width,.083f,.493f+.173f*j,j==1?Teal:Wood);
                Slat(x,2.378f+.092f*j,-.246f-.088f*j,width*.817f,.014f,.026f,Gold,Gilt);
            }
            m.StemArc(X*x+Y*2.085f-Z*.151f,X*x+Y*2.416f-Z*.266f,
                X*x+Y*2.61f-Z*.512f,.055f,.029f,Maple,8,Timber);
            Seal(m,new Vector3(x,2.56f,-.423f),X,Y,.074f,Teal);
        }
        // Small lattice window above the child's reach.
        Slat(.067f,2.164f,-.062f,1.177f,.285f,.026f,Bark);
        Slat(.067f,2.164f,-.079f,1.124f,.249f,.016f,C(0xe9a45d),Lining);
        for(int j=-5;j<=5;j++){
            float x=.067f+.104f*j;
            Slat(x,2.164f,-.093f,.017f,.258f,.018f,Wood);
            for(int s=-1;s<=1;s+=2)
                Slat(x+.021f*s,2.164f+s*.066f,-.094f,.036f,.014f,.017f,Wood);
        }
        for(int s=-1;s<=1;s+=2){
            Slat(.067f,2.164f+s*.135f,-.098f,1.172f,.029f,.037f,Maple);
            Slat(.067f,2.164f+s*.121f,-.119f,1.151f,.004f,.007f,Brass,Gilt);
        }
        var stamp=new Vector3(.067f,2.164f,-.112f);
        m.Oval(stamp,new Vector3(.138f,.138f,.02f),Dark,Glaze,18,7);
        Seal(m,stamp-Z*.019f,X,Y,.128f,Gold);
        // Knife marks record seven summers. The last one is taller than the handle.
        for(int i=0;i<7;i++){
            var a=new Vector3(-.786f,.762f+i*.117f,-.186f);
            var b=a+X*(i%3==0?.054f:.032f)+Y*.006f;
            Rail(m,a,b,.0038f,Gold,Gilt,5);
            m.Oval(a-X*.021f,Vector3.one*.008f,C(RainBell.Pigment(i)),Glaze,7,4);
        }
        // Lower half of the plate, with the actual key's tooth profile.
        var lockAt=new Vector3(.446f,.716f,-.064f);
        m.Oval(lockAt,new Vector3(.145f,.166f,.025f),Teal,Glaze,25,10);
        m.SeaRing(lockAt-Z*.021f,X,Y,.128f,.011f,Brass,Gilt,40,7);
        m.Oval(lockAt-Z*.023f,new Vector3(.113f,.112f,.019f),Aged,Copper,25,10);
        m.SeaRing(lockAt-Z*.032f,X,Y,.099f,.004f,Gold,Gilt,40,5);
        Teeth(m,lockAt-X*.078f+Y*.034f-Z*.045f,X,-Y,.258f,true);
        // The sill carries two parallel scratches where the chair was dragged.
        Slat(0,.027f,-.248f,1.478f,.091f,.532f,C(0x865435));
        Slat(0,.011f,-.514f,1.499f,.115f,.033f,Maple);
        for(int s=-1;s<=1;s+=2){
            var p=new Vector3(-.068f+s*.257f,.077f,-.511f);
            Line(m,u=>p+Z*(u*.442f)+X*(u*(.027f+.007f*Sin(10*u+s))),.014f,.008f,Bark,Timber,14,6);
            Line(m,u=>p+Z*(u*.443f)+X*(u*(.027f+.007f*Sin(10*u+s)))+Y*.009f,.0055f,.002f,C(0xffce91),Timber,12,5);
            Slat(.623f*s,.019f,-.536f,.089f,.059f,.016f,Aged,Copper);
        }
        // Inside, a sliding bolt, two keepers and a single worn stop.
        Slat(.356f,1.185f,.113f,.762f,.05f,.077f,Aged,Copper);
        for(int i=0;i<2;i++)Slat(.137f+.536f*i,1.185f,.157f,.059f,.129f,.034f,Teal,Glaze);
        m.Oval(new Vector3(.382f,1.185f,.192f),Vector3.one*.046f,Brass,Gilt,12,6);
    }

    // The last half metre of the spring used to count as swimming even
    // with both feet on the bottom. Keep each rise below the capsule's
    // 22 cm step offset. Only the broad stone blocks are colliders.
    internal static void Doorsteps(ForestMesh m){
        float[] tops={-.084f,-.251f,-.416f,-.579f,-.736f,-.809f};
        for(int i=0;i<tops.Length;i++){
            float shift=.066f*Sin(3.22f*i+1);
            float half=.987f+.041f*Sin(4.1f*i)+.055f*i;
            var top=new Vector3(shift,tops[i],-.661f-i*.508f);
            Color stone=i%2==0?C(0x5f7775):C(0x576769);
            m.Box(top-Y*.252f,new Vector3(half*2,.504f,.513f),stone,Rock);
            // A shallow lip picked out in worn pale stone.
            m.Box(top-Z*.247f-Y*.028f,new Vector3(half*1.85f,.026f,.026f),C(0x8ba098),Rock,false);
            for(int s=-1;s<=1;s+=2){
                var end=top+X*(s*(half-.145f));
                var dye=s==1?Teal:Maple;
                m.SeaRing(end+Y*.001f,X,Z,.074f,.008f,dye,Glaze,26,6);
                m.Oval(end+Y*.003f,new Vector3(.026f,.006f,.026f),Brass,Gilt,8,5);
                for(int j=0;j<4;j++){
                    var p=end+X*(s*(.117f+.051f*j))-Y*.128f+Z*(.173f*Sin(i*7+j*2));
                    m.Oval(p,new Vector3(.154f,.105f,.132f)*m.Range(.69f,1),C(0x394f49),Rock,9,5);
                    if((i+j)%2==0)continue;
                    Leaf(m,p,p+Y*.107f,p+Y*.153f+X*(s*.178f),Z*.039f,Y*.021f,
                        C(0x205747),C(0x78a260),Petal,false,5);
                }
            }
            // Pair of shallow scrapes pointing from the water to the sill.
            if(i<3){
                for(int s=-1;s<=1;s+=2){
                    var q=top+X*(s*.257f-.068f-shift);
                    Line(m,t=>q+Z*((t-.5f)*.427f)+X*(.012f*Sin(7*t+i)),
                        .007f,.004f,C(0xbfa57f),Rock,11,4);
                }
            }
        }
        m.Weight(0,0);
    }

    internal static void ReturnThread(ForestMesh m){
        for(int i=0;i<7;i++){
            float a=-.64f+.087f*i;
            var ray=X*Sin(a)-Y*Cos(a);
            m.SeaRing(ray*.125f,ray,Z,.025f,.0054f,i%2==0?Silk:Red,Braid,17,6);
        }
        var knot=X*(-.062f)-Y*.128f-Z*.014f;
        for(int s=-1;s<=1;s+=2){
            Line(m,t=>knot+.05f*X*s*Sin(PI*t)-Y*(.022f*Sin(Tau*t)+.024f*Sin(PI*t))
                -Z*(.013f*Sin(t*PI)),.006f,.005f,Red,Braid,22);
        }
        m.Oval(knot,Vector3.one*.017f,Silk,Braid,10,7);
        Tassel(m,knot,.125f,-.38f);
    }
}
