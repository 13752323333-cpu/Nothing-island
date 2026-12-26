using UnityEngine;
using static UnityEngine.Mathf;

// Keep one simulation for the travelling puzzles and the real water sets.
// The forest, ferry and blossom pool all use world-space geometry.
internal sealed partial class BreezeStage : System.IDisposable {
    readonly BreezeTrial game;
    readonly GameObject root=new GameObject("七岛 · 风的戏匣");
    readonly Material mat=new Material(Resources.Load<Shader>("BreezeStage"));
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    readonly Part[] pieces=new Part[12],beams=new Part[12],lights=new Part[24];
    readonly System.Collections.Generic.List<Mesh> meshes=new System.Collections.Generic.List<Mesh>();
    Part focus,token,outline;
    Vector3 lookout;
    public bool Scenic=>game.Island>=2 && game.Island<=5;
    float lastTime;
    readonly float[] angles=new float[4];

    sealed class Part {
        public Transform tr;
        public Renderer renderer;
        public float last=1;
        public void Put(Vector2 p,float angle=0,float size=1,float front=.18f){
            tr.localPosition=P(p.x,p.y,front);
            tr.localRotation=Quaternion.Euler(0,0,angle);
            tr.localScale=Vector3.one*Max(.001f,size);
        }
        public void Visible(bool value){if(tr.gameObject.activeSelf!=value)tr.gameObject.SetActive(value);}
        public void Stretch(Vector2 a,Vector2 b,float width,float front=.095f){
            var dir=b-a;
            tr.localPosition=P(a.x,a.y,front);
            tr.localRotation=Quaternion.Euler(0,0,Atan2(dir.y,dir.x)*Rad2Deg);
            tr.localScale=new Vector3(Max(.0001f,dir.magnitude),width,1);
        }
    }
    static readonly int LightID=Shader.PropertyToID("_Light");
    void Light(Part p,float v){
        if(Abs(p.last-v)<.002f)return;
        p.last=v;block.SetFloat(LightID,v);p.renderer.SetPropertyBlock(block);
    }
    Part Make(string label,System.Action<ForestMesh> build){
        var mesh=new ForestMesh(192+meshes.Count);
        build(mesh);
        var tr=mesh.Place(label,mat,Vector3.zero,false);
        meshes.Add(tr.GetComponent<MeshFilter>().sharedMesh);
        return Bind(tr);
    }
    Part Bind(Transform tr){
        tr.SetParent(root.transform,false);
        var r=tr.GetComponent<MeshRenderer>();
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;
        return new Part{tr=tr,renderer=r};
    }
    Part Copy(Part p)=>Bind(Object.Instantiate(p.tr));
    void Group(Part[] set,int n,string label,System.Action<ForestMesh> build){
        set[0]=Make(label,build);
        for(int i=1;i<n;i++)set[i]=Copy(set[0]);
    }
    public BreezeStage(BreezeTrial game,Meadow world){
        this.game=game;
        root.name=game.Title;
        mat.SetFloat("_Dialect",game.Island);
        radiance=new Radiance(root.transform);
        if(game.ForestRun){
            Group(pieces,4,"风环",Wreath);
            for(int i=0;i<4;i++)pieces[i].tr.position=game.Gates[i];
            return;
        }
        if(WaterSet)SetWater(world);
        else if(Scenic)lookout=world.stories.spots[game.Island];
        else Make("漆木嵌金",m=>Casing(m,game.Island));
        switch(game.Island){
            case 1:
                for(int i=0;i<4;i++){
                    bool linked=BreezeTrial.Coupled(i);
                    pieces[i]=i<2?Make(linked?"咬合的金镜":"独转的青镜",m=>Disc(m,linked)):Copy(pieces[i-2]);
                    angles[i]=game.Slash(i)?45:-45;
                }
                Group(beams,5,"一缕光",m=>Beam(m,Ice,6));
                token=Make("未拆的信",Envelope);
                token.Put(BreezeTrial.Letter);
                Make("晨星",m=>StarCarving(m,Gold)).Put(BreezeTrial.StartLight,0,1.36f);
                focus=Make("取镜",Halo);
                break;
            case 2:
                Make("荷塘渡头",Pier).Put(new Vector2(-3.28f,-.775f));
                token=Make("篷船",Boat);
                outline=Make("船桨",Paddle);
                wake=Make("船头涟漪",Ripple);
                Group(lights,3,"纸灯",Lantern);
                lights[3]=Make("火星",m=>Glow(m,Gold));
                for(int i=4;i<20;i++)lights[i]=Copy(lights[3]);
                focus=Make("火种",m=>Glow(m,Pink));
                target=Make("落点",Halo);
                break;
            case 3:
                Make("照水樱枝",Blossoms);
                token=Make("花篓",Basket);
                helper=Make("捧花的兔子",Courier);
                wake=Make("涟漪",Ripple);
                for(int i=0;i<BreezeTrial.Petals;i++)pieces[i]=i<2?Make("落英",m=>Flower(m,false)):
                    game.Ink(i)?Make("墨团",m=>Flower(m,true)):Copy(pieces[0]);
                focus=Make("阵风",Halo);
                Group(lights,5,"花瓣",m=>Flower(m,false));
                break;
            case 4:
                Make("风声亭",Arch);
                for(int i=0;i<3;i++)pieces[i]=Make("回声",m=>Chime(m,i));
                Group(lights,4,"听过的声音",m=>Glow(m,Milk));
                focus=Make("余韵",Halo);
                break;
            case 5:
                for(int i=0;i<8;i++){
                    pieces[i]=Make("星",m=>StarCarving(m,i==5?Pink:Ice));
                    pieces[i].Put(BreezeTrial.Stars[i],0,1,.372f);
                }
                Group(beams,BreezeTrial.Edges.Length,"鲸歌",m=>Beam(m,Ice,6));
                token=Make("星纹鲸",m=>m.SongWhale());
                Make("镜渊星群",Fireflies);
                focus=Make("下一颗星",Halo);
                outline=Make("手上的线",m=>Glow(m,Gold));
                break;
            case 6:
                Make("两扇门",Maze);
                pieces[0]=Make("灯",m=>Traveller(m,Gold,false));
                pieces[1]=Make("风",m=>Traveller(m,Sky,true));
                pieces[0].Put(Tile(0,false));pieces[1].Put(Tile(3,true));
                break;
        }
    }
    public float Frame(float aspect,ref Vector3 eye,ref Vector3 focus){
        if(WaterSet)return OverWater(aspect,ref eye,ref focus);
        float t=game.Age+game.FinishAge;
        if(game.Island==5){
            eye=lookout+P(0,2.47f,6.1f);
            focus=eye+Quaternion.Euler(-22,92+1.81f*Sin(.31f*t),0)*Z;
            return 56;
        }
        eye=lookout+P(0,2.47f,4.88f);
        focus=eye+Quaternion.Euler(-7+1.32f*Sin(.58f*t),211,0)*Z;
        return 54;
    }

    public bool Cursor(Camera eye,Vector3 screen,out float x){
        var at=root.transform;
        var ray=eye.ScreenPointToRay(screen);
        var plane=new Plane(-at.forward,at.TransformPoint(P(0,0,.19f)));
        x=0;
        if(!plane.Raycast(ray,out float d))return false;
        var local=at.InverseTransformPoint(ray.GetPoint(d));
        x=local.x;
        return Abs(local.x)<4.2f && Abs(local.y)<2.09f;
    }
    public int Pick(Camera eye,Vector3 screen){
        int n=game.Island==1?4:game.Island==4?3:game.Island==5?8:0;
        float radius=game.Island==4?.81f:game.Island==1?.62f:.41f;
        for(int i=0;i<n;i++){
            var tr=pieces[i].tr;
            var q=eye.WorldToScreenPoint(tr.position);
            float r=Vector2.Distance(q,eye.WorldToScreenPoint(tr.position+eye.transform.right*radius*root.transform.localScale.x));
            if(Vector2.Distance(q,screen)<=r)return i;
        }
        return -1;
    }
    public void Show(Camera eye){
        float t=game.Age+game.FinishAge;
        float elapsed=Max(0,t-lastTime);
        lastTime=t;
        mat.SetFloat("_Hour",t);
        if(game.ForestRun){
            for(int i=0;i<4;i++){
                var item=pieces[i];
                item.Visible(i>=game.Score && !game.Assisted);
                if(i<game.Score)continue;
                var dir=eye.transform.position-game.Gates[i];dir.y=0;
                if(dir.sqrMagnitude>.06f)
                    item.tr.rotation=Quaternion.LookRotation(dir,Y)*Quaternion.Euler(0,0,13*t+15*i);
                bool active=i==game.Gate;
                item.tr.localScale=Vector3.one*(active?1+.038f*Sin(3.23f*t):.78f);
                Light(item,active?1.17f+.28f*Sin(t*4):.44f);
            }
            Illuminate(t);
            return;
        }
        if(!WaterSet){
            const float d=.61f;
            float scale=2*d*Tan(eye.fieldOfView*Deg2Rad*.5f)/Max(6.25f,9.64f/Max(.5f,eye.aspect));
            var tr=root.transform;
            tr.SetPositionAndRotation(eye.transform.TransformPoint(new Vector3(0,.147f*scale,d)),eye.transform.rotation);
            tr.localScale=Vector3.one*scale;
        }
        switch(game.Island){
            case 1:
                var from=BreezeTrial.StartLight;
                for(int i=0;i<4;i++){
                    Vector2 to=BreezeTrial.MirrorAt(i);
                    angles[i]=MoveTowards(angles[i],game.Slash(i)?45:-45,elapsed*562);
                    pieces[i].Put(to,angles[i]);
                    Light(pieces[i],i<=game.Score?1:.64f);
                    beams[i].Visible(i<=game.Score);
                    beams[i].Stretch(from,to,.032f);
                    from=to;
                }
                int last=Min(3,game.Score);
                beams[4].Stretch(BreezeTrial.MirrorAt(last),game.EndLight,.032f);
                focus.Put(BreezeTrial.MirrorAt(game.Focus),38*t,1.33f,.297f);
                Light(token,game.Done?1.49f:.83f);
                break;
            case 2:
                Ferry(t);
                break;
            case 3:
                CatchFlowers(t,elapsed);
                break;
            case 4:
                for(int j=0;j<3;j++){
                    float ring=game.Lit==j?game.Pulse:0;
                    var point=new Vector2((j-1)*2.35f,.115f);
                    var clapper=pieces[j];
                    float swing=ring*Sin(25*t)*7+1.32f*Sin(t*1.67f+j);
                    clapper.Put(point,swing);
                    clapper.tr.localPosition+=Y*1.69f-clapper.tr.localRotation*(Y*1.69f);
                    Light(pieces[j],.86f+ring*1.1f);
                    if(game.Lit==j)focus.Put((Vector2)clapper.tr.localPosition,62*t,2.31f-.47f*ring,.313f);
                }
                focus.Visible(game.Lit>=0 && game.Pulse>0);
                for(int j=0;j<4;j++){
                    lights[j].Visible(j<game.Length);
                    lights[j].Put(new Vector2(.37f*(j-(game.Length-1)*.5f),-1.54f),0,.71f);
                    Light(lights[j],j<game.Beat?1.25f:.23f);
                }
                break;
            case 5:
                float rise=SmoothStep(0,1,game.FinishAge*.91f);
                token.tr.localPosition=P(.29f+.23f*rise,.11f+.078f*Sin(t*1.7f)+.36f*rise,-1.22f);
                token.tr.localRotation=Quaternion.Euler(-4+2*Sin(t)-9*rise,90,24);
                token.tr.localScale=new Vector3(.36f,.792f,.89f);
                Light(token,game.Done?1.43f:.74f+.04f*game.Score);
                for(int j=0;j<BreezeTrial.Edges.Length;j++){
                    var e=BreezeTrial.Edges[j];
                    beams[j].Stretch(BreezeTrial.Stars[e.x],BreezeTrial.Stars[e.y],game.Used(j)?.027f:.015f,.32f);
                    Light(beams[j],(game.Used(j)?1.28f:.52f)*(1-rise*.86f));
                }
                for(int j=0;j<8;j++)Light(pieces[j],game.Reach(j) || game.Done?1.29f:j==5?1:.59f);
                outline.Put(BreezeTrial.Stars[game.Star],0,1.46f,.49f);
                focus.Visible(game.Focus>=0);
                if(game.Focus>=0)focus.Put(BreezeTrial.Stars[game.Focus],36*t,.742f,.467f);
                break;
            case 6:
                for(int j=0;j<2;j++){
                    var at=Tile(j==0?game.Left:game.Right,j==1);
                    var current=(Vector2)pieces[j].tr.localPosition;
                    pieces[j].Put(Vector2.Lerp(current,at,1-Exp(-24*elapsed)),
                        game.Miss*9*Sin(36*t),1+.047f*Sin(3*t),.234f);
                }
                break;
        }
        Illuminate(t);
    }
    public void Dispose(){
        if(root)root.SetActive(false);
        radiance.Dispose();
        foreach(var mesh in meshes)IslandResources.Free(mesh);
        IslandResources.Free(root);IslandResources.Free(mat);
    }
}
