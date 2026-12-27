using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Add only the working parts. The original walls, stairs and deck collisions
// remain in place. Each rung, foot target and landing comes from one survey.
internal sealed partial class HearthMap {
    readonly Transform joinery=new GameObject("檐下 · 木作").transform;
    static readonly Color Beam=C(0x794832),Board=C(0xb37447),Cord=C(0xefca8b),Brass=C(0xe9ac54),Ink=C(0x304c47);
    internal sealed class Ladder {
        internal Vector3 foot,lip,landing,inward;
        internal int steps;
        internal float Height=>lip.y-foot.y;
        internal float Rise=>Height/steps;
    }

    Transform Build(ForestMesh m,string name,Vector3 origin,Quaternion angle,bool solid=true){
        var t=m.Place(name,wood,origin,solid);
        t.SetParent(joinery,false);
        t.rotation=angle;
        return t;
    }
    // The deep porch has room for a pair of paper screens to run along
    // the *outside* wall. No panel sweeps through a person in the room.
    const float TrackZ=-2.235f;
    static Vector3 Runner(int side,float open)=>V(side*(1.012f+1.037f*SmoothStep(0,1,open)),0,TrackZ);
    void MakeDoors(House h,int id){
        h.doors=new Transform[2];
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            var m=new ForestMesh(653+id);
            Vector3 u=-X*side;
            var panel=id==1?C(0x995633):id==4?C(0x78402b):Ink;
            for(int k=0;k<6;k++){
                var board=u*(.09f+k*.167f);
                m.Box(board+Y*.72f,V(.165f,1.37f,.073f),panel*m.Range(.91f,1.11f));
                m.Box(board+Y*2.61f,V(.165f,.315f,.073f),panel);
            }
            for(int j=0;j<2;j++){
                m.Box(u*(.049f+.896f*j)+Y*1.395f,V(.093f,2.75f,.117f),Beam);
                m.Box(u*.50f+Y*(1.41f+j*1.03f),V(.98f,.106f,.108f),Board);
                m.Box(u*.50f+Y*(.183f+j*1.011f),V(.91f,.071f,.103f),Board);
                m.Box(u*.854f-Z*.091f+Y*(1.13f+.047f*j),V(.081f,.18f,.034f),Brass,7);
                m.Hoop(u*.855f+Z*(j==0?-.131f:.131f)+Y*1.13f,X,Y,.079f,.017f,Brass,7,13);
            }
            m.Box(u*.5f+Y*1.922f,V(.861f,.989f,.048f),C(0xf2b66e),10);
            for(int k=0;k<3;k++){
                m.Box(u*(.28f+.224f*k)+Y*1.92f,V(.029f,1,.081f),Beam);
                m.Box(u*.5f+Y*(1.64f+k*.28f),V(.88f,.027f,.081f),Beam);
            }
            bool sliding=h.shelter<0;
            var mount=sliding?Runner(side,0):V(side*1.012f,0,-1.925f);
            var leaf=h.doors[i]=Build(m,sliding?"移门 · 纸窗":"双扇花窗",h.At(mount),h.origin.rotation,false);
            if(sliding){
                leaf.gameObject.layer=IslandContact.MovingLayer;
                var frame=leaf.gameObject.AddComponent<BoxCollider>();
                frame.center=u*.5f+Y*1.396f;frame.size=V(.998f,2.75f,.127f);
            }
        }
    }
    // These doors open before a running traveller reaches the sill, even
    // when the player simply walks through or their companion is coming out.
    internal void Doors(Vector3 player,Vector3? friend,float dt,IslandSound sound,IslandFolk villagers=null){
        bool moved=false;
        for(int i=0;i<6+addresses.Length;i++){
            var h=i<6?houses[i]:addresses[i-6];
            if(h?.doors==null)continue;
            float distance=DoorRange(h,player);
            if(friend.HasValue)distance=Min(distance,DoorRange(h,friend.Value));
            if(i>=6 && villagers!=null && villagers.Index==i-6){
                if(villagers.Passing)distance=Min(distance,DoorRange(h,villagers.Actor.Foot));
                if(villagers.Guest!=null && villagers.GuestPassing)distance=Min(distance,DoorRange(h,villagers.Guest.Foot));
            }
            float target=distance<(h.swing>0?3.52f:2.94f)?1:0;
            float a=h.swing;
            h.swing=MoveTowards(a,target,dt*(target==1?3.43f:1.71f));
            if(distance<1.13f)h.swing=1;
            if(a==h.swing)continue;
            if(a==0 || a==1)sound?.Play(IslandSound.Fx.Axle,h.doors[0].position+Y,.145f,11,.84f,a==0?1.19f:.9f);
            if(h.shelter<0){
                for(int j=0;j<2;j++)h.doors[j].position=h.At(Runner(j==0?-1:1,h.swing));
                moved=true;
                continue;
            }
            var turn=SmoothStep(0,99,h.swing);
            for(int j=0;j<2;j++)h.doors[j].rotation=h.origin.rotation*Quaternion.Euler(0,j==0?-turn:turn,0);
        }
        if(moved)Physics.SyncTransforms();
    }
    static float DoorRange(House h,Vector3 p){
        if((p-h.center).sqrMagnitude>64)return 100;
        var q=h.origin.InverseTransformPoint(p);
        if(h.shelter<0)return Abs(q.x)>2.84f || q.y>2.93f || q.y< -2.46f?100:Abs(q.z-TrackZ);
        return Abs(q.x)>1.85f || Abs(q.y) > 2.85f?100:Abs(q.z+1.925f);
    }
    void Tower(House h){
        var m=new ForestMesh(2934);
        // Carry the lower landing past the edge of the ground floor.
        m.Box(V(-3.515f,.171f,0),V(.969f,.2f,2.56f),Beam);
        for(int j=0;j<6;j++)m.Box(V(-3.56f,.27f,.41f*(j-2.5f)),V(.916f,.035f,.387f),Board,0,false);
        for(int j=-1;j<=1;j+=2)m.Tube(V(-3.81f,-2.27f,j*1.07f),V(-3.81f,.19f,j*1.07f),.114f,.107f,Beam,8);
        Build(m,"望台 · 梯脚",h.center,h.origin.rotation);
        Rungs(h,h.At(V(-2.532f,3.919f,0)),h.origin.right,h.At(V(0,.271f,0)).y);
        Rungs(h,h.At(V(2.532f,7.6f,0)),-h.origin.right,h.At(V(0,3.919f,0)).y);
    }
    void Loft(House h,Vector3 center,Vector3 outside,int design){
        var m=new ForestMesh(4915+design);
        var q=h.At(center);
        var forward=h.origin.TransformDirection(-outside);
        var rot=Quaternion.LookRotation(forward);
        float half=h.shelter>=0?1.35f:1.07f;
        var deck=V(half*2,.19f,2.11f);
        m.Box(-Y*.115f,deck,Beam);
        var accent=design%3==0?Ink:design%3==1?C(0xa54a35):C(0x3b596b);
        for(int j=-3;j<=3;j++){
            var r=Z*(.301f*j);
            m.Box(r-Y*.022f,V(half*2+.047f,.043f,.291f),Board*m.Range(.94f,1.13f),0,false);
            for(int s=-1;s<=1;s+=2)m.Oval(r+X*(s*(half-.213f)),V(.03f,.016f,.03f),Brass,7,5,3);
        }
        for(int s=-1;s<=1;s+=2){
            var end=X*s*(half-.073f);
            for(int k=-1;k<=1;k+=2){
                var post=end+Z*(k*.966f);
                var low=post+Y*(h.center.y-q.y-2.14f);
                m.Tube(low,post+Y*.958f,.107f,.076f,Beam,8);
                m.Tube(post-Y*1.02f,post-X*s*.815f-Y*.142f,.081f,.065f,Board,7,0,false);
                m.Tube(post+Y*.922f,post+Y*.989f,.128f,.13f,Brass,8,7,false);
                m.Tube(post+Y*.986f,post+Y*1.026f,.142f,.075f,accent,8,0,false);
                if(k==1 || h.shelter>=0)continue;
                m.Oval(post+Y*1.16f,V(.114f,.181f,.114f),C(0xffb362),3);
                m.Oval(post+Y*1.32f,V(.154f,.06f,.154f),Ink,7);
            }
            m.Box(end+Y*.89f,V(.103f,.116f,2.06f),accent);
            m.Box(end+Y*.411f,V(.051f,.057f,1.96f),Board,0,false);
            for(int j=-1;j<=1;j++)m.Box(end+Y*.472f+Z*.46f*j,V(.048f,.89f,.048f),Board,0,false);
            if(h.shelter>=0)m.Box(X*(-1.14f)+Y*(-.28f)+Z*.74f*s,V(1.68f,.19f,.18f),Beam);
            else m.Box(Z*1.009f+X*.52f*s-Y*.302f,V(.157f,.195f,1.51f),Beam,0,false);
        }
        m.Box(Y*.88f+Z*.973f,V(2*half,.097f,.095f),accent);
        m.Box(Y*.41f+Z*.973f,V(2*half,.071f,.053f),Board,0,false);
        Build(m,h.name+" · 眺台",q,rot);
        var rail=q-forward*1.158f;
        var sample=rail-forward*.49f;
        sample.y=h.center.y;
        float ground=IslandContact.Surface(sample,1.56f);
        if(ground<sample.y-3 || ground>q.y-2)ground=sample.y;
        Rungs(h,rail,forward,ground);
        if(h.shelter>=0){
            h.Place(Use.Look,"眺望群岛",center,center+X*1.09f+Y,1.39f);
            h.Bench(center+Z*.51f,-Z,0,design,"坐看云海").at=q+forward*.24f;
        }
    }
    void Rungs(House h,Vector3 rail,Vector3 inward,float ground){
        var line=rail-inward*.516f;
        var l=new Ladder{foot=new Vector3(line.x,ground,line.z),lip=line,landing=rail+inward*.911f,inward=inward};
        l.steps=Clamp(RoundToInt(l.Height/.33f),5,26);
        var m=new ForestMesh(375+l.steps);
        for(int j=-1;j<=1;j+=2){
            var post=X*.39f*j;
            m.Tube(post-Y*l.Height,post,.06f,.056f,Beam,9,8,false);
            var head=post+X*.229f*j+Y*.47f;
            m.Tube(post,head,.061f,.047f,Beam,9,8,false);
            m.Tube(head,head+Y*.41f,.047f,.051f,Board,8,8,false);
            m.Oval(head+Y*.417f,Vector3.one*.075f,Brass,7);
            for(int k=0;k<=l.steps;k++){
                var tie=post-Y*(k*l.Rise);
                m.Tube(tie-Y*.028f,tie+Y*.028f,.068f,.068f,Cord,8,9,false);
                if(k%4==0)m.Tube(tie,tie+Z*.25f,.052f,.05f,Ink,6,0,false);
            }
        }
        for(int k=0;k<l.steps;k++)m.Box(-Y*(k*l.Rise),V(.84f,.072f,.118f),k%3==0?Cord:Board,9,false);
        Build(m,h.name+" · 系绳木梯",rail,Quaternion.LookRotation(inward),false);
        Spot End(Use use,Vector3 at,Vector3 mark,string label){
            var s=h.Place(use,label,Vector3.zero,Vector3.zero,1.65f);
            s.at=at;s.mark=mark;s.front=inward;s.ladder=l;
            return s;
        }
        End(Use.Up,l.foot,l.foot+inward*.49f+Y*1.47f,"爬上木梯");
        End(Use.Down,l.landing,rail+Y*.34f,"沿梯爬下");
    }
    public void Dispose()=>IslandResources.FreeMeshes(joinery,true);
}
