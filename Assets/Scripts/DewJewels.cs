using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class DewCraft {
    static readonly Color Gilt=C(0xf4bb59),Bronze=C(0xb96b39),Silver=C(0xb4ddfb),
        Ivory=C(0xfff6e8),Lagoon=C(0x11c7c9),Violet=C(0x9760fa),Garnet=C(0xf6366a),
        Apricot=C(0xffb082),Blush=C(0xffbacb),Jade=C(0x269681);
    public Transform Ornament(int id,Spirit body,bool inCase=false){
        bool detailed=body.root.gameObject.layer==24;
        string name=id<9?DewLedger.Clothes[id]:DewLedger.Rouge[id-9];
        if(id>=6 && id<9 && body.Male)name+=" · 杉";
        bool paired=inCase && id==5;
        if(paired)name+=" · 并排";
        var t=Make(detailed?name+" · 细节":name,body.root,
            m=>CarveOrnament(m,id,detailed,body.Male,paired),finish:jewels);
        // Hands and shoulders can change proportions independently of the
        // head. Measure spacing between joints, never the animated silhouette.
        var rig=body.CostumeRig;
        var fingers=rig.sides[0].fingers;
        if(id<3)t.localScale=Vector3.one*(Vector3.Distance(fingers[0].bone.position,fingers[3].bone.position)/.047035f);
        else if(id>=6 && id<9){
            float width=Vector3.Distance(rig.sides[0].arm.bone.position,rig.sides[1].arm.bone.position);
            t.localScale=Vector3.one*(width/(body.Male?.29738f:.2756f));
        }else t.localScale=Vector3.one*HeadScale(body);
        t.gameObject.layer=body.root.gameObject.layer;
        return t;
    }
    internal static void CarveOrnament(ForestMesh m,int id,bool detailed,bool male,bool paired=false){
        m.Loupe=detailed;
        if(id<3)Wristlet(m,id);
        else if(id<6)Hairpiece(m,id,paired);
        else if(id<9)Mantle(m,id,male);
        else EarDrops(m,id-9);
    }
    internal static float HeadScale(Spirit body)=>body.CostumeRig.model.localScale.x/1.49f;
    public Transform Velvet(Transform lens){
        var t=Make("首饰衬布",lens,m=>m.Quad(-X-Y,-X+Y,X+Y,X-Y,Ink,8),Z*6,finish:jewels);
        t.localScale=V(1.525f,1.73f,1);
        t.gameObject.layer=24;
        return t;
    }
    static void Rosette(ForestMesh m,Vector3 q,Vector3 right,Vector3 up,float r,Color center,Color edge,int count=5){
        var n=Vector3.Cross(right,up).normalized;
        m.Tube(q-n*r*.36f,q+n*r*.042f,r*.189f,r*.329f,Gilt,10,Alloy,false);
        for(int i=0;i<count;i++){
            float a=(i+.22f)*2*PI/count;
            var d=right*Sin(a)+up*Cos(a);
            var side=right*Cos(a)-up*Sin(a);
            m.PetalBlade(q,(d+n*(i%2==0?.065f:.205f))*r,side*(r*(count==5?.427f:.334f)),n,center,edge);
        }
        var middle=q+n*r*.238f;
        m.Bead(middle,r*.224f,Gilt,Alloy);
        m.Bead(middle+n*r*.124f,r*.157f,Ivory);
        for(int i=0;i<5;i++){
            float a=i*2*PI/5;
            m.Bead(middle+(up*Cos(a)+right*Sin(a))*r*.296f,.068f*r,Gilt,Alloy);
        }
    }
    static void Frond(ForestMesh m,Vector3 q,Vector3 length,Vector3 face,Color tint,bool gold=false){
        float w=length.magnitude;
        var side=Vector3.Cross(length,face).normalized*(w*.245f);
        m.PetalBlade(q,length,side,face,gold?Bronze:Jade,tint,true,gold?Alloy:BlossomGlaze);
        if(m.Loupe || gold)m.Arc(q,q+length*.43f+face*w*.13f,q+length*.94f,w*.03f,Gilt,.27f,8);
    }
    static void Cabochon(ForestMesh m,Vector3 q,Vector3 x,Vector3 y,Color gem,Color metal,bool pear=false){
        float r=x.magnitude;
        var normal=Vector3.Cross(x/r,y.normalized).normalized;
        Vector3 Edge(float a)=>q+x*(Sin(a)*(pear?1-.57f*Cos(a):1))+y*Cos(a);
        m.Wire(t=>Edge(t*2*PI),r*.14f,metal,32,true);
        m.Brilliant(q+normal*r*.09f,x,y,normal*r*.78f,gem,pear);
        for(int i=0;i<4;i++){
            var tip=Edge((i+.5f)*PI*.5f);
            m.Bead(tip+normal*r*.12f,r*.156f,metal,Alloy);
        }
    }
    static void Pendant(ForestMesh m,Vector3 at,Vector3 right,Vector3 up,float r,Color tint,Color metal){
        var normal=Vector3.Cross(right,up);
        m.Link(at-up*r*.28f,right*r*.304f,up*r*.41f,.087f*r,metal,14);
        m.Bead(at-up*r*.72f,r*.235f,metal,Alloy);
        Cabochon(m,at-up*r*1.52f+normal*(r*.04f),right*(r*.53f),up*(r*.85f),tint,metal,true);
    }
    static void Wristlet(ForestMesh m,int id){
        // The left forearm is oval and widens towards the elbow. Front
        // faces the back of the hand, with room for the flexing palm.
        Vector3 Out(float a)=>Z*Sin(a+.24f)-X*Cos(a+.24f);
        Vector3 Across(float a)=>Z*Cos(a+.24f)+X*Sin(a+.24f);
        Vector3 At(float a,float h=0){
            var v=Out(a);
            return V(-.0012f+v.x*(.0277f+.132f*h),h,.001f+v.z*(.0249f+.116f*h));
        }
        var front=Out(0);
        var u=Across(0);
        var mid=At(0)+front*.003f;
        BraceletEngraving(m,id,At,Out,Across);
        if(id==0){
            m.Wire(t=>At(t*PI*2),.00112f,Gilt,56,true);
            for(int k=1;k<16;k++){
                float a=k*PI/8;
                m.Bead(At(a),k%2==0?.0043f:.00345f,k%4==0?Lagoon:Ivory);
                m.Bead(At(a+.193f),.00164f,Gilt,Alloy);
            }
            for(int i=-1;i<=1;i+=2){
                m.Wire(t=>At(i*(.27f+1.32f*t),-.0071f*Sin(PI*t)),.00066f,Gilt,20);
                m.Link(At(i*.47f),Across(i*.47f)*.0052f,Y*.0055f,.00069f,Gilt);
                for(int k=1;k<4;k++){
                    float t=k*.25f;
                    m.Bead(At(i*(.27f+1.32f*t),-.0071f*Sin(PI*t)),k==2?.00188f:.00124f,k==2?Ivory:Gilt,k==2?Pearl:Alloy);
                }
            }
            Cabochon(m,mid,u*.0075f,Y*.0106f,Lagoon,Gilt,true);
            Vector3 Apron(float a)=>mid+u*(.0122f*Sin(a))-Y*(.0125f*Cos(a));
            m.Wire(t=>Apron((t-.5f)*1.98f),.00069f,Gilt,26);
            for(int s=-1;s<=1;s+=2){
                var loop=At(s*.47f)-Y*.0055f;
                m.Arc(Apron(s*.99f),Apron(s*1.26f),loop,.00072f,Gilt);
            }
            for(int k=0;k<7;k++){
                float a=(k-3)*.33f;
                m.Bead(Apron(a),.00151f,Ivory);
            }
            Pendant(m,mid-Y*.0121f,u,Y,.0047f,Lagoon,Gilt);
        }else if(id==1){
            for(int s=-1;s<=1;s+=2)m.Wire(t=>At(t*PI*2,s*.0029f*Cos(t*6*PI)),.00121f,s==1?Gilt:Bronze,64,true);
            for(int i=0;i<8;i++){
                float a=i*PI*.25f;
                var d=Out(a);var x=Across(a);var q=At(a);
                var between=At(a+.39f);
                Frond(m,between,(Across(a+.39f)*.0051f+Y*(i%2==0?.0095f:-.0095f)),Out(a+.39f),Mint);
                m.Bead(between+Out(a+.39f)*.002f,.00261f,Ivory);
                if(i%2==0 || i==1 || i==7){
                    var bloom=q+d*.0032f;
                    m.Link(q,x*.0034f,Y*.0033f,.00084f,Gilt,12);
                    Rosette(m,bloom,x,Y,i==0?.0138f:i%2==0?.0094f:.0077f,i%2==0?Garnet:Rose,i%2==0?Blush:Ivory);
                }else m.Bead(q,.00445f,Blush);
            }
            m.Link(mid-Y*.0104f,u*.0034f,Y*.0047f,.00077f,Gilt,16);
            m.Bead(mid-Y*.0169f,.00313f,Ivory);
        }else{
            for(int i=-1;i<=1;i+=2){
                m.Wire(t=>At(t*2*PI,i*(.0069f+.0032f*Cos(t*6*PI))),.00155f,Silver,72,true);
                m.Wire(t=>At(t*2*PI,i*.0064f*Cos(t*6*PI)),.00103f,Gilt,64,true);
            }
            for(int i=1;i<6;i++){
                float a=i*PI/3;
                var at=At(a)+Out(a)*.0015f;
                m.Arc(At(a,-.0065f),at+Out(a)*.002f,At(a,.0065f),.00092f,Gilt,1,8);
                if(i%2==1)m.StarCut(at,Across(a)*.0047f,Y*.0068f,Out(a)*.0025f,Gilt);
                else Cabochon(m,at,Across(a)*.0036f,Y*.0045f,Violet,Silver);
            }
            m.Link(mid,u*.0129f,Y*.013f,.0011f,Silver,32);
            // Suspend the star between the bezels. A wide bar behind it
            // would fill the negative space between the moon's tips.
            for(int s=-1;s<=1;s+=2){
                var setting=mid+u*.0042f+front*.0031f;
                var attach=mid+u*.0042f+Y*(s*.0123f);
                m.Arc(attach,setting+Y*(s*.0101f),setting+Y*(s*.0061f),.00047f,Silver,1,8);
            }
            m.Crescent(mid+front*.0016f,u*.0111f,Y*.0111f,front,Gilt);
            for(int i=-3;i<=3;i++){
                float a=i*.27f;
                var q=mid+front*.0036f-u*(.0085f*Cos(a))+Y*(.0098f*Sin(a));
                m.Bead(q,i==0?.00133f:.00081f,i==0?Violet:Ivory);
            }
            m.StarCut(mid+front*.0031f+u*.0042f,u*.0061f,Y*.0093f,front*.0035f,Silver);
            m.Brilliant(mid+u*.0042f+front*.0064f,u*.0031f,Y*.0047f,front*.0029f,Violet);
            Pendant(m,mid-Y*.0127f,u,Y,.0046f,Violet,Silver);
        }
    }
    static void Hairpiece(ForestMesh m,int id,bool paired){
        Vector3 Radial(float a)=>X*Sin(a)+Z*Cos(a);
        Vector3 Across(float a)=>X*Cos(a)-Z*Sin(a);
        Vector3 Band(float a){
            float back=Max(0,-Cos(a));
            float r=.202f+.041f*back+.012f*Cos(a)*Cos(a)-.006f*back*back;
            return Radial(a)*r+Y*(.266f+.027f*Cos(a)+.01f*Cos(2*a));
        }
        if(id==3){
            // Loosely plaited stem, with the fullest spray above one brow.
            for(int i=-1;i<=1;i+=2)m.Wire(t=>Band(2*PI*t)+Y*(i*.0054f*Cos(16*PI*t)),.0035f,i==1?Gilt:Jade,112,true);
            for(int j=0;j<16;j++){
                float a=j*PI/8;
                var n=Radial(a);var x=Across(a);
                var q=Band(a)+n*.005f;
                var up=(Y-n*.34f).normalized;
                Frond(m,q,(x*.037f+up*(j%2==0?.036f:-.029f)),n,j%3==1?C(0x5fc8a6):Mint);
                Frond(m,q,(x*.044f-up*(j%2==0?.022f:-.026f)),n,Gilt,true);
                if(j%2==0 || j==13 || j==15){
                    float r=j==14?.054f:j==2?.043f:j%4==0?.035f:.028f;
                    Rosette(m,q+n*.008f,x,up,r,C(0xffc36c),Ivory,6);
                }else m.Bead(q,.011f,Ivory);
                m.Bead(Band(a+.19f)+Radial(a+.19f)*.008f,.0066f,j%3==0?Lagoon:Ivory);
            }
            Pendant(m,Band(0)-Y*.018f+Z*.012f,X,Y,.019f,Lagoon,Gilt);
            Spray(m,Band(0)+Z*.013f,X,Y,Z,id);
            return;
        }
        int start=id==4?1:-1;
        for(int s=start;s<=1;s+=2){
            float a=s*(id==4?1.015f:.91f);
            var q=paired?V(s*.092f,s*.019f,0):Band(a)+Radial(a)*(id==4?.001f:.003f);
            float facing=paired?.19f*s:id==4?a:a*.67f;
            var n=(Radial(facing)+Y*(id==4?.49f:.27f)).normalized;
            var right=Across(facing);
            var up=Vector3.Cross(n,right).normalized;
            var outwards=right*s;
            Spray(m,q+n*.009f,outwards,up,n,id);
            if(id==4){
                for(int k=-2;k<=2;k++){
                    var root=q+right*(k*.016f);
                    m.Arc(root,root-up*.037f-n*.057f,root-up*.064f-n*.092f,.004f,Gilt,.25f);
                }
                // Three arching ears of grain follow the curve of the hair.
                for(int k=-1;k<=1;k++){
                    var end=right*(k*.086f-.017f)+up*(k==0?.137f:.098f)-n*.016f;
                    Vector3 Stem(float t)=>q+end*t+right*(.044f*t*(1-t));
                    m.Wire(Stem,.0037f,Gilt,16,false,.26f);
                    var axis=end.normalized;
                    for(int i=0;i<6;i++){
                        float t=.23f+i*.119f;
                        var direction=(axis+right*(i%2==0?-.77f:.67f)).normalized;
                        Frond(m,Stem(t),direction*(.041f-.002f*i),n,Gilt,true);
                    }
                    m.Bead(Stem(1),.0072f,Ivory);
                }
                m.Link(q,right*.035f,up*.035f,.0039f,Gilt,36);
                Cabochon(m,q+n*.005f,right*.021f,up*.029f,Lagoon,Gilt,true);
                for(int k=0;k<2;k++){
                    var anchor=Band(a+.88f)+Y*(.004f+k*.019f);
                    Vector3 Swag(float t)=>Vector3.Lerp(q,anchor,t)+(right*.032f+n*.115f-Y*(.245f+k*.076f))*t*(1-t);
                    m.Wire(Swag,.0021f,Gilt,28);
                    for(int j=1;j<8;j++)m.Bead(Swag(j/8f),.0049f,j%2==1?Ivory:Gilt,j%2==1?Pearl:Alloy);
                    m.Bead(anchor,.0094f,Lagoon);
                }
                Pendant(m,q-up*.032f,right,Y,.034f,Lagoon,Gilt);
            }else{
                for(int fork=-1;fork<=1;fork+=2){
                    var h=outwards*(fork*.014f);
                    m.Arc(q+h,q+h-up*.037f-n*.056f,q+h-up*.086f-n*.078f,.0038f,Bronze,.27f);
                }
                m.Link(q,right*.023f,up*.017f,.0036f,Gilt);
                var twig=q+outwards*.083f+up*.105f-n*.071f;
                var bud=q-outwards*.06f+up*.047f+n*.017f;
                var spray=twig-outwards*.042f-up*.037f;
                m.Arc(q,q+up*.058f,twig,.006f,Bronze,.4f);
                m.Arc(q,q+up*.069f,spray,.0046f,Gilt,.48f);
                m.Arc(q,q+up*.043f,bud,.0044f,Bronze,.39f);
                Frond(m,q,outwards*.101f+up*.015f,n,C(0x69dbc3));
                Frond(m,q,-outwards*.048f+up*.083f,n,Gilt,true);
                Frond(m,twig-up*.052f,-outwards*.056f+up*.032f,n,Gilt,true);
                m.Bead(twig,.0148f,Garnet);
                Rosette(m,bud,right,up,.034f,Rose,Ivory);
                Rosette(m,spray,right,up,.038f,Garnet,Blush);
                Rosette(m,q+n*.014f,right,up,.057f,Garnet,Blush);
                for(int j=0;j<2;j++){
                    var top=q+outwards*(.026f+j*.03f);
                    var tip=top-Y*(j==0?.066f:.039f);
                    m.Arc(q,top+Y*.019f,top,.0032f,Gilt);
                    m.Arc(top,top-Y*.023f,tip,.0023f,Gilt);
                    m.Bead(Vector3.Lerp(top,tip,.68f),.0064f,Ivory);
                    Pendant(m,tip,right,Y,.019f,j==0?Garnet:Apricot,Gilt);
                }
            }
        }
    }
    static void EarDrops(ForestMesh m,int effect){
        for(int s=-1;s<=1;s+=2){
            var q=V(.205f*s,.084f,-.084f);
            var x=V(.936f,0,-s*.352f);
            var n=Vector3.Cross(x,Y);
            m.Link(q-Y*.005f,x*.008f,Y*.013f,.0021f,Gilt);
            if(effect==0){
                Rosette(m,q+n*.008f,x,Y,.019f,Garnet,Blush);
                m.Bead(q-Y*.023f,.0074f,Ivory);
            }else{
                var low=q-Y*.047f;
                m.Bead(q,.0084f,effect==2?Ivory:Blush);
                m.Arc(q-Y*.013f,q-Y*.017f,low+Y*.018f,.0017f,Gilt);
                if(effect==2){
                    m.Crescent(low,x*(.023f*s),Y*.024f,n,Gilt);
                    m.Arc(low+Y*.021f,low+x*(s*.008f)+Y*.021f,low+x*(s*.009f)+Y*.009f,.001f,Silver,1,8);
                    m.StarCut(low+x*(s*.009f),x*.0095f,Y*.014f,n*.005f,Silver);
                    m.Bead(low+Y*.022f,.0049f,Lagoon);
                    Pendant(m,low-Y*.021f,x,Y,.013f,Lagoon,Gilt);
                }else{
                    Rosette(m,low,x,Y,.026f,Garnet,Ivory);
                    Pendant(m,low-Y*.018f,x,Y,.017f,Blush,Gilt);
                }
            }
        }
    }
    static void Mantle(ForestMesh m,int id,bool male){
        var dye=C(DewLedger.Hues[id]);
        var metal=id==8?Silver:Gilt;
        Vector3 Fold(float a,float t){
            float forward=Max(0,Cos(a));
            float fall=forward*forward;
            float pleat=Cos(a*12);
            float edge=t*t*t;
            float petal=id==7?Pow(.5f-.5f*Cos(a*6),.68f):0;
            float eclipse=id==8?Pow(1-Abs(Sin(a)),2):0;
            float curl=t*t*(.008f*pleat+.003f*Cos(24*a))+
                edge*(petal*.012f+eclipse*.007f);
            float width=.074f+(male?.166f:.152f)*(1-Pow(1-t,2))+.006f*t+curl;
            float depth=.064f+(.077f+(male?.013f:.046f)*forward)*(1-Pow(1-t,1.9f))+curl;
            float drop=t*(.098f*t+.048f*fall)+.012f*t+.013f*pleat*t*t*t+(id==8?.018f*t:0);
            if(id==7)drop+=edge*(.036f*petal-.012f*Cos(a*6));
            if(id==8)drop+=edge*(.052f*eclipse+.011f*Sin(3*a));
            return V(Sin(a)*width,.038f-drop,Cos(a)*depth+.009f);
        }
        m.Drape(Fold,dye);
        m.Wire(t=>Fold(t*2*PI,0),.0044f,metal,64,true);
        m.Wire(t=>Fold(t*2*PI,.91f),.0021f,metal,144,true);
        m.Wire(t=>Fold(t*2*PI,1),.0037f,metal,144,true);
        for(int k=1;k<12;k++){
            float a=k*PI/6;
            var q=Fold(a,1);
            m.Link(q-Y*.004f,(X*Cos(a)-Z*Sin(a))*.0049f,Y*.006f,.0018f,metal,12);
            m.Bead(q-Y*.0127f,.0061f,Ivory);
        }
        var clasp=Fold(0,.69f)+Z*.012f;
        Brocade(m,id,Fold,clasp);
        for(int s=-1;s<=1;s+=2){
            var end=Fold(s*1.15f,.4f);
            Vector3 Loop(float t)=>Fold(t*s*1.15f,.69f-.29f*t+.195f*Sin(PI*t))+(Z*.009f+X*(s*t*.006f));
            m.Wire(Loop,.0019f,metal,40);
            for(int j=1;j<7;j++)m.Bead(Loop(j/7f),j%2==0?.0055f:.0036f,Ivory);
            m.Bead(end,.0073f,metal,Alloy);
            if(id!=8)Frond(m,clasp,(X*(s*.053f)+Y*.026f),Z,metal,id==7);
        }
        if(id==7)Rosette(m,clasp+Z*.009f,X,Y,.036f,Garnet,Blush,7);
        else if(id==8){
            m.Crescent(clasp,X*.031f,Y*.032f,Z,Gilt);
            m.StarCut(clasp+X*.008f,X*.019f,Y*.028f,Z*.011f,Silver);
            m.Bead(clasp+X*.008f+Z*.011f,.0074f,Violet);
        }else Cabochon(m,clasp,X*.022f,Y*.029f,Lagoon,metal,true);
        Pendant(m,clasp-Y*.029f,X,Y,.018f,id==8?Violet:Ivory,metal);
    }
}
