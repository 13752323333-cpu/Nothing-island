using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal static partial class RelicWork {
    internal static void Pen(ForestMesh m){
        // Inked hair, a split-bamboo collar, then a hollow reed bound in silk.
        m.Tube(Y*.001f,Y*.051f,.001f,.016f,Black,22,Plume,false);
        m.Tube(Y*.051f,Y*.087f,.016f,.013f,C(0xecd3ac),22,Plume,false);
        for(int i=0;i<17;i++){
            var d=Rad(Tau*i/17);
            Line(m,t=>d*(.001f+.0158f*Sin(PI*t*.672f))+Y*(.003f+.08f*t),
                .00038f,.00112f,i%3==0?C(0x6a4134):C(0x403548),Plume,9,4);
        }
        m.Tube(Y*.082f,Y*.123f,.0168f,.0197f,Teal,22,Glaze,false);
        m.Tube(Y*.122f,Y*.41f,.0196f,.0141f,C(0xb06431),22,Timber,false);
        m.Tube(Y*.407f,Y*.439f,.0148f,.0148f,Teal,18,Glaze,false);
        for(int i=0;i<8;i++)
            Band(m,Y*(.13f+.0043f*i),.0196f,.00252f,i==1||i==6?Gold:Red,Braid,24);
        foreach(var y in new[]{.081f,.088f,.119f,.171f,.368f,.404f,.435f})
            Band(m,Y*y,y<.11f?.0171f:y>.28f?.0148f:.0193f,.0022f,Brass);
        m.Oval(Y*.442f,new Vector3(.0138f,.018f,.0138f),Jade,Glaze,14,7);
        m.SeaRing(Y*.46f,X,Y,.012f,.0032f,Gold,Gilt,24,6);
        Line(m,u=>Y*(.471f-.024f*u)+X*.059f*Sin(PI*u)-Z*.019f*Sin(Tau*u),.003f,.003f,Silk,Braid);
    }
}

internal sealed partial class RainThreshold {
    Material carving;
    Transform frame,thread,nib,steps;
    void Furnish(Vector3 at){
        carving=new Material(Resources.Load<Shader>("ShoreKin"));
        carving.SetColor("_Tint",C(0xf5aa59));
        carving.SetFloat("_Ease",.95f);
        var m=new ForestMesh(953);
        RelicWork.Porch(m);
        m.Weight(0,0);
        m.SolidSkin(0,ForestMesh.Skin.Structure,.026f);
        frame=m.Place("檐下 · 七个夏天",carving,at);
        frame.gameObject.layer=IslandContact.MovingLayer;
        WaterBody.Box(frame,Pin+Z*.066f,new Vector3(.296f,.297f,.116f));
        var stone=new ForestMesh(229);
        RelicWork.Doorsteps(stone);
        steps=stone.Place("旧门前的六级踏石",carving,at,true);
    }
    internal RelicView Study(bool close,bool answered)=>Plan(close,answered).Of(new RelicSubject(door,frame,handle));
    RelicView Plan(bool close,bool answered){
        if(!close)return new RelicView(site+Y*1.47f,X*.31f+Y*.116f-Z,4.861f,4.21f);
        return new RelicView(site+new Vector3(.423f,answered?.997f:.875f,-.181f),
            -X*.404f+Y*.163f-Z,1.119f,answered?1.09f:.849f,new Vector3(-.062f,answered?.183f:.31f,.365f));
    }
    void HouseLight(float t,float strike,RainRitual act){
        carving.SetFloat("_WindTime",t);
        carving.SetFloat("_Ease",Min(1,(act!=null && act.HearsClock?.961f:.83f)+Exp(-4*strike)*.19f));
        if(act==null || !(act.HomeAnswered || act.Homecoming && act.Stage==RainRitual.Act.Reply))return;
        if(!thread){
            var m=new ForestMesh(954);
            RelicWork.ReturnThread(m);
            m.Weight(0,0);
            thread=m.Place("风还的红绳",carving,Vector3.zero,false);
            thread.SetParent(handle,false);
            thread.localPosition=-Y*.129f-Z*.012f;
        }
        thread.localRotation=Quaternion.Euler(0,0,1.81f*Sin(t*1.9f));
    }
    void DrawBrush(float time,RainRitual act){
        if(!act.Writing || act.Dry>.67f){
            if(nib)nib.gameObject.SetActive(false);
            paper.SetVector("_Pen",Vector4.zero);
            return;
        }
        if(!nib){
            var m=new ForestMesh(812);
            RelicWork.Pen(m);
            m.Weight(0,0);
            nib=m.Place("过海的笔",carving,Vector3.zero,false);
            nib.SetParent(letter,false);
        }
        float age=act.PageAge;
        float enter=RainFinale.Ease(age,.72f,RainBrush.Settle);
        float outOfSight=RainFinale.Ease(act.Dry,.12f,.67f);
        float lift=1-enter+outOfSight;
        nib.gameObject.SetActive(lift<1);
        float u=act.Sweep;
        var tip=RainPage.AtStroke(u);
        paper.SetVector("_Pen",new Vector4(tip.x,tip.y,1-lift,u));
        // Match the deformed sheet in RainLetter.shader in the local frame.
        tip.z+=.126f*tip.x*tip.x+.031f*Sin(4.3f*tip.x+1.16f*time)*tip.y+
            .012f*Sin(10*tip.y+1.41f*time)*RainFinale.Ease(Abs(tip.x),.22f,.46f);
        nib.localPosition=tip+lift*(Y*.138f+X*.128f-Z*.235f);
        nib.localScale=Vector3.one*SmoothStep(1,.02f,lift);
        nib.localRotation=Quaternion.FromToRotation(Y,new Vector3(.87f-.4f*u,1,-.78f+.035f*Sin(7*time)));
    }
}
