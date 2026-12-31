using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    public void RainDrop(Vector3 center,Vector3 size,Color tint,int kind){
        int begin=p.Count;
        Oval(center,size,tint,kind,5,3);
        for(int i=begin;i<p.Count;i++){
            uv[i]=new Vector2(kind,center.x);
            grain[i]=new Vector2(center.y,center.z);
        }
    }
}

// BellStep constrains feet to the deck and moving plate during the story.
// The dais retracts once free flight replaces the story encounter.
internal sealed partial class RainBell : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Verdigris=IslandPigments.Enamel,Brass=IslandPigments.Gilt,Ink=IslandPigments.Ink,Silk=IslandPigments.Braid;
    const float Tau=2*PI;
    readonly Transform tower,clapper,knot,veil,second,chasing,shafts;
    readonly Material metal,water,spray;
    RainWindow window;
    float time,glow,throb,laneClock;
    internal RainBell(){
        var shader=Resources.Load<Shader>("RainKeeper");
        metal=new Material(shader);
        water=new Material(shader);
        var body=new ForestMesh(600);
        var bell=new ForestMesh(205,ForestMesh.Detail.Close);
        var rope=new ForestMesh(22);
        var drops=new ForestMesh(105);
        var sky=new ForestMesh(79);
        var twin=new ForestMesh(80);
        var filigree=new ForestMesh(71);
        var streams=new ForestMesh(161);
        Cast(body,filigree,sky,streams);
        Tie(rope,bell,twin);
        for(int j=0;j<96;j++){
            var d=Rad(Tau*j*.618f);
            var p=d*drops.Range(1.52f,4.8f)+Y*drops.Range(.04f,7);
            drops.RainDrop(p,new Vector3(.032f,.17f,.032f)*drops.Range(.54f,1.42f),Ink,12);
        }
        for(int k=0;k<7;k++){
            Vector3 Trace(float t)=>Rad(k*Tau/7+t*2.1f)*(2.24f+t*1.38f)+Y*(t*5.7f-1.2f);
            for(int i=0;i<17;i++){
                float a=i/17f,b=(i+1)/17f;
                var p=Trace(a);var q=Trace(b);
                drops.Quad(p,q,q+Y*(.26f*Sin(PI*b)),p+Y*(.26f*Sin(PI*a)),Ink,13);
            }
        }
        body.SolidSkin(0,ForestMesh.Skin.Structure,.073f);
        tower=body.Place("落泉 · 雨钟",metal,Vector3.zero);
        tower.gameObject.layer=IslandContact.MovingLayer;
        Transform Child(ForestMesh m,string title){
            var t=m.Place(title,metal,Vector3.zero,false);
            t.SetParent(tower,false);
            return t;
        }
        chasing=Child(filigree,"铃兰 · 卷草錾纹");
        spray=new Material(Resources.Load<Shader>("RainThreads"));
        shafts=streams.Place("七海垂泉",spray,Vector3.zero,false);
        shafts.SetParent(tower,false);
        shafts.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        knot=Child(rope,"左手结");
        clapper=Child(bell,"第三声");
        second=Child(twin,"第二滴雨");
        Child(sky,"逆雨");
        MakeDais();
        Rig(rope);
        veil=drops.Place("没说完的话",water,Vector3.zero,false);
        foreach(var mesh in tower.GetComponentsInChildren<MeshFilter>()){
            var b=mesh.sharedMesh.bounds;b.Expand(mesh.transform==shafts?22:6);mesh.sharedMesh.bounds=b;
        }
        var rain=veil.GetComponent<MeshFilter>().sharedMesh;
        var bounds=rain.bounds;bounds.Expand(5);rain.bounds=bounds;
        tower.gameObject.SetActive(false);veil.gameObject.SetActive(false);
    }
    internal static int Pigment(int i)=>IslandPigments.Blossom(i);
    static void Show(Transform t,bool value){if(t.gameObject.activeSelf!=value)t.gameObject.SetActive(value);}
    // The first spring is crossed by the living root. Keep the seven curls
    // on the water on both sides of it, below even the low end of the deck.
    // The two visitors see the same surface even if only one is on the bridge.
    internal static Vector3 VeilScale(bool dive,int island,Vector3 center,Vector3 p,Vector3? partner){
        if(dive)return Vector3.one;
        if(island!=0 || Place.Deck(center.x,center.z)<=center.y)return Vector3.one*.67f;
        float distance=(p-center).sqrMagnitude;
        if(partner.HasValue)distance=Min(distance,(partner.Value-center).sqrMagnitude);
        float height=SmoothStep(.073f,.117f,InverseLerp(4,12,Sqrt(distance)));
        return new Vector3(.67f,height,1.38f);
    }
    public void Pulse()=>throb=1;
    public void Release()=>glow=1;
    public void Step(Vector3 p,DeepSea sea,int island,Vector3 pool,RainStory story,RainRitual act,float dt,Vector3 door=default,bool study=false,Vector3? partner=null){
        time+=dt;glow=Max(0,glow-dt*.24f);throb=Max(0,throb-dt*.58f);
        bool high=p.y>105;
        Show(tower,high);
        if(high){
            tower.position=RainRitual.Bell(act.Performing && RainFinale.Overhead(act.PageAge)?Vector3.zero:p);
            Show(chasing,(p-tower.position).sqrMagnitude<82*82 && !(act.Performing && RainFinale.Overhead(act.PageAge)));
            PositionDais(p,story.Awake && !story.Healed && chasing.gameObject.activeSelf);
            float size=1-SmoothStep(0,1,act.RainTime*.52f);
            Show(second,story.Ending==2);
            float t=act.PageAge;
            float down=act.Performing?RainFinale.Release(t):story.Healed?1:0;
            float drift=act.Performing?1-RainFinale.Ease(t,0,.48f)-down:1-2*down;
            laneClock+=dt*drift;
            // Rotate about the suspension bolt inside the vault.
            float swing=Sin(time*3.3f)*(throb*15+(story.Healed?4:0));
            if(act.Performing){
                float since=Max(0,t-RainFinale.Bronze);
                swing=Sin(since*3.63f+PI*.5f)*34*Exp(-since*.43f)*RainFinale.Ease(t,.91f,RainFinale.Bronze);
            }
            DrawRope(p,partner,dt,size,swing);
            metal.SetFloat("_RainTime",time);metal.SetFloat("_RainMask",story.Mask);
            metal.SetFloat("_Down",down);metal.SetFloat("_Strike",throb);
            metal.SetFloat("_LaneClock",laneClock);
            float wave=act.Performing?Max(0,t-RainFinale.Bronze):0;
            metal.SetFloat("_BellWave",wave);
            Show(shafts,chasing.gameObject.activeSelf);
            spray.SetFloat("_BellWave",wave);
            spray.SetFloat("_LaneClock",laneClock);
            spray.SetFloat("_RainTime",time);
            spray.SetFloat("_Strike",throb);
            spray.SetFloat("_RainMask",story.Mask);
            spray.SetVector("_Hammer",clapper.TransformPoint(Y*.25f)-tower.position);
        }
        bool dive=sea.Active;
        bool wet=!high && (dive || (island>=0 && (p-pool).sqrMagnitude<42*42));
        bool pane=wet && !dive && story.Free(island) && (p-pool).sqrMagnitude<32*32;
        bool recall=high && act.WindowAtBell;
        if((pane || recall || act.WindowAtHome) && window==null)window=new RainWindow();
        if(recall)window.Recall(story.Windows.Last,p,act.PageAge,dt);
        else if(act.WindowAtHome)window.Home(story.Windows.Last,door,act.PageAge,dt);
        else if(pane)window.Show(island,pool,p,act,dt,partner);
        else window?.Hide();
        Show(veil,wet && !act.AtWindow && !study);
        if(!wet)return;
        int id=dive?sea.Isle:island;
        bool clear=story.Free(id);
        var center=dive?sea.Encounter:pool;
        veil.position=center;
        veil.localScale=VeilScale(dive,island,center,p,partner);
        water.SetVector("_Visitor",new Vector4(p.x,p.y+1.24f,p.z,1));
        water.SetVector("_VisitorB",partner.HasValue?(Vector4)(partner.Value+Y*1.24f):Vector4.zero);
        water.SetFloat("_Paired",partner.HasValue?1:0);
        water.SetFloat("_Near",dive?SmoothStep(0,1,InverseLerp(14,5,(p-center).magnitude)):0);
        water.SetFloat("_RainTime",time);water.SetFloat("_Down",clear?1:0);
        water.SetColor("_Dew",C(Pigment(id)));water.SetFloat("_Strike",glow);
        if(dive)sea.WaterMaterial.SetVector("_RainScar",new Vector4(center.x,center.y,center.z,study?0:clear?1+glow:-1));
    }
    public void Dispose(){
        IslandResources.FreeMeshes(tower,true);
        IslandResources.FreeMeshes(veil);
        window?.Dispose();
        IslandResources.Free(metal);IslandResources.Free(water);IslandResources.Free(spray);
    }
}
