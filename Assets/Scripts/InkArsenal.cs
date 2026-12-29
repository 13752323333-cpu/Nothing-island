using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Rigid weapons are drawn from the two animated hand positions. No hit
// colliders or physics bodies are added to the traveller. Each weapon is
// forged once per world. Both travellers share the same meshes and material.
internal sealed class InkArsenal : System.IDisposable {
    readonly Mesh[] shapes=new Mesh[InkWeapon.Count+1];
    readonly MeshFilter[] grips=new MeshFilter[4];
    Material metal;
    readonly static Color gold=C(0xeab45b),pearl=C(0xfff0ce),lacquer=C(0x483044),steel=C(0x91b7c2);

    internal void Hide(int first=-1){
        for(int i=first<0?0:first;i<(first<0?grips.Length:first+2);i++){
            var grip=grips[i];
            if(grip && grip.gameObject.activeSelf)grip.gameObject.SetActive(false);
        }
    }
    public void Dispose(){
        foreach(var grip in grips)if(grip)IslandResources.Free(grip.gameObject);
        foreach(var mesh in shapes)IslandResources.Free(mesh);
        IslandResources.Free(metal);
    }
    MeshFilter Grip(int i,int id,Transform root){
        if(!metal)metal=new Material(Resources.Load<Shader>("DewJewel")){name="七岛兵器 · 玉金"};
        if(!shapes[id])shapes[id]=Forge(id);
        if(!grips[i]){
            var go=new GameObject(i%2==0?"握兵 · 左":"握兵 · 右");
            grips[i]=go.AddComponent<MeshFilter>();
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=metal;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var hand=grips[i];
        if(hand.transform.parent!=root)hand.transform.SetParent(root,false);
        if(hand.sharedMesh!=shapes[id])hand.sharedMesh=shapes[id];
        if(!hand.gameObject.activeSelf)hand.gameObject.SetActive(true);
        return hand;
    }
    internal void Pose(Spirit actor,InkDuel fight,float time,bool visiting=false){
        int first=visiting?2:0;
        var hands=actor?.Signs;
        bool battle=fight?.Active==true;
        if(hands==null || !actor.root || !actor.root.gameObject.activeInHierarchy || hands.hold.Held ||
            battle && fight.Retry>0 || hands.Pulse>.09f && hands.Last>0){Hide(first);return;}
        var gear=battle?fight.Arts:hands.Gear;
        int id=gear.Weapon;
        bool block=battle?fight.Blocking:hands.defense.Held;
        bool hit=hands.Pulse>0 && hands.Last==0;
        if(id==0 || !battle && !block && !hit && !hands.dodge.Active && (hands.Show<2 || hands.Last!=0)){Hide(first);return;}
        if(id!=InkWeapon.Twins && grips[first+1] && grips[first+1].gameObject.activeSelf)grips[first+1].gameObject.SetActive(false);
        float u=hit?Clamp01(1-hands.Pulse/.48f):1;
        float wind=hit?Sin(PI*Clamp01(u*3.9f)):0;
        float strike=hit?SmoothStep(0,1,InverseLerp(.11f,.42f,u))*(1-SmoothStep(0,1,InverseLerp(.49f,.96f,u))):0;
        bool longArm=id is InkWeapon.Staff or InkWeapon.Spear;
        for(int i=0;i<(id==InkWeapon.Twins?2:1);i++){
            float s=i==0?-1:1;
            var arm=Grip(first+i,id,actor.root).transform;
            var start=new Vector3(s*.41f,.78f,.66f);
            var end=new Vector3(s*.49f,.05f,1.25f);
            if(id==InkWeapon.Bow){start=new Vector3(-.29f,1,.05f);end=Vector3.up;}
            else if(id==InkWeapon.Fan){start=new Vector3(-.73f,.7f,.33f);end=new Vector3(-.5f,.29f,1);}
            else if(longArm){start=new Vector3(-.38f,.8f,.77f);end=new Vector3(-.22f,.19f,1);}
            else if(id==InkWeapon.Hammer){start=new Vector3(-.52f,.32f,.72f);end=new Vector3(-.32f,-.11f,1);}
            bool active=id!=InkWeapon.Twins || hands.Beat>=3 || hands.Beat==i+1;
            Vector3 axis=Vector3.Lerp(start,end,active?strike:0);
            axis+=new Vector3(s*.42f,.23f,-.23f)*wind;
            if(hit && hands.Beat<4){
                float cut=SmoothStep(0,1,InverseLerp(.1f,.68f,u));
                float swing=Sin(PI*Clamp01(u*1.21f));
                if(id==InkWeapon.Sword){
                    float b=Lerp(-1.17f,1.18f,cut);
                    Vector3 edge=hands.Beat==1?new Vector3(Sin(b),.18f*Sin(b),Cos(b)):
                        hands.Beat==2?new Vector3(-.64f*Sin(b),.84f*Sin(b),Cos(b)):
                        new Vector3(.14f,-Sin(b),Cos(b));
                    axis=Vector3.Lerp(axis,edge,swing);
                }
                if(id==InkWeapon.Twins){
                    float b=Lerp(1.12f,-.93f,cut);
                    axis=Vector3.Lerp(axis,new Vector3(s*Sin(b),Sin(b)*(hands.Beat==2?-1:1),Cos(b)),swing);
                }
                if(id==InkWeapon.Hammer)axis=Vector3.Lerp(axis,new Vector3(-.19f,1.18f-1.95f*cut,.71f),swing);
                if(id==InkWeapon.Spear)axis=Vector3.Lerp(axis,new Vector3(.09f,.03f,1),strike);
            }
            if(hands.dodge.Active)axis=new Vector3(s*.51f,.14f,-.88f);
            else if(block && !(hit && hands.riposte))axis=new Vector3(-s*.48f,.9f,.22f);
            axis=actor.root.TransformDirection(axis.normalized);
            var facing=id==InkWeapon.Bow?actor.root.right:actor.root.forward;
            var normal=Vector3.ProjectOnPlane(facing,axis);
            if(normal.sqrMagnitude<.018f)normal=Vector3.Cross(axis,actor.root.right);
            var rot=Quaternion.LookRotation(normal.normalized,axis);
            arm.SetPositionAndRotation(actor.Palm(i)+actor.root.forward*.022f,rot);
            arm.localScale=Vector3.one*(actor.Male?1.07f:1);
        }
        metal.SetFloat("_DewTime",time);
    }
    internal static Mesh Forge(int id){
        var m=new ForestMesh(436+id);
        var jade=C(InkWeapon.Rack[id].Hue);
        Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        void Rod(Vector3 a,Vector3 b,float start,float end,Color tint,int kind=1,int sides=9)=>
            m.Tube(a,b,start,end,tint,sides,kind,false);
        void Gem(Vector3 p,float r,Color tint)=>Rod(p-Y*r,p+Y*r*.06f,.004f,r,tint,3,7);
        void Ring(Vector3 center,Vector3 x,Vector3 y,float radius,float width,Color tint){
            Vector3 last=center+radius*x;
            for(int i=1;i<=16;i++){
                float u=2*PI*i/16;
                var next=center+radius*(Cos(u)*x+Sin(u)*y);
                Rod(last,next,width,width,tint,1,6);
                last=next;
            }
        }
        void Jewel(Vector3 center,float r){
            Gem(center,r,jade);Rod(center,center+Y*r,r,.003f,jade,3,7);
        }
        void Blade(float low,float length,float w){
            var at=Y*low;
            // A diamond-section blade with a narrow glint along the ridge.
            for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2){
                var edge=X*w*s;var ridge=Z*w*.32f*t;
                var neck=at+Y*(length*.8f);
                m.Quad(at+edge,at+ridge,neck+ridge*.6f,neck+edge*.67f,t*s>0?pearl:steel,1);
                m.Quad(neck+edge*.67f,neck+ridge*.6f,at+Y*length,at+Y*length-X*s*.004f,jade,1);
            }
            Rod(at,at+Y*length*.92f,w*.37f,.003f,jade,3,6);
        }
        bool pole=id is InkWeapon.Spear or InkWeapon.Staff;
        float butt=pole?-.54f:id==InkWeapon.Hammer?-.29f:-.158f;
        float crown=pole?.97f:id==InkWeapon.Hammer?.66f:.15f;
        Rod(Y*butt,Y*crown,.025f,.021f,lacquer,4,10);
        for(int i=0;i<5;i++)Ring(Y*(-.092f+.046f*i),X,Z,.023f,.0043f,i%2==0?jade:gold);
        Rod(Y*(butt-.03f),Y*(butt+.02f),.023f,.035f,gold);
        Jewel(Y*(butt-.04f),.035f);
        if(id is InkWeapon.Sword or InkWeapon.Twins){
            for(int i=-1;i<=1;i+=2){
                var tip=X*(i*.149f)+Y*.19f;
                Rod(Y*.123f,tip,.032f,.012f,gold);
                Rod(Y*.111f,tip-Y*.057f,.017f,.006f,jade,2);Jewel(tip,.019f);
            }
            Blade(.137f,id==InkWeapon.Sword?.884f:.54f,.051f);
            Jewel(Y*.15f,.052f);
        }else if(id==InkWeapon.Fan){
            Vector3 Ray(float a)=>Y*Cos(a)+X*Sin(a);
            const int n=16;
            for(int i=0;i<=n;i++){
                float u=-1.17f+2.34f*i/n;
                Vector3 v=Ray(u),fold=Z*(i%2==0?.028f:-.028f);
                Rod(-Y*.077f,v*.584f+fold,.009f,.006f,i==0 || i==n?gold:lacquer);
                if(i==n)break;
                Vector3 b=Ray(u+2.34f/n);
                m.Quad(v*.245f+fold*.5f,b*.245f-fold*.5f,b*.56f-fold,v*.56f+fold,
                    Color.Lerp(jade,pearl,i%2==0?.22f:.59f),5);
                Rod(v*.55f+fold,b*.55f-fold,.011f,.011f,gold);
                Rod(v*.36f+fold*.75f,b*.36f-fold*.75f,.006f,.006f,gold);
            }
        }else if(id==InkWeapon.Spear){
            Blade(.936f,.456f,.073f);Jewel(Y*.94f,.051f);
            for(int s=-1;s<=1;s+=2){
                Rod(Y*.89f,Y*1.10f+X*s*.112f,.031f,.002f,gold);
                Rod(Y*.9f,Y*.643f+X*s*.081f,.024f,.004f,jade,5);
            }
        }else if(id==InkWeapon.Hammer){
            var at=Y*.68f;
            m.Box(at,new Vector3(.29f,.247f,.214f),lacquer,4,false);
            for(int i=-1;i<=1;i+=2){
                Rod(at+X*i*.086f,at+X*i*.208f,.171f,.155f,gold,1,8);
                Rod(at+X*i*.2f,at+X*i*.23f,.161f,.15f,steel,1,8);
                var p=at+Z*i*.113f;
                Ring(p,X,Y,.087f,.018f,gold);Jewel(p,.068f);
            }
        }else if(id==InkWeapon.Bow){
            for(int s=-1;s<=1;s+=2){
                Vector3 a=Y*s*.095f;
                for(int k=1;k<=12;k++){
                    float f=k/12f;
                    var b=Y*s*(.095f+.67f*f)-X*(.197f*f*f+.065f*Sin(PI*f));
                    Rod(a,b,.03f-.016f*f,.028f-.016f*f,k%4==0?gold:jade,1,7);a=b;
                }
                Jewel(a,.03f);
                Rod(a,-X*.34f,.004f,.004f,pearl,2,5);
            }
        }else{
            var hub=Y*1.116f;
            Ring(hub,X,Y,.158f,.019f,gold);
            Ring(hub,(X+Z).normalized,Y,.128f,.009f,jade);
            Jewel(hub,.083f);
            for(int i=-1;i<=1;i+=2){
                var v=hub+X*i*.209f;
                Rod(hub-Y*.204f,v,.026f,.007f,gold);
                Rod(v,v-Y*.17f,.009f,.005f,jade,5);
                Jewel(v-Y*.178f,.025f);
            }
        }
        var mesh=m.Bake("七岛兵器 · "+InkWeapon.Rack[id].Name);
        mesh.RecalculateBounds();
        return mesh;
    }
}
