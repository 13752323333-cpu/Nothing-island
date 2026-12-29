using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class WindMotes {
    readonly float[] impacted={-10,-10,-10};
    readonly int[] hearts=new int[3];
    readonly Vector3[] hits=new Vector3[3];
    InkDuel lastDuel;
    int lastChapter=-1;
    float parry=-10,previousTime;
    Vector3 reflectedAt;
    // Red telegraphs follow the frozen lock position. The ring closes
    // to the actual swept-hit radius as the cast becomes a projectile.
    void Forecast(InkDuel.Shade foe,float t,Color warning,bool fan){
        float wind=foe.Warning;
        float grow=SmoothStep(0,1,wind*5);
        float radius=InkDuel.HitRadius+.959f*(1-wind);
        var a=foe.Position;var b=foe.Lock;
        var flare=C(0xff942a);
        var side=Vector3.Cross(Y,b-a).normalized;
        if(side.sqrMagnitude<.1f)side=lens.right;
        brush.Arc(b,X,Z,radius,0,Tau,.071f,warning,.916f*grow,t*.196f,37);
        for(int j=0;j<3;j++){
            float angle=Tau*j/3+t*1.91f+wind*wind;
            brush.Arc(b,X,Z,radius+.112f,angle,(1.41f-.77f*wind),.034f,flare,grow,0,9);
            var pulse=b+Rad(angle)*radius;
            Dot(pulse,.096f,flare,grow,Ink.Spark,angle);
        }
        Ray(a,b,Vector3.zero,.057f,warning,flare,grow*(.45f+wind*.31f),t*.097f);
        for(int j=-1;j<=1;j+=2){
            if(fan){
                var end=a+Quaternion.AngleAxis(j*InkDuel.FanAngle,Y)*(b-a);
                Ray(a,end,Vector3.zero,.061f,warning,flare,grow*.55f,j);
            }
            for(int k=0;k<5;k++){
                float u=Repeat(k*.2f+t*.496f,1);
                var q=Vector3.Lerp(a,b,u);
                q+=side*(j*(.026f+.104f*(1-wind))*Sin(u*PI));
                Dot(q,.062f+.034f*wind,warning,grow*Sin(PI*u),Ink.Spark,.13f*j);
            }
        }
        var focus=a+(b-a).normalized*.678f;
        brush.Arc(focus,lens.right,lens.up,.123f+.393f*(1-wind),t*4,Tau*wind,.057f,warning,grow*.91f,0,23);
        Dot(focus,.219f+.167f*wind,warning,grow*.864f,Ink.Star,-t);
    }
    void Dart(InkDuel.Spark bolt,InkDuel fight,float t,Color warning){
        bool friendly=bolt.Friendly;
        var p=bolt.At;
        var dir=friendly?(fight.Foes[bolt.Owner].Position-p).normalized:bolt.Velocity.normalized;
        if(dir.sqrMagnitude<.01f)dir=lens.forward;
        var side=Vector3.Cross(lens.up,dir).normalized;
        if(side.sqrMagnitude<.1f)side=lens.right;
        var rise=Vector3.Cross(dir,side);
        bool reflected=bolt.Power>1 || bolt.Lotus;
        var tint=bolt.Heavy?C(0xffbf67):bolt.Sign>0?C(InkSigns.Tints[bolt.Sign]):bolt.Lotus?C(fight.Arts.Skill switch{1=>0x72ffdd,2=>0xff93bf,3=>0x93b0ff,_=>0xffdd74}):
            friendly?(reflected?light:C(0x48fafa)):warning;
        var edge=bolt.Heavy?C(0xff6a34):friendly?C(0x527bff):C(0x790b52);
        float life=SmoothStep(0,1,bolt.Life*3);
        float size=bolt.Heavy?1.72f:reflected?1.29f:!friendly && fight.Mood==InkMood.Grief?1.42f:1;
        float len=Min(friendly?2.126f:1.713f,((bolt.Returned?3:4.5f)-bolt.Life+.013f)*(friendly?29:6)+.28f);
        var tail=p-dir*len;
        Ray(tail,p,Vector3.zero,.197f*size,edge,tint,.922f*life,0,9);
        // Two ribbons wrap the moving dart. Their bases narrow at the
        // head, so the centre, direction and allegiance stay readable.
        for(int j=-1;j<=1;j+=2){
            for(int k=0;k<9;k++){
                float u=k*.125f;
                float a=t*10+u*5.24f;
                strand[k]=Vector3.Lerp(tail,p,u)+(side*Cos(a)+rise*Sin(a))*
                    (j*.169f*size*(1-u*u)*Sin(u*PI));
            }
            brush.Stroke(strand,9,.046f,edge,tint,.867f*life,.27f*j);
            var spur=p-dir*(.389f*size)+side*(j*.214f*size);
            Ray(spur,p,side*(.041f*j),.077f,tint,friendly?pale:C(0xff7218),.854f*life,j,5);
            Dot(spur,.103f*size,tint,.931f*life,Ink.Spark,j*.62f);
        }
        Dot(p,.493f*size,tint,.715f*life);
        Dot(p,.234f*size,tint,life,friendly?Ink.Star:Ink.Spark,t*.36f);
        Dot(p+dir*.056f,.082f*size,shell,life);
    }
    void Defend(InkDuel fight,Vector3 chest,Color warning){
        float t=fight.Age;
        if(fight.Blocking || fight.Guard>0){
            float u=fight.Blocking?Min(.67f,fight.defense.Age*1.5f):1-Clamp01(fight.Guard/fight.GuardLength);
            float strength=.36f+.56f*SmoothStep(0,1,(1-u)*4.38f);
            bool precise=fight.PreciseGuard;
            var hue=precise?C(0xffdb76):fight.Blocking?C(fight.Arts.Arm.Hue):C(0x479aff);
            float radius=1.203f+.141f*Sin(PI*u);
            brush.Shell(chest,radius,t*.859f,hue,strength);
            for(int j=0;j<3;j++){
                float a=Tau*j/3+t*2.71f;
                var axis=Rad(a);
                var vertical=Quaternion.AngleAxis(29,axis)*Y;
                brush.Arc(chest,axis,vertical,radius,1.57f+u*1.7f,4.52f,
                    .047f,precise?light:pale,strength,.33f*j,22);
                Dot(chest+axis*radius,.154f,light,strength,Ink.Star,a);
            }
        }
        if(fight.Hurt>0){
            float u=1-fight.Hurt/.4f;
            for(int k=0;k<19;k++){
                var dir=Rad(k*2.4f)+Y*Sin(k*3.8f);
                var q=chest+dir*(.48f+u*.87f)-Y*(u*u*.63f);
                Dot(q,.158f,warning,1-u,Ink.Feather,t+k);
                Dot(q,.37f,ash,(1-u)*.637f,Ink.Fog);
            }
            brush.Arc(chest,X,Z,.562f+1.763f*u,0,Tau,.123f,warning,.918f*(1-u),t,36);
        }
        if(fight.Parried){parry=t;reflectedAt=chest;}
        float echo=(t-parry)/.587f;
        if(echo>=0 && echo<1){
            float v=1-(1-echo)*(1-echo);
            for(int j=0;j<2;j++){
                var y=(Y+Rad(t+j*PI)*.381f).normalized;
                brush.Arc(reflectedAt,Rad(t+PI*.5f),y,1.14f+v*(.938f+.61f*j),0,Tau,
                    .091f,j==0?pale:light,.99f*(1-echo),j,32);
            }
            for(int j=0;j<15;j++){
                var at=reflectedAt+Rad(j*2.4f)*(.947f+1.358f*v)+Y*(v*1.167f+.582f*Cos(j*4));
                Dot(at,.184f,j%3==0?light:pale,1-echo,Ink.Star,t*.51f+j);
            }
        }
        if(fight.Peace<=0)return;
        float peace=fight.Peace;
        float glow=SmoothStep(0,1,peace*6);
        var root=chest-Y*.708f;
        brush.Arc(root,X,Z,1.145f,-PI*.5f,Tau*peace,.142f,light,.951f*glow,t,46);
        for(int k=0;k<7;k++){
            float a=k*Tau/7+.36f*t;
            var d=Rad(a);
            var side=Rad(a+PI*.5f);
            float f=Repeat(k*.382f+t*.24f,1);
            var q=root+d*(1.174f+2.35f*peace)+Y*(.21f+.24f*Sin(t+a));
            brush.Lobe(root,q-root,Y*(.14f+.093f*Sin(t)),side*(.31f+.38f*peace),pale,light,glow*.738f,a,8);
            Dot(q+Y*f*1.27f,.193f,light,glow*Sin(PI*f),Ink.Moth,.55f*Sin(a+t));
        }
    }
    void Clash(InkDuel fight,Vector3 chest){
        var warning=C(0xff243d);
        float t=fight.Age;
        if(lastDuel!=fight || lastChapter!=fight.Chapter || previousTime>t){
            parry=-10;
            for(int j=0;j<fight.Count;j++){impacted[j]=-10;hearts[j]=fight.Foes[j].Hearts;}
        }
        lastChapter=fight.Chapter;lastDuel=fight;previousTime=t;
        for(int j=0;j<fight.Count;j++){
            var foe=fight.Foes[j];
            var q=foe.Position;
            if(hearts[j]>foe.Hearts){hits[j]=q;impacted[j]=t;}
            hearts[j]=foe.Hearts;
            float u=(t-impacted[j])/.552f;
            if(u>=0 && u<1){
                float r=.38f+1.46f*u;
                brush.Arc(hits[j],lens.right,lens.up,r,0,Tau,.091f,light,1-u,t,28);
                for(int k=0;k<17;k++){
                    var pos=hits[j]+(Rad(k*2.4f)+Y*Sin(k*1.66f))*r;
                    Dot(pos,.153f,k%3==0?light:pale,1-u,k%3==0?Ink.Star:Ink.Feather,k+u*3);
                }
                Dot(hits[j],1.063f,light,.58f*(1-u));
            }
            if(foe.Hearts<=0)continue;
            if(j==0 && fight.Protected){
                var violet=C(0xad4ace);
                float shellSize=fight.Wild?1.36f:2.23f;
                brush.Shell(q,shellSize,-t*.412f,violet,.721f);
                for(int k=1;k<fight.Count;k++){
                    if(fight.Foes[k].Hearts<=0)continue;
                    var to=fight.Foes[k].Position;
                    var from=q+(to-q).normalized*shellSize;
                    Ray(from,to,-Y*.628f,.092f,violet,warning,.762f,.21f*k,20);
                    Dot(from,.273f,warning,.956f,Ink.Spark);
                }
            }
            if(foe.Charging && fight.Lull<=0)Forecast(foe,t,warning,fight.Fan && j==0);
        }
        foreach(var bolt in fight.Sparks)if(bolt.Life>0)Dart(bolt,fight,t,warning);
        Defend(fight,chest,warning);
    }
}
