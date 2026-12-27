using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ForestMesh {
    // A courtyard is one mesh. Every blade needs its own root, not the
    // pivot of the house. UV0.y stores the weight along the stem.
    internal void GardenLeaf(Vector3 foot,Vector3 length,Vector3 width,Color colour){
        int first=VertexCount;
        BankLeaf(foot,length,width,colour,11,true);
        AttachLeaf(first,foot);
    }
    // Outdoor instruments, life rings and barrels use open hoops. Copy the
    // skin into the solid mesh so an empty centre remains a real opening.
    internal void FittedRing(Vector3 at,Vector3 x,Vector3 y,float r,float band,Color tint,int kind,int count){
        int first=ids.Count;
        SeaRing(at,x,y,r,band,tint,kind,count,6);
        for(int i=first;i<ids.Count;i++)hard.Add(ids[i]);
    }
}

internal sealed partial class HearthMap {
    sealed partial class Cottage {
        Color Slate=>Color.Lerp(C(0x837566),dye,.22f);
        Color Foliage=>C(id switch {
            1=>0x959342,2=>0x438769,3=>0x73914c,4=>0x9f713d,5=>0x53687b,6=>0x64814d,_=>0x588338
        });
        Color Bud=>id==3?C(0xf5a5a5):id==5?C(0x93bfce):id==4?C(0xe88238):C(0xffda8a);

        internal void Landscape(Chart chart,Vector3 centre,Quaternion turn,int steps,float drop,float lift){
            // Sample the same land surface used for planting, before any
            // stones are placed. The hidden cove has its own height field.
            float Soil(Vector3 q){
                var at=centre+turn*q;
                return (id==6?HiddenCove.Floor(at):chart.islands[id].Floor(at))-centre.y;
            }
            for(int side=-1;side<=1;side+=2){
                Revetment(Z,side*X,4.34f,-4.105f,4.105f,Soil);
                Revetment(X,-Z,4.175f,side<0?-4.444f:1.24f,side<0?-1.24f:4.444f,Soil);
                // Planks recessed between the two stone coping courses.
                for(int n=0;n<21;n++){
                    var p=V(side*3.598f,-.012f,n*.378f-3.78f);
                    Slat(p,.956f,.048f,.369f,Beam*m.Range(.92f,1.23f),0);
                }
                for(int n=0;n<3;n++){
                    Slat(V(2.132f*side,-.009f,-3.211f-n*.298f),1.991f,.045f,.289f,Board*.86f,0);
                }
                for(int n=0;n<5;n++){
                    float z=1.986f*(n-2);
                    var post=V(4.13f*side,0,z);
                    Shoe(post);
                }
                Shoe(V(1.695f*side,0,-3.97f));
                Wall(Z,X*side,3.072f,.177f,4.237f);
                Lamp(side);
            }
            Revetment(X,Z,4.175f,-4.444f,4.444f,Soil);
            Wall(X,Z,2.396f,0,5.99f);
            for(int n=0;n<5;n++){
                Slat(V(0,-.011f,2.565f+n*.301f),6.206f,.05f,.292f,Board*m.Range(.79f,.94f),0);
            }
            // Break the worn edges of the stair treads. One solid box per
            // riser still carries the traveller across the dry joints.
            for(int i=0;i<steps;i++){
                float join=.33f*(i%2==0?-1:1)+m.Range(-.18f,.18f);
                for(int s=-1;s<=1;s+=2){
                    float w=1.25f-s*join;
                    var at=V(join+w*.5f*s,-i*drop/steps-.046f,-4.248f-.225f*i);
                    Slat(at,w-.009f,.105f,.223f,Slate*m.Range(1.09f,1.31f),6);
                }
            }
            Roof(lift);
        }

        void Revetment(Vector3 across,Vector3 outwards,float distance,float left,float right,
            System.Func<Vector3,float> soil){
            // Shorter courses disappear into the uphill bank. Bonded joints
            // stagger independently and the coping is wider than the wall.
            bool along=across==X;
            var face=outwards*distance;
            for(int row=0;row<9;row++){
                float y=row==0?.019f:-.131f-(row-1)*.224f;
                float h=row==0?.15f:.224f;
                float x=left;
                bool exposed=false;
                while(x<right-.01f){
                    float len=m.Range(.49f,1.02f);
                    if(x+len>right-.29f)len=right-x;
                    var p=face+across*(x+len*.5f);
                    x+=len;
                    if(row!=0 && y<soil(p)-.235f)continue;
                    exposed=true;
                    float w=len-.008f,b=row==0?.337f:m.Range(.214f,.271f);
                    var centre=p+Y*(y-h*.5f)-outwards*.055f;
                    Color stone=Slate*(row==0?m.Range(1.04f,1.29f):m.Range(.66f,1.12f));
                    Slat(centre,along?w:b,h-.005f,along?b:w,stone,6,row==0);
                }
                if(!exposed)break;
            }
            // Natural clusters only at a few joints. Leave room for the
            // lantern seed beside the orchard, and either side of the steps.
            for(float u=left+m.Range(.15f,.76f);u<right-.13f;u+=m.Range(.86f,2.21f)){
                if(id==3 && outwards==-X && Abs(u-.54f)<1.06f)continue;
                var point=face+across*u+outwards*.197f;
                float size=m.Range(.122f,.289f);
                for(int n=0;n<3;n++){
                    var q=point+across*(n==0?0:n==1?-.21f:.254f)+outwards*m.Range(0,.095f);
                    float r=size*(n==0?1.19f:m.Range(.48f,.75f));
                    q.y=soil(q);
                    if(q.y< -2.35f || q.y>.1f)continue;
                    m.Oval(q+Y*r*.1f,V(1.06f,.81f,1.12f)*r,Slate*m.Range(.68f,1.11f),6,7,5,true);
                    var plant=q+across*m.Range(-.11f,.11f)+outwards*r*.79f;
                    plant.y=soil(plant)-.06f;
                    Tuft(plant,m.Range(.25f,.54f));
                }
            }
        }

        internal void Planter(){
            var baseAt=V(-2.35f,.157f,-3.45f);
            var soil=C(0x544333);
            Slat(baseAt+Y*.067f,1.264f,.155f,.612f,soil,6,true);
            for(int side=-1;side<=1;side+=2){
                Slat(baseAt+Z*(side*.312f)+Y*.067f,1.315f,.203f,.043f,Oak,0);
                Slat(baseAt+X*(side*.634f)+Y*.067f,.057f,.203f,.613f,Oak,0);
                Slat(baseAt+Z*(side*.326f)+Y*.171f,1.348f,.036f,.051f,Tea);
            }
            for(int j=0;j<9;j++){
                var root=baseAt+V((j-4)*.131f,.13f,j%2==0?.142f:-.114f);
                var flower=root+V(m.Range(-.08f,.08f),m.Range(.257f,.514f),m.Range(-.055f,.055f));
                Tuft(root,m.Range(.17f,.31f));
                m.Tube(root,flower,.014f,.007f,Foliage*.88f,5,5,false);
                if(id==0){
                    m.Oval(flower,V(.042f,.086f,.039f),Bud,10,7,4);
                    m.Oval(flower+Y*.068f,Vector3.one*.022f,Silk,10,6,4);
                }else Bloom(flower,(Y*.722f-Z+X*m.Range(-.62f,.62f)).normalized);
            }
        }
        void Shoe(Vector3 post){
            Slat(post+Y*.081f,.216f,.138f,.224f,Slate,6);
            Slat(post+Y*.169f,.16f,.041f,.16f,Tea,7);
            if(Abs(post.x)>4){
                Slat(post+Y*.908f,.179f,.058f,.179f,Dark);
                Slat(post+Y*.949f,.133f,.029f,.133f,Tea,7);
            }
        }
        void Tuft(Vector3 at,float length){
            float angle=m.Range(0,Tau);
            for(int j=0;j<9;j++){
                var d=Rad(angle+j*2.39996f);
                var blade=(Y*m.Range(.58f,1.04f)+d*m.Range(.29f,.81f))*length;
                m.GardenLeaf(at+d*.026f,blade,Vector3.Cross(Y,d)*(length*m.Range(.053f,.144f)),Foliage*m.Range(.66f,1.35f));
            }
        }

        void Wall(Vector3 along,Vector3 normal,float depth,float offset,float span){
            bool rear=normal==Z;
            var baseAt=normal*depth+along*offset;
            Vector3 P(float x,float y,float z)=>baseAt+along*x+Y*y+normal*z;
            void Timber(float x,float y,float z,float w,float h,float d,Color col,int mat=8)=>
                Slat(P(x,y,z),rear?w:d,h,rear?d:w,col,mat);
            Color shade=Color.Lerp(Dark,dye,.23f);
            Color lintel=Color.Lerp(Oak,Dark,.29f);
            // Dragon-tie braces and a raised skirt shelter the limewash from splash.
            Timber(0,.104f,.022f,span,.167f,.137f,Slate,6);
            int panels=rear?17:13;
            for(int i=0;i<panels;i++){
                float x=span*((i+.5f)/panels-.5f);
                Timber(x,.453f,.008f,span/panels-.011f,.59f,.08f,lintel*m.Range(.87f,1.13f),0);
            }
            Timber(0,.768f,.063f,span,.112f,.143f,shade);
            Timber(0,.839f,.051f,span,.028f,.125f,Tea);
            Timber(0,2.786f,.071f,span+.247f,.211f,.203f,Beam,0);
            Timber(0,2.664f,.039f,span,.046f,.139f,lintel);
            for(int s=-1;s<=1;s+=2){
                float post=(rear?1.048f:1.081f)*s;
                float edge=(span*.5f-.108f)*s;
                Timber(post,1.472f,.044f,.129f,2.872f,.119f,Beam,0);
                Timber(post,2.574f,.093f,.242f,.112f,.137f,shade);
                Timber(post,2.632f,.121f,.358f,.054f,.129f,Tea);
                Timber(post,.931f,.056f,.155f,.154f,.149f,lintel);
                Link(P(edge,2.079f,.065f),P(edge-s*.563f,2.677f,.065f),.058f,lintel);
                if(rear){
                    // A paired folding shutter flanks the wheel window.
                    float x=s*1.91f;
                    Timber(x,1.723f,.012f,1.239f,1.457f,.088f,shade);
                    for(int j=-3;j<=3;j++){
                        Timber(x+.152f*j,1.723f,.068f,.144f,1.312f,.055f,Oak*m.Range(.81f,1.05f),0);
                    }
                    for(int j=-1;j<=1;j+=2){
                        Timber(x,1.724f+.462f*j,.117f,1.157f,.099f,.074f,shade);
                        Timber(x+s*.397f,1.724f+.462f*j,.171f,.219f,.057f,.033f,Tea,7);
                    }
                }
            }
            var light=Color.Lerp(C(0xffc37b),dye,.24f);
            Timber(0,.976f,.088f,2.224f,.103f,.232f,Beam,0);
            if(rear){
                var centre=P(0,1.79f,.076f);
                m.Tube(centre-normal*.09f,centre,.78f,.755f,light*.78f,30,10,false);
                m.Hoop(centre,X,Y,.78f,.061f,shade,8,32);
                m.Hoop(centre+normal*.06f,X,Y,.748f,.018f,Tea,7,32);
                m.Hoop(centre+normal*.034f,X,Y,.283f,.037f,shade,8,24);
                for(int k=0;k<12;k++){
                    float a=(k+.5f)*Tau/12;
                    var axis=along*Cos(a)+Y*Sin(a);
                    var hub=centre+normal*.032f;
                    Link(hub+axis*.28f,hub+axis*.771f,.024f,shade);
                }
                // A small variation in the light-filled medallion for each trade.
                m.Tube(centre+normal*.012f,centre+normal*.047f,.163f,.163f,dye,id+4,8,false);
                m.Tube(centre+normal*.042f,centre+normal*.058f,.082f,.082f,Edge,10,10,false);
            }else{
                Timber(0,1.813f,.017f,1.782f,1.232f,.067f,light*.66f,10);
                for(int j=-3;j<=3;j++){
                    Timber(.294f*j,1.816f,.061f,j%3==0?.084f:.038f,1.27f,.063f,shade);
                }
                for(int j=-2;j<=2;j++){
                    Timber(0,1.816f+.302f*j,.062f,1.844f,j%2==0?.067f:.038f,.073f,shade);
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=-1;j<=1;j++){
                        var c=P(j*.588f,1.816f,.09f);
                        Link(c+along*.289f*s,c+Y*.299f,.019f,shade);
                        Link(c+along*.289f*s,c-Y*.299f,.019f,shade);
                    }
                }
                Timber(0,1.154f,.064f,1.95f,.095f,.197f,lintel);
                Timber(0,2.478f,.074f,1.95f,.095f,.217f,lintel);
            }
        }

        void Lamp(int side){
            // The paper cylinder stands clear of its post and the sliding door.
            var centre=V(side*2.779f,2.394f,-3.146f);
            var paper=C(0xffbc64);
            Slat(centre+V(0,.432f,.123f),.138f,.106f,.644f,Dark);
            Link(centre+Y*.428f,centre+Y*.273f,.026f,Brass,7);
            m.Tube(centre-Y*.237f,centre+Y*.237f,.171f,.171f,paper,12,10,true);
            for(int n=0;n<8;n++){
                var q=centre+Rad(n*Tau/8)*.169f;
                Link(q-Y*.242f,q+Y*.242f,.012f,Beam);
            }
            for(int k=-1;k<=1;k+=2){
                var rim=centre+Y*k*.237f;
                m.Tube(rim,rim+Y*k*.048f,.218f,.188f,Dark,12,8,false);
                m.Hoop(centre+Y*k*.185f,X,Z,.17f,.012f,Tea,7,16);
            }
            Link(centre-Y*.28f,centre-Y*.36f,.015f,Brass,7);
            m.Tube(centre-Y*.36f,centre-Y*.491f,.024f,.049f,Red,7,8,false);
            Slat(V(side*2.779f,.204f,-2.811f),.236f,.371f,.242f,Slate,6);
            Slat(V(side*2.779f,.418f,-2.811f),.202f,.062f,.211f,Tea,7);
        }

        void Roof(float lift){
            // Roll tiles finish in a bronze nail and a turned wooden fascia.
            float ridge=3.156f+lift;
            for(int side=-1;side<=1;side+=2){
                var peak=V(0,ridge,0);
                var low=V(3.615f*side,2.912f,0);
                var slope=low-peak;
                var n=V(side*(ridge-2.912f),3.615f,0).normalized;
                for(int j=1;j<=7;j++){
                    var start=peak+slope*(j*.128f)+n*.026f;
                    Link(start-Z*3.211f,start+Z*2.94f,.032f,dye*.67f,8,5);
                }
                for(int j=0;j<=24;j++){
                    var p=low+Z*(-3.25f+.258f*j);
                    Link(p,p+X*side*.047f,.057f,j%3==0?Tea:dye*.64f,8);
                }
                Slat(low+V(-.09f*side,-.06f,-.156f),.175f,.162f,6.298f,Beam,0);
                for(int end=-1;end<=1;end+=2){
                    float z=end<0?-3.246f:2.945f;
                    var start=peak+Z*z;
                    var tip=low+Z*z;
                    if(end==1)m.Tube(start,tip,.094f,.124f,Beam,8,0,false);
                    Link(start+Z*(.092f*end),tip+Z*(.113f*end),.023f,Tea,7);
                    var tail=tip-X*(side*.025f);
                    var corner=tail+X*side*.249f+Y*.215f;
                    m.StemArc(tail-X*side*.172f,tail+X*side*.227f-Y*.088f,corner,.123f,.044f,Beam,7,0);
                    m.Oval(corner,Vector3.one*.059f,Brass,7,7,4);
                }
                if(id!=0 && id!=3)continue;
                // Vines follow the tile pitch, fold over two corners and
                // drape in unequal strands. Flowers face out of the eaves.
                for(int row=0;row<3;row++){
                    var a=peak+Z*(row==0?-3.258f:row==1?2.929f:m.Range(-2,1.1f));
                    float start=m.Range(.16f,.54f);
                    float trail=m.Range(.49f,row==0?1.539f:1.088f);
                    var prev=a+slope*start+n*.036f;
                    for(int i=1;i<=23;i++){
                        float t=i/15f;
                        var next=t<1?a+slope*Lerp(start,1,t)+n*(.096f+.052f*Sin(i))+
                            Z*(.154f*Sin(i*1.413f)):a+slope+X*(side*(.139f+.068f*Cos(i*1.25f)))-
                            Y*((i-15)*.12f*trail)+Z*(.098f*Sin(i));
                        m.Tube(prev,next,.019f,.016f,C(0x5b5a2a),5,8,false);
                        var d=Rad(i*2.4f+row*1.56f);
                        if(i>15)d=(d+X*side*.87f).normalized;
                        var leaf=(d+Y*(i>15?-.79f:.11f))*m.Range(.195f,.347f);
                        var width=Vector3.Cross(d,Y)*m.Range(.067f,.132f);
                        m.BankLeaf(next,leaf,width,Foliage*m.Range(.73f,1.27f),5);
                        m.BankLeaf(next,-leaf*.83f+Y*.055f,width*.72f,Foliage*m.Range(.62f,1.19f),5);
                        if((i+side+row)%(id==3?2:5)==0){
                            var outwards=row==0?-Z:row==1?Z:X*side;
                            Bloom(next,(outwards+Y*(i>15?.19f:.67f)).normalized);
                        }
                        prev=next;
                    }
                }
            }
        }
        void Bloom(Vector3 root,Vector3 axis){
            var heart=root+axis*.116f;
            Link(root,heart,.012f,Foliage);
            float r=m.Range(.082f,.156f);
            var across=Vector3.Cross(Y,axis).normalized;
            var up=Vector3.Cross(axis,across);
            var petal=Color.Lerp(Bud,Silk,m.Range(.1f,.56f));
            for(int j=0;j<5;j++){
                float a=j*Tau/5;
                var len=(Cos(a)*up+Sin(a)*across+axis*.176f)*r;
                var width=(Sin(a)*up-Cos(a)*across)*(.54f*r);
                m.BankLeaf(heart,len,width,petal,8);
            }
            m.Oval(heart+axis*.044f,Vector3.one*(r*.253f),Brass,10,6,4);
        }
    }
}
