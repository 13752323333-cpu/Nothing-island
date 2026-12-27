using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    void Pony(){
        var wine=C(0x692e27);var coral=C(0xb85931);
        var apricot=C(0xe4994f);var pearl=C(0xffe6ac);
        Vector3 Trunk(float t,float a){
            float y=Lerp(-.67f,1.27f,t);
            float belly=Exp(-Pow((t-.37f)*4.94f,2));
            float width=(.191f+.127f*belly+.041f*Blend(.75f,.93f,t))*
                (1+.067f*Cos(t*Tau*12)+.051f*Cos(a*6));
            float gate=Min(1,Max(0,7*t))*Min(1,Max(0,12*(1-t)));
            float z=.04f-.24f*Blend(.39f,.79f,t)+.37f*Blend(.73f,.992f,t);
            return V(width*gate*Cos(a),y,z-width*gate*Sin(a)*(1.18f+.34f*belly));
        }
        Color TrunkSkin(float t,float a){
            var baseTone=Mix(coral,wine,.43f+.29f*Sin(a)+.18f*Cos(t*Tau*12));
            baseTone=Mix(baseTone,apricot,.45f+.23f*Cos(a*6));
            return Mix(baseTone,pearl,Blend(.63f,.9f,-Sin(a))*(.64f-.16f*Cos(t*Tau*12)));
        }
        m.Coat(Body,close?84:24,close?32:12,Trunk,TrunkSkin);
        // The bone plates rise into paired ridges at the back and wrap
        // into the pale breast. Leave a break at the neck and tail joints.
        if(close)for(int j=2;j<=10;j++)for(int s=-1;s<=1;s+=2){
            float t=j/12f;
            Vector3 Scale(float u){
                float a=Lerp(-.84f,1.11f,u);
                var q=Trunk(t+.013f*Sin(u*PI*2),s<0?PI-a:a);
                return q+X*(s*(.002f+.018f*Pow(Sin(PI*u),2)));
            }
            Cord(Body,Scale,Y,u=>.012f+.012f*Sin(PI*u),
                (u,a)=>Mix(apricot,pearl,.21f+.24f*Cos(a)),13,6,1);
            var tubercle=Scale(.77f);
            Bud(Body,tubercle-X*(s*.031f),tubercle+X*(s*.039f),tubercle+V(s*.055f,.04f,-.017f),
                Y,.033f,.031f,coral,pearl,6,6);
        }
        Limb(Body,V(0,1.09f,-.181f),V(0,1.24f,.25f),V(0,1.04f,.697f),X,
            t=>new Vector2(.326f,.346f)*BellCurve(t)*(1.23f-.59f*t),
            (t,a)=>Mix(Mix(pearl,apricot,Blend(-.84f,-.13f,Sin(a))),coral,.38f+.29f*Sin(a)),20,24);
        var start=V(0,1.11f,.411f);var end=V(0,.889f,.948f);
        Limb(Body,start,V(0,1.023f,.69f),end,X,
            t=>Vector2.one*Min(1,6*(1-t))*(.091f+.103f*Pow(1-t,3)+.034f*Blend(.63f,.87f,t)),
            (t,a)=>Mix(Mix(apricot,coral,Sin(a)),pearl,.81f*t),17,17);
        var turn=Quaternion.LookRotation(V(0,-.41f,1));
        Ellipse(end-turn*Z*.044f,V(.123f,.104f,.079f),apricot,Body,16,turn);
        Ellipse(end+turn*Z*.024f,V(.081f,.069f,.022f),wine,Body,13,turn);
        if(close)Ellipse(end+turn*Z*.038f,V(.069f,.043f,.019f),Ink,Body,13,turn);
        for(int j=-2;j<=2;j++){
            float f=j*.5f;
            var basePt=V(.099f*f,1.33f,.159f);
            var tip=V(.249f*f,1.691f-.108f*Abs(f),-.084f-.051f*Cos(j*3));
            Bud(Body,basePt,basePt+Y*.31f-X*f*.05f,tip,X,.087f,.076f,wine,Honey,11,8);
            Pearl(tip,.016f,pearl,Body);
        }
        for(int s=-1;s<=1;s+=2){
            float sign=s;
            var cheek=V(s*.26f,1.176f,.402f);
            var normal=V(s,.04f,.45f);
            Ellipse(cheek-normal*.036f,V(.124f,.134f,.121f),apricot,Body,13,Quaternion.LookRotation(normal));
            Lens(cheek+normal*.031f,normal,.085f,C(0xd99134),Body,1.076f);
            if(close){
                for(int i=0;i<6;i++){
                    float a=i*.45f+.71f;
                    var dot=cheek+V(-.016f*s,-.151f*Sin(a),.136f*Cos(a));
                    Pearl(dot,.021f-.008f*Cos(i*2.2f),pearl,Body,7);
                }
                Pearl(V(.104f*s,1.081f,.757f),.018f,wine,Body,7);
            }
            for(int j=0;j<9;j++){
                float t=.233f+.082f*j;
                var basePt=Trunk(t,s>0?1.03f:2.11f);
                var tip=basePt+V(s*.072f,.126f+.097f*t,-.083f-.091f*t);
                Bud(Body,basePt+Z*.042f,basePt+V(s*.026f,.093f,-.071f),tip,X,.053f,.082f,coral,apricot,8,7);
                if(close){
                    var dot=Trunk(t,s>0?0:PI);
                    Pearl(dot,.024f+.009f*Sin(j*2.42f),pearl,Body,8);
                }
            }
            Vector3 Flare(float u,float v){
                var root=Trunk(.367f+.303f*u,s>0?1.09f:2.05f);
                float r=Sin(u*PI);
                return root+V(s*v*(.19f+.203f*r),v*(u-.5f)*.55f,-v*(.179f+.237f*r+.031f*Cos(u*Tau*8)));
            }
            Fan(Wing,8,Flare,wine,coral,pearl,11);
            // One tail curls toward the jaw, the other toward the nape.
            // Their centres diverge before the first turn, also in profile.
            Vector3 Coil(float t){
                float r=(.614f-.549f*t)*(s>0?1:.903f);
                float a=Tau*(1.39f*t+.108f);
                return V(s*(.043f+.247f*Blend(0,.32f,t)),
                    -.921f+r*Cos(a)-.126f*Blend(.09f,.43f,t),
                    s*(.392f-r*Sin(a))-.028f);
            }
            Cord(Body,Coil,X,t=>(.168f-.139f*t)*(1+.046f*Cos(17*Tau*t)),
                (t,a)=>Mix(Mix(wine,coral,.57f-.37f*Cos(17*Tau*t)),apricot,.31f+.24f*Sin(a)+.31f*t),68,12,.91f);
            if(close)for(int j=1;j<16;j++){
                float t=j/17f;
                var spot=Coil(t)+X*s*(.169f-.143f*t);
                Pearl(spot,.026f-.013f*t,pearl,Body,7);
            }
        }
    }
}
