using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal static partial class RelicWork {
    // A hinge, not a scaled sphere. Both halves share the same scalloped edge
    // and have a second skin of nacre on the inside of the ribs.
    internal static void Scallop(ForestMesh m,bool upper){
        var root=upper?Vector3.zero:Y*1.18f+Z*1.65f;
        float side=upper?1:-1;
        Vector3 Fan(float f,float u,bool inside=false){
            float a=(u-.5f)*2.86f;
            float fan=Sin(PI*Clamp01(f));
            float flute=Cos(Tau*13*u);
            float radius=f*(3.66f+.169f*flute+.034f*Cos(Tau*39*u));
            float dome=Pow(Max(.0001f,fan),.82f)*(.871f+.128f*flute-.29f*Pow(Abs(2*u-1),5));
            float thickness=inside?.06f+.12f*dome:0;
            return root+new Vector3(.778f*Sin(a)*radius,side*(dome-thickness+.03f*f*flute),-Cos(a)*radius);
        }
        for(int k=0;k<2;k++){
            bool inside=k==1;
            Color inner=inside?C(0x5e9aab):C(0x23576a);
            Color outer=inside?C(0xffefd1):C(0xff9e9c);
            m.Enamel(19,156,(u,v)=>Fan(.012f+.988f*u,v,inside),(u,v)=>{
                float rib=Cos(13*Tau*v);
                var tint=Color.Lerp(inner,outer,SmoothStep(0,1,u+.097f*rib));
                var highlight=inside?C(0xffdffa):C(0xffe9d1);
                return Color.Lerp(tint,highlight,Max(0,rib)*(.25f+.14f*Sin(u*39)));
            },Lining);
        }
        Line(m,t=>Fan(1,t)-Y*(.026f*side),.061f,.055f,Gold,Gilt,208,7);
        for(int j=0;j<=13;j++){
            float v=j/13f;
            Line(m,t=>Fan(t,v),.013f,.055f,upper?Ivory:Pink,Lining,21);
            for(int s=-1;s<=1;s+=2){
                if(j==0 && s==-1 || j==13 && s==1)continue;
                float edge=v+s*.013f;
                Line(m,t=>Fan(.13f+t*.86f,edge)+Y*.013f*side,.009f,.019f,Brass,Gilt,14,5);
            }
            var tip=Fan(.939f,v)+Y*.04f*side;
            m.Oval(tip,Vector3.one*(j%3==2?.081f:.053f),j%3==2?Jade:Gold,j%3==2?Glaze:Gilt,10,6);
        }
        for(int j=0;j<5;j++){
            float u=.28f+j*.139f;
            Line(m,t=>Fan(u+.008f*Sin(t*Tau*13),t)+Y*.012f*side,.013f,.013f,
                 j%2==0?C(0xa95f6a):Gold,j%2==0?Lining:Gilt,143,5);
        }
        if(upper){
            // The loop crosses left over right on the inner valve. This
            // side is only visible when the shell decides to open.
            var knot=Fan(.516f,.367f,true)-Y*.193f;
            Line(m,u=>knot+X*(.371f*Sin(Tau*u)) - Z*(.191f*Sin(2*Tau*u))
                -Y*(.067f*Cos(Tau*u)),.036f,.028f,Silk,Braid,53,7);
            for(int j=-1;j<=1;j+=2){
                float s=j;
                Line(m,t=>knot+X*(s*.286f*t+.047f*Sin(7.7f*t))+Z*(t*(s>0?.366f:.536f))
                    -Y*(.072f+.081f*Sin(PI*t)),.036f,.012f,Red,Braid,18);
            }
            m.Oval(knot-Y*.071f,Vector3.one*.074f,Silk,Braid,12,8);
            Line(m,u=>Fan(.056f+.46f*u,.407f-.04f*u,true)-Y*(.033f+.143f*u),
                .031f,.028f,Red,Braid,32);
            return;
        }
        Rail(m,root-X*.83f,root+X*.83f,.166f,Brass,Copper,18);
        for(int j=-2;j<=2;j++)m.SeaRing(root+X*(j*.33f),Y,Z,.17f,.042f,Gold,Gilt,24);
        for(int j=0;j<7;j++){
            float a=Tau*j/7;
            var d=Rad(a);
            m.Oval(d*1.59f-Y*.24f,new Vector3(1.38f,.52f,1.048f),j%2==1?Teal:Ash,Rock,14,7);
            for(int k=0;k<3;k++){
                var q=new Vector3(2.39f*d.x,-.041f,1.53f*d.z)+Rad(a+k)*.14f;
                float height=.12f+.24f*Abs(Sin(k*1.4f+a));
                m.Oval(q,new Vector3(.119f,height,.111f),k==0?Peach:Jade,Lining,9,6);
            }
        }
    }

    // The letter has not been sent. Red silk passes through the cork and
    // ends at the broken edge of the seal. One line on the paper stops short.
    internal static void Letter(ForestMesh glass,ForestMesh page,ForestMesh echo,ForestMesh skin,Font script){
        Turning(skin,Vector3.zero,1,C(0x79e8d7),13,56,
            (-1.45f,.04f),(-1.43f,.51f),(-1.39f,.659f),(-1.31f,.713f),(-1.2f,.745f),
            (-.91f,.771f),(.26f,.766f),(.548f,.738f),(.719f,.687f),(.84f,.628f),(.963f,.499f),
            (1.08f,.316f),(1.16f,.265f),(1.63f,.251f),(1.7f,.323f),(1.79f,.324f),(1.84f,.223f));
        Turning(glass,Vector3.zero,1,Wood,Timber,24,(1.67f,.192f),(1.82f,.224f),(1.87f,.268f),
            (2.065f,.261f),(2.088f,.221f),(2.09f,0));
        Band(glass,Y*1.76f,.305f,.051f,Gold);
        Band(glass,Y*2.039f,.263f,.023f,Brass,Copper);
        Band(glass,-Y*1.32f,.707f,.076f,Teal,Glaze,48);
        Band(glass,-Y*1.372f,.737f,.019f,Gold);
        Band(glass,-Y*1.174f,.746f,.018f,Gold);
        Band(glass,Y*.654f,.715f,.024f,Gold);
        for(int j=0;j<8;j++){
            float a=Tau*j/8;
            float r=j%2==0?.019f:.009f;
            Line(glass,u=>Rad(a+.46f*Sin(PI*u))*(.76f-.043f*Pow(Abs(u*2-1),6))+Y*(.66f-1.88f*u),
                 r,r,Brass,Gilt,24);
            Line(glass,u=>Rad(a+Tau*u/8)*(.754f)+Y*(-1.21f+.297f*Sin(u*PI)),.017f,.014f,Teal,Glaze,15);
            var bead=Rad(a+PI/8)*.763f-Y*.958f;
            glass.Oval(bead,new Vector3(.038f,.069f,.038f),Jade,Lining,8,5);
        }
        for(int k=0;k<4;k++)Band(glass,Y*(1.266f+k*.062f),.281f,.037f,k==2?Gold:Red,k==2?Gilt:Braid);
        for(int s=-1;s<=1;s+=2){
            Cord(glass,X*(.184f*s)+Y*1.38f-Z*.23f,Y*.444f-Z*.806f,.066f,.022f,Silk);
        }
        var stamp=Y*.302f-Z*.778f;
        glass.Oval(stamp,new Vector3(.239f,.262f,.083f),Red,Braid,20,9);
        Seal(glass,stamp-Z*.083f,X,Y,.186f,Gold);
        Tassel(glass,stamp-Y*.191f-Z*.07f,.465f,.32f);
        // An Archimedean spiral is visible at both ends of the rolled page.
        Vector3 Roll(float u,float t){
            float rad=.039f+t*.326f;
            return Rad(t*Tau*2.48f+.52f)*rad+Y*(u*1.91f-.83f+.019f*Sin(27*t));
        }
        page.Enamel(5,112,Roll,(u,v)=>Color.Lerp(C(0xd39767),Ivory,v),Paper);
        for(int j=0;j<5;j++){
            float t=.914f-j*.026f;
            Line(page,u=>Roll(.99f-.273f*u,t)*1.03f,.011f,.009f,Ink,Timber,12,4);
        }
        Band(page,Y*.04f,.369f,.037f,Red,Braid);
        Band(page,Y*.108f,.362f,.01f,Silk,Braid);
        // A translucent memory unfurls beside the sealed bottle as it is read.
        Vector3 Sheet(float u,float t)=>X*(u*2.16f)+Y*((t-.5f)*1.63f+.057f*Sin(u*Tau))
            +Z*(.26f*Sin(3.63f*u)+.16f*Cos(PI*t)+.137f*u*u);
        echo.Enamel(26,8,Sheet,(u,v)=>Color.Lerp(C(0xd39151),Ivory,Min(1,Min(v,1-v)*9+.19f)),Paper);
        for(int j=0;j<2;j++){
            float edge=j==0?.041f:.959f;
            Line(echo,u=>Sheet(edge,u),.06f,.06f,Maple,Timber);
            for(int s=0;s<2;s++)echo.Oval(Sheet(edge,s),new Vector3(.066f,.09f,.066f),Gold,Gilt,10,6);
            Line(echo,u=>Sheet(u,edge)-Z*.009f,.011f,.011f,Red,Braid,26);
        }
        // Separate UVs per glyph keep the ink attached to the rolling sheet.
        // The UI carries the same text if the machine has no CJK fonts.
        string words=TideMoment.LetterText.Replace("，","").Replace("\n","").TrimEnd('…');
        const int em=96;
        script.RequestCharactersInTexture(words,em,FontStyle.Normal);
        int index=0,missing=0;
        int[] lengths={5,3,5,5,5,2};
        for(int j=0;j<lengths.Length;j++){
            float x=.818f-.126f*j;
            for(int k=0;k<lengths[j] && index<words.Length;k++){
                char letter=words[index++];
                float h=.799f-k*.15f;
                if(!script.GetCharacterInfo(letter,out var ch,em,FontStyle.Normal)){
                    missing++;continue;
                }
                float w=.112f*ch.glyphWidth/em;
                float l=.146f*ch.glyphHeight/em;
                echo.InkMark(ch,(a,b)=>Sheet(x+w*(a-.5f),h+l*(b-.5f))-Z*.009f,Ivory);
            }
            if(j==1 || j==2){
                float h=.799f-lengths[j]*.15f+.041f;
                Line(echo,t=>Sheet(x+.012f*Sin(t*2.37f),h-.037f*t)-Z*.014f,.009f,.002f,Ink,Timber,4);
            }
        }
        for(int j=0;j<6;j++){
            float h=.511f-.032f*j-(j>=3?.033f:0);
            echo.Oval(Sheet(.188f,h)-Z*.014f,Vector3.one*.011f,Ink,Timber,6,4);
        }
        #if UNITY_EDITOR
        if(missing>0)Debug.LogWarning("瓶中信缺字 "+missing+" / "+index);
        #endif
        var point=Sheet(.207f,.19f)-Z*.06f;
        echo.Oval(point,new Vector3(.109f,.112f,.026f),Red,Braid,12,7);
        Seal(echo,point-Z*.028f,X,Y,.087f,Gold,false);
        // On the reverse, two uneven rings trace the base of a brass cup.
        // Capillary bleed climbs the fibres, away from the water line.
        for(int r=0;r<2;r++){
            float size=.176f-.023f*r;
            Line(echo,f=>{
                float a=Tau*f;
                float h=size+.0026f*Sin(13*a)+.0013f*Cos(58*a);
                return Sheet(.576f+Cos(a)*h,.374f+Sin(a)*1.29f*h)+Z*.014f;
            },r==0?.014f:.007f,.009f,r==0?Aged:Teal,Copper,128,5);
        }
        for(int j=0;j<11;j++){
            float x=.49f+.019f*j;
            float height=.063f+.209f*Pow(Abs(Sin(4.81f*j)),3);
            float first=.374f+.218f*Sqrt(1-Pow((x-.576f)/.176f,2));
            Line(echo,t=>Sheet(x+.007f*Sin(11*t+2.4f*j),first+t*height)+Z*.013f,.008f,.001f,
                j%3==0?Teal:Ink,Timber,17,4);
        }
    }

    internal static void CrescentKey(ForestMesh key,ForestMesh bubble){
        var center=Y*.598f;
        key.SeaRing(center,X,Y,.556f,.084f,Aged,Copper,72,10);
        key.SeaRing(center,X,Y,.646f,.023f,Gold,Gilt,72,6);
        key.SeaRing(center,X,Y,.462f,.024f,Gold,Gilt,64,6);
        for(int k=0;k<14;k++){
            float a=Tau*k/14;
            var d=X*Cos(a)+Y*Sin(a);
            key.Oval(center+d*.556f-Z*.085f,Vector3.one*(k%2==0?.048f:.023f),k%2==0?Jade:Gold,k%2==0?Glaze:Gilt,10,6);
        }
        // A missing moon, a single bead of light, and two tied ends.
        Line(key,u=>{
            float a=PI*(.185f+u*1.48f);
            return center+(X*Cos(a)+Y*Sin(a))*.363f;
        },.029f,.066f,Teal,Glaze,43,10);
        Line(key,u=>{
            float a=PI*(.185f+u*1.48f);
            return center+(X*Cos(a)+Y*Sin(a))*.324f+X*(.171f*Sin(PI*u));
        },.012f,.026f,Gold,Gilt,48);
        key.Oval(center+X*.125f,new Vector3(.097f,.146f,.07f),Ivory,Moon,16,9);
        key.SeaRing(center+Y*.703f,X,Y,.122f,.027f,Gold,Gilt,21,7);
        for(int s=-1;s<=1;s+=2){
            float sign=s;
            Line(key,u=>Y*(.034f-.439f*u)+X*(sign*(.329f*Cos(PI*u*.66f)+.106f)),.061f,.033f,Brass,Copper,16);
        }
        Turning(key,Vector3.zero,1,Brass,Copper,28,(-1.658f,.016f),(-1.611f,.119f),(-1.45f,.091f),
            (-.782f,.109f),(-.724f,.17f),(-.65f,.173f),(-.58f,.132f),(-.332f,.159f),
            (-.23f,.196f),(-.181f,.195f),(-.026f,.122f),(.101f,.061f));
        for(int j=0;j<5;j++){
            float y=-.24f-j*.094f;
            Band(key,Y*y,j==0?.188f:.152f,.024f,j==0||j==4?Gold:Teal,j==0||j==4?Gilt:Glaze,24);
        }
        // The teeth have the same unequal spacings and drop lengths as the
        // apertures in the last door. A missing fourth tooth is intentional.
        Teeth(key,-Y*1.102f,X,-Y,1,false);
        Tassel(key,-X*.403f+Y*.19f,.73f,-.62f);
        bubble.Oval(Vector3.zero,Vector3.one,C(0xbdfff6),13,21,14);

    }
    internal static void LastDrop(ForestMesh m){
        // A single black raindrop breaks the surface just after the key.
        m.Enamel(16,20,(u,v)=>{
            float r=.151f*Pow(Max(.001f,Sin(PI*u)),.681f)*(.37f+.86f*u);
            return Y*(.59f*u-.357f)+Rad(Tau*v)*r+X*(.067f*(u-1)*(u-1));
        },(u,v)=>Color.Lerp(C(0x9a326f),C(0x171027),u),Glaze,true);
        m.Oval(Y*.101f-Z*.162f-X*.064f,new Vector3(.018f,.05f,.014f),Ivory,Lining,9,7);
        for(int i=0;i<4;i++)
            m.Oval(-Y*(.417f+.164f*i)+X*(.064f*Sin(i*3.5f)),Vector3.one*(.072f-.013f*i),Ink,Glaze,10,6);
    }
    static void Teeth(ForestMesh m,Vector3 at,Vector3 right,Vector3 down,float scale,bool socket){
        Color material=socket?Black:Brass;
        int k=socket?Timber:Copper;
        void Block(float x,float y,float w,float h){
            var size=new Vector3(w,h,socket?.018f:.149f)*scale;
            m.Box(at+scale*(right*x+down*y),size,material,k,false);
        }
        Block(.298f,0,.542f,.119f);
        Block(.166f,.144f,.094f,.31f);
        Block(.321f,.085f,.084f,.193f);
        Block(.511f,.178f,.138f,.411f);
        if(!socket)Rail(m,at-Z*.083f,at+right*.573f-Z*.083f,.019f,Gold);
    }
}
