using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Each face can darken into the soil independently of the world light.
// A separate UV keeps the outside bevel rough and the worn centre pale.
internal sealed partial class ForestMesh {
    internal void Tread(Vector3 center,Vector3 a,Vector3 b,Color pigment,int type){
        Facet(center,a,b,pigment,type,true);
        grain[p.Count-3]=new Vector2(1,0);
        grain[p.Count-2]=new Vector2(1,1);
        grain[p.Count-1]=new Vector2(1,1);
    }
}

internal sealed partial class ShoreKin {
    readonly Transform[] settings=new Transform[HiddenCove.Index+1];
    Material earth;
    internal static Vector3 TurnIn(Vector3 toRoad,float u,float sign){
        var side=new Vector3(toRoad.z,0,-toRoad.x).normalized;
        return toRoad*u+side*(sign*Sin(PI*u)*Min(.321f,.145f*toRoad.magnitude));
    }
    // Four fittings at most on one shore (three old stops and one toy).
    // Bend the existing grass below plinths without flattening a clearing.
    static readonly int PackedEarth=Shader.PropertyToID("_LaidStones");
    readonly Vector4[] packed=new Vector4[4];
    void Roots(){
        int n=0;
        for(int j=0;j<9;j++){
            bool craft=Toy(j) && Island!=3;
            if(!craft && j%3!=2)continue;
            var p=Sites[j];
            if(!craft && j!=8)p=models[j].TransformPoint(j==2?-.742f:-.823f,0,.063f);
            float r=craft?Island switch {0=>1.08f,1=>1.41f,2=>1.47f,4=>1.63f,5=>1.52f,_=>1.662f}:j==8?1.32f:.635f;
            packed[n++]=new Vector4(p.x,p.y,p.z,1f/(r*r));
        }
        for(;n<packed.Length;n++)packed[n]=Vector4.zero;
        Shader.SetGlobalVectorArray(PackedEarth,packed);
    }
    void LeaveSetting(){
        System.Array.Clear(packed,0,packed.Length);
        Shader.SetGlobalVectorArray(PackedEarth,packed);
        if(Island>=0 && settings[Island])settings[Island].gameObject.SetActive(false);
    }
    void FreeSettings(){
        LeaveSetting();
        foreach(var root in settings)IslandResources.FreeMeshes(root,true);
        IslandResources.Free(earth);
    }
    void ArrangeSetting(Meadow world){
        Roots();
        if(!earth)earth=new Material(Resources.Load<Shader>("TrailSetting"));
        if(!settings[Island]){
            var m=new ForestMesh(3179+Island*139);
            for(int j=0;j<models.Length;j++)new Verge(world,this,j,m).Sow();
            var t=m.Place("岸边 · 石脚与花径 "+Island,earth,Vector3.zero);
            // A step supports a foot but never changes the altitude datum,
            // or a survey when the island is visited a second time.
            t.gameObject.layer=IslandContact.MovingLayer;
            settings[Island]=t;
        }
        settings[Island].gameObject.SetActive(true);
    }

    // A workshop leaves a different mark on the soil from a lamp, a
    // resting animal or a clump of flowers. Leave the approach side open.
    sealed class Verge {
        const int Stone=0,Timber=1,Inlay=2,Blade=3,Petal=4,Bloom=5,Litter=6;
        readonly int island,id;
        readonly bool toy,built,animal;
        readonly ForestMesh m;
        readonly Meadow world;
        readonly Vector3 q,right,back,path;
        readonly Color rock,moss,green,tip,chip;
        readonly float sign,span;
        static readonly int[] mineral={0x707c6d,0x957f62,0x647361,0x93858a,0x91765c,0x6c6f6c,0x696963};
        static readonly int[] foliage={0x55945a,0x9f9d45,0x4e9b49,0x7f9a60,0x998546,0x447980,0x458c6e};
        static readonly int[] bud={0xe6ead3,0xf3cf7c,0xffab6e,0xffc1ce,0xf0aa58,0x95c4de,0xc6ead1};

        internal Verge(Meadow map,ShoreKin shore,int j,ForestMesh mesh){
            m=mesh;world=map;island=shore.Island;id=j;q=shore.Sites[j];
            path=world.trees.paths.Route(island).PathSide(q);
            toy=shore.Toy(j) && island!=3;built=toy || j%3==2;animal=shore.Living(j);
            if(built || path.sqrMagnitude<.09f)back=shore.models[j].forward;
            else back=-path.normalized;
            right=Vector3.Cross(Y,back);
            sign=((island+3*j)&1)==0?1:-1;
            span=toy?Max(.923f,Footprint(island).x+.19f):id==8?.934f:animal?.911f:.673f;
            rock=C(mineral[island]);green=C(foliage[island]);tip=C(bud[island]);
            moss=Color.Lerp(rock,green,.58f)*.76f;chip=Color.Lerp(rock,tip,.28f);
        }
        float R(float a,float b)=>m.Range(a,b);
        Vector3 At(float x,float z)=>q+right*x+back*z;
        bool Ground(Vector3 p,out RaycastHit hit){
            p.y=q.y;
            return Physics.Raycast(p+Y*2.36f,-Y,out hit,4.88f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)
                && hit.normal.y>.665f && Abs(hit.point.y-p.y)<.39f+.79f*(p-q).magnitude
                && world.pools.At(hit.point)==null;
        }

        readonly System.Collections.Generic.List<Slab> laid=new System.Collections.Generic.List<Slab>();
        readonly struct Slab {
            readonly Vector3 center,along,across;
            readonly float x,z;
            public Slab(Vector3 p,Vector3 d,float w,float h){
                center=p;along=d;across=Vector3.Cross(d,Y);x=w;z=h;
            }
            float Width(Vector3 d)=>Abs(Vector3.Dot(d,along))*x+Abs(Vector3.Dot(d,across))*z;
            bool Clear(Slab other,Vector3 d)=>Abs(Vector3.Dot(d,other.center-center))>Width(d)+other.Width(d);
            public bool Across(Slab other)=>!(Clear(other,along) || Clear(other,across)
                || Clear(other,other.along) || Clear(other,other.across));
            public bool Contains(Vector3 p,float r)=>Abs(Vector3.Dot(p-center,along))<x+r &&
                Abs(Vector3.Dot(p-center,across))<z+r;
        }
        bool UnderStone(Vector3 p,float r){
            foreach(var slab in laid)if(slab.Contains(p,r))return true;
            return false;
        }

        // A chipped coping with its skirt sunk into the actual slope. Sample
        // all four corners before laying a stone. Never bridge a drop.
        bool Paver(Vector3 at,Vector3 axis,float x,float z,float h,int kind=Stone,int mark=0){
            if(!Ground(at,out var hit))return false;
            var a=axis.normalized;
            var b=Vector3.Cross(a,Y);
            var size=new Slab(at,a,x+.008f,z+.008f);
            foreach(var previous in laid)if(size.Across(previous))return false;
            var top=hit.point+Y*(kind==Timber?h:h*.63f);
            var normal=hit.normal;
            Vector3 Level(Vector3 d)=>d-Y*(Vector3.Dot(d,normal)/normal.y);
            var u=Level(a)*x;var v=Level(b)*z;
            float sink=.105f+h;
            for(int k=0;k<4;k++){
                var toe=top+((k&1)==0?-u:u)+(k<2?-v:v);
                if(!Ground(toe,out var land))return false;
                float step=toe.y-land.point.y;
                if(step>.198f || step<-.153f)return false;
                sink=Max(sink,step+.081f);
            }
            laid.Add(size);
            bool wood=kind==Timber;
            Color tint=wood?Color.Lerp(IslandPigments.Bark,rock,.24f)*R(.94f,1.29f):Color.Lerp(rock,chip,R(.12f,.81f))*R(.743f,.97f);
            float bevel=Min(.034f,.23f*Min(x,z));
            float w=wood?.035f:R(.411f,.77f);
            var rim=new Vector3[8]{
                -u*(1-w)-v, u*(1-w*.64f)-v, u-v*(1-w*.47f), u+v*(1-w),
                u*(1-w*.67f)+v, -u*(1-w)+v, -u+v*(1-w*.53f), -u-v*(1-w*.46f)
            };
            for(int k=0;k<8;k++){
                // Shorten alternate arrises and let the edges sink into
                // the soil. The inlaid face remains planar.
                float Weather(int i)=>wood?1:.912f+.08f*Sin(17*i+3.82f*at.x+1.57f*at.z);
                var l=rim[k]*Weather(k);var r=rim[(k+1)%8]*Weather((k+1)%8);
                var c=top+l;var d=top+r;
                var e=c+l.normalized*bevel-Y*bevel;
                var f=d+r.normalized*bevel-Y*bevel;
                m.Tread(top,d,c,tint,kind);
                m.Quad(c,d,f,e,wood?tint*.81f:Color.Lerp(tint,moss,.59f)*.81f,kind,true);
                m.Quad(e,f,f-Y*sink,e-Y*sink,wood?tint*.68f:moss*R(.72f,.89f),kind,true);
            }
            // Dull flush bronze survives in the engraved channels.
            var face=top+normal*.005f;
            var brass=Color.Lerp(IslandPigments.Brass,chip,.42f);
            void Score(Vector3 d,Vector3 w){
                m.Quad(face-d-w,face-d+w,face+d+w,face+d-w,brass,Inlay);
            }
            if(mark==1)Score(u*.68f,v*.042f);
            if(mark==2 || mark==3){
                float lens=mark==2?.179f:.296f;
                m.Quad(face-u*lens,face+v*lens,face+u*lens,face-v*lens,brass,Inlay);
                Score(u*.62f,v*.042f);
                if(mark==3)Score(v*.69f,-u*.038f);
            }
            if(wood || mark==4)for(int k=-1;k<=1;k+=2){
                var nail=face+u*(k*.75f);
                m.Tube(nail-normal*.006f,nail+normal*.006f,.022f,.018f,IslandPigments.Patina,6,Inlay,false);
            }
            return true;
        }

        void Boulder(Vector3 p,float size,float rise){
            if(!Ground(p,out var hit))return;
            if(UnderStone(p,size*.796f))return;
            var foot=hit.point;
            var color=Color.Lerp(rock,moss,R(.02f,.94f))*R(.91f,1.17f);
            m.Outcrop(foot-Y*(rise*.39f),size,rise,color,island,rise>.093f);
        }
        void Shale(Vector3 center,float size){
            for(int k=0;k<8;k++){
                var p=center+Rad(k*2.401f)*R(.05f,.41f)*size;
                float r=R(.037f,.122f)*size;
                Boulder(p,r,Min(.086f,r*.742f));
            }
        }
        void Clump(Vector3 at,float height,bool flowers){
            if(!Ground(at,out var hit))return;
            if(UnderStone(at,height*.44f))return;
            var root=hit.point-Y*.046f;
            var leaf=green*R(.82f,1.21f);
            int count=island==5?9:7;
            for(int k=0;k<count;k++){
                var d=Rad(k*2.4f+at.x);
                var side=Vector3.Cross(Y,d);
                var length=(d*R(.33f,.98f)+Y*R(.47f,1.17f))*height;
                float width=height*R(.061f,.151f)*(island==5?.57f:island==2?1.39f:1);
                m.BankLeaf(root+d*.03f,length,side*width,leaf*R(.75f,1.18f),Blade,true);
            }
            if(!flowers)return;
            var head=root+Y*height*1.184f+Rad(at.z)*(.28f*height);
            int start=m.VertexCount;
            m.Tube(root,head,.012f,.007f,leaf,4,Bloom,false);
            var tint=Color.Lerp(tip,IslandPigments.Rice,R(.03f,.48f));
            for(int k=0;k<5;k++){
                var d=Rad(Tau*k/5);
                m.BankLeaf(head,(d*.159f+Y*.104f)*height,Vector3.Cross(Y,d)*(.087f*height),tint,Petal);
            }
            m.Oval(head+Y*.014f,Vector3.one*.022f,IslandPigments.Gilt,Bloom,5,3);
            m.RootFrom(start,root,height);
        }
        void Drift(Vector3 p,float r,bool pink){
            for(int k=0;k<(pink?32:9);k++){
                var spot=p+Rad(2.401f*k)*R(.19f,r);
                if(!Ground(spot,out var hit) || UnderStone(spot,.073f))continue;
                var n=hit.normal;
                var dir=Vector3.Cross(n,Rad(R(0,Tau))).normalized;
                float w=R(.021f,.045f);
                var tint=pink?Color.Lerp(tip,IslandPigments.Blush,R(.08f,.58f)):Color.Lerp(chip,green,R(.25f,.8f));
                m.BankLeaf(hit.point+n*.009f,dir*(w*R(2,3.8f)),Vector3.Cross(dir,n)*w,tint,Litter);
            }
        }

        void Workshop(){
            switch(island){
                case 0: // The wind hoop was lashed to two old root stumps.
                    for(int k=-1;k<=1;k+=2){
                        Paver(At(k*.62f,0),back,.493f,.214f,.082f,Timber);
                        Boulder(At(k*.88f,.24f),.228f,.26f);
                        Clump(At(k*.94f,-.19f),.402f,true);
                    }
                    break;
                case 1: // Broken sun rays in the birch mirror's apron.
                    for(int i=0;i<7;i++){
                        float a=.51f*(i-3);
                        var d=right*Sin(a)-back*Cos(a);
                        Paver(q+d*R(1.059f,1.146f),d,R(.207f,.284f),.153f,R(.048f,.082f),Stone,i%2==0?1:0);
                    }
                    break;
                case 2: // Timbers of the slipway, worn short at the path.
                    for(int k=-2;k<=2;k++){
                        var here=At(k*.472f,-.163f);
                        Paver(here,back,R(.868f,1.021f),.191f,R(.048f,.086f),Timber);
                        Shale(here-back*.927f,.59f);
                    }
                    break;
                case 4: // Stone shoes under each upright. Three notes.
                    for(int k=-1;k<=1;k+=2){
                        Paver(At(k*1.047f,0),back,.542f,.296f,.087f,Stone,4);
                        Boulder(At(k*1.327f,.418f),.294f,.28f);
                    }
                    for(int i=-1;i<=1;i++)
                        Paver(At(i*.519f,-.58f),back,.245f-.06f*i,.199f,.053f,Stone,1);
                    break;
                case 5: // An incomplete, half-buried register of star sights.
                    for(int i=-5;i<=5;i++){
                        if(i==-3 || i==4)continue;
                        float a=.514f*i;
                        var outwards=right*Sin(a)-back*Cos(a);
                        var d=outwards*R(1.148f,1.253f);
                        Paver(q+d,outwards,R(.213f,.283f),.20f,R(.058f,.098f),Stone,i%2==0?3:2);
                    }
                    for(int k=0;k<4;k++)Boulder(At((k-1.47f)*.519f,.974f),.38f,R(.174f,.32f));
                    break;
                case 6: // Fragments of a sill, ending at the two leaves.
                    for(int k=-2;k<=2;k++){
                        Paver(At(k*.608f,-.074f),back,.461f,.281f,.092f,Stone,4);
                        if(Abs(k)<2)Paver(At(k*.714f,-.853f),right,.33f,.229f,.058f);
                    }
                    break;
            }
        }
        void Seat(){
            if(id==8){
                for(int k=-1;k<=1;k+=2){
                    Paver(At(k*.544f,0),back,.683f,.207f,.078f);
                    Paver(At(k*.43f,-.918f),right,.37f,.19f,.039f);
                }
            }else{
                var post=At(id==2?-.742f:-.823f,.063f);
                Paver(post,right,.36f,.32f,.08f);
                Boulder(post+.448f*back,.291f,.36f);
                Boulder(post-.426f*right,.238f,.241f);
                Shale(post-back*.361f,1);
                Clump(post+.292f*back-.309f*right,.48f,true);
                Clump(post+.295f*right,.29f,false);
            }
        }
        void Approach(){
            float edge=path.magnitude;
            if(edge<1.48f)return;
            var side=Vector3.Cross(Y,path.normalized);
            for(float d=toy?1.69f:id==8?1.525f:.677f;d<Min(edge-.29f,3.63f);d+=R(.491f,.695f)){
                var turn=q+TurnIn(path,d/edge,sign);
                var dir=(side+path.normalized*R(-.16f,.16f)).normalized;
                if(toy || id==8 || R(0,1)<.44f)
                    Paver(turn+side*R(-.096f,.096f),dir,R(.257f,.409f),R(.109f,.188f),R(.029f,.068f));
                Shale(turn+side*R(.317f,.656f)*sign,.73f);
            }
        }
        internal void Sow(){
            if(toy)Workshop();
            else if(built)Seat();
            if(built)Approach();
            bool flowers=!built && !animal;
            // Asymmetric islands of foliage lead back into the understory.
            // Even a deer bed has a low, clear opening toward the trail.
            float flank=toy?span+.45f:built && id!=8?span+.59f:span+.22f;
            for(int k=-1;k<=1;k+=2){
                var patch=At(k*flank,R(.092f,.67f));
                bool high=k==sign;
                float scale=high?1:.71f;
                if(!flowers)Boulder(patch+back*.386f,R(.29f,.572f)*scale,R(.329f,.551f)*scale);
                else Boulder(patch,R(.13f,.231f),.196f);
                Shale(patch,scale);
                for(int j=0;j<(high?12:7);j++){
                    var d=Rad(j*2.4f+island);
                    var p=patch+d*R(.243f,.818f);
                    if((p-q).sqrMagnitude<span*span*.762f)continue;
                    var h=R(.222f,.529f)*scale*(flowers?1.1f:1);
                    Clump(p,h,j%3==0 || flowers && j%2==0);
                }
                Drift(patch,1.158f,island==3);
            }
            if(!built){
                for(int j=0;j<12;j++){
                    float theta=R(-1.724f,1.724f);
                    var d=back*Cos(theta)+right*Sin(theta);
                    float edge=flowers?R(.289f,.752f):R(.874f,1.059f);
                    Clump(q+d*edge,R(.186f,.442f),flowers && j%3==1);
                }
                if(island==3)Drift(q,1.36f,true);
            }
        }
    }
}
