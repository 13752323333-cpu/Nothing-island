using UnityEngine;
using static UnityEngine.Mathf;
using Ink=WispCanvas.Ink;

internal sealed partial class BreezeStage {
    readonly Radiance radiance;
    void Illuminate(Camera eye,float t){
        var v=radiance;
        v.Begin(eye,t);
        var pen=v.canvas;
        float pulse=game.Pulse;
        Vector3 mark=Vector3.zero;
        void Scatter(Vector3 at,float progress,float radius,Color tint,int n){
            if(progress<=0)return;
            float u=1-progress;
            for(int i=0;i<n;i++){
                float a=i*2.4f;
                float spread=.23f+.17f*Cos(a*5.21f)+u*(.78f+.24f*Sin(i*71));
                var q=at+Ray(a+u*.32f)*radius*spread+
                    P(0,.24f-u*u,.12f+u*.31f*Sin(2*a))*radius;
                float extent=radius*(.064f+.031f*Sin(i*6.91f));
                float alpha=progress*(.49f+.391f*Sin(PI*u));
                var kind=i%3==0?Ink.Star:i%3==1?Ink.Spark:game.Island==3?Ink.Petal:Ink.Drop;
                pen.Mark(q,extent,tint,alpha,kind,a+u*3);
            }
        }
        switch(game.Island){
            case 0:
                if(!game.Done){
                    var hoop=pieces[game.Gate].tr;
                    var center=hoop.TransformPoint(-Z*.197f);
                    for(int i=0;i<3;i++){
                        float f=Repeat(t*.491f+i/3f,1);
                        pen.Arc(center+hoop.forward*(f*1.92f),hoop.right,hoop.up,1.91f-.531f*f,
                            t,-Tau,.093f,i==0?Gold:Ice,Sin(PI*f)*.779f,i*.31f,42);
                    }
                    for(int i=0;i<32;i++){
                        float turn=t+i*Tau/32;
                        float r=2.08f+.145f*Sin(6*t+i*3.14f);
                        var glow=hoop.TransformPoint(Ray(turn)*r-Z*.144f);
                        v.Dot(glow,.585f,i%2==0?Gold:Ice,.19f+.141f*Sin(4*t+i));
                        if(i%4==0)pen.Mark(glow,.204f,Milk,.86f,i%8==0?Ink.Moth:Ink.Star,.42f*Sin(t+i));
                    }
                }
                if(!game.Assisted && game.Score>0 && pulse>0){
                    var at=game.Gates[game.Score-1];
                    pen.Arc(at,eye.transform.right,eye.transform.up,2.41f+1.65f*(1-pulse),
                        0,Tau,.118f,Gold,pulse,0,51);
                    Scatter(at,pulse,2.41f,Milk,32);
                }
                break;
            case 1:
                int n=Min(game.Score,3);
                mark=(Vector3)game.EndLight-Z*.222f;
                v.Dot(mark,.51f,Milk,.62f);
                v.Dot(mark,.214f,Milk,1,1);
                for(int i=0;i<=n;i++)
                    v.Dot((Vector3)BreezeTrial.MirrorAt(i)-Z*.32f,.684f,Ice,.22f);
                v.Dot((Vector3)BreezeTrial.StartLight-Z*.23f,.63f,Gold,.62f);
                // Send one pulse along the actual reflected ray, including
                // the leg that stops at the edge after a wrong turn.
                var start=(Vector3)BreezeTrial.StartLight-Z*.26f;
                for(int i=0;i<=n+1;i++){
                    var end=i==n+1?mark:(Vector3)BreezeTrial.MirrorAt(i)-Z*.26f;
                    v.Beam(start,end,Vector3.zero,Gold,Ice,.641f,.056f,i*.378f);
                    float u=Repeat(t*.88f-i*.231f,1);
                    pen.Mark(Vector3.Lerp(start,end,u),.105f,Milk,Sin(PI*u),Ink.Star,.23f);
                    start=end;
                }
                if(game.LastCue==BreezeTrial.Cue.Turn && pulse>0){
                    var disc=(Vector3)BreezeTrial.MirrorAt(game.Focus)-Z*.32f;
                    v.Ring(disc,.362f+(1-pulse)*.42f,t,Tau,.057f,Gold,pulse);
                }
                break;
            case 2:
                var hull=token.tr.localPosition;
                var below=P(hull.x,waterline+.037f,.247f);
                v.Dot(below,1.17f,Dark,.59f,2);
                v.Dot(P(-3.31f,waterline+.035f,.28f),1.02f,Dark,.74f,2);
                for(int k=0;k<3;k++){
                    float phase=Repeat(t*.837f+k/3f,1);
                    float offset=game.Boat(t-phase*.75f)-hull.x;
                    var at=below+X*offset;
                    pen.Arc(at,X,Z*.527f,.593f+phase,0,Tau,.029f,Ice,
                        (1-phase)*.726f,k*.214f,38);
                }
                for(int i=0;i<3;i++){
                    if(i>=game.Score && !game.Assisted)continue;
                    mark=lights[i].tr.localPosition-Z*.146f;
                    v.Dot(mark,.63f,Gold,.41f);
                    v.Dot(mark,.327f,Milk,.58f,1);
                    v.Dot(P(mark.x,waterline+.05f,1.15f),.84f,Gold,.63f,3);
                }
                if(!game.Done){
                    var fire=focus.tr.localPosition-Z*.048f;
                    v.Dot(fire,.565f,Gold,.61f);
                    v.Dot(fire,.284f,Milk,.94f,1);
                    v.Dot(target.tr.localPosition,.566f,game.Aligned?Ice:Gold,game.Aligned?.53f:.11f);
                    float f=Clamp01(game.ThrowAge/BreezeTrial.FlightTime);
                    bool hit=game.Aligned;
                    var glow=hit?Ice:Gold;
                    v.Ember(game,0,1,Gold,glow,.049f,hit?.698f:.396f);
                    for(int k=0;k<17;k++){
                        float u=Repeat(k/17f+t*.149f,1);
                        var q=(Vector3)game.Ember(u)-Z*.468f;
                        pen.Mark(q,.061f+.031f*u,glow,.78f*Sin(u*PI),k%4==0?Ink.Star:Ink.Spark,.33f);
                    }
                    if(f>0){
                        v.Ember(game,Max(0,f-.39f),f,Pink,Milk,.103f,1);
                        for(int j=1;j<=19;j++){
                            float age=j/20f;
                            float u=f-age*.287f;
                            if(u<=0)break;
                            var q=(Vector3)game.Ember(u)-Z*.491f+Ray(2.4f*j+t)*(.139f*age);
                            pen.Mark(q,.091f-age*.042f,Gold,1-age,j%3==0?Ink.Star:Ink.Spark,j);
                        }
                    }
                }
                if(pulse>0 && game.LastCue==BreezeTrial.Cue.Spark)
                    Scatter(mark,pulse,.731f,Gold,20);
                if(game.Miss>0){
                    var at=P(game.X,waterline+.086f,.47f);
                    float r=1-game.Miss;
                    pen.Arc(at,X,Z,.228f+.751f*r,0,Tau,.055f,Ice,game.Miss,0,31);
                    for(int j=0;j<9;j++){
                        var q=at+X*(Sin(2.41f*j)*r*.76f)+Y*((.447f+.222f*Cos(j*4))*Sin(PI*r));
                        pen.Mark(q,.091f,Ice,game.Miss,Ink.Drop,.81f*Sin(2.41f*j));
                    }
                }
                break;
            case 3:
                mark=token.tr.localPosition-Z*.131f;
                v.Dot(P(game.X,waterline+.04f,.1f),.74f,Dark,.69f-.39f*game.Jump,2);
                for(int i=0;i<BreezeTrial.Petals;i++){
                    if(!game.Falling(i,out _,out _) || game.Ink(i))continue;
                    var q=pieces[i].tr.localPosition-Z*.075f;
                    v.Dot(q,.42f,Pink,.28f);
                    v.Dot(q,.148f,Milk,.95f,1);
                }
                if(game.Gust>BreezeTrial.GustTime-.57f){
                    float u=(BreezeTrial.GustTime-game.Gust)/.57f;
                    var current=mark+Y*(.282f+.473f*u)+Z*.891f;
                    float reach=.398f+u*1.451f;
                    for(int i=0;i<3;i++){
                        float a=7*u+i*Tau/3;
                        v.Ring(current,reach,a,1.79f,.06f,Ice,1-u*u,18);
                        pen.Mark(current+Ray(a+1.62f)*reach,.127f,Pink,1-u*u,Ink.Petal,a*1.46f);
                    }
                    for(int i=0;i<BreezeTrial.Petals;i++){
                        if(!game.Falling(i,out var q,out _) || game.Ink(i))continue;
                        if(Abs(q.x-game.X)>1.61f || q.y>.716f+game.Jump)continue;
                        v.Beam(pieces[i].tr.localPosition,mark,Y*.324f+X*.289f,
                            Pink,Ice,(1-u)*.773f,.042f);
                    }
                }
                if(game.LastCue==BreezeTrial.Cue.Spark)Scatter(mark,pulse,.674f,Pink,17);
                if(game.Miss>0)for(int j=0;j<9;j++){
                    var q=mark+Ray(2.41f*j)*(.316f+.63f*(1-game.Miss));
                    pen.Mark(q,.217f,Dark,.72f*game.Miss,Ink.Fog);
                }
                if(game.Done || game.Streak>0 && game.Gust<BreezeTrial.GustEnd)
                    v.Dot(mark+Y*.138f,.65f,Gold,.48f*pulse);
                break;
            case 4:
                for(int i=0;i<3;i++){
                    float on=game.Done?1:game.Lit==i?pulse:0;
                    mark=pieces[i].tr.localPosition;
                    var tint=i==0?Pink:i==1?Sky:Gold;
                    v.Dot(mark+Z*.11f,1.51f,tint,.116f+.397f*on);
                    if(on<=0)continue;
                    float wave=1-pulse;
                    var at=mark-Z*.57f;
                    v.Ring(at,.548f+.719f*wave,0,Tau,.041f,tint,pulse,37);
                    for(int k=0;k<2;k++){
                        var q=at+P((k==0?-1:1)*(.524f+.342f*wave),.19f+.913f*wave);
                        pen.Mark(q,.141f+.081f*wave,k==1?Milk:tint,pulse,Ink.Chord,.18f*Sin(3*t+k));
                    }
                    Scatter(at,pulse,.97f,i==1?Ice:Gold,14);
                }
                break;
            case 5:
                for(int j=0;j<8;j++){
                    var at=(Vector3)BreezeTrial.Stars[j]-Z*.437f;
                    bool lit=game.Reach(j)||j==game.Star || game.Done;
                    v.Dot(at,.641f,j==5?Pink:Sky,lit?.435f:.113f);
                    if(lit)v.Dot(at,.314f,Milk,.84f,1);
                }
                for(int j=0;j<BreezeTrial.Edges.Length;j++){
                    if(!game.Used(j))continue;
                    var e=BreezeTrial.Edges[j];
                    var a=(Vector3)BreezeTrial.Stars[e.x]-Z*.366f;
                    var b=(Vector3)BreezeTrial.Stars[e.y]-Z*.366f;
                    v.Beam(a,b,Y*(.047f*Sin(t+j)),Sky,Ice,.792f,.044f,j*.63f);
                    float s=Repeat(.62f*t+j*.71f,1);
                    pen.Mark(Vector3.Lerp(a,b,s),.102f,Milk,Sin(PI*s),Ink.Star,j);
                }
                mark=outline.tr.localPosition;
                if(game.LastCue==BreezeTrial.Cue.Spark || game.Done){
                    v.Ring(mark,.157f+.389f*(1-pulse),0,Tau,.053f,Gold,pulse);
                    Scatter(mark,pulse,.548f,Ice,12);
                }
                break;
            case 6:
                for(int i=0;i<2;i++){
                    var c=i==1?Sky:Gold;
                    var q=pieces[i].tr.localPosition;
                    v.Dot(q+Z*.086f,.61f,c,.32f+.24f*pulse);
                    var at=(Vector3)Tile(i==0?15:12,i==1)-Z*.161f;
                    v.Dot(at,.42f,c,.24f+.068f*Sin(t*4));
                    float phase=Repeat(t*.64f+i*.5f,1);
                    v.Ring(at,.173f+phase*.269f,0,Tau,.034f,c,.51f*Sin(PI*phase));
                    var offset=(Vector3)Tile(i==0?game.Left:game.Right,i==1)-Z*.26f;
                    var motion=q-offset;
                    if(motion.sqrMagnitude>.012f && motion.sqrMagnitude<1.02f){
                        var tail=q+motion*1.376f;
                        v.Beam(tail,q,Y*.071f,c,Milk,.861f,.071f,i*.724f);
                        for(int j=0;j<4;j++)
                            pen.Mark(Vector3.Lerp(q,tail,(j+1)*.2f),.068f,c,.783f,Ink.Spark,.3f*j);
                    }
                    if(game.Miss>0)v.Ring(q,.234f+.129f*(1-game.Miss),0,Tau,.044f,Red,game.Miss);
                    if(game.Done)Scatter(at,pulse,.67f,c,21);
                }
                break;
        }
        if(game.Done && game.Island!=0 && game.Island!=6 && game.Island!=4 && pulse>0)
            Scatter(mark-Z*.107f,pulse,.97f,Milk,26);
        if(game.PointAt>=0){
            var q=pieces[game.PointAt].tr.localPosition-Z*.322f;
            float r=game.Island==1?.41f:.27f;
            v.Dot(q,.74f,Gold,.61f);
            for(int i=0;i<3;i++){
                float a=t*2+i*Tau/3;
                v.Ring(q,r,a,1.44f,.034f,Gold,.95f,12);
                pen.Mark(q+Ray(a+1.44f)*r,.091f,Milk,.97f,Ink.Star,a);
            }
        }
        v.Draw();
    }
}
