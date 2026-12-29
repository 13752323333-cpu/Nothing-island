using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WaysideCraft {
    void Firing(Vector3 kiln,Vector3 rack,Vector3 mouth){
        // Arch stones around a recessed grate and split lengths of fuel.
        for(int j=0;j<11;j++){
            float a=(j+.5f)*PI/11;
            var v=Axis(a);
            TiltBox(mouth+v*.506f+Z*.021f,V(.211f,.13f,.187f),V(0,0,a*Rad2Deg),
                j==5?Gold:j%2==0?accent:Salt,false,Tile);
        }
        if(fine){
            for(int j=-1;j<=1;j++){
                var p=mouth+V(.171f*j,-.293f,.127f);
                Timber(p,p+Y*.383f,.019f,Ink,false,1,Metal);
                m.Quill(p+Y*.012f,p+V(.078f,.503f-.141f*Abs(j),-.043f),X*.126f,Z*.034f,
                    j==0?Cream:Rose,Lamp);
            }
            Timber(mouth+V(-.399f,-.271f,.149f),mouth+V(.399f,-.271f,.149f),.044f,Ink,false);
            for(int i=0;i<6;i++){
                var p=kiln+V(-1.233f-.184f*(i%3),-.302f+.181f*(i/3),.222f+.113f*Sin(i));
                Timber(p-Z*.498f,p+Z*.421f,.111f,Bark,false,.939f,Trunk);
                Timber(p+Z*.422f,p+Z*.431f,.087f,Cedar,false);
            }
        }
        var post=rack+Y*2.537f;
        BoardBox(post,V(1.872f,.161f,1.051f),Bark);
        for(int j=-1;j<=1;j+=2){
            var end=post+X*j*.746f;
            Timber(end-Y*.449f,end-X*j*.331f,.097f,Cedar,false);
            Timber(end+Z*.469f,end-Z*.469f,.046f,Gold,false,1,Metal);
            if(j>0)Lantern(end+Y*.087f+Z*.48f,.151f,ShellPink);
        }
        if(design==0){
            // A celadon urn and a crooked rain cup with a snail.
            var foot=post+Y*.077f;
            Timber(foot,foot+Y*.297f,.348f,Teal,true,1.34f,Glaze);
            int skin=m.SkinStart;
            m.Oval(foot+Y*.551f,V(.581f,.577f,.581f),accent,Glaze,fine?18:8,fine?12:6);
            if(fine)m.SolidSkin(skin,ForestMesh.Skin.Structure,.155f);
            m.Tube(foot+Y*.966f,foot+Y*1.479f,.269f,.219f,C(0x519f86),fine?18:8,Glaze,fine);
            Ring(foot+Y*1.487f,X,Z,.217f,.061f,Gold);
            if(fine)for(int j=0;j<10;j++){
                var d=Rad(j*Tau/10);
                m.Quill(foot+Y*.316f+d*.526f,foot+Y*.943f+d*.427f,
                    CrossXZ(d)*.143f,d*.172f,Cream,Glaze);
            }
            var baseAt=V(-1.891f,.512f,.683f);
            Timber(baseAt-Y*.976f,baseAt,.267f,Cedar,true,.821f,Trunk);
            BoardBox(baseAt,V(.791f,.119f,.732f),Bark);
            var cup=baseAt+Y*.061f;
            var tilted=Quaternion.Euler(0,0,16);
            var lip=cup+tilted*Y*.338f;
            Timber(cup,lip,.146f,Teal,false,1.771f,Glaze);
            Ring(lip,tilted*X,Z,.261f,.026f,Cream);
            var water=lip+tilted*Y*.006f;
            Timber(water,water+tilted*Y*.005f,.228f,Aqua,false,1,Water);
            if(fine){
                var snail=lip-tilted*X*.236f;
                m.Oval(snail+Z*.052f,V(.106f,.037f,.044f),Moss,Paint,8,5);
                Orb(snail+Y*.071f+Z*.051f,.074f,Cedar,Glaze);
                Ring(snail+Y*.071f+Z*.116f,X,Y,.036f,.008f,Gold,Metal,13);
                for(int k=-1;k<=1;k+=2){
                    var eye=snail+V(.104f,.087f,.05f+.031f*k);
                    Timber(snail+X*.061f+Z*.05f,eye,.0061f,Moss,false);
                    Orb(eye,.01f,Ink,Glaze);
                }
            }
        }else if(design==1){
            // Folded sod canopy over the cooling shelf.
            var ridge=post+Y*.947f;
            for(int s=-1;s<=1;s+=2){
                var tip=post+V(s*1.208f,.299f,0);
                for(int i=-1;i<=1;i+=2){
                    var at=post+V(s*.711f,0,i*.428f);
                    Timber(at,at+Y*.562f,.083f,Cedar);
                    Timber(at,at+V(-s*.42f,.758f,0),.061f,Bark,false);
                }
                for(int i=0;i<6;i++){
                    float z=(i-2.5f)*.243f;
                    TiltBox(Vector3.Lerp(tip,ridge,.5f)+Z*z,V(1.464f,.161f,.237f),
                        V(0,0,-s*28),i%2==1?Teal:Moss,true,Tile);
                    if(fine)m.Oval(tip+Z*z,V(.187f,.102f,.176f),i%2==0?Leaf:Moss,Foliage,8,4);
                }
                Timber(ridge+Z*.738f,tip+Z*.738f,.071f,Rope,false,1,Fibre);
            }
            Timber(ridge-Z*.769f,ridge+Z*.869f,.129f,accent,false,1,Tile);
            Medallion(post+V(0,.411f,.74f),.324f,6,Teal,Cream);
            if(fine){
                Vine(post+V(.823f,.517f,.654f),1.171f,12);
                Vine(post+V(.374f,.38f,.61f),.846f,8);
            }
        }else{
            var bloom=post+Y*.076f;
            var bowl=bloom+Y*.382f;
            m.Tube(bloom,bowl,.348f,.681f,accent,16,Glaze,fine);
            Ring(bowl,X,Z,.687f,.05f,Gold);
            for(int j=0;j<10;j++){
                var d=Rad(j*Tau/10);var side=CrossXZ(d);
                var point=bowl+d*(j%2==0?.961f:.481f)+Y*(j%2==0?.571f:.861f);
                Vector3 Petal(float u,float v){
                    float t=u*2-1;
                    return Vector3.Lerp(bowl+d*.08f,point,v)+side*(.023f+Sin(PI*v)*.371f)*t
                        +d*(.324f*Sin(PI*v)*(1-.636f*t*t));
                }
                m.Web(Glaze,fine?5:2,fine?8:4,Petal,(u,v)=>Color.Lerp(j%2==0?Rose:ShellPink,Cream,v));
                if(fine)Trace(t=>Petal(.5f,t),7,.014f,Gold);
            }
            Orb(bowl+Y*.691f,.249f,Flame);
            var seal=rack+V(.011f,1.281f,.397f);
            Timber(seal-Z*.241f,seal,.32f,ShellPink,false,1,Glaze);
            Ring(seal,X,Y,.327f,.031f,Cream,Glaze,21);
            if(fine)Trace(u=>seal+Z*.019f+Axis(u*25.13f)*(.026f+.259f*u),68,.013f,Old);
        }
    }

    // A crane's long neck, or the low S of a goose leaning towards its mate.
    // Reliefs are painted wood. They stay out of the roaming bird population.
    void RoostBird(Vector3 p,int sign,bool crane){
        int start=m.VertexCount;
        var d=X*sign;
        var body=p+Y*(crane?.531f:.253f);
        var wing=crane?Ink:C(0x737283);
        m.Oval(body,V(.416f,.219f,.175f),Cream,Paint,fine?12:7,fine?8:4);
        var neck=body+d*.233f;
        Vector3 Nape(float u)=>neck+Y*(u*(crane?.97f:.619f))
            +d*((crane?.134f:.081f)*Sin(Tau*u)+.209f*u);
        Trace(Nape,15,crane?.084f:.097f,crane?Cream:wing,Paint);
        var head=Nape(1);
        Orb(head,.158f,crane?Cream:wing,Paint);
        if(crane)m.Oval(head+Y*.121f,V(.116f,.048f,.088f),Rose,Paint,8,5);
        Timber(head+d*.095f,head+d*(crane?.508f:.317f)-Y*.066f,
            .067f,Gold,false,.047f,Metal);
        for(int s=-1;s<=1;s+=2){
            var side=CrossXZ(d)*s;
            var foot=p+side*.074f;
            Timber(foot,body+side*.058f,.029f,Old,false);
            Timber(foot,foot+d*.159f,.036f,Gold,false);
            Orb(head+side*.138f+d*.043f+Y*.034f,.029f,Ink,Glaze);
            m.Oval(body+side*.13f-d*.081f,V(.294f,.143f,.084f),wing,Paint,fine?9:6,5);
            int count=fine?6:2;
            for(int j=0;j<count;j++){
                float u=j/(count-1f);
                m.Quill(body+side*.152f+d*.112f,
                    body+side*.139f-d*(.623f-.234f*u)+Y*(.129f-.229f*u),
                    Y*(.187f/count),side*.103f*Sin(.4f+2.4f*u),j%2==0?wing:accent,Paint);
            }
        }
        m.RotateFrom(start,p,Quaternion.Euler(0,-sign*(crane?16:32),0));
    }
    void Colony(Vector3 perch){
        for(int s=-1;s<=1;s+=2){
            var q=V(s*1.552f,2.064f+s*(.286f-.279f*design),.099f);
            var roof=q+Y*1.174f;
            Timber(roof-Z*.556f,roof+Z*.603f,.074f,Gold,false,1,Metal);
            var stoop=q+V(0,.011f,.562f);
            if(design==0){
                // A shallow first step within hopping distance of the doorway.
                var pad=V(s*1.552f,.053f,1.358f);
                int steps=s<0?8:10;
                for(int j=-1;j<=1;j+=2){
                    var edge=X*(j*.218f);
                    Timber(pad+edge-Y*.241f,stoop+edge,.052f,Cedar);
                }
                for(int j=0;j<steps;j++){
                    var at=Vector3.Lerp(pad,stoop,(j+.347f)/steps);
                    BoardBox(at,V(.515f,.084f,.187f),j==0?Gold:Oak,false);
                }
                BoardBox(stoop+Y*.148f,V(.516f,.166f,.294f),Cedar,false);
                Lantern(roof+Z*.54f-Y*.103f,.116f,Flame);
                if(s>0)RoostBird(roof+Y*.068f,-1,true);
                else Swift(roof+Y*.162f,.642f,Cream,false);
            }else if(design==1){
                var top=roof+Y*.111f;
                m.Oval(top,V(.683f,.128f,.566f),C(0xe1eff0),Tile,fine?15:8,6);
                RoostBird(top+V(s*.169f,.093f,.242f),-s,false);
                for(int j=-1;j<=1;j+=2){
                    var tip=roof+V(.548f*j,-.314f,.507f);
                    Timber(roof+Y*.012f+Z*.517f,tip,.087f,Cream,false,1,Tile);
                    if(fine)for(int k=0;k<4;k++){
                        var ice=Vector3.Lerp(tip,roof+Z*.51f,.209f*k);
                        Timber(ice,ice-Y*(.194f+.066f*Cos(5*k)),.044f,Aqua,false,.023f,Glaze);
                    }
                }
                Cord(stoop,perch+V(0,-.849f,.735f),.462f,.024f,Rope);
            }else{
                var end=roof+V(s*.961f,-.249f,-.11f);
                Timber(roof,end,.053f,Gold,false,.721f,Metal);
                Chime(end,.24f,Gold);
                Timber(roof+Y*.047f,perch+Y*.988f,.041f,Gold,false,1,Metal);
                Swift(roof+Y*.157f,.647f,Night,false);
            }
        }
        if(design==0){
            Medallion(perch+V(0,.258f,1.109f),.332f,9,Rose,Cream);
        }else if(design==1){
            var mid=perch+Y*.311f;
            for(int i=-1;i<=1;i+=2){
                var end=mid+X*(i*1.046f);
                Timber(end,mid+Y*1.004f,.051f,accent,false);
                Lantern(end,.153f,ShellPink);
            }
            Trace(u=>mid+Axis(PI*u)*1.026f,27,.079f,Cream,Tile);
            Medallion(mid+Y*.862f+Z*.103f,.266f,6,Night,Aqua);
        }else{
            var hub=perch+Y*.943f;
            Timber(perch,hub,.098f,Old,false,1,Metal);
            Swift(hub+Y*.161f,1.764f,Night,true);
            for(int i=-1;i<=1;i+=2){
                var point=hub+V(1.472f*i,.726f,-.524f);
                Timber(hub,point,.031f,Gold,false,1,Metal);
                Lantern(point,.179f,Flame);
                Cord(point,hub,.311f,.018f,Gold);
            }
        }
    }
}
