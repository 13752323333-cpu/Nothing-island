using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class BreezeStage {
    readonly Radiance radiance;
    void Illuminate(float t){
        var v=radiance;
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
                v.Dot(q,radius*(.073f+.037f*Sin(i*6.91f)),tint,progress*(.49f+.391f*Sin(PI*u)),1);
            }
        }
        switch(game.Island){
            case 0:
                if(!game.Done){
                    var hoop=pieces[game.Gate].tr;
                    for(int i=0;i<32;i++){
                        float turn=t+i*Tau/32;
                        float r=2.08f+.145f*Sin(6*t+i*3.14f);
                        var glow=hoop.TransformPoint(Ray(turn)*r-Z*.144f);
                        v.Dot(glow,.585f,i%2==0?Gold:Ice,.19f+.141f*Sin(4*t+i));
                        if(i%4==0)v.Dot(glow,.276f,Milk,.89f,1);
                    }
                }
                if(!game.Assisted && game.Score>0 && pulse>0)
                    Scatter(game.Gates[game.Score-1],pulse,2.41f,Milk,32);
                break;
            case 1:
                int n=Min(game.Score,3);
                mark=(Vector3)game.EndLight-Z*.222f;
                v.Dot(mark,.51f,Milk,.62f);
                v.Dot(mark,.214f,Milk,1,1);
                for(int i=0;i<=n;i++)
                    v.Dot((Vector3)BreezeTrial.MirrorAt(i)-Z*.32f,.684f,Ice,.22f);
                v.Dot((Vector3)BreezeTrial.StartLight-Z*.23f,.63f,Gold,.62f);
                break;
            case 2:
                var hull=token.tr.localPosition;
                var below=P(hull.x,waterline+.037f,.247f);
                v.Dot(below,1.17f,Dark,.59f,2);
                v.Dot(P(-3.31f,waterline+.035f,.28f),1.02f,Dark,.74f,2);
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
                    if(game.ThrowAge>0)for(int j=1;j<=8;j++){
                        float u=(game.ThrowAge-j*.014f)/BreezeTrial.FlightTime;
                        if(u>=0)v.Dot((Vector3)game.Ember(u)-Z*.47f,.152f-j*.012f,Gold,.91f-j*.09f);
                    }
                }
                if(pulse>0 && game.LastCue==BreezeTrial.Cue.Spark)
                    Scatter(mark,pulse,.731f,Gold,20);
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
                if(game.Gust>1.04f)for(int i=0;i<24;i++){
                    float u=(1.61f-game.Gust)/.57f;
                    var at=mark+Ray(10*u+i*Tau/24)*(.29f+u*1.37f)+Y*(.31f+.47f*u);
                    v.Dot(at,.131f,Ice,1-u*u,1);
                }
                if(game.Done || game.Streak>0 && game.Gust<1.21f)
                    v.Dot(mark+Y*.138f,.65f,Gold,.48f*pulse);
                break;
            case 4:
                for(int i=0;i<3;i++){
                    float on=game.Done?1:game.Lit==i?pulse:0;
                    mark=pieces[i].tr.localPosition;
                    v.Dot(mark+Z*.11f,1.51f,i==0?Pink:i==1?Sky:Gold,.129f+.54f*on);
                    v.Dot(mark-Z*.66f,.875f,Milk,.51f*on);
                    if(on>0)Scatter(mark-Z*.57f,pulse,.96f,i==1?Ice:Gold,14);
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
                    var q=Vector2.Lerp(BreezeTrial.Stars[e.x],BreezeTrial.Stars[e.y],Repeat(.62f*t+j*.71f,1));
                    v.Dot((Vector3)q-Z*.346f,.164f,Ice,1,1);
                }
                mark=outline.tr.localPosition;
                break;
            case 6:
                for(int i=0;i<2;i++){
                    var c=i==1?Sky:Gold;
                    var q=pieces[i].tr.localPosition;
                    v.Dot(q+Z*.086f,.61f,c,.32f+.24f*pulse);
                    var at=(Vector3)Tile(i==0?15:12,i==1)-Z*.161f;
                    v.Dot(at,.42f,c,.24f+.068f*Sin(t*4));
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
            for(int i=0;i<9;i++)
                v.Dot(q+Ray(3*t+i*Tau/9)*r,.123f,Milk,.97f,1);
        }
        v.Draw(t);
    }
}
