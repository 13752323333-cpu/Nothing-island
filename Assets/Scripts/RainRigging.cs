using UnityEngine;
using static UnityEngine.Mathf;

// The lower line leaves the striker below the lip, turns on the left
// column, then runs outside the lift to the fairlead on its rim.
internal sealed partial class RainBell {
    const float PivotHeight=9.66f,StrikerArm=8.56f,GripHeight=1.034f,GripZ=1.45f;
    static readonly Vector3 Guide=new Vector3(-3.24f,1.036f,1.985f);
    static readonly Vector3 Roller=new Vector3(-2.683f,.672f,1.83f);
    static readonly Vector3 Hand=new Vector3(0,GripHeight,GripZ);
    WaterBody striker;
    MeshCollider bronze;
    CapsuleCollider echoWeight;
    MooringLine lead,travel,tail;
    static void Guides(ForestMesh beam,ForestMesh deck){
        void Wheel(ForestMesh m,Vector3 p,float size){
            m.Tube(p-X*.162f,p+X*.162f,size*.651f,size*.651f,OldGold,15,1,false);
            for(int s=-1;s<=1;s+=2){
                var boss=p+X*(s*.124f);
                m.SeaRing(boss,Y,Z,size,.031f,Brass,1,24,6);
                m.Tube(boss,boss+X*(s*.064f),size*.937f,size*.862f,Jade,17,1,false);
                m.Oval(boss+X*(s*.072f),Vector3.one*.072f,Leaf,1,9,6);
            }
        }
        Wheel(beam,Guide,.202f);
        var post=new Vector3(-LineX-Sheave,Guide.y,LineZ+.45f);
        beam.Tube(post,Guide,.145f,.095f,Jade,11,1,false);
        Wheel(deck,Roller,.159f);
        var basePoint=new Vector3(-2.133f,0,1.56f);
        deck.Tube(basePoint-Y*.133f,Roller,.139f,.098f,OldGold,12,1,false);
        deck.Tube(basePoint+X*.39f,Roller-Y*.052f,.078f,.048f,Jade,9,1,false);
        for(int s=-1;s<=1;s+=2){
            var foot=Hand+X*(s*1.116f)-Y*GripHeight;
            deck.Tube(foot-Y*.065f,foot+Y*.123f,.255f,.216f,Jade,18,1,false);
            Circle(deck,foot+Y*.124f,.214f,.027f,Brass,1,23);
            deck.Tube(foot+Y*.115f,foot+Y*.872f,.129f,.087f,OldGold,13,1,false);
            for(int j=0;j<3;j++)Circle(deck,foot+Y*(.191f+.25f*j),.128f-j*.014f,.026f,Brass,1,18);
            deck.Tube(foot+Y*.27f,Hand+X*(s*.331f)-Y*.167f,.077f,.044f,Jade,9,1,false);
        }
        deck.Tube(Hand-X*1.247f-Y*.185f,Hand+X*1.247f-Y*.185f,.121f,.121f,OldGold,18,1,false);
    }
    void Rig(ForestMesh braid){
        bronze=tower.GetComponent<MeshCollider>();
        var pivot=new GameObject("钟枢").transform;
        pivot.SetParent(tower,false);
        pivot.localPosition=Y*PivotHeight;
        var gauge=WaterBody.Gauge(tower);
        foreach(var part in new[]{clapper,second}){
            part.SetParent(pivot,false);
            part.localPosition=-Y*StrikerArm;
        }
        WaterBody.Pill(pivot,-Y*(StrikerArm*.5f),.239f,StrikerArm-.79f);
        WaterBody.Pill(pivot,Y*(.25f-StrikerArm),.916f,2.24f);
        echoWeight=pivot.gameObject.AddComponent<CapsuleCollider>();
        echoWeight.center=Y*(.27f-StrikerArm)-X*1.38f;
        echoWeight.radius=.438f;echoWeight.height=1.32f;
        striker=new WaterBody(pivot,gauge,StrikerArm+1,IslandContact.MovingLayer);

        // Make the braid part of the moving control, keeping the open
        // centre of the ring. The lift will never drag it through a rider.
        braid.SolidSkin(0,ForestMesh.Skin.Structure,.068f);
        knot.SetParent(pan,false);
        var core=new GameObject("左手结 · 绳股").transform;
        core.SetParent(knot,false);
        core.gameObject.layer=IslandContact.MovingLayer;
        core.gameObject.AddComponent<MeshCollider>().sharedMesh=braid.Bake("绳股",true);
        lead=new MooringLine(tower,metal,3,Silk,.084f,.038f);
        travel=new MooringLine(tower,metal,3,Silk,.079f,.014f);
        tail=new MooringLine(tower,metal,3,Silk,.083f,.018f);
        lead.Hide();travel.Hide();tail.Hide();
    }
    void DrawRope(Vector3 feet,Vector3? partner,float dt,float size,float swing){
        echoWeight.enabled=second.gameObject.activeSelf;
        striker.Swing(Quaternion.Euler(0,0,swing),bronze,feet,partner);
        // The knot reels into its fastening, not the centre of the loop.
        bool attached=landing.gameObject.activeSelf && size>.012f;
        Show(knot,attached);
        if(!attached){
            lead.Hide();travel.Hide();tail.Hide();
            return;
        }
        knot.localScale=Vector3.one*size;
        knot.localPosition=Hand+Y*(1.81f*size);
        var fixedEye=landing.TransformPoint(Guide);
        var rim=pan.TransformPoint(Roller);
        var pin=pan.TransformPoint(Hand-X*(1.132f*size)-Y*.075f);
        lead.Step(clapper.TransformPoint(-X*.791f-Z*.426f),fixedEye,feet,partner,dt,-Y*3.46f);
        travel.Step(fixedEye,rim,feet,partner,dt,-X*2.6f);
        tail.Step(rim,pin,feet,partner,dt,-Y*4);
    }
}
