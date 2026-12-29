using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Repeat the same three motifs across the four slots: paired laurel leaves,
// a blooming camellia, or a crescent surrounded by a constellation.
internal sealed partial class DewCraft {
    static void BraceletEngraving(ForestMesh m,int id,System.Func<float,float,Vector3> seat,
                                 System.Func<float,Vector3> normal,System.Func<float,Vector3> across){
        var stone=C(DewLedger.Hues[id]);
        for(int s=-1;s<=1;s+=2){
            float a=s*(id==2?.53f:.71f);
            var x=across(a)*s;
            var d=normal(a);
            var root=seat(a,0)+d*.002f;
            if(id==0){
                for(int k=-1;k<=1;k+=2){
                    m.Scute(root,x*.014f+Y*(.007f*k),Y*.0031f,d*.0014f,.001f,Gilt,stone,BlossomGlaze);
                    m.Tusk(root,root+x*.009f+d*.003f,root+x*.014f+Y*(.008f*k),.00059f,Gilt,Ivory,Alloy,6);
                }
            }else if(id==1){
                for(int j=0;j<5;j++){
                    float b=j*PI*.4f;
                    var v=x*Cos(b)+Y*Sin(b);
                    m.Scute(root,v*.0071f,Vector3.Cross(v,d)*.0029f,d*.0034f,.0011f,Garnet,Blush,BlossomGlaze);
                }
                m.Bead(root+d*.003f,.00174f,Gilt,Alloy);
            }else{
                m.StarCut(root+d*.003f,x*.0042f,Y*.0073f,d*.0019f,Silver);
                m.Brilliant(root+d*.0048f,x*.0019f,Y*.0029f,d*.0012f,stone);
            }
            for(int j=1;j<=5;j++){
                float b=a+s*(.27f+j*.276f);
                var pos=seat(b,.002f*Sin(j*1.62f))+normal(b)*.00213f;
                m.Link(pos,across(b)*.00213f,Y*.0031f,.00047f,id==2?Silver:Gilt,10);
                m.Bead(pos+normal(b)*.00066f,.00145f,j%2==0?stone:Ivory,Crystal);
            }
        }
    }

    static void Spray(ForestMesh m,Vector3 p,Vector3 x,Vector3 y,Vector3 n,int id){
        var hue=C(DewLedger.Hues[id]);
        if(id==3){
            for(int s=-1;s<=1;s+=2){
                var tip=p+x*(s*.085f)+y*.076f-n*.028f;
                m.Tusk(p,p+x*(s*.039f)+y*.013f,tip,.0061f,Jade,Gilt,Alloy);
                m.Tusk(tip-y*.016f,tip+n*.014f,tip+y*.023f,.012f,Gilt,Lagoon,Crystal);
                m.Scute(p,x*(s*.036f)+y*.075f,x*.013f,n*.014f,.006f,Jade,Silver,BlossomGlaze);
            }
        }else if(id==4){
            var at=p+x*.018f;
            for(int i=0;i<7;i++){
                float a=i*PI*2/7;
                var d=y*Cos(a)+x*Sin(a);
                m.Scute(at,d*.047f,Vector3.Cross(n,d)*.014f,n*.021f,.004f,Bronze,Gilt,Alloy);
            }
            m.Bead(at+n*.029f,.014f,hue,Crystal);
        }else{
            var at=p+x*.042f+y*.024f+n*.017f;
            m.Crescent(at,x*.031f,y*.033f,n,Silver);
            m.StarCut(at+x*.009f,x*.014f,y*.022f,n*.004f,Gilt);
            m.Bead(at+x*.008f+n*.004f,.006f,hue,Crystal);
        }
    }

    static void Brocade(ForestMesh m,int id,System.Func<float,float,Vector3> fold,Vector3 clasp){
        var metal=id==8?Silver:Gilt;
        var stone=C(DewLedger.Hues[id]);
        for(int i=0;i<12;i++){
            float a=(i+.5f)*PI/6;
            var outward=(Z*Cos(a)+X*Sin(a))*.81f+Y*.59f;
            var t=X*Cos(a)-Z*Sin(a);
            var from=fold(a,.42f)+outward*.0023f;
            var at=fold(a,.81f)+outward*.0031f;
            m.Tusk(from,(from+at)*.5f+outward*.003f,at,.00178f,metal,Ivory,Alloy,6);
            if(id==8){
                m.StarCut(at,t*.011f,(at-from).normalized*.016f,outward*.004f,metal);
                var start=fold(a,.94f);
                var b=a+PI/6;
                if(i%2==0){
                    Vector3 Strand(float v)=>Vector3.Lerp(start,fold(b,.94f),v)
                        +outward*(.036f*Sin(PI*v))-Y*(.058f*Sin(PI*v));
                    m.Wire(Strand,.00173f,Silver,16);
                    var drop=Strand(.5f);
                    m.StarCut(drop,t*.009f,Y*.015f,outward*.0032f,Gilt);
                    m.Bead(drop+outward*.005f,.0046f,stone,Crystal);
                }
            }
            else for(int s=-1;s<=1;s+=2){
                var span=(from-at)*.46f+t*(s*.019f);
                m.Scute(at,span,t*.007f,outward*.005f,.0014f,id==7?Garnet:Jade,id==7?Blush:Mint,BlossomGlaze);
            }
            if(id==7 && i%2==0){
                var center=fold(a,.72f)+outward*.009f;
                Rosette(m,center,t,Vector3.Cross(outward,t).normalized,.0215f,Garnet,Blush);
                Pendant(m,fold(a,1)+outward*.004f,t,Y,.0125f,Apricot,Gilt);
            }else m.Bead(at+outward*.005f,.0041f,stone,Crystal);
        }
        for(int s=-1;s<=1;s+=2){
            var x=X*s;
            var anchor=clasp+x*.029f;
            var tip=anchor+x*.062f-Y*.027f-Z*.018f;
            m.Tusk(anchor,anchor+x*.032f-Y*.035f,tip,.0032f,metal,Ivory,Alloy);
            m.Scute(anchor,tip-anchor,Y*.011f,Y*.019f,.0047f,metal,stone,Crystal);
            Pendant(m,tip,X,Y,.011f,stone,metal);
        }
    }

    internal Transform WingJewel(int id,Spirit body){
        int layer=body.root.gameObject.layer;
        bool detailed=layer==24;
        var t=Make(DewLedger.Clothes[id]+(detailed?" · 细节":""),body.root,
            m=>CarveWingJewel(m,id,detailed),finish:jewels);
        t.gameObject.layer=layer;
        return t;
    }
    internal static void CarveWingJewel(ForestMesh m,int id,bool detailed){
        m.Loupe=detailed;
        var metal=id==11?Silver:Gilt;
        var gem=C(DewLedger.Hues[id]);
        m.Link(Vector3.zero,X*.044f,Y*.052f,.0054f,metal,34);
        m.Link(Z*.003f,X*.032f,Y*.043f,.002f,metal,28);
        if(id==9){
            Cabochon(m,Z*.014f,X*.026f,Y*.036f,gem,metal,true);
        }else if(id==10)Rosette(m,Z*.017f,X,Y,.046f,Garnet,Blush,8);
        else{
            m.Crescent(Z*.017f,X*.038f,Y*.046f,Z,Gilt);
            m.StarCut(X*.01f+Z*.023f,X*.022f,Y*.034f,Z*.011f,Silver);
            m.Brilliant(X*.01f+Z*.034f,X*.009f,Y*.014f,Z*.008f,gem);
        }
        for(int s=-1;s<=1;s+=2){
            var d=X*s;
            var lower=d*.036f-Y*.021f;
            if(id==10){
                // Two openwork butterfly lobes. Each glass petal sits
                // underneath the camellia and ends at a real metal edge.
                for(int k=0;k<2;k++){
                    var lobe=lower+d*(k==0?.055f:.051f)+Y*(k==0?.07f:-.013f);
                    var axis=(d*(k==0?.79f:1)+Y*(k==0?.88f:-.42f)).normalized;
                    var t=Vector3.Cross(axis,Z);
                    float h=k==0?.083f:.064f;
                    Vector3 Rim(float a)=>lobe+axis*(Cos(a*2*PI)*h)+t*(Sin(a*2*PI)*.043f)+Z*(.007f*Cos(4*PI*a));
                    m.Wire(Rim,.0033f,Gilt,36,true);
                    for(int j=-1;j<=1;j++){
                        var root=lobe-axis*h*.87f;
                        var end=Rim(j*.092f);
                        m.PetalBlade(root,end-root,t*.019f,Z,Garnet,j==0?Blush:Ivory);
                        m.Bead(end+Z*.005f,.0053f,gem,Crystal);
                    }
                }
                var baseAt=lower+d*.041f+Y*.026f+Z*.018f;
                Rosette(m,baseAt,X,Y,.029f,Garnet,Ivory,6);
                m.Tusk(baseAt,baseAt+Y*.064f,baseAt+Y*.085f+d*.024f,.0024f,Gilt,Ivory,Alloy);
            }else if(id==11){
                var center=lower+d*.062f+Y*.053f;
                m.Crescent(center,d*.066f,Y*.074f,Z,Silver);
                m.Crescent(center+Z*.008f,d*.045f,Y*.054f,Z,Gilt);
                var hub=center+d*.014f+Z*.027f;
                m.StarCut(hub,d*.033f,Y*.048f,Z*.012f,Silver);
                m.Brilliant(hub+Z*.011f,d*.011f,Y*.021f,Z*.01f,gem);
                for(int k=0;k<3;k++){
                    float taper=.142f-k*.023f;
                    var top=lower+d*taper+Y*(.081f-k*.032f);
                    var span=top-lower;
                    var bend=Y*(.009f+.017f*k)+Z*.009f;
                    m.Scute(lower,span,Vector3.Cross(span,Z).normalized*.0091f,bend,
                        .0041f,Violet,gem,Crystal);
                    m.Tusk(lower,lower+span*.51f+bend*2+Z*.009f,top,.0034f,Gilt,Silver,Alloy);
                    m.Bead(top,.0048f,Ivory);
                }
            }else for(int i=0;i<5;i++){
                float angle=.86f-i*.321f;
                var ray=(d*Cos(angle)+Y*Sin(angle))*(.143f-i*.014f);
                var q=lower+Y*(.037f-.009f*i);
                var tangent=Vector3.Cross(ray.normalized,Z);
                var bend=Y*.018f+Z*(.014f+i*.002f);
                m.Scute(q,ray,tangent*.021f,bend,.009f,Jade,i%2==0?gem:Ivory,Crystal);
                m.Tusk(q,q+ray*.45f+2*bend+Z*.018f,q+ray,.0047f,metal,Silver,Alloy);
                m.Bead(q+ray,.0054f,i%2==0?metal:gem,i%2==0?Alloy:Crystal);
            }
            var anchor=lower+d*.086f+Y*.043f;
            Vector3 Filament(float t)=>Vector3.Lerp(lower,anchor,t)-Y*(.214f*t*(1-t))+Z*.012f;
            m.Wire(Filament,.00194f,metal,26);
            for(int k=1;k<6;k++)m.Bead(Filament(k/6f),k==3?.0081f:.0041f,k==3?gem:Ivory);
            Pendant(m,Filament(.41f),X,Y,.017f,gem,metal);
        }
        Pendant(m,-Y*.044f,X,Y,.028f,gem,metal);
    }
}
