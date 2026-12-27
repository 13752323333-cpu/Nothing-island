using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class BeaconForge {
    // A bowed shell with a folded spine and turned-back lip. Its gilded
    // leading and decorative ribs follow exactly the same hinge as the panel.
    void Petal(Vector3 d,Vector3 root,float reach,float rise,float span,float bow,
               float curl,int kind,Color tint,float opening=0){
        var w=Vector3.Cross(d,Y);
        bool lamp=kind==Porcelain;
        Vector3 Shell(float u,float t){
            float f=2*u-1;
            float bell=Pow(Max(0,Sin(t*PI)),.68f);
            float breadth=span*(.008f+bell*(1.16f-.32f*t));
            float fold=bell*(.038f*Exp(-Abs(f)*7)-.127f*f*f);
            float distance=reach*t+bow*Sin(PI*t)+curl*t*t*t*t;
            return root+d*(distance+(lamp?fold:0))+w*(breadth*f)+Y*(rise*t+(lamp?0:.17f*Sin(PI*t)+fold));
        }
        if(opening>0)Pivot(root,opening);
        Grid(fine?12:6,fine?18:7,kind,tint,Shell);
        if(fine){
            for(int k=0;k<2;k++)Fillet(v=>Shell(k,v),w,.012f,.006f,Gilt,Gold,18,5);
            Fillet(v=>Shell(.5f,v*.994f),w,lamp?.016f:.021f,.003f,lamp?Brass:Green,lamp?Gold:Jade,18,6);
            if(lamp){
                for(int s=-1;s<=1;s+=2){
                    Fillet(t=>Shell(.5f+s*.346f*Sin(PI*t),.13f+.625f*t)+d*.004f,w,.007f,.004f,Gilt,Gold,30,5);
                }
                Ball(Shell(.5f,.758f)+d*.012f,.024f,Gilt,Gold,1.44f,8);
            }
        }
        if(opening>0)hinge=default;
    }
    void Flower(BeaconForge bud){
        Turn(O,Teal,Jade,40,(1.30f,.208f),(1.54f,.163f),(1.77f,.178f),(1.93f,.326f),(2.01f,.495f));
        Turn(O,Brass,Cast,52,(1.86f,.26f),(1.927f,.403f),(2.02f,.621f),(2.095f,.681f),(2.147f,.672f),(2.18f,.495f),(2.18f,.004f));
        Loop(Y*1.846f,X,Z,.252f,.036f,Gilt,Gold);
        Loop(Y*2.09f,X,Z,.672f,.029f,Gilt,Gold);
        for(int i=0;i<10;i++){
            var d=Rad(i*Tau/10);var w=Vector3.Cross(d,Y);
            var crown=d*1.41f+Y*2.831f;
            var a=d*.29f+Y*1.94f;
            Fillet(t=>Curve(a,d*1.05f+Y*2.16f,d*1.508f+Y*2.012f,crown,t),w,.066f,.022f,Brass,Cast,21,10);
            if(fine){
                Fillet(t=>Curve(d*.51f+Y*2f,d*.88f+Y*1.977f,d*1.277f+Y*1.932f,d*1.382f+Y*2.402f,t),
                    w,.021f,.011f,Gilt,Gold,16,6);
                Ball(crown,.038f,Gilt,Gold,1.38f);
                Loop(crown+d*.126f-Y*.041f,w,Y,.044f,.01f,Gilt,Gold,16);
            }
            Fillet(t=>Curve(crown,crown+d*.022f+Y*.128f,crown+d*.148f+Y*.092f,crown+d*.126f,t),
                w,.02f,.012f,Gilt,Gold,11);
            var hook=crown+d*.126f-Y*.085f;
            if(!fine)Rod(crown+d*.126f,hook,.012f,Gilt,Gold);
            float drop=.48f+.115f*(i%2);
            var end=hook-Y*drop;
            Pivot(hook,-1.0f);
            Rod(hook,end,.008f,Brass,Gold);
            if(fine){
                for(int k=0;k<3;k++)Ball(hook-Y*(k*drop*.34f+.032f),.018f,Brass,Gold,1.1f,7);
                Loop(end-Y*.086f,w,Y,.097f,.011f,Gilt,Gold,22);
                Ball(end,.037f,Teal,Jade,.83f);
            }
            Ball(end-Y*.109f,.061f,Wax,Glass,1.45f);
            Ball(end-Y*.212f,.024f,Gilt,Gold,1.58f,8);
            hinge=default;
            Petal(d,Y*(1.346f+.12f*(i%2))+d*.128f,1.036f,.386f+.13f*(i%2),.286f,.032f,-.082f,
                Jade,(i%2==0)?Teal:Green);
        }
        // The two staggered rows open by different amounts around the lamp.
        for(int row=0;row<2;row++)for(int i=0;i<7;i++){
            var d=Rad(Tau*(i+.5f*row)/7);
            if(row==0)bud.Petal(d,d*.281f-Y*.543f,.59f,1.32f,.481f,.365f,.189f,Porcelain,Ivory,.228f);
            else bud.Petal(d,d*.184f-Y*.51f,.26f,1.736f,.343f,.309f,.159f,Porcelain,Wax,.156f);
        }
        bud.Turn(O,Brass,Cast,36,(-.555f,.375f),(-.516f,.41f),(-.451f,.37f),(-.421f,.038f));
        bud.Loop(-Y*.48f,X,Z,.41f,.022f,Gilt,Gold);
        bud.Ball(Y*.313f,.418f,Honey,Glass,1.77f,32);
        bud.Loop(Y*.244f,X,Z,.42f,.023f,Brass,Gold);
        for(int i=0;i<9;i++){
            var d=Rad(i*Tau/9);
            var tip=d*.316f+Y*(1.159f+.084f*Sin(2.21f*i));
            bud.Rod(d*.38f+Y*.402f,tip,.014f,Brass,Gold,.009f);
            bud.Ball(tip,.038f,Honey,Glass,1.54f,10);
        }
        bud.Turn(O,Brass,Cast,24,(.97f,.182f),(1.074f,.155f),(1.143f,.073f),(1.264f,.047f));
        bud.Ball(Y*1.271f,.074f,Wax,Glass,1.68f,16);
    }
    void Sails(BeaconForge rotor){
        var o=Y*3.9f;
        Turn(O,Cedar,Wood,32,(1.295f,.19f),(2.87f,.15f),(3.94f,.139f),(4.046f,.116f),(4.05f,.005f));
        for(int j=0;j<4;j++)Loop(Y*(1.392f+j*.787f),X,Z,.19f-.013f*j,.026f,Brass,Cast);
        Rod(o-Z*.36f,o+Z*.48f,.155f,Brass,Cast,.161f,26);
        Ball(o-Z*.354f,.154f,Teal,Jade);
        Loop(o+Z*.099f,X,Y,1.816f,.044f,Brass,Cast,92);
        for(int j=-1;j<=1;j+=2){
            Rod(Y*2.134f,Y*2.481f+X*(j*1.136f)+Z*.086f,.046f,Brass,Cast,.033f);
            Ball(Y*2.481f+X*(j*1.136f)+Z*.086f,.069f,Gilt,Gold);
        }
        for(int j=0;j<8;j++){
            var d=Clock(Tau*j/8);var w=Vector3.Cross(Z,d);
            rotor.Rod(d*.142f,d*1.855f,.053f,Cedar,Wood,.028f);
            Vector3 Sail(float u,float v){
                float r=.352f+1.416f*v;
                return d*(r-.158f*u*(.5f+v))+w*(u*r*.36f)+
                    Z*(.159f*u-.12f*Sin(u*PI)*Sin(v*PI)+.021f*Sin(3*PI*v)*u);
            }
            rotor.Grid(fine?10:3,fine?16:5,Silk,j%2==0?Ivory:C(0x93c4b2),Sail);
            rotor.Fillet(t=>Sail(1,t),Z,.02f,.011f,Brass,Gold);
            rotor.Rod(Sail(0,1),Sail(1,1),.023f,Cedar,Wood,.018f);
            if(fine)for(int k=0;k<=4;k++){
                float v=k/4f;
                rotor.Fillet(t=>Sail(t,v),Z,.013f,.008f,k%4==0?Brass:Ivory,k%4==0?Gold:Silk,10,6);
                rotor.Ball(Sail(0,v)+Z*.039f,.018f,Gilt,Gold,1,8);
            }
            rotor.Ball(d*1.836f,.054f,Gilt,Gold);
        }
        rotor.Loop(O,X,Y,.301f,.036f,Gilt,Gold,36);
        rotor.Ball(Z*.069f,.264f,Teal,Jade,1,28);
        rotor.Loop(Z*.29f,X,Y,.143f,.02f,Gilt,Gold);
        rotor.Ball(Z*.31f,.107f,Wax,Glass);
    }
    void Moon(BeaconForge dial){
        var o=Y*2.47f;
        for(int j=-1;j<=1;j+=2){
            var p=X*(.555f*j)+Y*.59f;
            Turn(p,Brass,Cast,24,(0,.195f),(.126f,.177f),(.173f,.12f),(.609f,.11f),(.75f,.169f),(.822f,.006f));
            Loop(p+Y*.149f,X,Z,.137f,.019f,Gilt,Gold,24);
            Ball(p+Y*.805f,.152f,Teal,Jade);
        }
        Loop(o,X,Y,1.298f,.092f,Teal,Jade,76);
        Loop(o,X,Y,1.412f,.027f,Gilt,Gold,84);
        Loop(o+Z*.075f,X,Y,1.266f,.021f,Brass,Gold,84);
        for(int k=-4;k<=4;k++){
            float x=k*.234f,b=Sqrt(1.298f*1.298f-x*x);
            var from=X*x+Y*b;
            float length=.475f+.258f*Cos(k*.72f);
            var cord=from-Y*(.697f+.132f*Cos(k*1.41f)+k*.028f);
            Ball(o+from,.098f,Brass,Cast);
            dial.Pivot(from,-1.36f);
            dial.Rod(from,cord,.011f,Brass,Gold);
            dial.Ball(cord+Y*.076f,.039f,Gilt,Gold,1.4f,10);
            dial.Turn(cord,k%2==0?Brass:Teal,k%2==0?Cast:Jade,20,(-length+.038f,.077f),(-length,.091f),(-length,.105f),(-length+.037f,.094f),(-length+.158f,.063f),(-.067f,.06f),(-.028f,.049f),(0,.009f));
            dial.Loop(cord-Y*(length-.054f),X,Z,.089f,.011f,Gilt,Gold,20);
            dial.Rod(cord,cord-Y*(length+.099f),.01f,Deep,Cast);
            dial.Ball(cord-Y*(length+.087f),.047f,Honey,Glass,1.32f);
            dial.hinge=default;
        }
        // Tapered chased crest standing clear of the suspension points.
        for(int j=-1;j<=1;j+=2){
            Fillet(t=>o+Clock(PI*.5f+j*t*1.8f)*(1.52f+.124f*Cos(t*PI)),Z,.187f,.01f,Brass,Cast,32,14);
        }
        for(int k=-5;k<=5;k++){
            var d=Clock(PI*.5f+k*.263f);
            float h=1.52f+.124f*Cos(k*.263f/1.8f*PI);
            Ball(o+d*h+Z*(.162f-.023f*Abs(k)),.042f,Teal,Jade);
            if(fine)Rod(o+d*1.35f,o+d*h,.017f,Gilt,Gold);
        }
        Ball(o+Y*1.636f+Z*.128f,.121f,Wax,Glass,1.21f,16);
        Loop(o+Y*1.636f+Z*.183f,X,Y,.132f,.018f,Gilt,Gold,28);
    }
    void Orrery(BeaconForge dial){
        var o=Y*2.87f;
        Turn(O,Ink,Cast,36,(1.284f,.243f),(1.368f,.36f),(1.486f,.421f),(1.51f,.01f));
        Loop(o,X,Y,1.505f,.09f,Brass,Cast,96);
        Loop(o,X,Y,1.628f,.025f,Gilt,Gold,96);
        Loop(o+Z*.086f,X,Y,1.494f,.021f,Teal,Jade,96);
        for(int k=0;k<48;k++){
            if(!fine && k%2!=0)continue;
            var d=Clock(Tau*k/48);
            var start=o+d*1.49f+Z*.091f;
            Rod(start,start+d*(k%4==0?.201f:.083f),.017f,Gilt,Gold,.011f,6);
            if(k%4==0)Ball(o+d*1.628f,.059f,k%12==0?Honey:Teal,k%12==0?Glass:Jade);
        }
        Rod(o-Y*1.524f,o+Y*1.527f,.027f,Brass,Gold);
        Ball(o+Y*1.552f,.112f,Teal,Jade,1.56f);
        for(int j=0;j<3;j++){
            float r=1.313f-.349f*j;
            var a=Quaternion.Euler(34,61*j,58-46*j);
            dial.Loop(O,a*X,a*Z,r,.035f,j==1?Teal:Brass,j==1?Jade:Gold,76);
            if(fine)dial.Loop(O,a*X,a*Z,r-.054f,.009f,Gilt,Gold,76);
            for(int k=0;k<6;k++){
                var at=a*Rad(k*Tau/6+j)*r;
                if(k==0){
                    dial.Ball(at,.124f,j==0?Teal:Ivory,Enamel,1,24);
                    dial.Loop(at,a*X,a*Z,.126f,.012f,Gilt,Gold,32);
                }else dial.Ball(at,.041f,Honey,Glass);
            }
            var normal=a*Y;
            var joint=Vector3.Cross(normal,Y).normalized*r;
            if(j==0){
                // Pin the inclined frame to a rotating collar on the spindle.
                var foot=Vector3.ProjectOnPlane(Y,normal).normalized*r;
                for(int sign=-1;sign<=1;sign+=2){
                    var collar=Y*(sign*foot.y);
                    dial.Rod(collar,foot*sign,.023f,Brass,Cast);
                    dial.Ball(collar,.065f,Gilt,Gold);
                    dial.Ball(foot*sign,.047f,Brass,Gold);
                }
            }
            if(j<2){
                var b=Quaternion.Euler(34,61*(j+1),58-46*(j+1));
                joint=Vector3.Cross(normal,b*Y).normalized;
                dial.Rod(joint*(r-.349f),joint*r,.023f,Brass,Cast);
                dial.Rod(-joint*(r-.349f),-joint*r,.023f,Brass,Cast);
            }else dial.Rod(-joint,joint,.019f,Brass,Cast);
        }
        dial.Ball(O,.337f,Wax,Glass,1,36);
        for(int i=-1;i<=1;i++)dial.Loop(Y*(.154f*i),X,Z,i==0?.336f:.301f,.017f,Gilt,Gold);
    }
}
