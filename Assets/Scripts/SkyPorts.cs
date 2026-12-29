using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static IslandPigments;
using Stamp=WispCanvas.Ink;

// One breathing space on the outside of each mail crossing. A fixed hull
// lets both walkers share exactly the same floor at every frame rate.
internal sealed class SkyPorts : System.IDisposable {
    internal const int Count=RimSurface.Count;
    internal static readonly string[] Names={"葫芦引","双灯照","折扇渡","锦鳞游","莲花盏","纸鸢行"};
    internal static string Name(int i)=>Names[i%Names.Length]+" · "+(i/Names.Length+1);
    internal sealed class Mooring {
        internal Vector3 origin,landing,eave;
        internal Quaternion yaw;
        internal Vector4 glaze;
        internal MeshRenderer view;
        internal MeshFilter filter;
        internal bool close,lit;
        internal float attention,fire,since=-100,last=-100;
        internal Vector3 Local(Vector3 p)=>Quaternion.Inverse(yaw)*(p-origin);
        internal Vector3 At(float x,float y,float z)=>origin+yaw*new Vector3(x,y,z);
        internal float Range(Vector3 p){
            var gap=p-landing;
            return Sqrt(gap.x*gap.x+gap.z*gap.z);
        }
        internal bool OnDeck(Vector3 p){
            if((p-origin).sqrMagnitude>121)return false;
            var q=Local(p);
            return Abs(q.z)<8.94f && Abs(q.x)<SailBarge.Beam(q.z)-.126f && q.y>-.091f && q.y<.314f;
        }
        internal Vector3 Aim(Vector3 p){
            float height=SmoothStep(0,1,InverseLerp(1.72f,34,Range(p)));
            return landing+up*Lerp(1.04f,115-landing.y,height);
        }
    }
    internal readonly SkyShoal shoal;
    internal readonly Mooring[] docks=new Mooring[Count];
    internal int Total {get;private set;}
    internal int Deck {get;private set;}=-1;
    readonly Mesh[] near=new Mesh[SailBarge.Styles],distant=new Mesh[SailBarge.Styles],shell=new Mesh[SailBarge.Styles];
    readonly Material textile=new Material(Resources.Load<Shader>("SkyPort"));
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    static readonly int State=Shader.PropertyToID("_Voyage"),Tint=Shader.PropertyToID("_Spool"),
        Glaze=Shader.PropertyToID("_Glaze");
    internal readonly WispCanvas wakeArt=new WispCanvas("候风舟 · 灯信",1152);
    static Color Spool(int i){
        return i/6==0?ForestMesh.C(0xf1bd8b):i/6==1?ForestMesh.C(0x93c3b7):ForestMesh.C(0xef9a81);
    }
    // Metres off each mail leg, positive seaward. Where two headlands
    // enclose the route, berth on the inside to keep the ship near land.
    static readonly float[] BerthOffset={
        78,-30,-74,50,32,-74, 31,32,-36,32,-60,32, -31,-52,32,32,32,32
    };
    internal SkyPorts(Chart chart,Transform root){
        for(int k=0;k<SailBarge.Styles;k++){
            var model=new SailBarge(k,true);
            shell[k]=model.Bake(true);
            near[k]=model.Bake();
            distant[k]=new SailBarge(k,false).Bake();
        }
        shoal=new SkyShoal(chart,this,root);
        for(int i=0;i<Count;i++){
            var a=chart.rim[i].landing;var b=chart.rim[(i+1)%Count].landing;
            var heading=ProjectOnPlane(b-a,up).normalized;
            var off=Cross(up,heading);
            var mid=Lerp(a,b,i==2?.395f:i==5?.43f:.5f);
            if(Dot(off,mid)<0)off=-off;
            mid+=off*BerthOffset[i];
            mid.y=51+4.7f*Sin(2.153f*i);
            float swing=.245f*Sin(1.919f*i+.28f);
            var dock=docks[i]=new Mooring{origin=mid,yaw=Quaternion.LookRotation(heading+off*swing)};
            dock.glaze=SailBarge.LampColour(i);
            dock.eave=SailBarge.FrontLight(i%SailBarge.Styles);
            dock.landing=dock.At(0,0,SailBarge.Mooring);
            int k=i%SailBarge.Styles;
            var ship=new GameObject("候风舟 · "+Name(i)){layer=IslandContact.Layer};
            ship.transform.SetParent(root,false);
            ship.transform.SetPositionAndRotation(mid,dock.yaw);
            ship.AddComponent<MeshCollider>().sharedMesh=shell[k];
            dock.filter=ship.AddComponent<MeshFilter>();
            dock.filter.sharedMesh=distant[k];
            dock.view=ship.AddComponent<MeshRenderer>();
            dock.view.sharedMaterial=textile;
            dock.view.shadowCastingMode=ShadowCastingMode.Off;
            dock.view.enabled=false;
        }
    }
    // Test each pair independently. A passer-by above a roof must not
    // steal a landing from another player already on the foredeck.
    internal void Step(Vector3 eye,Vector3 p,MeadowWake wake,float t,IslandSound sound){
        wakeArt.Begin(eye,t);
        float dt=Clamp(wake.Delta,0,.086f);
        bool pair=wake.Guest(out var guest);
        Deck=-1;
        for(int i=0;i<Count;i++){
            var dock=docks[i];
            bool aboard=dock.OnDeck(p),other=pair && dock.OnDeck(guest);
            if(aboard)Deck=i;
            if((aboard||other) && !dock.lit){
                dock.lit=true;dock.since=t;Total++;
                sound?.Play(IslandSound.Fx.Chimes,dock.landing,.316f,34,.46f,.917f+.057f*(i%6));
            }
            float sq=(dock.origin-eye).sqrMagnitude;
            // Even the silhouettes of travelling vessels are drawn through
            // the sky mist. The CPU retires them only beyond the last pixel.
            float d=Sqrt(sq);
            float cover=VistaFade.Vessel(d,eye.y);
            bool visible=cover>0;
            if(visible!=dock.view.enabled)dock.view.enabled=visible;
            if(!visible)continue;
            float fine=1-VistaFade.Rise(86,125,d);
            bool close=fine>0;
            if(dock.close!=close){
                int k=i%SailBarge.Styles;
                dock.filter.sharedMesh=close?near[k]:distant[k];
                dock.view.shadowCastingMode=close?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
                dock.close=close;
            }
            var q=dock.landing+up*6;
            var nearest=wake.Nearest(q,p,out _);
            float r=(nearest-q).sqrMagnitude;
            float target=SmoothStep(1,0,InverseLerp(10*10,52*52,r));
            if(target>.41f && t>dock.last+6){
                sound?.Play(IslandSound.Fx.Rigging,dock.origin,.26f,42,.62f,.921f);
                dock.last=t;
            }
            dock.attention=MoveTowards(dock.attention,target,dt*1.96f);
            dock.fire=MoveTowards(dock.fire,dock.lit?1:.364f*dock.attention,dt*1.473f);
            block.SetVector(State,new Vector4(dock.attention,t,dock.fire,i*2.316f));
            block.SetColor(Tint,Spool(i));
            block.SetVector(Glaze,dock.glaze);
            VistaFade.Set(block,0,close?Min(fine,cover):cover);
            dock.view.SetPropertyBlock(block);
            if(close && fine<1 && cover>fine)
                VistaFade.DrawRidge(textile,distant[i%SailBarge.Styles],dock.view.transform,block,fine,cover);
            if(sq>176*176)continue;
            Beacons(dock,t,i);
            if(aboard)Steps(p,dock,t,0);
            if(other)Steps(guest,dock,t,1);
        }
        shoal.Step(eye,p,wake,t,sound);
        wakeArt.Flush();
    }
    void Beacons(Mooring d,float t,int i){
        float warm=.187f+.64f*d.fire;
        var tint=new Color(d.glaze.x,d.glaze.y,d.glaze.z,1);
        for(int s=-1;s<=1;s+=2){
            var light=d.At(s*SailBarge.Beam(2.75f),1.66f,2.75f);
            wakeArt.Mark(light,.713f+.274f*d.fire,tint,warm*.58f);
            var e=d.eave;
            wakeArt.Mark(d.At(s*e.x,e.y,e.z),1.395f,tint,warm*.354f);
            if(!d.close || d.attention<.01f)continue;
            // Tea comes to a simmer as either guest approaches the cabin.
            for(int j=0;j<6;j++){
                float u=Repeat(t*.596f+j/6f+.23f*s,1);
                float bend=6.71f*u+s+t*.91f;
                var q0=d.At(s*(1.973f+.117f*u*Sin(bend)),1.16f+u*.72f,-3.96f-.193f*u*u);
                wakeArt.Mark(q0,.05f+.166f*u,Paper,.151f*d.attention*Sin(u*PI),Stamp.Fog,bend,.681f);
            }
        }
        wakeArt.Mark(d.At(0,4.14f,-.449f),1.51f,tint,warm*.293f);
        var q=d.landing+up*.086f;
        float age=t-d.since;
        if(age>0 && age<3){
            float u=age/3;
            wakeArt.Arc(q+up*u*.826f,d.yaw*right,d.yaw*forward,1.6f+3.74f*u,0,2*PI,.088f,Gilt,.682f*(1-u),t,52);
        }
        for(int j=0;j<26;j++){
            float h=Repeat(.179f*t+.2316f*j,1);
            float a=2.398f*j+.693f*t+i;
            float r=1.56f+h*(.733f+.463f*Sin(a));
            float lift=1.26f+3.6f*d.attention+4.9f*d.fire;
            var point=q+ForestMesh.Rad(a)*r+up*(h*lift);
            float alpha=Sin(h*PI)*(.15f+.34f*d.attention+.225f*d.fire);
            wakeArt.Mark(point,.075f+.048f*Sin(4*h),j%3==0?Jade:Wick,alpha,Stamp.Petal,a,.471f);
        }
    }
    void Steps(Vector3 p,Mooring dock,float t,int hand){
        var v=dock.Local(p);
        if(Abs(v.z)>7.42f)return;
        for(int j=0;j<8;j++){
            float h=Repeat(.824f*t+.236f*j,1);
            float a=j*2.399f+2*t+hand;
            var q=p+up*(.083f+.721f*h)+ForestMesh.Rad(a)*(.39f+.374f*h);
            wakeArt.Mark(q,.075f,hand==0?Wick:Jade,.63f*Sin(h*PI),Stamp.Foil,a,.48f);
        }
    }
    public void Dispose(){
        shoal.Dispose();wakeArt.Dispose();
        IslandResources.Free(textile);
        for(int k=0;k<near.Length;k++){
            IslandResources.Free(shell[k]);IslandResources.Free(near[k]);IslandResources.Free(distant[k]);
        }
    }
}
