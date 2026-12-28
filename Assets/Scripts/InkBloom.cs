using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class WindMotes {
    internal InkWash Wash;
    // The stain is drawn in the same world-space pass as the dart trails.
    // It never replaces the fur, fin or eye materials of the host.
    void DrawWash(InkDuel fight,float t,Spirit player){
        if(player?.Signs!=null)WriteSigns(player.Signs,player,fight,t);
        if(Wash==null)return;
        bool active=fight!=null && fight.Active;
        if(!active && Wash.Fade>0)OpenLotus(Wash.BloomAt,t,1-Wash.Fade/2.46f,1.36f,pale);
        if(!active && Wash.Area!=null){
            for(int i=0;i<Wash.Area.Count;i++){
                var other=Wash.Area.Nearby[i];
                if(!other.Live || Wash.Revealed && other.Key==Wash.Host.Key)continue;
                var pt=other.Point;
                float phase=(other.Key%131)*.81f+t*1.91f;
                var tint=C(InkMood.Hue[other.Mood]);
                float radius=other.Radius;
                brush.Arc(pt,lens.right,(lens.forward+.38f*lens.up).normalized,
                    radius*1.04f,phase,4.93f,.14f*radius,ash,.96f,phase,19);
                var tip=pt+Y*(radius*1.54f+.52f+.095f*Sin(phase));
                Dot(tip,.31f,ash,.92f,Ink.Drop,0);
                Dot(tip,.136f,tint,.93f,Ink.Star,phase);
            }
        }
        if(!active && !Wash.Revealed)return;
        if(active && player!=null && (fight.Fired>0 || fight.Bloom>0)){
            for(int i=0;i<(fight.Bloom>0?2:1);i++){
                float shine=Clamp01(Max(fight.Fired,fight.Bloom)*3);
                var hand=player.Palm(i)+Y*.055f;
                var gleam=fight.Bloom>0?light:pale;
                Dot(hand,.24f,gleam,.82f*shine);
                brush.Arc(hand,lens.right,lens.up,.17f+.08f*shine,t*6,5.69f,.034f,gleam,.82f*shine,t,22);
            }
        }
        if(active && fight.ReactionTime>.5f){
            float u=Clamp01((1.05f-fight.ReactionTime)/.55f);
            var tint=C(fight.Reaction==InkDuel.Combo.Gale?0x69ffd9:
                fight.Reaction==InkDuel.Combo.Shatter?0x9adfff:0xffd37a);
            for(int i=0;i<fight.Count;i++){
                if((fight.Reacted&(1<<i))==0)continue;
                var core=fight.Foes[i].Position;
                float radius=.42f+1.38f*u;
                brush.Arc(core,lens.right,lens.up,radius,t*3,5.9f,.08f,tint,1-u,t,24);
                for(int k=0;k<7;k++){
                    float a=k*.8976f+u*(fight.Reaction==InkDuel.Combo.Gale?2.5f:.43f);
                    var ray=lens.right*Cos(a)+lens.up*Sin(a);
                    Dot(core+ray*radius,.24f,tint,1-u,Ink.Star,a);
                }
            }
        }
        if(active && fight.Bloom>0){
            var center=fight.Foes[Max(0,fight.Target)].Position;
            OpenLotus(center,t,1-fight.Bloom/.84f,.88f,fight.Arts.Skill==2?C(0xff9dbf):pale);
        }
        if(active && fight.Lull>0){
            for(int i=0;i<fight.Count;i++)if(fight.Foes[i].Hearts>0){
                var core=fight.Foes[i].Position;
                for(int j=-1;j<=1;j+=2)
                    brush.Arc(core,lens.right,(lens.up*j+lens.forward*.51f).normalized,1.12f,j*t*2,4.64f,
                        .068f,C(0x8daeff),Min(1,fight.Lull*3),j,21);
            }
        }
        bool waiting=!active;
        if(!Wash.Host.Live || !waiting && !Wash.Tether)return;
        var host=Wash.Host;
        var at=host.Point;
        float r=host.Radius;
        float amount=waiting?1:Clamp01(1-fight.Age*.46f);
        var hue=C(InkMood.Hue[active && !fight.Wild?0:Wash.Mood]);
        var plum=C(0x5b2d62);
        if(amount>0){
            float drift=active && !fight.Wild?0:host.Key%157*.113f;
            float speed=Wash.Mood==InkMood.Fear?2.1f:Wash.Mood==InkMood.Grief?.88f:1.6f;
            for(int side=0;side<2;side++){
                float angle=drift+t*speed+side*PI;
                for(int k=0;k<=21;k++){
                    float u=k/21f;
                    float a=angle+u*4.88f;
                    strand[k]=at+Rad(a)*r*(1.18f-.48f*u)+Y*(r*(-.55f+u*1.66f)+.13f*Sin(a*3));
                    if((k&3)==0)Dot(strand[k],r*(.38f+.55f*u),ash,amount*.66f,Ink.Fog,a);
                }
                brush.Stroke(strand,22,r*.21f,ash,plum,amount,angle);
                Dot(strand[19],.093f,hue,amount,Ink.Spark,t+side);
            }
            var seed=at+Y*(r*1.54f+.52f+.095f*Sin(t*3));
            Ray(strand[21],seed,lens.right*(r*.39f),.092f,plum,ash,amount,t);
            Dot(seed,.42f,ash,amount,Ink.Fog,t);
            Dot(seed,.27f,plum,amount,Ink.Drop,0);
            Dot(seed,.125f,hue,amount,Ink.Star,-t);
            for(int j=0;j<8;j++){
                float u=Repeat(t*.54f+j*.125f,1);
                var q=at+Y*(r*.4f+u*(r+.65f))+Rad(j*2.4f+t)*(r*(1-u));
                Dot(q,.068f,hue,amount*Sin(PI*u),Ink.Drop,t+j);
            }
        }
        if(waiting)return;
        float glow=.78f*(1-InverseLerp(6,15,(fight.Origin-at).magnitude));
        if(glow<=0)return;
        for(int i=0;i<fight.Count;i++){
            var foe=fight.Foes[i];
            if(foe.Hearts<=0)continue;
            var sway=lens.right*(.48f*Sin(t*1.91f+i))+Y*.32f;
            Ray(at,foe.Position,sway,.072f,plum,hue,glow,t+i,17);
            float u=Repeat(t*.57f+i*.39f,1);
            var q=Vector3.Lerp(at,foe.Position,u)+sway*Sin(u*PI);
            Dot(q,.112f,hue,glow,Ink.Feather,t+u);
        }
    }

    void OpenLotus(Vector3 center,float t,float u,float size,Color tint){
        float show=SmoothStep(0,1,u*7)*(1-SmoothStep(0,1,InverseLerp(.51f,1,u)));
        float open=SmoothStep(0,1,u*2.37f);
        float span=size*(.29f+open*1.48f);
        var root=center-Y*size*.16f;
        for(int j=0;j<14;j++){
            float a=j*PI/7+t*.41f;
            bool outer=(j&1)==0;
            var side=Rad(a+PI*.5f);
            var tip=Rad(a)*span*(outer?1:.68f)+Y*size*(1.25f-(outer?1.04f:.48f)*open);
            brush.Lobe(root,tip,-Y*size*.26f,side*(span*(outer?.29f:.23f)),light,outer?tint:shell,
                show*(outer?.68f:.92f),a,8);
            var drift=root+Rad(a)*(span*(.8f+u))+Y*size*u*(2.56f+.62f*Sin(a*4));
            Dot(drift,.18f,outer?tint:light,show,outer?Ink.Petal:Ink.Star,a+t*1.4f);
        }
        brush.Arc(root,X,Z,span*(1+u),0,Tau,.061f,tint,show,t,36);
        Dot(center+Y*.31f,span*.82f,shell,show*.73f);
    }
}
