using UnityEngine;
using static UnityEngine.Mathf;

// The central chart and seal collection share one index. None of these
// numbers is a story island id. Hovering reveals the subject, never the text
// of a letter that has yet to be found.
public sealed partial class IslandGame {
    static readonly Vector2 RimCenter=new Vector2(250,221);
    const float RimScale=.164f;
    static Vector2 MailPoint(Vector3 q)=>RimCenter+new Vector2(q.x,-q.z)*RimScale;
    static Vector2 MailMarker(Vector3 q)=>RimCenter+Vector2.ClampMagnitude(MailPoint(q)-RimCenter,158);
    void ChangeMailChart(){
        if(!RimOpen)return;
        rimPage=!rimPage;
        if(!rimPage)return;
        journalKeepsakes=false;fieldIsland=-1;
        var islands=meadow.chart.rim;
        int here=RimSurface.Near(meadow.chart,p,.5f);
        if(rimMail.Target>=0)mailFocus=rimMail.Target;
        else if(here>=0)mailFocus=here;
        else if(mailFocus<0)mailFocus=rimMail.Nearest(islands,p,rimMail.Mask!=RimLetters.Full);
    }
    int PickPost(Vector2 cursor){
        int pick=-1;
        float best=17.9f*17.9f;
        foreach(var r in meadow.chart.rim){
            float d=(MailPoint(r.Center)-cursor).sqrMagnitude;
            if(d>=best)continue;
            pick=r.index;best=d;
        }
        return pick;
    }
    int PickDeck(Vector2 cursor){
        int best=-1;
        float radius=9.23f*9.23f;
        var docks=meadow.wild.ports.docks;
        for(int i=0;i<docks.Length;i++){
            float d=(MailPoint(docks[i].landing)-cursor).sqrMagnitude;
            if(d>=radius)continue;
            best=i;radius=d;
        }
        return best;
    }
    void TurnPost(int amount){
        mailFocus=(mailFocus+RimSurface.Count+amount)%RimSurface.Count;
    }
    void MailChart(float a,ChartRect page){
        var isles=meadow.chart.rim;
        int near=rimMail.Nearest(isles,p,true);
        var ports=meadow.wild.ports;
        int deck=PickDeck(page.Cursor);
        int pick=deck<0?PickPost(page.Cursor):-1;
        int goal=rimMail.ForDeck?-1:rimMail.Target;
        int boat=rimMail.ForDeck?rimMail.Target:-1;
        if(pick>=0)mailFocus=pick;
        if(mailFocus<0)mailFocus=near>=0?near:0;
        int active=mailFocus;
        var eventNow=Event.current;
        var sea=WithAlpha(UiCeladon,a);var honey=WithAlpha(UiGold,a);var white=WithAlpha(UiIvory,a);
        var night=WithAlpha(UiMistDeep,a);
        void Dot(Vector2 q,float r,Color color)=>GlowDot(page.x+q.x,page.y+q.y,r,color);
        void Halo(Vector2 q,float r,float width,Color color){
            GUI.DrawTexture(page.Box(q.x-r,q.y-r,r*2,r*2),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,color,width,r);
        }
        void Track(Vector2 from,Vector2 to,float stride,Color color,float width){
            int n=Max(1,RoundToInt((to-from).magnitude/stride));
            for(int j=1;j<n;j++)Dot(Vector2.Lerp(from,to,(float)j/n),width,color);
        }
        Card(page.Box(0,0,500,468),.95f*a,16,UiBorderSoft,UiMistDeep);
        if(ActionButton(page.Box(14,8,112,28),aloft?"G  云海图":"G  七岛总览",false,false,a,14))rimPage=false;
        Label(page.Box(127,8,231,28),"远屿来信    ·    北 ↑",17,a);
        DrawStyledText(page.Box(357,8,127,28),"已收   "+rimMail.Total+" / "+RimSurface.Count,text,14,UiCeladon,a);
        Hairline(page.x+16,page.y+42,468);
        Halo(RimCenter,111,.93f,WithAlpha(UiCeladon,.13f*a));
        Halo(RimCenter,60,.93f,WithAlpha(UiCeladon,.16f*a));
        for(int i=0;i<isles.Length;i++){
            var p0=MailPoint(isles[i].Center);
            var p1=MailPoint(isles[(i+1)%isles.Length].Center);
            var q=MailPoint(ports.docks[i].landing);
            Track(p0,q,6,WithAlpha(UiCeladon,.29f*a),1.14f);
            Track(q,p1,6,WithAlpha(UiCeladon,.29f*a),1.14f);
        }
        for(int i=0;i<=HiddenCove.Index;i++){
            var land=i==HiddenCove.Index?null:meadow.chart.islands[i];
            var center=MailPoint(i==HiddenCove.Index?HiddenCove.Center:land.P);
            shores.Draw(land,i,page.Point(center),false,RimScale);
        }
        var here=MailMarker(p);
        if(boat>=0)Track(here,MailPoint(ports.docks[boat].landing),5,honey,1.49f);
        else if(goal>=0)Track(here,MailPoint(isles[goal].landing),5,honey,1.49f);
        else if(deck>=0)Track(here,MailPoint(ports.docks[deck].landing),6,WithAlpha(UiGold,.61f*a),1.26f);
        else Track(here,MailPoint(isles[active].landing),6,WithAlpha(UiIvory,.42f*a),1.23f);
        for(int i=0;i<isles.Length;i++){
            var q=MailPoint(isles[i].Center);
            bool read=rimMail.Read(i);
            Color ink=i==goal?honey:read?sea:white;
            if(active==i || goal==i)Halo(q,16.5f,1.74f,i==goal?honey:white);
            Dot(q,13.1f,ink);
            if(!read)Dot(q,11.8f,night);
            DrawStyledText(page.Box(q.x-13,q.y-12,26,24),(i+1).ToString(),text,13,read?UiMistDeep:ink,a);
        }
        for(int i=0;i<ports.docks.Length;i++){
            var dock=ports.docks[i];var q=MailPoint(dock.landing);
            if(i==boat||i==deck)Halo(q,8.93f,1.56f,i==boat?honey:white);
            float r=i==deck?5.65f:4.73f;
            Dot(q,r+.79f,night);
            Dot(q,r,honey);
            Dot(q-Vector2.up*r,1.36f,honey);
            Dot(q+Vector2.up*(r+1.16f),1.46f,honey);
            Dot(q,r-1.47f,dock.lit?white:night);
        }
        if(paired && DeepSea.Region(other)<0)Dot(MailMarker(other),4.5f,sea);
        var front=new Vector2(Sin(yaw*Deg2Rad),-Cos(yaw*Deg2Rad));
        // Keep the digits readable even when standing under an arrival pin.
        int onBoat=PickDeck(here);
        if(onBoat>=0){
            var q=MailPoint(ports.docks[onBoat].landing);
            here=q+(RimCenter-q).normalized*17;
        }else if(PickPost(here)>=0){
            var q=MailPoint(isles[PickPost(here)].Center);
            here=q+(RimCenter-q).normalized*22;
        }
        Dot(here,6.35f,night);Dot(here,4.84f,honey);Dot(here,1.91f,night);
        Dot(here+front*7.75f,1.86f,honey);
        LabelColored(page.Box(13,351,117,28),"空心   待拆",13,UiIvory,.87f*a);
        LabelColored(page.Box(9,314,115,29),"舟灯  "+ports.Total+" / 18",14,UiGold,.96f*a);
        LabelColored(page.Box(379,314,115,29),"点金灯登舟",14,UiGold,.96f*a);
        LabelColored(page.Box(370,351,118,28),"实心   已读",13,UiCeladon,.87f*a);
        Hairline(page.x+16,page.y+389,468);
        string title=RimSurface.Names[active];
        int distance=RoundToInt((isles[active].landing-p).magnitude);
        int preview=deck>=0?deck:pick<0?boat:-1;
        if(preview>=0){
            var dock=ports.docks[preview];
            distance=RoundToInt((dock.landing-p).magnitude);
            LabelColored(page.Box(10,395,480,28),"候风舟  ·  "+SkyPorts.Name(preview)+"  ·  "+distance+
                " 米  ·  "+(dock.lit?"舟灯已亮":"落脚点灯"),15,UiGold,a);
        }else LabelColored(page.Box(10,395,480,28),title+"   ·   "+distance+" 米   ·   "+
            (rimMail.Read(active)?"已读":"待拆")+"   ·   点击标记引航",15,pick>=0?UiGold:UiIvory,a);
        bool guided=rimMail.Target>=0;
        if(ActionButton(page.Box(15,430,132,29),"结束引航",false,guided,a,14,guided)){
            rimMail.Clear();Say("已收起远屿航线");
        }
        if(ActionButton(page.Box(157,430,172,29),"前往最近未读",true,false,a,14,near>=0))FlyToPost(near);
        if(ActionButton(page.Box(339,430,146,29),"飞往"+title,false,false,a,14))FlyToPost(active);
        if(journalOpen && ReadingRim && (pick>=0||deck>=0) && eventNow.type==EventType.MouseDown && eventNow.button==0){
            eventNow.Use();PlayUiTone(.13f,1.22f);
            FlyToPost(deck>=0?deck:pick,deck>=0);
        }
    }
    void MailAlbum(float x,float y,float width,float a){
        var page=new ChartRect(x,y);
        int i=Clamp(mailFocus,0,RimSurface.Count-1);
        bool read=rimMail.Read(i);
        string chapter=RimLetters.Crafts[i%6];
        DrawStyledText(page.Box(20,55,width-103,28),(i+1).ToString("00")+"    "+RimSurface.Names[i],textLeft,19,UiIvory,a);
        if(ActionButton(page.Box(width-82,56,27,27),"‹",false,false,a,17))TurnPost(-1);
        if(ActionButton(page.Box(width-47,56,27,27),"›",false,false,a,17))TurnPost(1);
        DrawStyledText(page.Box(20,89,width-40,24),chapter+"   "+rimMail.Series(i)+" / 3    ·    「"+RimLetters.Titles[i]+"」",textLeft,15,UiGold,a);
        Card(page.Box(18,123,width-36,114),.57f*a,10,UiBorderSoft,UiMistCard);
        string line=read?RimLetters.Text[i]:"信封上的蜡印还在。\n沿光路飞向这座小岛，在红旗信箱前按 E，拆开这封信。";
        DrawStyledText(page.Box(33,129,width-66,100),line,prose,16,read?UiIvory:UiCeladon,.96f*a);
        DrawStyledText(page.Box(20,246,width-40,24),"远屿邮戳     ·     点选回看",textLeft,14,UiCeladon,a);
        for(int n=0;n<RimSurface.Count;n++){
            var box=page.Box(20+55*(n%6),278+33*(n/6),48,27);
            if(ActionButton(box,(n+1).ToString("00"),n==i,rimMail.Read(n),a,14))mailFocus=n;
        }
        Hairline(page.x+20,page.y+384,width-40);
        string how=rimMail.Mask==RimLetters.Full?"十八封信都归了巢。再去一回，燕子还记得你。":
            "Ctrl 升空，按 Q 乘风。接近信箱后松开 Q，按 Shift 降落。";
        DrawStyledText(page.Box(21,389,width-42,48),how,prose,14,UiMuted,a);
        DrawStyledText(page.Box(21,436,width-42,25),"Shift + 回车   ·   前往这座岛旁的候风舟",textLeft,13,UiGold,a);
    }
}
