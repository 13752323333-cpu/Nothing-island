using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// One cached mesh for each cut. The pose uses the neck origin and the
// chest orientation so looking over a shoulder never twists the collar.
internal sealed partial class DewCraft {
    internal Transform Collar(int id,Spirit body){
        var look=TravelOutfit.All[id];
        var item=Make("旅衣 · "+look.name,body.root,m=>CutCollar(m,id,look),finish:jewels);
        item.gameObject.layer=body.root.gameObject.layer;
        if(body.Male)item.localScale=V(1.08f,1.04f,1.045f);
        return item;
    }

    static void CutCollar(ForestMesh m,int id,TravelOutfit look){
        Color ink=look.ground,silk=look.panel,trim=look.thread;
        float point=id==3?.075f:id==6?.063f:.036f;
        Vector3 Cloth(float a,float t){
            float front=Cos(a),side=Sin(a),flute=Cos(12*a);
            float edge=id switch{
                1=>.025f*(1-Cos(10*a)),
                2=>.048f*Abs(Sin(3*a+.31f)),
                3=>.05f*Max(0,-front)-.018f*Abs(side),
                4=>.024f*(1-Cos(7*a)),
                5=>.016f*Abs(Sin(8*a)),
                6=>.058f*Pow(Abs(front),5)+.015f*Sin(3*a),
                _=>.029f*(1-Sin(a+.52f))
            };
            float spread=t*(2-t),fold=t*t*(.006f*flute+.003f*Sin(a*6));
            float width=.061f+spread*(id==5?.154f:id==3?.113f:.135f)+fold;
            float depth=.057f+spread*(.054f+.017f*Max(0,front))+fold;
            float drop=t*(.024f+.058f*t+point*Pow(Max(0,front),3))+
                t*t*t*(edge+.005f*flute);
            return V(width*side,.021f-drop,depth*front+.003f);
        }
        m.Drape(Cloth,id==2 || id==4 || id==7?silk:ink);
        m.Wire(t=>Cloth(2*PI*t,0),.0038f,trim,72,true);
        m.Wire(t=>Cloth(2*PI*t,.90f),.0021f,id==3?Ivory:ink,168,true);
        m.Wire(t=>Cloth(2*PI*t,1),.0031f,trim,192,true);
        var clasp=Cloth(0,.68f)+Z*.012f;
        switch(id){
            case 1:
                // Curled leaves grow from the neckline. Stems end in open
                // porcelain bells, with the stamens visible from below.
                for(int k=0;k<10;k++){
                    float a=(k+.5f)*PI/5;
                    var outwards=V(Sin(a),0,Cos(a));
                    var root=Cloth(a,.23f)+Y*.004f;
                    var tip=Cloth(a,.95f)+outwards*.018f-Y*.01f;
                    var vein=outwards*.82f+Y*.57f;
                    m.PetalBlade(root,tip-root,V(Cos(a),0,-Sin(a))*.041f,vein,C(0x27724e),silk,true);
                    m.Arc(root,(root+tip)*.5f+vein*.019f,tip,.00185f,trim,.27f);
                }
                for(int i=-1;i<=1;i++){
                    var q=clasp+V(i*.025f,-.018f-(i==0?.022f:0),.006f);
                    m.Arc(clasp+Y*.012f,q+Y*.034f,q,.0021f,silk);
                    m.Oval(q,V(.013f,.015f,.013f),Ivory,Pearl,10,6);
                    for(int j=0;j<5;j++)m.Bead(q-Y*.010f+Rad(j*1.257f)*.012f,.0055f,Ivory);
                    m.Bead(q-Y*.017f,.0055f,Gilt,Alloy);
                }
                break;
            case 2:
                for(int s=-1;s<=1;s+=2){
                    var end=Cloth(s*1.31f,.54f)+V(s*.041f,.060f,.014f);
                    var fold=Cloth(s*.67f,.66f)+V(s*.006f,.008f,.023f);
                    var low=Cloth(s*1.05f,1)+V(s*.018f,-.017f,.008f);
                    m.Quad(clasp,fold,end,low,Ivory,BlossomGlaze,false);
                    m.Quad(clasp,low,end,Cloth(s*1.33f,1),ink,BlossomGlaze,false);
                    m.Arc(clasp,fold+Y*.018f,end,.0023f,trim,.33f);
                }
                m.Oval(clasp,V(.029f,.03f,.013f),C(0xcb3327),BlossomGlaze,14,7);
                m.Link(clasp+Z*.01f,X*.021f,Y*.021f,.002f,trim);
                m.StarCut(clasp+Z*.016f,X*.013f,Y*.017f,Z*.006f,trim);
                break;
            case 3:
                m.Wire(t=>Cloth(2*PI*t,.8f),.0035f,Ivory,172,true);
                for(int s=-1;s<=1;s+=2){
                    var tail=V(s*.051f,-.154f,.009f);
                    m.PetalBlade(clasp,tail,X*.025f,Z,C(0xbc2921),C(0xff6151),true);
                    m.Link(clasp+V(s*.029f,0,.006f),X*.028f,Y*.012f,.006f,C(0xe84928));
                }
                m.Link(clasp+Z*.01f,X*.02f,Y*.02f,.004f,trim);
                m.StarCut(clasp+Z*.015f,X*.014f,Y*.026f,Z*.007f,trim);
                break;
            case 4:
                for(int k=0;k<7;k++){
                    float a=(k+.5f)*2*PI/7;
                    var face=V(Sin(a),.35f,Cos(a)).normalized;
                    var root=Cloth(a,.17f)+Y*.003f;
                    m.PetalBlade(root,Cloth(a,1)-root+face*.025f,V(Cos(a),0,-Sin(a))*.055f,face,ink,Blush);
                }
                var pin=Cloth(.53f,.71f)+V(.004f,.008f,.024f);
                Rosette(m,pin,X,Y,.054f,ink,Ivory);
                Rosette(m,pin+V(.042f,.029f,-.01f),X,Y,.031f,Garnet,Blush);
                for(int s=-1;s<=1;s+=2)
                    Pendant(m,pin+V(s*.016f,-.026f,0),X,Y,s<0?.015f:.023f,Blush,Gilt);
                break;
            case 5:
                for(int k=0;k<16;k++){
                    float a=k*PI/8;
                    var normal=V(Sin(a),.4f,Cos(a)).normalized;
                    var from=Cloth(a,.42f)+normal*.004f;
                    var end=Cloth(a,1)+normal*.013f-Y*(k%2==0?.021f:.037f);
                    m.PetalBlade(from,end-from,V(Cos(a),0,-Sin(a))*.038f,normal,ink,silk,true);
                    m.Bead(end+Y*.004f,.005f,trim,Alloy);
                }
                for(int k=-1;k<2;k++){
                    var q=Cloth(k*.35f,.89f)+V(.004f*k,-.017f,.018f);
                    m.Link(q,X*.007f,Y*.013f,.0026f,trim);
                    m.Tube(q-Y*.012f,q-Y*.04f,.011f,.021f,Gilt,12,Alloy,false);
                    m.Link(q-Y*.04f,X*.021f,Z*.021f,.002f,trim);
                    m.Bead(q-Y*.044f,.007f,silk,Ember);
                }
                break;
            case 6:
                for(int i=0;i<17;i++){
                    float a=(i+.5f)*2*PI/17;
                    var q=Cloth(a,1);
                    float tail=.014f+.019f*(1+Cos(a*6));
                    var end=q-Y*tail;
                    m.Tube(q,end,.0012f,.0012f,trim,5,Alloy,false);
                    m.StarCut(end,V(Cos(a),0,-Sin(a))*.01f,Y*.015f,V(Sin(a),0,Cos(a))*.007f,trim);
                }
                m.Crescent(clasp,X*.038f,Y*.041f,Z,Gilt);
                m.StarCut(clasp+V(.011f,.004f,.009f),X*.018f,Y*.029f,Z*.012f,trim);
                Pendant(m,clasp-Y*.04f,X,Y,.021f,Violet,Silver);
                break;
            case 7:
                for(int s=-1;s<=1;s+=2){
                    for(int k=0;k<4;k++){
                        var end=V(s*(.075f+.029f*k),-.127f+.039f*k,.007f-.02f*k);
                        m.PetalBlade(clasp,end,X*.022f+Y*(s*.015f),Z,ink,k%2==0?silk:Mint,true);
                        m.Arc(clasp,clasp+end*.43f+Z*.012f,clasp+end,.0017f,trim,.23f);
                    }
                    for(int k=0;k<5;k++){
                        float a=.27f+k*.25f;
                        m.Wire(t=>Cloth(s*(a+.39f*t),.12f+.85f*t)+Y*.002f,.0024f,trim);
                    }
                }
                Cabochon(m,clasp+Z*.011f,X*.023f,Y*.035f,Lagoon,Gilt,true);
                break;
        }
    }
}
