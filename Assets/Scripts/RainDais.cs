using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The seven glass drops on the bell have matching sockets underfoot.
// Two lines wrap over separate sheaves. Raising the central disk by a metre
// pays out exactly a metre on each outer counterweight.
internal sealed partial class RainBell {
    Transform landing,pan,weights,innerLine,outerLine;
    const float WheelY=13.6f,LineX=2.87f,LineZ=1.05f,Sheave=.48f;
    static void Circle(ForestMesh m,Vector3 center,float radius,float width,Color color,int k=1,int n=72)=>
        m.SeaRing(center,X,Z,radius,width,color,k,n,7);
    void MakeDais(){
        var fixedPart=new ForestMesh(401);
        var disk=new ForestMesh(402);
        var bolts=new ForestMesh(403);
        var a=new ForestMesh(404);
        var b=new ForestMesh(405);
        var soot=C(0x303642);var stone=C(0x666c72);var cord=C(0x962823);
        // The outer walk is a ring. Looking down beside a raised lift reveals
        // the underside, an open shaft and the cross braces, not a second floor.
        for(int j=0;j<112;j++){
            float u=Tau*j/112,v=Tau*(j+1)/112;
            Vector3 left=Rad(u),right=Rad(v);
            var tint=j%4==0?C(0x414f56):j%4==1?C(0x49555a):C(0x45515b);
            fixedPart.Quad(left*3.03f,right*3.03f,right*10.67f,left*10.67f,tint,0);
            fixedPart.Quad(left*3.03f,left*3.03f-Y*.9f,right*3.03f-Y*.9f,right*3.03f,Jade,1);
            fixedPart.Quad(left*10.67f,right*10.67f,right*10.36f-Y*.72f,left*10.36f-Y*.72f,stone,0);
            fixedPart.Quad(left*10.36f-Y*.72f,right*10.36f-Y*.72f,right*3.03f-Y*.9f,left*3.03f-Y*.9f,soot,0);
            if(j%4==0){
                fixedPart.Tube(left*3.14f,left*10.44f,.014f,.027f,OldGold,5,1,false);
                fixedPart.Tube(left*3.52f-Y*.81f,left*9.86f-Y*.71f,.19f,.12f,Jade,6,1,false);
            }
        }
        Circle(fixedPart,Vector3.zero,3.13f,.073f,Brass);
        Circle(fixedPart,Vector3.zero,3.5f,.027f,OldGold);
        Circle(fixedPart,Vector3.zero,8.29f,.041f,OldGold,1,112);
        Circle(fixedPart,Vector3.zero,10.44f,.097f,OldGold,1,112);
        Circle(fixedPart,-Y*.66f,10.35f,.14f,Jade,1,112);
        // BellStep supplies the walking plane, including a descending
        // disk. Only the furniture above it should push back on a rider.
        int railStart=fixedPart.SkinStart;
        for(int j=0;j<28;j++){
            float angle=Tau*j/28;
            var d=Rad(angle);var start=d*10.47f;
            var finial=start+Y*(j%4==0?.86f:.51f);
            fixedPart.Tube(start-Y*.94f,finial,.179f,.11f,Jade,8,1,false);
            fixedPart.Oval(finial,X*.147f+Y*.196f+Z*.147f,Brass,1,9,6);
            Stroke(fixedPart,9,u=>Rad(angle+u*Tau/28)*10.47f+Y*(.42f-.26f*Sin(u*PI)),.039f,.039f,OldGold);
            if(j%4==0){
                int index=j/4;
                var anchor=start-Y*2.25f;
                fixedPart.Tube(start-Y*.67f,anchor,.044f,.032f,Silk,7,3,false);
                fixedPart.Oval(anchor,new Vector3(.184f,.364f,.184f),C(Pigment(index)),4+index,12,7);
            }
        }
        // Inlaid iris with seven curved, overlapping rays and a rolled apron.
        disk.Tube(-Y*.54f,-Y*.018f,2.69f,2.95f,C(0x224951),96,1,false);
        disk.Tube(-Y*.84f,-Y*.49f,1.57f,2.71f,OldGold,84,1,false);
        Circle(disk,-Y*.42f,2.78f,.074f,Brass);
        Circle(disk,-Y*.026f,2.93f,.041f,Brass);
        Circle(disk,Vector3.zero,2.61f,.019f,Leaf,2);
        Circle(disk,Vector3.zero,.61f,.027f,Brass);
        for(int j=0;j<7;j++){
            int index=j;
            float angle=Tau*j/7-PI*.5f;
            var d=Rad(angle);
            for(int s=-1;s<=1;s+=2){
                int side=s;
                Stroke(disk,19,u=>Rad(angle+.29f*u+side*.292f*Sin(PI*u))*(.65f+1.78f*u)
                    +Y*.005f,.026f,.012f,Brass);
                Stroke(fixedPart,18,u=>Rad(angle+side*.16f*Sin(PI*u))*(3.61f+4.21f*u),
                    .024f,.011f,OldGold);
            }
            var bud=Rad(angle+.196f)*1.83f;
            Circle(disk,bud,.207f,.024f,OldGold,1,24);
            disk.Oval(bud,new Vector3(.179f,.043f,.179f),C(Pigment(index)),4+index,16,6);
            for(int k=0;k<4;k++){
                float r=4.22f+k*.48f;
                fixedPart.Oval(d*r,new Vector3(.07f,.024f,.07f),C(Pigment(index)),4+index,8,4);
            }
        }
        for(int s=-1;s<=1;s+=2){
            var line=X*(LineX*s)+Z*LineZ;
            var returnLine=line+X*(2*s*Sheave);
            var center=line+X*(s*Sheave);
            var axle=center+Y*WheelY;
            var post=center+Z*.45f;
            fixedPart.Tube(post-Y*.76f,post+Y*(WheelY+.51f),.167f,.118f,Jade,12,1,false);
            for(int k=0;k<6;k++){
                var top=post+Y*(.12f+2.49f*k);
                fixedPart.Tube(top,top+Y*.085f,.221f,.202f,OldGold,12,1,false);
            }
            fixedPart.Tube(axle-Z*.185f,axle+Z*.61f,.116f,.116f,Brass,12,1,false);
            fixedPart.SeaRing(axle,X,Y,Sheave,.127f,OldGold,1,46,9);
            for(int k=0;k<8;k++){
                var radius=X*Cos(Tau*k/8)+Y*Sin(Tau*k/8);
                fixedPart.Tube(axle,axle+radius*Sheave,.057f,.033f,Brass,7,1,false);
            }
            fixedPart.Oval(post+Y*(WheelY+.56f),new Vector3(.18f,.31f,.18f),Leaf,2,10,6);
            disk.Tube(line-X*(s*.62f)-Y*.34f,line-Y*.34f,.168f,.126f,OldGold,9,1,false);
            disk.SeaRing(line-Y*.183f,X,Y,.19f,.061f,Brass,1,24);
            a.Tube(line,line+Y,.04f,.04f,cord,9,3,false);
            b.Tube(returnLine,returnLine+Y,.04f,.04f,cord,9,3,false);
            bolts.Tube(returnLine-Y*1.17f,returnLine,.293f,.182f,Jade,16,1,false);
            for(int k=0;k<3;k++)Circle(bolts,returnLine-Y*(.176f+.448f*k),.202f+.04f*k,.039f,Brass,1,21);
            bolts.Oval(returnLine-Y*1.19f,new Vector3(.2f,.24f,.2f),OldGold,1,12,7);
        }
        var barStart=disk.SkinStart;
        Guides(fixedPart,disk);
        fixedPart.SolidSkin(railStart,ForestMesh.Skin.Structure,.048f);
        disk.SolidSkin(barStart,ForestMesh.Skin.Structure,.039f);
        Transform Part(ForestMesh m,string label,Transform parent,bool solid=false){
            var tr=m.Place(label,metal,Vector3.zero,solid);
            if(solid)tr.gameObject.layer=IslandContact.MovingLayer;
            tr.SetParent(parent,false);
            return tr;
        }
        landing=Part(fixedPart,"落泉台 · 七海环廊",tower,true);
        landing.localPosition=Z*-8.8f;
        pan=Part(disk,"七瓣升台",landing,true);
        weights=Part(bolts,"压雨砣",landing);
        innerLine=Part(a,"内绳",landing);
        outerLine=Part(b,"外绳",landing);
        for(int s=-1;s<=1;s+=2){
            var line=X*(LineX*s)+Z*LineZ;
            var outside=line+X*(2*s*Sheave);
            WaterBody.Pill(weights,outside-Y*.738f,.296f,1.544f);
            WaterBody.Box(innerLine,line+Y*.5f,new Vector3(.078f,1,.078f));
            WaterBody.Box(outerLine,outside+Y*.5f,new Vector3(.078f,1,.078f));
        }
        foreach(var part in new[]{pan,weights,innerLine,outerLine}){
            part.gameObject.layer=IslandContact.MovingLayer;
            var body=part.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true;body.useGravity=false;
        }
    }
    void PositionDais(Vector3 p,bool present){
        Show(landing,present);
        if(!present)return;
        float h=Clamp(p.y-tower.position.y,0,10.5f);
        float counter=12.58f-h;
        pan.localPosition=innerLine.localPosition=Y*h;
        weights.localPosition=outerLine.localPosition=Y*counter;
        innerLine.localScale=new Vector3(1,WheelY-h,1);
        outerLine.localScale=new Vector3(1,WheelY-counter,1);
    }
}
