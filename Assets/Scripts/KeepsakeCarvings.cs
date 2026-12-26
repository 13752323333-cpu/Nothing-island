using UnityEngine;
using static ForestMesh;

// All coordinates are in metres, with the face toward -Z. The moving
// detail is baked in its own pivot space. Only its transform changes.
internal sealed partial class Keepsakes {
    sealed class Carving {
        public readonly Mesh body,detail;
        public readonly Vector3 pivot,travel,axis;
        public readonly float degrees;
        public Carving(int index,Tale story,bool sky){
            var maker=new Maker(index,sky);
            maker.Draw(story.form);
            body=maker.main.Bake(story.title);
            detail=maker.moving.Bake(story.title+" · 回响");
            pivot=maker.pivot;axis=maker.axis;travel=maker.travel;degrees=maker.degrees;
        }
    }

    sealed class Maker {
        public readonly ForestMesh main=new ForestMesh(83,ForestMesh.Detail.Close),moving=new ForestMesh(17,ForestMesh.Detail.Close);
        public Vector3 pivot,travel,axis;
        public float degrees;
        ForestMesh m;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward,O=Vector3.zero;
        static readonly Color gold=C(0xe4ad58),oak=C(0x88462e),paper=C(0xffedbf),ink=C(0x293244);
        readonly Color silk,light;
        readonly int chapter,fabric,metal,lit;
        public Maker(int index,bool sky){
            chapter=index<OriginalCount?index/PerChapter:SeaStart+(index-OriginalCount)/2;
            bool sea=chapter>=SeaStart&&chapter<SkyStart;
            m=main;
            silk=C(Dye[chapter]);light=Color.Lerp(silk,Color.white,.56f);
            fabric=sky?1:sea?14:8;
            metal=sky?1:sea?5:2;
            lit=sky?3:sea?4:10;
        }
        void Hinge(Vector3 at,Vector3 direction,float turn,Vector3 slide=default){
            m=moving;pivot=at;axis=direction;degrees=turn;travel=slide;
        }
        static Vector3 V(float x,float y,float z=0)=>new Vector3(x,y,z);
        static Vector3 Dial(float a)=>X*Mathf.Cos(a)+Y*Mathf.Sin(a);
        int Surface(Color c)=>c==light?lit:c==gold?metal:fabric;
        void Rod(Vector3 a,Vector3 b,float r,Color c,float end=-1,int sides=8)=>
            m.Tube(a-pivot,b-pivot,r,end<0?r:end,c,sides,Surface(c),false);
        void Block(Vector3 at,float x,float y,float z,Color c)=>m.Box(at-pivot,V(x,y,z),c,Surface(c),false);
        void Bead(Vector3 at,float x,float y,float z,Color c)=>m.Oval(at-pivot,V(x,y,z),c,Surface(c),10,6);
        void Ring(Vector3 at,float radius,Color c,bool flat=false,float tube=.018f)=>
            m.Hoop(at-pivot,X,flat?Z:Y,radius,tube,c,Surface(c),18);
        void Tri(Vector3 a,Vector3 b,Vector3 d,Color c)=>m.Facet(a-pivot,b-pivot,d-pivot,c,Surface(c));
        void Plate(Vector3 q,float r,Color c)=>Rod(q+Z*.023f,q-Z*.023f,r,c,-1,24);
        // Inlays share the pivot, material and motion of the surface beneath.
        void Inlay(Vector3 root,Vector3 length,Vector3 half,Vector3 curve,Color a,Color b)=>
            m.Vane(root-pivot,length,half,curve,a,b,Surface(a));
        void Tea(Vector3 q,Color c,int side){
            Rod(q-Y*.17f,q+Y*.09f,.127f,c,.2f,16);
            Ring(q+Y*.09f,.2f,gold,true,.012f);
            Rod(q+Y*.09f,q+Y*.096f,.172f,oak,-1,16);
            Ring(q+X*side*.205f-Y*.02f,.087f,c);
            Rod(q-Y*.2f,q-Y*.17f,.223f,paper,.258f,16);
            Ring(q-Y*.167f,.244f,gold,true,.007f);
            for(int j=0;j<8;j++){
                var d=Rad(j*Mathf.PI*.25f);
                Inlay(q+d*.144f-Y*.14f,Y*.193f+d*.054f,Vector3.Cross(d,Y)*.043f,d*.009f,gold,paper);
            }
        }
        void Seat(Vector3 q){
            Block(q,.43f,.07f,.43f,oak);
            for(int i=-1;i<=1;i+=2){
                Rod(q+V(i*.17f,-.39f,-.17f),q+V(i*.17f,0,-.17f),.027f,oak);
                Rod(q+V(i*.17f,-.39f,.17f),q+V(i*.17f,.47f,.21f),.028f,oak);
            }
            Block(q+V(0,.39f,.2f),.44f,.11f,.05f,silk);
            Bead(q+V(0,.39f,.164f),.05f,.04f,.018f,light);
        }
        void Flame(Vector3 a){
            Bead(a,.061f,.122f,.059f,light);
            Rod(a,a+V(.046f,.2f),.063f,silk,.002f);
        }
        void Feather(Vector3 v,Vector3 d,float w,Color c){
            var s=Vector3.Cross(Z,d).normalized*w;
            Inlay(v,d,s,-Z*.038f,c,Color.Lerp(c,paper,.58f));
            Vector3 Spine(float f)=>v+d*f-Z*((.039f*4*f*(1-f))+.27f*w*Mathf.Sin(f*Mathf.PI));
            for(int j=0;j<8;j++){
                float t=j*.125f;
                Rod(Spine(t),Spine(t+.125f),.006f,gold,-1,5);
                if(j>0 && j<7)for(int k=-1;k<=1;k+=2){
                    float u=t+.138f;
                    Rod(Spine(t),v+d*u+s*(k*Mathf.Sin(u*Mathf.PI))-Z*(.152f*u*(1-u)),.004f,paper,.001f,4);
                }
            }
        }
        public void Draw(Form form){
            const float tau=2*Mathf.PI;
            switch(form){
            case Form.Drum:
                Rod(-Y*.22f,Y*.22f,.37f,silk,-1,20);
                for(int s=-1;s<=1;s+=2){
                    Rod(Y*s*.21f,Y*s*.25f,.39f,paper,-1,24);
                    Ring(Y*s*.2f,.39f,gold,true,.026f);
                    Ring(Y*s*.252f,.324f,gold,true,.006f);
                    for(int k=0;k<8;k++){
                        var dir=Rad(tau*(k+.5f)/8);
                        Inlay(Y*s*.253f+dir*.079f,dir*.227f,Vector3.Cross(Y,dir)*.05f,Y*s*.004f,silk,gold);
                        Bead(Y*s*.188f+dir*.398f,.021f,.021f,.021f,gold);
                    }
                }
                for(int k=0;k<16;k++)
                    Rod(Rad(k*tau/16)*.39f+Y*(k%2==0?.2f:-.2f),Rad((k+1)*tau/16)*.39f+Y*(k%2==0?-.2f:.2f),.011f,oak);
                Hinge(V(.49f,.39f),Z,-47);
                Rod(V(.49f,.39f),V(-.05f,.32f),.023f,oak);
                Bead(V(-.05f,.32f),.079f,.079f,.079f,light);break;
            case Form.Stamp:
                Block(-Y*.14f,.68f,.13f,.51f,oak);
                Block(-Y*.053f,.59f,.051f,.44f,silk);
                Hinge(O,Z,-14,Y*.26f);
                Rod(O,Y*.107f,.25f,gold,-1,20);
                Rod(Y*.107f,Y*.41f,.19f,oak,.066f);
                Ring(Y*.114f,.19f,gold,true,.012f);
                Ring(Y*.346f,.097f,gold,true,.012f);
                for(int j=0;j<8;j++){
                    var d=Rad(tau*j/8);
                    Inlay(d*.189f+Y*.129f,Y*.187f-d*.077f,Vector3.Cross(d,Y)*.034f,d*.008f,gold,paper);
                }
                Bead(Y*.48f,.196f,.139f,.18f,oak);
                Bead(V(0,.47f,-.17f),.039f,.046f,.024f,light);break;
            case Form.Shuttle:
                for(int s=-1;s<=1;s+=2){
                    var tip=V(s*.56f,.06f);
                    for(int k=-1;k<=1;k+=2)
                        Rod(tip,V(0,k*.17f),.034f,oak,.068f);
                    Rod(O,tip,.04f,gold);
                }
                Hinge(O,X,148);
                for(int k=-5;k<=5;k++)
                    m.Hoop(X*(k*.036f),Y,Z,.108f,.021f,C(0xcb3929),16,12);
                Rod(-Z*.11f,V(.46f,-.2f,-.17f),.021f,light);break;
            case Form.Paddle:
                Block(O,.57f,.11f,.32f,oak);
                Ring(O,.084f,gold);
                Hinge(O,Z,-51);
                Rod(V(.61f,-.16f),V(-.28f,.08f),.037f,oak);
                Rod(V(.6f,-.23f),V(.63f,-.09f),.04f,gold);
                Feather(V(-.24f,.067f),V(-.51f,.14f),.17f,silk);break;
            case Form.WateringCan:
                Rod(-Y*.27f,Y*.19f,.29f,silk,.25f,16);
                Ring(Y*.19f,.25f,gold,true);
                Ring(-Y*.24f,.292f,gold,true,.011f);
                for(int j=0;j<9;j++){
                    var d=Rad(tau*(j+.25f)/9);
                    Inlay(d*.292f-Y*.215f,Y*.344f-d*.03f,Vector3.Cross(d,Y)*.075f,d*.012f,paper,gold);
                }
                Ring(X*.26f,.21f,oak,false,.031f);
                Rod(-X*.24f-Y*.14f,V(-.57f,.23f),.083f,silk,.044f);
                Rod(V(-.57f,.23f),V(-.63f,.3f),.046f,gold,.12f);
                Hinge(-Y*.27f,Y,0,-Y*.19f);
                for(int j=-1;j<=1;j++)Bead(V(j*.12f,-.32f-.045f*j,-.17f),.024f,.046f,.024f,light);
                break;
            case Form.Ticket:
                for(int k=0;k<2;k++){
                    if(k==1)Hinge(-Y*.16f,Z,24,V(.19f,.12f));
                    var mid=X*(k==0?-.213f:.213f);
                    Block(mid,.409f,.49f,.06f,paper);
                    Block(mid-Y*.13f-Z*.041f,.41f,.057f,.019f,silk);
                    for(int j=-1;j<=1;j++)Block(mid+X*j*.072f+Y*.07f-Z*.041f,.026f,.13f,.021f,ink);
                    for(int j=-3;j<=3;j++)Bead(mid+V((k==0?1:-1)*.193f,j*.061f,-.03f),.014f,.014f,.01f,gold);
                }
                break;
            case Form.Teapot:
                Bead(O,.33f,.258f,.31f,silk);
                Ring(X*.31f,.166f,gold,false,.029f);
                Rod(-X*.24f,V(-.49f,.09f),.089f,paper,.055f);
                Rod(V(-.49f,.09f),V(-.54f,.21f),.055f,paper,.072f);
                Ring(-Y*.208f,.169f,gold,true);
                for(int j=0;j<12;j++){
                    var dir=Rad(j*tau/12);
                    var wide=Vector3.Cross(dir,Y);
                    Inlay(dir*.228f-Y*.19f,Y*.36f,wide*.067f,dir*.112f,gold,paper);
                }
                Hinge(Y*.21f,Z,13,Y*.147f);
                Bead(Y*.23f,.233f,.059f,.225f,paper);
                Bead(Y*.31f,.055f,.06f,.055f,light);break;
            case Form.Compass:case Form.Clock:{
                bool compass=form==Form.Compass;
                Plate(O,.411f,gold);Plate(-Z*.042f,.366f,compass?ink:paper);
                Ring(Y*.477f,.082f,gold);Ring(-Z*.07f,.333f,silk,false,.009f);
                for(int i=0;i<12;i++){
                    var d=Dial(tau*i/12);Rod(d*(i%3==0?.236f:.277f)-Z*.073f,d*.313f-Z*.073f,.014f,gold);
                }
                for(int j=0;j<8;j++){
                    var ray=Dial(tau*j/8);
                    Inlay(ray*.044f-Z*.069f,ray*(j%2==0?.177f:.108f),Vector3.Cross(ray,Z)*.027f,-Z*.003f,gold,silk);
                }
                if(!compass)Rod(-Z*.083f,V(-.17f,.098f,-.083f),.025f,ink);
                Hinge(O,Z,compass?158:-108);
                var q=-Z*.115f;
                Tri(q+Y*.32f,q+X*.048f,q-X*.048f,compass?silk:oak);
                Tri(q-Y*(compass?.285f:.08f),q+X*.048f,q-X*.048f,light);
                Bead(q,.046f,.046f,.04f,gold);break;
            }
            case Form.Lamp:case Form.Candle:{
                bool lamp=form==Form.Lamp;
                Rod(-Y*.39f,-Y*.31f,.23f,oak,.29f,16);
                Ring(-Y*.315f,.28f,gold,true);
                if(lamp){
                    for(int i=0;i<6;i++){
                        var v=Rad(i*tau/6)*.206f;
                        Rod(v-Y*.31f,v+Y*.22f,.018f,gold);
                    }
                    Rod(Y*.21f,Y*.39f,.314f,silk,.105f,12);
                    Ring(Y*.475f,.089f,gold);
                }else{
                    Rod(-Y*.31f,Y*.17f,.142f,paper,-1,18);
                    Rod(Y*.17f,Y*.225f,.012f,ink);
                    for(int i=0;i<5;i++)Bead(Rad(i*1.26f)*.134f+Y*.11f,.033f,.081f+.033f*Mathf.Sin(i),.034f,paper);
                    Ring(-Y*.19f,.151f,silk,true);
                }
                var p=lamp?-Y*.14f:Y*.21f;
                Hinge(p,Z,-16,Y*.051f);Flame(p+Y*.082f);break;
            }
            case Form.Chair:
                if(chapter!=4){
                    Seat(O);
                    Hinge(Y*.054f,Z,37,V(-.26f,.33f,-.12f));
                    Feather(V(-.16f,.042f,-.016f),V(.312f,.041f,.08f),.07f,light);
                    break;
                }
                Seat(-X*.275f);
                Hinge(X*.34f,Y,-18,-X*.139f);Seat(X*.34f);break;
            case Form.Cup:
                if(chapter==0 || chapter==SeaStart+5){
                    Tea(O,silk,-1);
                    Hinge(Y*.11f,Z,14,Y*.148f);
                    for(int k=0;k<3;k++){
                        var prev=V((k-1)*.08f,.128f);
                        for(int j=1;j<=8;j++){
                            var p=V((k-1)*.08f+.029f*Mathf.Sin(j*.8f+k),.128f+.039f*j);
                            Rod(prev,p,.015f-j*.0013f,light);prev=p;
                        }
                    }
                    break;
                }
                Tea(-X*.28f,silk,-1);
                Hinge(X*.35f,Z,12,V(-.178f,.046f));Tea(X*.35f,paper,1);break;
            case Form.Glass:
                Ring(O,.075f,gold,true);
                Hinge(O,Z,180);
                for(int i=-1;i<=1;i+=2){
                    Rod(Y*i*.36f,Y*i*.43f,.283f,oak,.267f,16);
                    Rod(O,Y*i*.353f,.034f,silk,.222f,16);
                    Ring(Y*i*.31f,.203f,gold,true);
                }
                for(int i=0;i<3;i++){
                    var d=Rad(i*tau/3)*.245f;
                    Rod(d-Y*.37f,d+Y*.37f,.019f,gold);
                }
                Bead(V(0,-.26f,-.146f),.136f,.067f,.043f,light);break;
            case Form.Bell:
                Ring(Y*.382f,.102f,gold);
                Rod(-Y*.21f,Y*.11f,.279f,gold,.173f,16);
                Bead(Y*.117f,.174f,.174f,.174f,silk);
                Ring(-Y*.211f,.281f,gold,true,.039f);
                Hinge(Y*.092f,Z,21);
                Rod(O,-Y*.38f,.015f,ink);
                Bead(-Y*.37f,.076f,.078f,.078f,light);break;
            case Form.Book:case Form.Box:{
                bool book=form==Form.Book;
                float w=book?.68f:.82f,h=book?.87f:.55f,d=book?.16f:.48f;
                Block(O,w,h,d,book?paper:oak);
                Block(Z*(d*.5f),w+.05f,h+.04f,.04f,silk);
                for(int i=-1;i<=1;i+=2)Block(X*i*(w*.5f),.04f,h+.036f,d,gold);
                if(book){
                    Feather(V(-.16f,-.26f,-.092f),V(.29f,.52f),.14f,silk);
                    Block(V(.22f,-.45f),.054f,.19f,.02f,light);
                }else Bead(V(0,0,-.26f),.154f,.12f,.054f,light);
                Hinge(V(-w*.5f,0,-d*.5f),Y,113);
                Block(-Z*(d*.5f+.028f),w+.041f,h+.034f,.05f,silk);
                Ring(-Z*(d*.5f+.06f),.142f,gold);
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2){
                    var corner=V(a*(w*.5f-.035f),b*(h*.5f-.035f),-d*.5f-.061f);
                    Rod(corner,corner-X*a*.13f,.009f,gold);
                    Rod(corner,corner-Y*b*.13f,.009f,gold);
                    Inlay(corner,V(-a*.096f,-b*.096f),V(a*.026f,-b*.026f),-Z*.009f,gold,paper);
                }
                Bead(-Z*(d*.5f+.07f),.057f,.085f,.031f,light);break;
            }
            case Form.Frame:case Form.Mirror:case Form.Locket:{
                if(form==Form.Frame){
                    for(int i=-1;i<=1;i+=2){
                        Block(X*i*.47f,.081f,.78f,.08f,oak);
                        Block(Y*i*.35f,.95f,.081f,.076f,gold);
                    }
                    Block(O,.86f,.63f,.03f,silk);
                    for(int i=-1;i<=1;i+=2)Tri(V(-.41f,-.31f,-.02f),V(.15f*i,.07f*i,-.025f),V(.41f,-.31f,-.02f),i==1?ink:oak);
                }else{
                    Plate(O,.343f,gold);Plate(-Z*.042f,.301f,silk);
                    Ring(-Z*.071f,.278f,gold,false,.011f);
                    if(form==Form.Mirror)Rod(-Y*.31f,-Y*.68f,.063f,gold,.036f);
                    else{
                        Ring(Y*.398f,.061f,gold);
                        Bead(-Z*.083f,.117f,.163f,.04f,paper);
                        Hinge(-X*.334f-Z*.09f,Y,139);
                        Plate(-Z*.102f,.332f,gold);Plate(-Z*.142f,.267f,silk);
                        Bead(-Z*.171f,.082f,.11f,.038f,light);break;
                    }
                }
                Hinge(O,Z,33,V(.19f,.08f));
                Bead(V(-.14f,.105f,-.083f),.089f,.089f,.019f,light);break;
            }
            case Form.Leaf:{
                var stem=V(-.204f,-.364f);
                Rod(V(-.279f,-.531f),stem,.018f,oak);
                Hinge(stem,Z,-29);
                Vector3 Edge(int j,int side){
                    float f=j/12f;
                    float w=side*.246f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*f)),.75f)*(j%2==0?1:.93f);
                    return stem+V(.425f*f+w,.86f*f-.52f*w,w*w*1.62f-.088f*Mathf.Sin(f*Mathf.PI));
                }
                for(int i=0;i<12;i++){
                    var a=Edge(i,0);var b=Edge(i+1,0);
                    Rod(a,b,.011f,i>8?light:oak);
                    for(int j=-1;j<=1;j+=2){
                        var u=Edge(i,j);var v=Edge(i+1,j);
                        var dye=Color.Lerp(silk,paper,.11f*(j+1)+i*.022f);
                        if(i>0)Tri(a,u,v,dye);
                        if(i<11)Tri(b,a,v,dye);
                        if(i%2==0&&i<10)Rod(a,Edge(i+2,j),.008f,gold,.003f);
                    }
                }
                break;
            }
            case Form.Pen:{
                var d=V(.48f,.88f);
                var side=V(.88f,-.48f);
                Rod(-d*.299f,d*.47f,.062f,ink,.077f,14);
                Rod(d*.455f,d*.54f,.083f,gold,.046f,12);
                Rod(-d*.37f,-d*.29f,.049f,gold,.072f);
                Rod(d*.46f-Z*.084f,d*.19f-Z*.084f,.016f,gold);
                Tri(-d*.37f+side*.066f,-d*.37f-side*.066f,-d*.56f,gold);
                Rod(-d*.41f-Z*.009f,-d*.55f-Z*.009f,.006f,ink);
                Hinge(-d*.29f,Z,8,d*.13f);
                Rod(d*.02f,d*.08f,.079f,silk);
                Bead(-d*.563f,.027f,.045f,.027f,light);break;
            }
            case Form.Plane:{
                var nose=V(.66f,.17f);
                Tri(V(-.5f,-.024f),V(0,-.201f),nose,paper);
                Tri(-X*.33f,nose,V(-.23f,.35f,.62f),silk);
                Hinge(-Y*.03f,X,36);
                Tri(-X*.33f,nose,V(-.29f,.038f,-.62f),light);
                Tri(V(-.29f,.038f,-.62f),nose,V(-.26f,-.018f,-.63f),gold);break;
            }
            case Form.Bird:{
                var breast=V(.137f,-.13f);
                var neck=V(.323f,.384f);
                Tri(breast,neck,V(.287f,.036f),paper);
                Tri(neck,V(.298f,.283f),V(.53f,.234f),gold);
                Bead(V(.331f,.32f,-.015f),.019f,.02f,.02f,ink);
                Tri(V(-.58f,.18f),V(-.18f,-.174f),O,gold);
                Tri(V(-.18f,-.174f),V(.287f,.036f),O,silk);
                Tri(breast,V(-.18f,-.174f),V(.287f,.036f),paper);
                Tri(breast,V(-.18f,-.174f),V(-.33f,.39f,.54f),paper);
                Hinge(breast,X,51);
                Tri(breast,V(-.18f,-.174f),V(-.43f,.25f,-.63f),silk);
                Tri(breast,V(-.43f,.25f,-.63f),V(-.26f,.25f,-.58f),light);break;
            }
            case Form.Kite:
                for(int i=-1;i<2;i+=2){
                    var a=V(.4f*i,.096f);
                    Tri(a,Y*.52f,O,i==1?silk:paper);Tri(a,-Y*.42f,O,i==1?gold:silk);
                    Rod(a,Y*.52f,.014f,gold);Rod(a,-Y*.42f,.015f,oak);
                }
                Bead(O,.051f,.053f,.04f,light);
                Hinge(-Y*.42f,Z,34);
                for(int i=0;i<3;i++){
                    var d=V(.04f*i,-.42f-.105f*i);
                    Rod(d,d+V(.04f,-.105f),.009f,oak);
                    for(int j=-1;j<=1;j+=2)Tri(d,d+V(.071f*j,.056f),d+V(.065f*j,-.045f),silk);
                }
                break;
            case Form.Spool:
                Rod(-Y*.29f,Y*.29f,.22f,silk);
                for(int i=-1;i<2;i+=2)Rod(Y*i*.28f,Y*i*.34f,.3f,oak,-1,16);
                for(int i=0;i<11;i++)Ring(Y*(i-5)*.05f,.218f,i%5==0?gold:silk,true,.022f);
                Hinge(-X*.21f,Z,37);
                Rod(-X*.21f,V(-.45f,-.27f),.012f,silk);
                Bead(V(-.45f,-.27f),.05f,.07f,.05f,light);break;
            case Form.Boat:
                for(int i=-1;i<2;i+=2){
                    var a=V(0,-.1f,i*.19f);var b=V(0,-.32f,i*.09f);
                    for(int j=-1;j<=1;j+=2){
                        var tip=V(j*.61f,-.034f);
                        Tri(a,b,tip,oak);Rod(a,tip,.021f,gold);
                    }
                }
                Rod(-Y*.19f,Y*.52f,.019f,oak);
                Tri(Y*.39f,O,-X*.34f,paper);
                Hinge(O,Y,54);
                Tri(Y*.48f,V(.19f,.14f,-.107f),O,silk);
                Tri(V(.19f,.14f,-.107f),X*.47f,O,light);
                Tri(V(.19f,.14f,-.107f),X*.47f,Y*.48f,silk);break;
            case Form.Letter:
                Block(O,.89f,.58f,.035f,paper);
                for(int j=-1;j<=1;j+=2)Rod(V(j*.438f,-.282f,-.027f),-Z*.028f,.009f,oak);
                Hinge(Y*.287f,X,151);
                Tri(V(-.445f,.29f,-.024f),V(.445f,.29f,-.024f),V(0,-.08f,-.05f),silk);
                Bead(V(0,-.05f,-.061f),.084f,.084f,.024f,gold);
                Bead(V(0,-.05f,-.085f),.037f,.039f,.018f,light);break;
            case Form.Chime:
                Rod(V(-.4f,.33f),V(.4f,.33f),.035f,oak);
                for(int i=-1;i<=1;i+=2)Rod(V(.37f*i,.33f),Y*.56f,.012f,gold);
                Hinge(Y*.33f,Z,15);
                for(int i=-2;i<=2;i++){
                    var a=X*i*.152f;
                    Rod(a+Y*.33f,a+Y*.17f,.009f,ink);
                    Rod(a+Y*.17f,a-Y*(.52f-.12f*Mathf.Abs(i)),.041f,i==0?silk:gold);
                    Bead(a-Y*(.54f-.12f*Mathf.Abs(i)),.044f,.054f,.044f,light);
                }
                break;
            case Form.Umbrella:case Form.Fan:{
                bool fan=form==Form.Fan;
                var joint=fan?-Y*.39f:Y*.44f;
                if(fan)Bead(joint,.079f,.078f,.054f,gold);
                else{
                    Rod(-Y*.51f,Y*.48f,.023f,oak);
                    Ring(V(.078f,-.5f),.077f,gold);
                }
                Hinge(joint,fan?Z:Y,fan?25:146);
                Vector3 Edge(float t)=>joint+(fan?Dial(.32f+t*2.5f)*.83f:Rad(t*tau)*.61f-Y*.277f);
                for(int k=0;k<16;k++){
                    var a=Edge(k/16f);var b=Edge((k+1)/16f);
                    Tri(joint,a,b,k%2==0?silk:paper);
                    Rod(joint,a,.009f,gold);Rod(a,b,.011f,k%4==0?light:gold);
                }
                break;
            }
            case Form.Flower:case Form.Crown:{
                bool crown=form==Form.Crown;
                if(crown){
                    Ring(O,.427f,gold,true,.029f);
                    Ring(-Y*.087f,.417f,silk,true);
                }else{
                    Rod(-Y*.52f,Y*.12f,.023f,oak);
                    for(int i=-1;i<=1;i+=2)Feather(-Y*.32f,V(.27f*i,.25f),.084f,C(0x83ba78));
                }
                var o=crown?O:Y*.13f;
                if(!crown)Bead(o,.135f,.125f,.116f,light);
                Hinge(o,crown?Y:Z,75);
                for(int i=0;i<10;i++){
                    var d=Rad(i*tau/10);var v=crown?d*.426f:o+Dial(i*tau/10)*.227f;
                    if(crown){
                        var peak=v+Y*(i%2==0?.29f:.14f);
                        Tri(v,peak,Rad((i+1)*tau/10)*.426f,silk);Bead(peak,.04f,.05f,.04f,light);
                    }else Bead(v,.134f,.133f,.064f,i%2==1?silk:paper);
                }
                break;
            }
            case Form.Key:case Form.Anchor:{
                bool key=form==Form.Key;
                Ring(Y*.31f,key?.168f:.11f,gold);
                Rod(Y*.16f,-Y*.45f,.039f,key?gold:ink);
                if(key){
                    Block(V(.093f,-.381f),.19f,.063f,.08f,gold);
                    Block(V(.063f,-.253f),.13f,.053f,.08f,gold);
                }else{
                    Rod(V(-.3f,.143f),V(.3f,.143f),.031f,oak);
                    for(int i=-1;i<=1;i+=2){
                        var end=V(.39f*i,-.163f);
                        Rod(-Y*.45f,end,.061f,ink,.032f);
                        Tri(end+V(.056f*i,.16f),end-X*i*.16f,end-Y*.125f,gold);
                    }
                }
                Hinge(Y*.31f,Z,165);Bead(Y*.31f,.06f,.082f,.044f,light);
                Tri(Y*.42f,V(.31f,.61f),V(.28f,.48f),silk);break;
            }
            case Form.Mask:
                for(int i=-1;i<=1;i+=2){
                    var o=V(.174f*i,.05f);
                    Bead(o,.248f,.212f,.123f,silk);
                    Bead(o-Z*.115f,.137f,.062f,.034f,ink);
                    Tri(o+X*.214f*i,o+V(.299f*i,.383f),o+Y*.17f,gold);
                }
                Tri(-X*.211f,X*.211f,V(0,-.271f,-.145f),paper);
                Hinge(O,Y,180);
                for(int i=-1;i<=1;i+=2)Bead(V(.174f*i,.054f,-.156f),.045f,.046f,.019f,light);
                break;
            case Form.Moon:{
                Vector3 Arc(int i,float r)=>V(.17f-r*Mathf.Sin(i*Mathf.PI/18),.442f*Mathf.Cos(i*Mathf.PI/18));
                for(int i=0;i<18;i++){
                    var a=Arc(i,.62f);var b=Arc(i+1,.62f);
                    Tri(a,b,Arc(i,.32f),silk);Tri(b,Arc(i+1,.32f),Arc(i,.32f),gold);
                    Rod(a,b,.014f,light);
                }
                Hinge(O,Z,-78);Bead(X*.233f,.119f,.119f,.119f,light);break;
            }
            case Form.Bottle:
                Bead(-Y*.127f,.256f,.329f,.256f,silk);
                Rod(Y*.12f,Y*.405f,.139f,paper,.085f,16);
                Ring(Y*.361f,.104f,gold,true);
                Block(V(0,-.15f,-.24f),.27f,.156f,.024f,paper);
                Bead(V(0,-.15f,-.265f),.04f,.04f,.025f,gold);
                Hinge(Y*.39f,Z,-24,Y*.202f);
                Rod(Y*.39f,Y*.491f,.078f,oak,.09f);
                Bead(Y*.428f,.048f,.051f,.04f,light);break;
            case Form.Shell:
                Bead(V(0,-.155f),.39f,.116f,.315f,silk);
                Bead(O,.123f,.124f,.122f,light);
                Hinge(V(0,-.14f,.27f),X,54);
                for(int i=-6;i<=6;i++){
                    float a=i*.161f;
                    var tip=V(.52f*Mathf.Sin(a),.1f+.064f*Mathf.Cos(a*2),.27f-.631f*Mathf.Cos(a));
                    Rod(pivot,tip,.027f,i%2==0?paper:silk,.064f);
                }
                break;
            case Form.Cage:
                Ring(Y*.48f,.083f,gold);
                Rod(-Y*.39f,-Y*.315f,.329f,oak,.31f,16);
                Ring(Y*.13f,.298f,gold,true);
                for(int i=-4;i<=4;i++){
                    var a=Rad(tau*i/12+1.57f)*.29f;
                    Rod(a-Y*.327f,a+Y*.13f,.015f,gold);
                    Rod(a+Y*.13f,Y*.42f,.015f,gold);
                }
                Hinge(O,Y,43,V(.34f,.5f,-.5f));
                Bead(-Y*.095f,.121f,.103f,.086f,light);
                Tri(O,-X*.23f+Y*.19f,-Y*.103f,silk);break;
            case Form.Star:case Form.Wheel:{
                bool star=form==Form.Star;
                if(star)Ring(O,.476f,gold);
                else Rod(O,-Y*.64f,.021f,oak);
                Bead(-Z*.064f,.066f,.066f,.056f,light);
                Hinge(O,Z,star?144:510);
                for(int i=0;i<6;i++){
                    float a=i*tau/6;
                    var tip=Dial(a)*.433f;
                    Tri(O,tip,Dial(a+.5f)*(star?.173f:.307f),i%2==0?silk:paper);
                    Tri(O,tip,Dial(a-.5f)*(star?.173f:.073f),star?light:gold);
                }
                break;
            }
            case Form.Scope:{
                for(int i=0;i<3;i++)Rod(Rad(i*tau/3)*.29f-Y*.46f,O,.021f,oak);
                Hinge(O,Z,29);
                Vector3 At(float v)=>Y*.13f+V(1,.27f)*v;
                Rod(At(-.48f),At(.43f),.076f,gold,.151f,16);
                Rod(At(.32f),At(.46f),.16f,silk,-1,16);
                Rod(At(.461f),At(.47f),.135f,light,-1,16);
                Rod(At(-.55f),At(-.38f),.067f,ink);break;
            }
            default:throw new System.ArgumentOutOfRangeException(nameof(form));
            }
        }
    }
}
