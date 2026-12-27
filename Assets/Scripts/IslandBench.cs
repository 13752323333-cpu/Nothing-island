using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class IslandFolk {
    // A split-reed mat catches wood curls or keeps a packet of letters off
    // the damp grass. It follows the ground; the table stays level above it.
    static void Rushes(VillageMesh m,Vector3 at,Quaternion turn,bool paper){
        const int length=24,width=14;
        var grid=new Vector3[width+1,length+1];
        var binding=paper?slate:Dye(0x7b3727);
        var reed=paper?Dye(0xb69669):Dye(0x937552);
        var field=paper?"Field1":HiddenCove.Name;
        for(int j=0;j<=width;j++)for(int i=0;i<=length;i++){
            float u=2f*i/length-1,v=2f*j/width-1;
            float corner=u*u*v*v;
            var p=V(.824f*u+.023f*v+.012f*Sin(j*1.6f),0,.494f*v+.022f*u+.011f*Sin(i*.84f));
            p*=1-.054f*corner*corner;
            if(!Physics.Raycast(at+turn*p+Y,-Y,out var hit,2,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) ||
                hit.collider.name!=field || hit.normal.y<.884f || Abs(hit.point.y-at.y)>.38f)return;
            p.y=hit.point.y-at.y+.013f+.019f*(1-u*u)*(1-v*v)+.002f*Sin(2.6f*i+4.9f*j);
            grid[j,i]=p;
        }
        Vector3 Cloth(float u,float v){
            float x=Clamp01(u)*length,z=Clamp01(v)*width;
            int i=Min((int)x,length-1),j=Min((int)z,width-1);
            return Vector3.Lerp(Vector3.Lerp(grid[j,i],grid[j,i+1],x-i),
                Vector3.Lerp(grid[j+1,i],grid[j+1,i+1],x-i),z-j);
        }
        Color Fibre(float u,float v){
            float stripe=Cos(u*PI*length);
            float cross=Sin(v*PI*width*.5f);
            var p=Cloth(u,v);
            float corner=V(Abs(p.x)-.567f,0,Abs(p.z)-.216f).sqrMagnitude;
            float shaded=.66f+.29f*Clamp01(corner*12)+.04f*stripe+.027f*cross;
            return Color.Lerp(reed,binding,Abs(u-.5f)>.44f?.63f:.06f)*shaded;
        }
        m.Surface(width,length,Cloth,reed,Linen,Fibre,false);
        for(int i=0;i<=length;i++)
            m.Line(t=>Cloth(i/(float)length,t),.006f,.006f,i%6==0?binding:reed*.96f,Linen,width,5);
        foreach(float edge in new[]{0f,1f}){
            m.Line(t=>Cloth(t,edge),.011f,.011f,binding,Linen,length,7);
            m.Line(t=>Cloth(t,Lerp(edge,1-edge,.044f))+Y*.004f,.005f,.005f,ochreWood,Linen,length,5);
            for(int j=0;j<23;j++){
                var p=Cloth(edge,(j+.5f)/23f);
                var tip=p+V((2*edge-1)*(.044f+.018f*Sin(3.7f*j)),-.01f,.012f*Cos(1.4f*j));
                m.Rod(p,tip,.006f,j%3==0?binding:reed,Linen,5);
            }
        }
        if(paper)return;
        // A few spills of pale cedar lead back to the hand plane above.
        for(int j=0;j<13;j++){
            var p=Cloth(.614f+.197f*Sin(8*j),.85f+.124f*Sin(2*j));
            m.Sweep(t=>p+V(.024f*Cos(9*t),.022f*(1+Sin(9*t)),.038f*(t-.5f)),
                t=>new Vector2(.009f,.002f),Z,ivory*.86f,Wood,14,5);
        }
    }

    static void LowerRack(VillageMesh m,bool paper){
        for(int j=-1;j<=1;j++)
            Plank(m,V(0,.538f,.109f*j),V(1.166f,.042f,.106f),cedar*.9f);
        for(int s=-1;s<=1;s+=2){
            var corner=V(.594f*s,.691f,.261f);
            m.Curve(corner,corner-X*(.038f*s)-Y*.116f,corner-X*(.213f*s),
                .023f,.022f,cedar,Wood);
            m.Egg(corner,V(.022f,.022f,.01f),bronze,Gold,12,6);
        }
        if(paper){
            // A stack of stitched packets, tied along the short edge.
            for(int i=0;i<3;i++){
                var c=V(-.239f+.026f*Sin(87*i),.58f+.038f*i,.01f);
                Plank(m,c,V(.4f,.037f,.296f),i==1?Dye(0xb8b495):ivory*.86f,Linen);
                Plank(m,c,V(.233f,.041f,.302f),slate*1.31f,Felt);
            }
            for(int i=0;i<2;i++){
                var axle=V(.191f+.136f*i,.615f,.009f);
                m.Rod(axle-Z*.139f,axle+Z*.139f,.056f,ivory,Linen,16);
                m.Rod(axle-Z*.158f,axle+Z*.158f,.017f,bark,Wood);
                m.Ring(axle,X*.055f,Y*.055f,.009f,silk,Silk,16);
            }
        }else{
            for(int i=0;i<3;i++){
                var beam=V(.032f*Sin(13*i),.605f,.105f*(i-1));
                Plank(m,beam,V(.89f,.089f,.096f),i==1?ochreWood:cedar);
                Plank(m,beam+X*.456f,V(.062f,.044f,.06f),ochreWood);
            }
        }
    }

    static void Binder(VillageMesh m){
        // Fold a single panel over the front edge of the desk. The last
        // rows carry the same paired stitches as the book's spine.
        Vector3 Cloth(float u,float t){
            float x=-.389f+.536f*(u-.5f);
            if(t<=.5f)return V(x,.847f,-.273f+t*1.214f);
            float f=2*t-1;
            float hem=.288f+.021f*Cos(4*PI*u)+.008f*Sin(3*PI*u);
            return V(x,.847f-hem*f,.334f+.033f*Sin(f*PI*.78f)+.015f*f*Cos(9*PI*u));
        }
        m.Surface(28,26,Cloth,slate,Silk,(u,t)=>Color.Lerp(slate,jade,.21f+.15f*Sin(u*PI*9)*t),false);
        foreach(float edge in new[]{0f,1f})
            m.Line(t=>Cloth(edge,t),.006f,.006f,bronze,Silk,28,5);
        foreach(float band in new[]{.828f,.943f,.99f})
            m.Line(u=>Cloth(u,band)+Z*.004f,.005f,.005f,band>.9f?ochreWood:jade,Linen,26,5);
        for(int j=0;j<11;j++){
            var p=Cloth(.05f+.09f*j,1);
            m.Rod(p,p-Y*(.031f+.012f*Sin(9*j)),.006f,j%2==0?bronze:jade,Silk,5);
        }
        for(int j=0;j<5;j++){
            var p=Cloth(.132f+.184f*j,.73f)+Z*.009f;
            m.Ring(p,X*.024f,Y*.032f,.0041f,j%2==1?ivory:bronze,Silk,9);
            m.Egg(p,V(.008f,.008f,.005f),jade,Glaze,8,6);
        }
        var tab=V(-.277f,1.11f,-.006f);
        Plank(m,tab,V(.084f,.005f,.241f),ivory,Linen);
        Plank(m,tab+V(0,.003f,.081f),V(.044f,.003f,.044f),silk,Silk);
        // An unrolled half-letter secured at the far end by a seal.
        Vector3 Letter(float u,float t)=>V(.266f+(u-.5f)*.436f,.851f+.021f*Pow(t,6)+.002f*Sin(u*7+t*4),
                .283f-.305f*t-.01f*Sin(PI*u*9)*(1-t));
        m.Surface(13,29,Letter,ivory,Linen,(u,t)=>ivory*(.952f+.048f*Sin(PI*u)),false);
        for(int i=0;i<3;i++){
            float u=.182f+.083f*i;
            m.Line(t=>Letter(u,.16f+t*(.53f+.13f*Cos(5*i)))+Y*.003f,.004f,.002f,bark,Linen,12,5);
        }
        var seal=Letter(.83f,.26f);
        Plank(m,seal+Y*.028f,V(.073f,.061f,.075f),silk,Felt);
        Plank(m,seal+Y*.056f,V(.07f,.013f,.07f),bronze,Gold);
        m.Egg(seal+Y*.074f,V(.025f,.024f,.023f),jade,Glaze);
    }

    static void Joiner(VillageMesh m){
        // A cloth tool roll wraps over the lip. Three chisels, each seated
        // in its own pocket, have ferrules matching the carpenter's key.
        var cloth=Dye(0x39514b);
        Vector3 Roll(float u,float t){
            float fold=Sin(Tau*(3*u+.26f))*.008f;
            var p=V(-.432f+.41f*(u-.5f),.845f,.106f);
            if(t<.4f)return p+Z*(t*.59f);
            return p+V(0,-.326f*(t-.4f)/.6f,.236f+(.028f+fold)*Sin((t-.4f)*4));
        }
        m.Surface(20,24,Roll,cloth,Linen,null,false);
        for(int j=0;j<3;j++){
            var p=Roll((j+.5f)/3,.735f)+Z*.03f;
            float reach=.091f+j*.012f;
            m.Rod(p-Y*.093f,p+Y*reach,.026f,j==1?cedar:bark,Wood);
            m.Egg(p+Y*reach,V(.026f,.009f,.026f),bronze,Gold,12,6);
            m.Ring(p+Y*(reach-.007f),X*.026f,Z*.026f,.0068f,bronze);
            m.Ring(p+Y*.012f,X*.026f,Z*.026f,.0052f,bronze);
        }
        Vector3 Pocket(float u,float t)=>Roll(u,.763f+.232f*t)+Z*(.021f+.055f*Abs(Sin(PI*u*3)));
        m.Surface(9,27,Pocket,ochreWood,Felt,(u,t)=>Color.Lerp(cedar,ochreWood,.18f+.25f*t),false);
        foreach(float edge in new[]{0f,1f})
            m.Line(u=>Pocket(u,edge),.006f,.006f,ochreWood,Linen,30,5);
        for(int k=0;k<4;k++){
            float u=k/3f;
            m.Line(t=>Pocket(u,t),.006f,.006f,bronze,Linen,10,5);
        }
        // A square and the short stop that holds a mortise in place.
        Plank(m,V(.113f,.859f,.269f),V(.643f,.022f,.047f),slate,Glaze);
        Plank(m,V(.43f,.868f,.137f),V(.057f,.041f,.351f),bark);
        for(int j=0;j<19;j++){
            var at=V(-.183f+.031f*j,.871f,.251f);
            m.Rod(at,at+Z*(j%4==0?.031f:.018f),.0024f,bronze,Gold,5);
        }
    }
}
