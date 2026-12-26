using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    public void RainDrop(Vector3 center,Vector3 size,Color tint,int kind){
        int begin=p.Count;
        Oval(center,size,tint,kind,5,3);
        for(int i=begin;i<p.Count;i++)grain[i]=new Vector2(center.y,0);
    }
}

// The whole installation hangs from the cloud layer. It has no solid shell:
// the player must be able to fly up through the loose loop and out again.
internal sealed class RainBell : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Verdigris=C(0x388483),Brass=C(0xf5ae55),Ink=C(0x28213d),Silk=C(0xdc4637);
    const float Tau=2*PI;
    readonly Transform tower,clapper,knot,veil,second,tether;
    readonly Material metal,water;
    float time,glow,throb,laneClock;
    internal RainBell(){
        var shader=Resources.Load<Shader>("RainKeeper");
        metal=new Material(shader);
        water=new Material(shader);
        var body=new ForestMesh(600);
        var bell=new ForestMesh(205,ForestMesh.Detail.Close);
        var rope=new ForestMesh(22);
        var thread=new ForestMesh(47);
        var drops=new ForestMesh(105);
        var sky=new ForestMesh(79);
        var twin=new ForestMesh(80);
        void Rim(Vector3 p,float radius,float width,Color color,int kind=1,int count=56){
            body.SeaRing(p,X,Z,radius,width,color,kind,count,9);
        }
        // Bell bronze, an outward rolled skirt, underside and petalled lip.
        float[] height={10.62f,10.49f,10.02f,9.32f,8.21f,5.6f,4.22f,3.54f,3.11f,2.75f,2.47f,2.38f,2.51f,3.12f,4.65f,8.8f};
        float[] radius={.3f,1.72f,2.71f,3.15f,3.43f,3.65f,4.05f,4.57f,5.46f,5.61f,5.64f,5.45f,5.17f,4.58f,3.53f,2.71f};
        Vector3 Profile(float angle,int k){
            float fold=Cos(7*angle);
            float petal=InverseLerp(5,2.4f,height[k]);
            return Rad(angle)*(radius[k]+fold*.28f*petal)+Y*(height[k]+fold*.43f*petal);
        }
        for(int j=0;j<84;j++){
            float a=Tau*j/84,b=Tau*(j+1)/84;
            for(int k=1;k<height.Length;k++){
                bool trim=k==2 || k==4 || k==8 || k==11 || k==12;
                body.Quad(Profile(a,k-1),Profile(b,k-1),Profile(b,k),Profile(a,k),
                    trim?Brass:Verdigris*(k>12?.43f:.91f+.075f*Cos(a*14)),trim?1:0);
            }
            if(j%6==0)for(int k=4;k<=8;k++)
                body.Tube(Profile(a,k-1),Profile(a,k),.047f,.057f,Brass,5,1,false);
        }
        Rim(Y*5.41f,3.7f,.092f,Brass);
        Rim(Y*8.15f,3.47f,.095f,Brass);
        body.Tube(Y*10.5f,Y*12.4f,1.28f,.41f,Brass,14,1,false);
        body.Hoop(Y*13.4f,X,Y,1.5f,.22f,Brass,1,26);
        for(int j=0;j<7;j++){
            float a=Tau*j/7-PI*.5f;
            var d=Rad(a);var across=Vector3.Cross(d,Y);
            var tint=C(Pigment(j));
            // Seven bent ribs become coloured glass after the respective sea clears.
            var hook=d*9+Y*(11.22f+.82f*Cos(2*a));
            body.Sweep(new[]{Y*10.8f+d*.63f,Y*12.2f+d*4,Y*13+d*7.34f,hook},
                new[]{.41f,.28f,.17f,.068f},Brass,8,1);
            var tip=hook-Y*(2.25f+1.02f*Cos(4*a));
            body.Tube(hook,tip,.037f,.04f,Brass,5,1,false);
            body.Oval(tip-Y*.96f,new Vector3(.54f,1.18f,.54f),tint,4+j,12,9);
            for(int s=-1;s<=1;s+=2){
                body.StemArc(tip+Y*.36f,tip-Y*.88f+across*s*1.37f,tip-Y*2.57f,.08f,.013f,Brass,6,1);
                var shoulder=d*3.52f+Y*6.8f;
                body.Quad(shoulder-Y*1.26f,shoulder+across*s*1.32f+d*.15f,
                    shoulder+Y*1.18f,shoulder+d*.53f,tint,4+j);
            }
            var boss=d*4.09f+Y*6.8f;
            body.Hoop(boss,across,Y,.243f,.031f,Brass,1,28);
            body.Oval(boss,Vector3.one*.194f,tint,4+j,14,9);
            for(int k=0;k<8;k++){
                float angle=k*Tau/8;
                var ray=across*Cos(angle)+Y*Sin(angle);
                var side=across*Sin(angle)-Y*Cos(angle);
                body.Vane(boss+ray*.24f,ray*.84f-d*.32f,side*.131f,d*.055f,Brass,tint,1);
            }
            for(int k=0;k<8;k++){
                var offset=d*body.Range(5.9f,11)+across*body.Range(-1.9f,1.9f);
                sky.RainDrop(offset+Y*body.Range(-14,13),new Vector3(.061f,.66f,.061f),tint,11);
            }
        }
        bell.Tube(Y*8,Y*.29f,.117f,.32f,Brass,12,1,false);
        bell.Oval(Y*.25f,new Vector3(.82f,1.12f,.82f),C(0xffedb8),2,20,13);
        twin.Oval(Y*.27f-X*1.38f,new Vector3(.43f,.66f,.43f),C(0x9bf9fa),2,16,8);
        // The loop sits on the approach side of the instrument, away from the hull.
        // The loose end runs from the striker through the knot. Its fixed
        // pivot stays at the striker as the travelling end follows the player.
        for(int j=0;j<3;j++){
            var nodes=new Vector3[23];var widths=new float[23];
            for(int k=0;k<nodes.Length;k++){
                float u=k/22f;
                float a=Tau*(u*4+j/3f);
                nodes[k]=Z*u+new Vector3(Cos(a),Sin(a),0)*.074f;
                widths[k]=.063f;
            }
            thread.Sweep(nodes,widths,j==0?Brass:Silk,5,3);
        }
        for(int k=0;k<4;k++)thread.Hoop(Y*(k*.21f-.25f),X,Z*.113f,.84f,.068f,Silk,3,20);
        rope.Hoop(Vector3.zero,X,Y,1.81f,.136f,Silk,3,33);
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<16;j++){
                float a=j*Tau/16,b=(j+1)*Tau/16;
                Vector3 Bow(float u)=>new Vector3(s*(1-Cos(u))*.96f,Sin(2*u)*.43f-1.92f,.21f*Sin(u));
                rope.Tube(Bow(a),Bow(b),.13f,.13f,Silk,6,3,false);
            }
            rope.Sweep(new[]{-Y*1.8f,-Y*3+X*s,-Y*4.1f+X*s*1.6f,-Y*5.1f+X*s*1.32f},
                new[]{.089f,.13f,.097f,.041f},Silk,6,3);
        }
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
        tower=body.Place("落泉 · 雨钟",metal,Vector3.zero,false);
        Transform Child(ForestMesh m,string title){
            var t=m.Place(title,metal,Vector3.zero,false);
            t.SetParent(tower,false);
            return t;
        }
        knot=Child(rope,"左手结");
        tether=Child(thread,"缠在钟舌上的红绳");
        clapper=Child(bell,"第三声");
        second=Child(twin,"第二滴雨");
        Child(sky,"逆雨");
        veil=drops.Place("没说完的话",water,Vector3.zero,false);
        foreach(var mesh in tower.GetComponentsInChildren<MeshFilter>()){
            var b=mesh.sharedMesh.bounds;b.Expand(6);mesh.sharedMesh.bounds=b;
        }
        var rain=veil.GetComponent<MeshFilter>().sharedMesh;
        var bounds=rain.bounds;bounds.Expand(5);rain.bounds=bounds;
        tower.gameObject.SetActive(false);veil.gameObject.SetActive(false);
    }
    internal static int Pigment(int i){
        switch(i){
            case 0:return 0x81d9ff;
            case 1:return 0xffbd68;
            case 2:return 0xff8962;
            case 3:return 0xffa5ce;
            case 4:return 0xffe996;
            case 5:return 0x9cafff;
            default:return 0x9afabe;
        }
    }
    static void Show(Transform t,bool value){if(t.gameObject.activeSelf!=value)t.gameObject.SetActive(value);}
    public void Pulse()=>throb=1;
    public void Release()=>glow=1;
    public void Step(Vector3 p,DeepSea sea,int island,Vector3 pool,RainStory story,RainRitual act,float dt){
        time+=dt;glow=Max(0,glow-dt*.24f);throb=Max(0,throb-dt*.58f);
        bool high=p.y>105;
        Show(tower,high);
        if(high){
            tower.position=RainRitual.Bell(act.Performing && RainFinale.Overhead(act.PageAge)?Vector3.zero:p);
            knot.localPosition=act.GripOffset+new Vector3(0,act.Pull*10.5f,-8.8f);
            knot.localScale=Vector3.one*(1-SmoothStep(0,1,act.RainTime*.52f));
            Show(knot,act.RainTime<2);Show(tether,act.RainTime<2);
            Vector3 end=knot.localPosition-Y*1.81f;
            tether.localRotation=Quaternion.LookRotation(end,Y);
            tether.localScale=new Vector3(knot.localScale.x,knot.localScale.y,end.magnitude*knot.localScale.x);
            Show(second,story.Ending==2);
            float t=act.PageAge;
            float down=act.Performing?RainFinale.Release(t):story.Healed?1:0;
            float drift=act.Performing?1-RainFinale.Ease(t,0,.48f)-down:1-2*down;
            laneClock+=dt*drift;
            // Rotate around the suspension bolt, not the bottom of the striker.
            float swing=Sin(time*3.3f)*(throb*15+(story.Healed?4:0));
            if(act.Performing){
                float since=Max(0,t-RainFinale.Bronze);
                swing=Sin(since*3.63f+PI*.5f)*34*Exp(-since*.43f)*RainFinale.Ease(t,.91f,RainFinale.Bronze);
            }
            clapper.localRotation=Quaternion.Euler(0,0,swing);
            clapper.localPosition=Y*8-clapper.localRotation*(Y*8);
            second.localRotation=clapper.localRotation;
            second.localPosition=clapper.localPosition;
            metal.SetFloat("_RainTime",time);metal.SetFloat("_RainMask",story.Mask);
            metal.SetFloat("_Down",down);metal.SetFloat("_Strike",throb);
            metal.SetFloat("_LaneClock",laneClock);
            metal.SetFloat("_BellWave",act.Performing?Max(0,t-RainFinale.Bronze):0);
        }
        bool dive=sea.Active;
        bool wet=!high && (dive || (island>=0 && (p-pool).sqrMagnitude<42*42));
        Show(veil,wet);
        if(!wet)return;
        int id=dive?sea.Isle:island;
        bool clear=story.Free(id);
        var center=dive?sea.Encounter:pool;
        veil.position=center;
        veil.localScale=Vector3.one*(dive?1:.67f);
        water.SetFloat("_RainTime",time);water.SetFloat("_Down",clear?1:0);
        water.SetColor("_Dew",C(Pigment(id)));water.SetFloat("_Strike",glow);
        if(dive)sea.WaterMaterial.SetVector("_RainScar",new Vector4(center.x,center.y,center.z,clear?1+glow:-1));
    }
    public void Dispose(){
        void Free(Object o){
            if(!o)return;
            if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);
        }
        foreach(var root in new[]{tower,veil})if(root){
            foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true))Free(mesh.sharedMesh);
            Free(root.gameObject);
        }
        Free(metal);Free(water);
    }
}
