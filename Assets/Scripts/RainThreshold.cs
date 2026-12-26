using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Seven stones, one for each sea. This small knocker and the cloud bell
// share both their casting and the order of the restored lights.
internal sealed partial class RainThreshold : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Brass=C(0xeab45f),Patina=C(0x216762),Dark=C(0x36252c),
        Copper=C(0xb66a32),Milk=C(0xffdda0);
    internal static readonly Vector3 Pin=new Vector3(.446f,1.168f,-.179f);
    internal static readonly Vector3 Centre=new Vector3(-.093f,1.374f,-.567f);
    internal readonly Transform handle;
    readonly Transform face,door;
    readonly Material patina;
    readonly WaterBody knocker;
    Material paper;
    Transform letter;
    readonly Vector3 site;
    const float Tau=2*PI;

    public RainThreshold(Vector3 at,Transform door){
        this.door=door;
        site=at;
        patina=new Material(Resources.Load<Shader>("RainKeeper"));
        patina.SetFloat("_Knocker",1);
        var plate=new ForestMesh(2026);
        var ring=new ForestMesh(52);
        Mount(plate);
        Furnish(at);
        Handle(ring);
        face=plate.Place("雾杉 · 七海门钉",patina,site,false);
        handle=ring.Place("第三声 · 门环",patina,site+Pin,false);
        WaterBody.Box(handle,-Y*.129f-Z*.022f,new Vector3(.288f,.315f,.067f));
        knocker=new WaterBody(handle,WaterBody.Gauge(frame),.32f,IslandContact.MovingLayer);
    }

    static void Mount(ForestMesh m){
        var center=Pin+Z*.111f;
        m.Oval(center,new Vector3(.16f,.162f,.024f),Dark,0,32,12);
        m.SeaRing(center-Z*.008f,X,Y,.152f,.009f,Brass,1,64,9);
        m.SeaRing(center-Z*.021f,X,Y,.082f,.013f,Copper,1,48,9);
        for(int i=0;i<7;i++){
            float a=i*Tau/7;
            var dir=X*Sin(a)+Y*Cos(a);
            var side=X*Cos(a)-Y*Sin(a);
            m.Vane(center+dir*.056f-Z*.029f,dir*.156f,side*.05f,Z*.026f,Patina,Copper,0);
            for(int k=-1;k<=1;k+=2){
                Vector3 Edge(float u)=>center-Z*(.027f+.014f*Sin(PI*u))+
                    dir*(.083f+.125f*u)+side*(k*.047f*Sin(PI*u));
                for(int j=0;j<9;j++)m.Tube(Edge(j/9f),Edge((j+1)/9f),.004f,.003f,Brass,5,1,false);
            }
            var eye=center+dir*.132f-Z*.046f;
            m.SeaRing(eye,X,Y,.024f,.005f,Brass,1,22,6);
            m.Oval(eye,new Vector3(.022f,.022f,.016f),C(RainBell.Pigment(i)),4+i,14,8);
            var bead=center+.103f*(X*Sin(a+PI/7)+Y*Cos(a+PI/7))-Z*.023f;
            m.Oval(bead,Vector3.one*.012f,Brass,1);
        }
        m.Tube(center-Z*.017f,Pin+Z*.012f,.059f,.036f,Patina,26,0,false);
        m.Tube(Pin-X*.064f,Pin+X*.064f,.026f,.026f,Brass,24,1,false);
        m.Oval(Pin-Z*.009f,new Vector3(.05f,.047f,.031f),Copper,1,22,11);
        m.SeaRing(Pin-Z*.036f,X,Y,.027f,.005f,Brass,1,28,7);
        m.Oval(Pin-Z*.039f,Vector3.one*.022f,Milk,2,13,8);
        // Two bronze straps end in unfurling stems. No new solid surfaces.
        for(int k=-1;k<=1;k+=2){
            var start=new Vector3(-.761f,1.14f+.79f*k,-.115f);
            for(int i=0;i<4;i++){
                var q=start+X*(.054f+.221f*i);
                m.Oval(q,new Vector3(.028f,.028f,.016f),Copper,1);
                m.Oval(q-Z*.013f,Vector3.one*.009f,Brass,1);
            }
            var tip=start+X*.756f;
            m.Vane(tip,X*.178f,Y*.057f,Z*.024f,Copper,Brass,1);
            for(int s=-1;s<=1;s+=2){
                m.StemArc(tip-X*.243f,tip+X*.16f+Y*(s*.104f),tip+X*.016f+Y*(s*.123f),.011f,.004f,Brass,7,1);
                m.Vane(tip+Y*(s*.106f),X*.212f+Y*(s*.047f),Y*.041f,Z*.02f,Patina,Brass,0);
            }
        }
    }
    static void Handle(ForestMesh m){
        var centre=-Y*.129f-Z*.012f;
        m.SeaRing(centre,X,Y,.123f,.018f,Brass,1,82,14);
        m.SeaRing(centre-Z*.012f,X,Y,.128f,.006f,Copper,1,80,7);
        for(int s=-1;s<=1;s+=2){
            var top=X*(s*.052f);
            m.SeaRing(top,Y,Z,.031f,.009f,Copper,1,24,8);
            m.Tube(top,top-X*(s*.01f)-Y*.033f,.014f,.016f,Brass,10,1,false);
            for(int j=0;j<6;j++){
                float angle=s*(.64f+.085f*j);
                var dir=X*Sin(angle)+Y*Cos(angle);
                var along=X*Cos(angle)-Y*Sin(angle);
                m.SeaRing(centre+.123f*dir,dir,Z,.02f,.004f,j%2==0?Copper:Patina,0,17,6);
                m.Vane(centre+dir*.124f,along*.017f,dir*.01f,Z*.021f,Patina,Brass,1);
            }
        }
        var foot=centre-Y*.124f;
        m.Oval(foot,new Vector3(.06f,.036f,.027f),Patina,0,22,10);
        m.SeaRing(foot-Z*.022f,X,Y,.022f,.006f,Brass,1,21,7);
        m.Oval(foot-Z*.026f,Vector3.one*.018f,C(0xce452c),3,14,9);
    }

    public void Step(float t,float knockAge,int mask,RainRitual act,Vector3 feet,Vector3? guest){
        var swing=Quaternion.Euler(43*Exp(-6*knockAge)*Abs(Sin(24*knockAge)),0,0);
        if(knocker.TurnTo(swing,feet,guest))handle.rotation=swing;
        patina.SetFloat("_RainMask",mask);
        patina.SetFloat("_RainTime",t);
        HouseLight(t,knockAge,act);
        patina.SetFloat("_Strike",Exp(-5*knockAge));
        bool reading=act!=null && act.AtLetter;
        if(!reading){
            if(letter && letter.gameObject.activeSelf)letter.gameObject.SetActive(false);
            return;
        }
        if(!letter){
            paper=new Material(Resources.Load<Shader>("RainLetter"));
            letter=RainPage.Make(paper);
        }
        if(!letter.gameObject.activeSelf)letter.gameObject.SetActive(true);
        letter.SetPositionAndRotation(site+Centre+Y*(.009f*Sin(t*1.68f)),
            Quaternion.Euler(2+Sin(t*1.17f),-5+Sin(t)*2,2*Sin(t*.83f)));
        paper.SetFloat("_InkAge",act.Inscribed?act.InkAge:-1);
        paper.SetFloat("_PageClock",t);
        paper.SetFloat("_Knock",Exp(-4*knockAge));
        DrawBrush(t,act);
    }

    internal static void Frame(Vector3 door,RainRitual act,float aspect,
                               ref Vector3 eye,ref Vector3 focus,ref float lens){
        float u=RainFinale.Ease(act.PageAge,0,4);
        if(act.AtLetter){
            focus=Centre-Y*.177f+X*.035f;
            eye=Centre+new Vector3(-.101f+.16f*u,.048f,-1.45f);
            lens=41;
        }else if(act.AtKnocker){
            // The hinge stays in frame across both knocks, even if the
            // player waits on the second button for several minutes.
            focus=Pin+new Vector3(-.032f,-.126f,0);
            eye=Pin+new Vector3(-.408f,.082f,-.864f);
            lens=40;
        }else if(act.Bloom){
            focus=new Vector3(-1.063f,.438f,-.39f);
            eye=new Vector3(-.277f-.182f*u,.82f-.19f*u,-2.05f);
            lens=44;
        }else if(act.WindowAtHome){
            focus=Centre-Y*.224f;
            eye=Centre+new Vector3(.16f-.23f*u,.042f,-1.87f);
            lens=43;
        }else{
            focus=new Vector3(-.058f,1.09f,-.07f);
            eye=new Vector3(1.24f-.66f*u,1.47f+.13f*u,-3.92f+.33f*u);
            lens=51;
        }
        eye=door+focus+(eye-focus)*Max(1,1.37f/Max(.6f,aspect));
        focus+=door;
    }
    public void Dispose(){

        foreach(var item in new[]{handle,face,nib,letter,frame,thread,steps})if(item){
            if(item.TryGetComponent<MeshCollider>(out var surface))IslandResources.Free(surface.sharedMesh);
            if(item.TryGetComponent<MeshFilter>(out var filter))IslandResources.Free(filter.sharedMesh);
            IslandResources.Free(item.gameObject);
        }
        IslandResources.Free(paper);IslandResources.Free(patina);IslandResources.Free(carving);
    }
}
