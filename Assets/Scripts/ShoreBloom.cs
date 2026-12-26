using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    static readonly Color Moss=C(0x2a6e45),Lime=C(0xc3df76),Berry=C(0x922347),Rose=C(0xff659d);
    static void Rosette(ForestMesh m,float reach){
        for(int i=0;i<15;i++){
            float a=i*2.39996f;
            var d=Rad(a);
            float l=reach*(.43f+.51f*(.5f+.5f*Sin(2.87f*i)));
            float h=.257f+.64f*(1-l)+.073f*Cos(3.81f*i);
            var tip=d*l+Y*h;
            Leaf(m,-Y*.081f,d*(l*.51f)+Y*(h+.42f),tip,Rad(a+PI/2)*(.139f+l*.059f),
                Y*.084f,Color.Lerp(Moss,Dark,.46f),Color.Lerp(Teal,Lime,.39f+.36f*Sin(a*2)),Petal,true,11);
        }
    }
    internal static void Plant(ForestMesh m,int kind){
        int start=m.Mark;
        if(kind==0)LilyBells(m);
        else if(kind==1)Fern(m);
        else StarFlower(m);
        m.Weight(start,3);
    }
    static void LilyBells(ForestMesh m){
        Rosette(m,.89f);
        for(int j=0;j<3;j++){
            var d=Rad(.14f+j*2.4f);
            float h=1.682f-j*.277f;
            Vector3 Bend(float u)=>Y*(h*Sin(1.79f*u))+d*(.264f*u+.192f*u*u*u);
            Line(m,Bend,.041f,.012f,Moss,Petal,18,7);
            for(int i=0;i<5;i++){
                float s=.561f+i*.108f;
                var stem=Bend(s);
                var crown=stem+d*(.193f+.065f*Sin(i*3))+Rad(i*2.44f)*.131f-Y*.094f;
                Line(m,u=>Vector3.Lerp(stem,crown,u)+Y*(.098f*Sin(PI*u)),.014f,.009f,Moss,Petal,9);
                float w=.091f+.043f*(1-i/5f);
                Vector3 Bell(float t,float u){
                    float fold=Cos(Tau*6*u);
                    float width=w*(.16f+.75f*Sin(2.63f*t)+.34f*t*t*t+.074f*fold*t);
                    return crown+Rad(Tau*u)*width-Y*(w*t*(1.64f+.176f*t*fold));
                }
                m.Enamel(8,30,Bell,(t,u)=>Color.Lerp(C(0x99d794),Ivory,SmoothStep(0,1,2*t)),Lining,true);
                Line(m,t=>Bell(1,t),.008f,.008f,Gold,Gilt,36,4);
                m.Oval(crown-Y*(1.71f*w),Vector3.one*(.369f*w),Heart,Moon,7,5);
            }
        }
    }
    static void Fern(ForestMesh m){
        for(int i=0;i<11;i++){
            float a=2.39996f*i;
            var d=Rad(a);var w=Rad(a+PI/2);
            float h=.629f+.431f*(.5f+.5f*Sin(i*2.6f));
            Vector3 Limb(float u)=>d*(u*u*.964f+.124f*u)+Y*(1.12f*h*Sin(2.06f*u));
            Line(m,Limb,.029f,.009f,Moss,Petal,16);
            for(int j=0;j<9;j++){
                float t=.243f+.084f*j;
                var o=Limb(t);
                for(int s=-1;s<=1;s+=2){
                    var v=w*(s*.234f*Sin(PI*t))+d*.183f;
                    var tip=o+v+Y*(.181f*(1-t));
                    Leaf(m,o,o+v*.53f+Y*.11f,tip,(d*.039f-w*s*.019f),Y*.026f,Moss,Lime,Petal,false,6);
                }
            }
        }
        for(int j=0;j<3;j++){
            float h=1.238f+.12f*j;
            var d=Rad(.29f+2.4f*j);
            var top=Y*h+d*.146f;
            Line(m,t=>Vector3.Lerp(-Y*.048f,top,t)+d*Sin(t*PI)*.106f,.042f,.022f,Moss,Petal,16);
            var heart=top+d*.161f;
            Line(m,t=>heart+(-d*Cos(t*9.73f)+Y*Sin(t*9.73f))*(.161f-.159f*t),.027f,.009f,Lime,Petal,36);
            m.Oval(heart,Vector3.one*.037f,Heart,Moon,8,5);
        }
    }
    static void StarFlower(ForestMesh m){
        Rosette(m,1.153f);
        var center=Y*1.534f;
        var axis=(Y*.76f-Z*.65f).normalized;
        var tangent=(Z*.76f+Y*.65f).normalized;
        Vector3 Stem(float u)=>Y*(1.68f*u-.147f)+X*(.084f*Sin(u*Tau))+Z*(.136f*Sin(u*PI));
        Line(m,Stem,.064f,.034f,Teal,Petal,20,10);
        Line(m,u=>Stem(u)+Rad(u*Tau*3)*(.063f-.031f*u),.012f,.007f,Lime,Petal,49,5);
        for(int j=0;j<4;j++){
            float u=.343f+.133f*j;
            var root=Stem(u);var d=Rad(2.393f*j);
            var tip=root+d*.494f+Y*.22f;
            Leaf(m,root,root+d*.36f+Y*.422f,tip,Vector3.Cross(d,Y)*.113f,Y*.047f,Teal,Lime,Petal,true,14);
            if(j%2==0){
                var q=tip+Y*.037f;
                m.Oval(q,new Vector3(.071f,.113f,.071f),Rose,Petal,9,6);
                Band(m,q-Y*.023f,.067f,.011f,Gold,Gilt,17);
            }
        }
        // Behind the blush petals a second whorl cups the pollen. The outer
        // seven form a star with the same spacing as the wax impression.
        for(int ring=0;ring<3;ring++){
            for(int j=0;j<7;j++){
                float a=Tau*(j+ring*.469f)/7;
                var d=X*Cos(a)+tangent*Sin(a);
                var w=-X*Sin(a)+tangent*Cos(a);
                float length=.829f-.181f*ring+.046f*Cos(3*a);
                float height=(ring==0?.036f:ring==1?.229f:.47f)+.083f*Sin(a*2);
                var tip=center+d*length+axis*height+w*(.057f*Cos(a*1.33f));
                var arc=center+axis*(ring==0?-.133f:.046f)+d*(length*.81f);
                var from=ring==0?Berry:ring==1?C(0xf23661):Peach;
                var to=ring==0?Rose:ring==1?Pink:Ivory;
                float width=.227f-ring*.033f;
                Leaf(m,center,arc,tip,w*width,-axis*.073f,from,to,Petal,true,16);
                for(int k=-1;k<=1;k+=2){
                    float s=k;
                    Line(m,u=>{
                        var p=Vector3.Lerp(Vector3.Lerp(center,arc,u),Vector3.Lerp(arc,tip,u),u);
                        return p+w*(s*width*Pow(Max(.0001f,Sin(PI*u)),.72f));
                    },.006f,.003f,ring==0?Pink:Ivory,Lining,15,4);
                }
                if(ring==0)m.Oval(tip,Vector3.one*.026f,Ivory,Moon,8,4);
            }
        }
        var centerLight=center+axis*.194f;
        m.Oval(centerLight,Vector3.one*.147f,Heart,Flame,14,9);
        for(int j=0;j<23;j++){
            float a=j*2.4f;
            var d=X*Cos(a)+tangent*Sin(a);
            var root=center+axis*.044f;
            var tip=root+d*(.117f+.111f*Abs(Sin(2*a)))+axis*(.237f+.23f*Abs(Cos(1.6f*a)));
            Line(m,t=>Vector3.Lerp(root,tip,t)-d*.027f*Sin(PI*t),.012f,.004f,Gold,Gilt,9,5);
            m.Oval(tip,Vector3.one*(j%3==0?.033f:.019f),j%3==2?Heart:Ivory,Moon,8,5);
        }
    }
    internal static void LoosePetal(ForestMesh m){
        Leaf(m,-X*.318f,X*.063f-Y*.079f,X*.297f+Y*.077f,Z*.202f,Y*.079f,Berry,Pink,Petal,true,18);
        for(int s=-1;s<=1;s+=2){
            float side=s;
            Line(m,u=>X*(u*.611f-.316f)+Z*(side*.202f*Sin(PI*u))+Y*(.071f*u*u-.053f*Sin(PI*u)),
                .009f,.003f,Ivory,Lining,15,5);
        }
    }
}
