using UnityEngine;
using static ForestMesh;

internal sealed partial class TrailShelters {
    static void Beam(ForestMesh m,Vector3 a,Vector3 b,float radius,Color c,int type=0){
        m.Tube(a,b,radius,radius,c,7,type,false);
    }
    static void Cord(ForestMesh m,Vector3 a,Vector3 b,float sag,float radius=.021f){
        Vector3 At(float u)=>Vector3.Lerp(a,b,u)-Y*(4*u*(1-u)*sag);
        for(int j=0;j<12;j++)Beam(m,At(j/12f),At((j+1)/12f),radius,C(0xb69663));
    }
    static void Deck(ForestMesh m,float w,Color timber,Vector3 center,Quaternion rot){
        m.Box(P(0,-.19f,-.4f),P(w*2,.32f,5.6f),Dark);
        // A single unbroken walkable floor below the individually cut boards.
        for(int k=0;k<20;k++){
            float z=-3.06f+k*.28f;
            m.Box(P(0,-.03f,z),P(w*2+m.Range(.01f,.074f),.06f,.27f),C(0xb47c4f)*m.Range(.78f,1.14f),0,false);
            for(int s=-1;s<=1;s+=2){
                var nail=P(s*(w-.18f),0,z);
                m.Tube(nail-Y*.003f,nail+Y*.009f,.031f,.024f,Dark,6,7,false);
            }
        }
        for(int sign=-1;sign<=1;sign+=2){
            for(int k=0;k<4;k++){
                var q=P(sign*(w-.18f),-.17f,-2.94f+k*1.68f);
                m.Tube(q-Y*2.12f,q,.24f,.17f,Stone,8,6);
                m.Tube(q-Y*.27f,q,.25f,.25f,timber,9,0,false);
            }
            m.Box(P(sign*(w-.185f),-.41f,-.41f),P(.27f,.23f,5.68f),timber);
        }
        // Even on the tall redwood foundation the stair risers stay below .18 m.
        float start=-3.2f;
        int stairs=2;
        for(int k=0;k<4;k++){
            var q=center+rot*P(0,0,start-.39f*stairs);
            float y=IslandContact.Surface(q,1.25f);
            stairs=Mathf.Clamp(Mathf.CeilToInt((center.y-y)/.171f),2,13);
        }
        float depth=stairs*.39f;
        float rise=Mathf.Clamp((center.y-IslandContact.Surface(center+rot*P(0,0,start-depth),1.25f))/(stairs+.3f),.072f,.178f);
        for(int k=0;k<stairs;k++){
            var step=P(0,-rise*(1+k),start-(k+.5f)*.39f);
            m.Box(step-.13f*Y,P(2.19f,.26f,.394f),timber*1.32f);
            Beam(m,step-1.11f*X-Z*.17f,step+1.11f*X-Z*.17f,.029f,C(0xe8b470));
        }
        for(int sign=-1;sign<=1;sign+=2){
            var top=P(1.14f*sign,.71f,-3.16f);
            var end=top-Z*(depth-.17f)-Y*(rise*stairs);
            Beam(m,top,end,.066f,timber);
            foreach(var q in new[]{top,end}){
                m.Tube(q-Y*1.13f,q+Y*.067f,.087f,.074f,timber,9);
                m.Tube(q+Y*.071f,q+Y*.15f,.112f,.04f,Brass,9,7,false);
            }
        }
    }
    // A ribbed paper shade with a wire cage, cap, wick and tassel.
    static Vector3 Lamp(ForestMesh m,int id,Vector3 hook,float chain,float scale=1){
        var q=hook-Y*(chain+.326f*scale);
        var light=C(Glass[id]);
        int sides=id==3?12:id==5?6:8;
        void Part(float a,float b,float r,float end,Color c,int kind){
            m.Tube(q+Y*(a*scale),q+Y*(b*scale),r*scale,end*scale,c,sides,kind,false);
        }
        Beam(m,hook,q+Y*(.326f*scale),.018f,Dark);
        Part(.235f,.329f,.305f,.068f,Brass,7);
        Part(.196f,.241f,.223f,.274f,Dark,0);
        Part(.108f,.203f,.236f,.166f,light,10);
        Part(-.145f,.113f,.235f,.236f,light,10);
        Part(-.228f,-.14f,.166f,.236f,light,10);
        Part(-.279f,-.214f,.154f,.201f,Brass,7);
        Part(-.349f,-.274f,.043f,.105f,Dark,0);
        m.Hoop(q+Y*(.238f*scale),X,Z,.292f*scale,.012f*scale,Brass,7,24);
        m.Hoop(q-Y*(.219f*scale),X,Z,.201f*scale,.011f*scale,Brass,7,24);
        for(int k=0;k<sides;k++){
            var outDir=Rad(6.283185f*k/sides)*.234f;
            Beam(m,q+(outDir-Y*.21f)*scale,q+(outDir+Y*.207f)*scale,.014f*scale,Dark);
            var d=Rad(6.283185f*(k+.5f)/sides);
            var across=Vector3.Cross(d,Y);
            float reach=id==3?.346f:id==0?.23f:.29f;
            var root=q+(d*.191f-Y*.204f)*scale;
            var end=(d*.054f+Y*reach+across*(id==2?.084f:0))*scale;
            m.Vane(root,end,across*((id==1?.066f:.041f)*scale),d*(.061f*scale),
                C(Frame[id]),Brass,7);
            if(k%2==0)m.Oval(root+end,Vector3.one*(.024f*scale),Brass,7,7,5);
        }
        for(int k=-1;k<=1;k++){
            var top=q+(X*(.021f*k)-Y*.31f)*scale;
            m.Tube(top,top+P(.025f*k,-.21f+.05f*k,0)*scale,.016f,.027f,C(id==5?0xb4d8dc:0xb54927),5,9,false);
        }
        return q;
    }
    static void Plant(ForestMesh m,Vector3 q,int id){
        var pot=C(id==1?0x417c76:0xb96842);
        m.Tube(q,q+Y*.382f,.213f,.31f,pot,13,6,false);
        m.Tube(q+Y*.31f,q+Y*.41f,.326f,.315f,pot*1.25f,13,6,false);
        m.Tube(q+Y*.417f,q+Y*.421f,.276f,.276f,Dark,12,0,false);
        for(int k=0;k<17;k++){
            var d=Rad(k*2.4f);
            var v=d*m.Range(.21f,.54f)+Y*m.Range(.13f,.75f);
            var b=q+Y*.389f+d*.095f;
            m.Blade(b,v,Vector3.Cross(d,Y)*.109f,C(0x81ac48)*m.Range(.61f,1.08f));
            if(k%3!=0)continue;
            var p=b+v*.92f;
            for(int j=0;j<5;j++){
                var petal=Rad(j*1.257f);
                m.Blade(p,petal*.092f+Y*.056f,Vector3.Cross(Y,petal)*.044f,C(id==3?0xffabc1:0xffde88));
            }
        }
    }
    static void Table(ForestMesh m,Vector3 q,Color timber,bool books){
        m.Box(q+Y*.74f,P(2.07f,.134f,.76f),timber*1.54f);
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
            m.Box(q+P(j*.84f,.36f,k*.248f),P(.109f,.72f,.107f),timber);
        var top=q+Y*.808f;
        if(books){
            for(int k=0;k<4;k++){
                var b=top+P(-.51f+.032f*k,.047f+.084f*k,0);
                var cover=C(k%2==0?0x4b7c68:0x92462b);
                m.Box(b,P(.51f,.069f,.36f),C(0xd9c297),9,false);
                m.Box(b+Y*.04f,P(.55f,.014f,.4f),cover,9,false);
                m.Box(b-Z*.18f,P(.55f,.084f,.035f),cover,9,false);
            }
        }else{
            m.Tube(top-X*.45f,top-X*.45f+Y*.2f,.204f,.236f,C(0x69856f),14,6,false);
            m.Tube(top-X*.45f+Y*.2f,top-X*.45f+Y*.34f,.25f,.071f,C(0xc3bf99),14,6,false);
            Beam(m,top-X*.636f+Y*.131f,top-X*.844f+Y*.29f,.052f,C(0xb9bc9c),6);
        }
        foreach(float x in new[]{.17f,.55f}){
            var p=top+X*x-Z*.13f;
            m.Tube(p,p+Y*.14f,.071f,.104f,C(0xf2dbb1),12,6,false);
            m.Tube(p+Y*.14f,p+Y*.145f,.092f,.092f,C(0x5b3118),12,0,false);
        }
    }
    static void Rails(ForestMesh m,Vector3 a,Vector3 b,Color timber){
        m.Box((a+b)*.5f+Y*.87f,P(Mathf.Abs(b.x-a.x)+.137f,.126f,Mathf.Abs(b.z-a.z)+.137f),timber);
        int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.53f);
        for(int k=0;k<=count;k++){
            var pos=Vector3.Lerp(a,b,k/(float)count);
            m.Tube(pos,pos+Y*.86f,.063f,.054f,timber,7,0,false);
        }
    }
    static void Furnish(ForestMesh m,int id,Color timber){
        // Wainscot and exposed beams break up the long interior walls.
        for(int sign=-1;sign<=1;sign+=2){
            for(int k=-6;k<=6;k++){
                var slat=P(sign*2.314f,.52f,.17f+k*.307f);
                m.Box(slat,P(.062f,1.07f,.295f),timber*m.Range(.92f,1.42f),0,false);
            }
            for(int j=0;j<3;j++){
                float z=-1.67f+j*1.73f;
                m.Box(P(sign*2.24f,1.65f,z),P(.17f,3.29f,.171f),Dark,0,false);
                if(sign==1)m.Box(P(0,3.219f,z),P(4.63f,.183f,.164f),Dark,0,false);
            }
            m.Box(P(sign*2.27f,1.095f,.12f),P(.15f,.083f,4.04f),C(0xbc8d56),0,false);
            for(int k=-1;k<=1;k++){
                var cushion=P(sign*1.936f,.73f,k*.53f+.22f);
                m.Box(cushion,P(.438f,.137f,.466f),C(k==0?0xb7754e:0x5a7c70),5,false);
            }
        }
        // Hem and woven diamond motif on the runner.
        for(int k=-2;k<=2;k++)for(int j=0;j<4;j++){
            Vector3 End(int u)=>P(.41f*k+.165f*Mathf.Sin(u*1.5708f),.049f,.28f+.282f*Mathf.Cos(u*1.5708f));
            Beam(m,End(j),End(j+1),.012f,C(0xe8c691),5);
        }
        if(id==1){
            var colors=new[]{0x466256,0xc57f43,0x953f2c,0x46677b,0xdeb369};
            for(int row=0;row<3;row++){
                var shelf=P(0,1.4f+.51f*row,1.88f);
                m.Box(shelf,P(3.32f,.083f,.405f),timber,0,false);
                for(int j=-10;j<=10;j++){
                    float ht=m.Range(.235f,.445f);
                    var b=shelf+P(j*.144f,.04f+ht*.5f,-.028f);
                    m.Box(b,P(.129f,ht,.298f),C(colors[(j+10+2*row)%5]),5,false);
                    m.Box(b+P(0,ht*.26f,-.152f),P(.122f,.027f,.012f),Brass,7,false);
                }
            }
            m.Box(P(0,2.96f,-2.19f),P(1.05f,.41f,.073f),C(0x326452),5,false);
            for(int j=-1;j<=1;j+=2){
                var o=P(j*.19f,2.93f,-2.24f);
                m.Quad(o-X*.149f-Y*.108f,o+X*.149f-Y*.108f,o+X*.149f+Y*.108f,o-X*.149f+Y*.108f,C(0xffdda0),5);
            }
        }else if(id==4){
            // A copper stove with a bright firebox, flue and split logs.
            var q=P(1.62f,0,1.39f);
            m.Box(q+Y*.69f,P(.91f,1.31f,.74f),Dark,6);
            m.Box(q+P(0,.69f,-.393f),P(.654f,.61f,.044f),C(0xff8035),3,false);
            for(int k=-2;k<=2;k++)
                m.Box(q+P(.129f*k,.69f,-.435f),P(.027f,.71f,.033f),Dark,0,false);
            m.Box(q+Y*1.363f,P(.99f,.097f,.84f),Brass,7,false);
            m.Tube(q+Y*1.41f,q+Y*3.48f,.15f,.144f,Dark,12,7,false);
            for(int i=0;i<5;i++)
                m.Box(P(-.61f,1.52f+.256f*i,2.01f),P(2.48f,.219f,.118f),timber*m.Range(.72f,1.34f),0,false);
            for(int i=0;i<6;i++){
                var hook=P(-1.39f+.32f*i,2.39f,1.88f);
                m.Tube(hook,hook-Y*.49f,.022f,.033f,Brass,6,7,false);
                m.Tube(hook-Y*.49f,hook-Y*.62f,.091f,.068f,C(0x788381),9,7,false);
            }
        }else{
            // Herb bundles dry above a desk. Light enters around a second lattice.
            Window(m,-.58f,2.014f,timber,id);
            Window(m,.58f,2.014f,timber,id);
            for(int j=-2;j<=2;j++){
                var pos=P(.56f*j,2.87f,1.64f);
                Beam(m,pos,pos+Y*.48f,.022f,Brass);
                Vines(m,pos-X*.125f,pos+X*.125f,id,6);
            }
            Vines(m,P(-.93f,3.39f,-3.16f),P(.36f,3.37f,-3.16f),id,9);
        }
    }
    static void Vines(ForestMesh m,Vector3 a,Vector3 b,int id,int count){
        for(int k=0;k<count;k++){
            Vector3 o=Vector3.Lerp(a,b,m.Range(0,1));
            var length=Y*m.Range(.21f,.94f);
            var hue=C(id==3?0xe2989d:id==1?0xc89838:0x79a141)*m.Range(.76f,1.22f);
            m.Spray(o,Rad(k)*.34f-length,(b-a).normalized*.266f,hue,k%4);
        }
    }
}
