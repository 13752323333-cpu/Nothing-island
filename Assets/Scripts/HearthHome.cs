using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class DewCraft {
    internal Transform FurnishingAt(int plot)=>furnishings[plot];
    void HangSwing(Transform frame){
        const float pivot=2.64f;
        Make("秋千 · 双绳与座板",frame,m=>{
            for(int i=-1;i<=1;i+=2)
                m.Tube(X*(i*.54f),V(i*.54f,.58f-pivot,0),.023f,.028f,Pale);
            m.Box(Y*(.55f-pivot),V(1.33f,.1f,.48f),Tile);
        },Y*pivot,true);
    }
}
internal sealed partial class ShoreKin {
    internal Transform Recovered=>HasVisit(Island)?returned[Island]:null;
}
internal sealed partial class HearthMap {
    readonly House[] plots=new House[DewLedger.Plots];
    House treeHome,returned;
    internal void Home(DewCraft craft,DewLedger ledger){
        if(treeHome==null){
            treeHome=Add("树冠小屋",craft.terrace,11);
            treeHome.Door(V(0,0,.12f),V(0,0,2.58f),"走进小屋");
            // Reserve the window recess between the player's two rear plots.
            craft.Piece(7,craft.terrace,V(0,0,5.16f));
            treeHome.Place(Use.Read,"读窗下的书",V(0,0,4.01f),V(-.29f,1.13f,5.16f),1.55f,35);
        }
        for(int i=0;i<plots.Length;i++){
            var t=craft.FurnishingAt(i);
            if(plots[i]!=null){
                var old=plots[i];
                if(t && t==old.origin && old.center==t.position && old.heading==t.rotation)continue;
                houses.Remove(old);
                plots[i]=null;
            }
            int type=ledger.garden[i];
            if(!t || type!=2 && type!=3 && type!=7 && type!=8 && type!=9)continue;
            var h=plots[i]=Add(DewLedger.Furniture[type],t,4.2f);
            switch(type){
                case 2:h.Place(Use.Play,"试奏竹管",-Z*1.28f,Y*1.2f,1.62f);break;
                case 3:h.Bench(Y*.707f,-Z,0,35,"靠进藤椅");break;
                case 7:h.Place(Use.Read,"翻开桌上的书",-Z*1.09f,Y,1.58f,35);break;
                case 8:
                    var s=h.Bench(Y*.593f,-Z,0,-1,"坐上秋千");
                    if(t.childCount>0)s.swing=t.GetChild(0);
                    break;
                case 9:
                    var glass=h.Place(Use.Look,"架起望远镜",-Z*1.15f,Y*1.41f,1.61f);
                    glass.front=h.origin.TransformDirection(V(.29f,0,.879f).normalized);
                    break;
            }
        }
    }
    internal Spot SeatAt(int i)=>plots[i]?.items[0];
    internal void Keepsake(ShoreKin kin){
        var t=kin?.Recovered;
        if(returned!=null && returned.origin==t && t)return;
        if(returned!=null){houses.Remove(returned);returned=null;}
        if(!t)return;
        switch(kin.Island){
            case 1:returned=Add("窗前的信",t,5);
                returned.Place(Use.Read,"读椅面上的信",-Z*1.11f,Y*.77f,1.71f,6);break;
            case 2:returned=Add("团圆饭桌",t,5);
                returned.Place(Use.Tea,"斟茶入席",-Z*1.36f,Y,1.72f);break;
            case 5:returned=Add("鸟栖枝",t,5);
                returned.Place(Use.Birds,"添几粒谷子",-Z*1.35f,Y*1.13f,1.8f);break;
            case 6:returned=Add("竹帘",t,5);
                returned.Place(Use.Weave,"添一道新纹",-Z*1.29f,Y*1.37f,1.61f);break;
        }
    }
}

public sealed partial class IslandGame {
    float swingAngle,swingVelocity;
    void PumpSwing(float dt,float push){
        var s=houseSpot;
        // Pendulum with a 2.09 m suspension. Drive only while seated.
        if(houseStep==VisitStep.Stand){
            swingAngle=MoveTowards(swingAngle,0,dt*1.87f);
            swingVelocity=0;
        }else{
            float a=-4.695f*Sin(swingAngle)-.22f*swingVelocity+push*.93f;
            swingVelocity+=a*dt;
            swingAngle+=swingVelocity*dt;
            if(Abs(swingAngle)>.432f){swingAngle=Sign(swingAngle)*.432f;swingVelocity*=-.29f;}
        }
        s.swing.localRotation=Quaternion.Euler(swingAngle*Rad2Deg,0,0);
        s.mark=s.swing.TransformPoint(Vector3.down*2.037f);
    }
}
