using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// A branch or spare beam carries each waterside window. The lacquered
// loop is over the pool, but the trunk and roots leave the dive lane clear.
internal sealed class SpringBough : System.IDisposable {
    readonly Material material=new Material(Resources.Load<Shader>("ShoreKin"));
    readonly Transform tree;
    readonly MooringLine silk;
    readonly Vector3 ring;
    internal readonly Vector3 center;
    static readonly Vector3 Y=Vector3.up;
    static Vector3 Bank(Vector3 water,int island){
        float best=float.MaxValue;
        Vector3 result=water;
        const int mask=1<<IslandContact.Layer;
        for(int j=0;j<48;j++){
            var side=Rad((j*2.399963f+.71f*island));
            float span=4.67f+j%7*.443f;
            var shore=water+side*span;
            if(!Physics.Raycast(shore+Y*1.09f,-Y,out var hit,9,mask,QueryTriggerInteraction.Ignore))continue;
            var origin=hit.point;
            if(Vector3.Dot(hit.normal,Y)<.55f)continue;
            float score=Abs(origin.y-water.y+.26f)+Abs(span-5.93f)*.41f+
                .69f*Abs(side.z)+.23f*side.x*Cos(island*5.3f);
            if(Physics.CheckCapsule(origin+Y*.67f,shore+Y*3.29f,.46f,mask,QueryTriggerInteraction.Ignore))
                score+=16;
            if(Physics.CheckCapsule(shore+Y*3.29f,water+Y*5.27f,.46f,mask,QueryTriggerInteraction.Ignore))
                score+=12;
            if(score<best){best=score;result=origin;}
        }
        if(best<float.MaxValue)return result;
        result=water+Vector3.right*5;
        float ground=IslandContact.Surface(result,1.4f);
        result.y=ground<water.y-9?water.y-3:ground;
        return result;
    }

    internal SpringBough(int island,Vector3 center){
        this.center=center;
        var water=center-Y*3.14f;
        var tint=C(RainBell.Pigment(island));
        var bark=Color.Lerp(C(0x69472f),tint,.126f);
        var leaf=Color.Lerp(C(0x467d57),tint,.31f);
        var tip=Color.Lerp(C(0xcad25b),tint,.42f);
        var gold=C(0xd69a48);
        var m=new ForestMesh(6723+island);
        float bend=Sin(water.x*.2f+water.z*.27f);
        Vector3 a,b,c;
        var end=Y*(5.82f+.25f*bend);
        bool growing=island==0 || island==2 || island==3;
        // Local attachment points match WaterGarden and the last post on
        // the secret cove's jetty. The moonship window is 1.85 m forward.
        switch(island){
            case 1: // Under the mill eave, outside the sweep of the wheel.
                a=new Vector3(-4.68f,8.01f,5.32f);b=Vector3.Lerp(a,end,.32f);
                c=Vector3.Lerp(a,end,.63f);
                break;
            case 2: // The second lantern fork of the banyan.
                a=new Vector3(1.89f,7.17f,4.28f);
                b=a+new Vector3(-.3f,.35f,-1.73f);
                c=new Vector3(-.13f,6.44f,.82f);
                break;
            case 3: // Continue the low branch of the flowering cherry.
                a=new Vector3(3.1f,4.72f,4.14f);
                b=new Vector3(2.1f,6.77f,3.8f);
                c=new Vector3(1.36f,6.21f,.84f);
                break;
            case 4: // Bolted beneath the front edge of the gallery.
                a=new Vector3(-1.21f,8.34f,3.68f);
                end.y=6.33f;
                b=Vector3.Lerp(a,end,.32f);c=Vector3.Lerp(a,end,.64f);
                break;
            case 5: // A slim spar passes between the two sails.
                a=new Vector3(.31f,6.22f,6.11f);
                end=new Vector3(.31f,5.79f,0);
                b=Vector3.Lerp(a,end,.333f);c=Vector3.Lerp(a,end,.667f);
                break;
            case 6: // The fishing rod is lashed below the pier light.
                var outwards=new Vector3(.79f,0,-.613f).normalized;
                a=outwards*7.02f+Y*1.76f+Vector3.Cross(Y,outwards)*(.72f*Sin(3.04f)-1.91f);
                b=a+Y*4.1f;c=Y*6.87f+outwards*2.83f;
                break;
            default:
                a=Bank(water,island)-water-Y*.31f;
                b=new Vector3(a.x,3.62f,a.z);
                c=new Vector3(a.x*.46f,6.92f+.42f*bend,a.z*.39f);
                break;
        }
        var axis=a;axis.y=0;
        var side=Vector3.Cross(axis,Y).normalized;
        if(growing)c+=side*(.35f+1.35f*bend);
        Vector3 Along(float u){
            float v=1-u;
            return a*(v*v*v)+3*u*v*v*b+3*u*u*v*c+u*u*u*end+
                side*(Sin(u*11.4f)*(growing?.126f:0)*Sin(PI*u));
        }
        var nodes=new Vector3[31];var radii=new float[nodes.Length];
        for(int j=0;j<nodes.Length;j++){
            float t=j/(nodes.Length-1f);
            nodes[j]=Along(t);
            radii[j]=growing?Lerp(.132f,.034f,Sqrt(t))+.052f*Exp(-31*t):Lerp(.097f,.042f,t);
        }
        m.Sweep(nodes,radii,bark,11,RelicWork.Timber,true,.16f);
        // The broken stub and shorter leaf fans keep the silhouette
        // asymmetric. The tips stop well above a swimmer's head.
        if(growing)for(int j=0;j<8;j++){
            float t=.264f+j*.091f;
            var root=Along(t);
            var away=side*(j%2==0?1:-1);
            var head=root+away*m.Range(.39f,.94f)+Y*m.Range(.151f,.36f)-axis*.039f;
            m.StemArc(root,root+Y*.23f+away*.19f,head,.048f,.012f,bark,7,RelicWork.Timber);
            for(int k=0;k<8;k++){
                var outwards=Rad(k*2.4f+j);
                var start=Vector3.Lerp(head,root,k*.039f);
                var length=outwards*m.Range(.083f,.307f)+away*.129f-Y*m.Range(.21f,.63f);
                m.Vane(start,length,Vector3.Cross(length,Y).normalized*.062f,
                    Y*.124f,leaf,k%3==0?tip:Color.Lerp(leaf,tip,.46f),RelicWork.Lining);
                if(island==3 && k%2==0)
                    m.Oval(start+length*.77f,Vector3.one*.073f,C(0xffc2bd),RelicWork.Lining,7,4);
            }
        }
        if(island==0)for(int k=0;k<17;k++){
            var d=Rad(k*2.4f);
            var start=a+d*m.Range(.13f,.393f);
            m.Vane(start,d*m.Range(.26f,.66f)+Y*m.Range(.58f,1.17f),
                Vector3.Cross(d,Y)*.079f,Y*.203f,leaf,tip,RelicWork.Lining);
        }
        if(!growing){
            var stay=island==5?new Vector3(.31f,9.49f,6.11f):
                island==1?new Vector3(-3.54f,8.03f,5.31f):
                island==4?new Vector3(.29f,8.27f,4.12f):a+Y*.34f;
            var tie=Along(island==6?.18f:.77f);
            if(island!=6)m.StemArc(stay,(stay+tie)*.5f-Y*.11f,tie,.026f,.022f,
                C(0xba8847),8,RelicWork.Braid);
            else m.Tube(stay,tie,.076f,.049f,bark,8,RelicWork.Timber,true);
            for(int j=1;j<=4;j++){
                float u=j*.014f;
                var dir=(Along(u+.01f)-Along(u)).normalized;
                m.SeaRing(Along(u),side.normalized,Vector3.Cross(side,dir).normalized,.106f,.024f,
                    j==1?gold:C(0x863c2b),RelicWork.Braid,14,6);
            }
        }
        for(int j=0;j<6;j++){
            float f=.95f+.008f*j;
            var tangent=(Along(f+.01f)-Along(f-.01f)).normalized;
            var radius=Vector3.Cross(tangent,side).normalized;
            m.SeaRing(Along(f),side,radius,.058f,.017f,j==1||j==4?gold:C(0xaa3925),RelicWork.Braid,13,5);
        }
        ring=water+end-Y*.158f;
        m.SeaRing(end-Y*.072f,side,Y,.091f,.021f,gold,RelicWork.Copper,20,6);
        // ShoreKin reserves motion 1 for swinging lanterns. The pole
        // and its colliding timbers stay fixed at their two attachments.
        m.Weight(0,0);
        material.SetColor("_Tint",tint);material.SetFloat("_Ease",1);
        tree=m.Place("潭边 · 悬窗",material,water,true);
        tree.gameObject.layer=IslandContact.MovingLayer;
        silk=new MooringLine(tree,material,RelicWork.Braid,C(0xc44d2b),.014f,.033f);
        Physics.SyncTransforms();
    }
    internal void Step(Transform charm,Vector3 player,Vector3? partner,float dt,float age){
        if(!tree.gameObject.activeSelf){tree.gameObject.SetActive(true);dt=-1;}
        material.SetFloat("_WindTime",age);
        silk.Step(ring,charm.TransformPoint(Y*1.064f),player,partner,dt,
            Vector3.right*(.71f*Sin(age*1.31f))-Y*5.7f);
    }
    internal void Hide(){
        if(tree && tree.gameObject.activeSelf){silk.Hide();tree.gameObject.SetActive(false);}
    }
    public void Dispose(){IslandResources.FreeMeshes(tree,true);IslandResources.Free(material);}
}
