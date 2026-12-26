using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    internal const string SeatLine="要是那天我",BellLine="明天见";
    internal static Font Hand(){
        return Font.CreateDynamicFontFromOSFont(new[]{
            "KaiTi","STKaiti","FangSong","Microsoft YaHei UI","Noto Serif CJK SC","Arial"
        },96);
    }
    static void Inscribe(ForestMesh m,Font brush,string words,Vector3 at,Vector3 right,Vector3 up,float em,Color surface,bool vertical=false){
        for(int j=0;j<words.Length;j++){
            if(!brush.GetCharacterInfo(words[j],out var ch,96,FontStyle.Normal))continue;
            var center=at+(vertical?-up:right)*(em*j);
            float dx=em*ch.glyphWidth/96,dy=em*ch.glyphHeight/96;
            m.InkMark(ch,(s,t)=>center+right*((s-.5f)*dx)+up*((t-.5f)*dy),surface);
        }
    }
    internal static void LandingSeat(ForestMesh m,Font brush,bool scarf=false){
        var elm=C(0x7c3523);
        var straw=C(0xd69a51);
        var rush=C(0x8d5528);
        // Hardwood seat, pinned aprons, through tenons and a woven mat.
        m.Box(Y*.586f,new Vector3(1.341f,.129f,1.193f),elm,Timber,false);
        m.Box(Y*.659f,new Vector3(1.149f,.079f,1.016f),rush,Timber,false);
        for(int i=0;i<2;i++){
            bool warp=i==0;
            float r=warp?.564f:.499f,w=warp?.499f:.564f;
            var d=warp?X:Z;var cross=warp?Z:X;
            for(int j=-10;j<=10;j++){
                float side=j/10.43f;
                float s=(j%2==0)==warp?1:-1;
                var color=Color.Lerp(straw,Gold,.2f+.24f*Sin(j*3.52f));
                m.Enamel(42,2,(t,v)=>Y*(.701f+s*.0087f*Cos(Tau*10.5f*t))
                    +d*((2*t-1)*r)+cross*((side+.09f*(v-.5f))*w),(t,v)=>color,Paper);
            }
        }
        for(int i=-1;i<=1;i+=2){
            float side=i;
            for(int j=-1;j<=1;j+=2){
                var foot=X*(.544f*i)+Z*(.497f*j);
                Turning(m,foot,1,elm,Timber,12,(-.177f,.068f),(.034f,.074f),(.144f,.05f),(.173f,.081f),
                    (.237f,.077f),(.269f,.061f),(.51f,.067f),(.548f,.082f),(.684f,.066f),
                    (.802f,.052f),(.904f,.061f),(.94f,.045f));
                Band(m,foot+Y*.19f,.079f,.013f,Brass,Copper,16);
                Band(m,foot+Y*.873f,.063f,.011f,Gold,Gilt,16);
                if(j<0){
                    m.Oval(foot+Y*.95f,Vector3.one*.081f,Teal,Glaze,10,6);
                    m.Oval(foot+Y*.974f-Z*.073f,Vector3.one*.026f,Gold,Gilt,8,5);
                }
                var rail=foot+Y*(j<0?.199f:.248f);
                if(i<0)Rail(m,rail,rail+X*1.077f,.032f,Maple,Timber,8);
            }
            Rail(m,X*(side*.545f)-Z*.507f+Y*.303f,X*(side*.545f)+Z*.5f+Y*.303f,.033f,Bark,Timber);
            Rail(m,X*(side*.666f)-Z*.556f+Y*.596f,X*(side*.666f)+Z*.556f+Y*.596f,.014f,Brass,Gilt);
            Rail(m,Z*(side*.591f)-X*.633f+Y*.596f,Z*(side*.591f)+X*.633f+Y*.596f,.014f,Brass,Gilt);
            // The bent crest flows through the arm rails into the front posts.
            Vector3 Arm(float u)=>X*(side*(.55f+.087f*Sin(u*PI)-.103f*u*u))
                +Z*(.491f-1.08f*u)+Y*(1.773f-.77f*Pow(u,.88f)-.181f*Sin(u*PI));
            Line(m,Arm,.083f,.056f,elm,Timber,21,10);
            Line(m,u=>Arm(u)+Y*.067f,.017f,.011f,Maple,Timber,21);
            Line(m,u=>X*(side*(.543f-.084f*u))+Z*(.486f+.04f*u)+Y*(.678f+1.091f*u),
                .061f,.053f,Maple,Timber,14,9);
            for(int k=0;k<3;k++){
                float t=.254f+.194f*k;
                var end=Arm(t);
                var start=end;start.y=.678f;
                Line(m,q=>Vector3.Lerp(start,end,q)+Z*.082f*Sin(PI*q),.029f,.024f,elm,Timber,11);
            }
            // The through-cut apron ends in a pair of small scrolls.
            Line(m,u=>X*(side*(.55f-.55f*u))+Y*(.269f+.228f*Pow(u,.414f))-Z*.515f,.046f,.025f,elm,Timber,18);
            var curl=X*(side*.363f)+Y*.397f-Z*.527f;
            m.SeaRing(curl,X,Y,.081f,.019f,Maple,Timber,19,6);
            m.Oval(curl,new Vector3(.033f,.042f,.021f),Gold,Gilt,8,5);
        }
        for(int i=-2;i<=2;i++){
            float x=i*.161f;
            Line(m,u=>X*(x*(1+.213f*u))+Y*(.669f+.991f*u)+Z*(.45f+.106f*u-.099f*Sin(u*PI)),
                .036f,.027f,elm,Timber,16);
        }
        m.Box(Y*1.179f+Z*.399f,new Vector3(.419f,.563f,.063f),Bark,Timber,false);
        Seal(m,Y*1.206f+Z*.358f,X,Y,.159f,Gold);
        Line(m,u=>X*(u*1.281f-.641f)+Y*(1.801f+.12f*Sin(u*PI)+.036f*Cos(4*u*PI))
            +Z*(.367f+.279f*Sin(PI*u)),.074f,.074f,elm,Timber,24,12);
        var back=Y*1.66f+Z*.49f;
        m.Box(back,new Vector3(1.166f,.291f,.152f),Wood,Timber,false);
        m.Box(back-Z*.081f,new Vector3(1.018f,.218f,.025f),Bark,Timber,false);
        // Space after the fifth character is deliberately left for the author.
        Inscribe(m,brush,SeatLine,back-X*.379f-Z*.097f,X,Y,.148f,Bark);
        for(int k=0;k<6;k++){
            var p=back+X*(.328f+.023f*k+(k>2?.024f:0))-Y*.031f-Z*.098f;
            m.Oval(p,new Vector3(.007f,.009f,.005f),Gold,Gilt,6,4);
        }
        if(!scarf)return;
        // Soft, unfinished scarf folded over the right rail. The last few
        // warp ends have been gathered in a knot like the one on the bottle.
        Vector3 Fabric(float u,float v){
            float x=.613f+.131f*Cos(PI*u);
            float y=1.237f-.538f*Pow(Abs(2*u-1),1.14f)-.138f*v;
            float z=-.22f+.246f*v-.097f*(1-u);
            float fold=Sin(v*PI*4+u*5);
            return X*(x+.016f*fold)+Y*(y+.024f*fold)+Z*z;
        }
        m.Enamel(28,22,Fabric,(u,v)=>Color.Lerp(Red,Silk,.24f+.26f*Sin(v*21)),Braid);
        for(int s=0;s<2;s++){
            float v=s==0?.057f:.943f;
            Line(m,u=>Fabric(u,v),.009f,.009f,Gold,Gilt,27,5);
            float h=s==0?.039f:.078f;
            Line(m,u=>Fabric(h,u)+X*.007f,.008f,.008f,Gold,Gilt,18,5);
        }
        Tassel(m,Fabric(.008f,.57f),.241f,.17f);
        m.Oval(Y*.765f-Z*.101f,new Vector3(.049f,.067f,.049f),Ivory,Moon,13,8);
    }
}
