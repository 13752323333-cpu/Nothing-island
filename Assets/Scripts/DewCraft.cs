using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Shared local-space patterns. One mesh per design, including when the
// same piece is placed eight times, gifted to a shore or tried on.
internal sealed partial class DewCraft : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Bark=C(0x773f35),Oak=C(0xb8663a),Beam=C(0xe29856),Pale=C(0xffe4ae),
        Tile=C(0x206966),Leaf=C(0x69ba71),Mint=C(0xa3efd1),Gold=C(0xffba3e),
        Rose=C(0xff7795),Ink=C(0x382631),Sea=C(0x3486a5);
    readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
    readonly Material bell=new Material(Resources.Load<Shader>("MoonBell"));
    readonly Material paint=new Material(Resources.Load<Shader>("ShoreKin"));
    readonly Material wood=new Material(Resources.Load<Shader>("DewWood"));
    readonly Material aurora=new Material(Resources.Load<Shader>("DewLight"));
    readonly Material jewels=new Material(Resources.Load<Shader>("DewJewel"));
    readonly Material[] silkWings=new Material[3];
    public readonly Transform root=new GameObject("雨后的世界").transform;
    public DewCraft(){
        paint.SetFloat("_Ease",1);paint.SetFloat("_Lift",.84f);
        paint.SetColor("_Tint",new Color(.32f,.26f,.17f));
    }
    public void TimeOfDay(float time){
        if(sprigPaint)sprigPaint.SetFloat("_WindTime",time);
        bell.SetFloat("_WindTime",time);
        paint.SetFloat("_WindTime",time);aurora.SetFloat("_WeatherTime",time);
        for(int i=0;i<silkWings.Length;i++)if(silkWings[i])silkWings[i].SetFloat("_DewTime",time);
    }
    public void Photos(DewAlbum pictures){
        wood.SetTexture("_Memories",pictures.page);
        wood.SetFloat("_Album",pictures.Visible);
    }
    public Transform Make(string key,Transform parent,System.Action<ForestMesh> build,Vector3 at=default,bool timber=false,Material finish=null){
        if(!shapes.TryGetValue(key,out var shape)){
            var m=new ForestMesh(714);
            build(m);shape=m.Bake(key);shapes.Add(key,shape);
            // Rigid jewellery is framed to its exact size. Remove the
            // wind margin once, before sharing it with the mirror.
            if(finish==jewels)shape.RecalculateBounds();
        }
        var obj=new GameObject(key);
        var t=obj.transform;
        t.SetParent(parent?parent:root,false);t.localPosition=at;
        obj.AddComponent<MeshFilter>().sharedMesh=shape;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=finish?finish:timber?wood:paint;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    public static void Release(Transform t){
        if(!t)return;
        t.gameObject.SetActive(false);
        IslandResources.Free(t.gameObject);
    }
    public void Dispose(){
        Release(root);
        foreach(var shape in shapes.Values)IslandResources.Free(shape);
        IslandResources.Free(bell);IslandResources.Free(paint);IslandResources.Free(wood);IslandResources.Free(aurora);
        IslandResources.Free(jewels);
        IslandResources.Free(sprigPaint);HerbGarden.ClearShade();
        foreach(var wing in silkWings)if(wing)IslandResources.Free(wing);
    }
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static void Blossom(ForestMesh m,Vector3 o,float r,Color c,bool vertical=false){
        for(int k=0;k<5;k++){
            float a=k*PI*.4f;
            var d=X*Cos(a)+(vertical?Y:Z)*Sin(a);
            m.Oval(o+d*r*.64f,(vertical?V(.5f,.5f,.17f):V(.5f,.23f,.5f))*r,c,1,7,4);
        }
        m.Oval(o+(vertical?Z:Y)*r*.17f,Vector3.one*r*.38f,Gold,3,7,4);
    }
    static void Lantern(ForestMesh m,Vector3 o,float r){
        m.Oval(o,V(.88f,1,.88f)*r,C(0xff9e40),3,12,7);
        for(int i=-1;i<=1;i+=2){
            var cap=o+Y*(i*r*.92f);
            m.Tube(cap,cap+Y*i*r*.15f,r*.63f,r*.49f,Bark,12);
            m.Hoop(o+Y*i*r*.58f,X,Z,r*.75f,.043f*r,Gold,1,16);
        }
        m.Tube(o-Y*r,o-Y*r*1.73f,.03f*r,.13f*r,Rose);
    }
    static void Frame(ForestMesh m,Vector3 o,float width,float height,float depth,Color shade){
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            var q=o+V(i*width*.43f,0,j*depth*.41f);
            m.Tube(q,q+Y*height,.05f,.066f,shade);
        }
        m.Box(o+Y*height,V(width,.09f,depth),Beam);
    }
    static void Tree(ForestMesh m,Vector3 o,float h){
        m.Tube(o,o+Y*h*.78f,.079f*h,.04f*h,Pale,12);
        for(int k=0;k<8;k++){
            var d=Rad(k*2.4f);
            var tip=o+h*(Y*(.57f+.064f*k)+d*(.3f-.027f*k));
            m.Tube(o+Y*h*(.26f+.057f*k),tip,h*.032f,h*.008f,Pale);
            m.Crown(tip,V(.179f,.115f,.155f)*h,k%2==0?Leaf:Mint);
            for(int j=0;j<8;j++)m.Crown(tip+Rad(j*PI/4)*(.132f*h),V(.081f,.053f,.082f)*h,Color.Lerp(Leaf,Mint,j/8f),6);
            var q=tip+d*.12f*h-Y*.15f*h;
            m.Tube(tip,q,.009f,.008f,Gold,5);
            m.Box(q,V(.05f,.09f,.009f)*h,Pale);
            m.Box(q+Z*.006f*h,V(.033f,.006f,.004f)*h,Rose);
        }
    }
    public Transform Piece(int kind,Transform parent,Vector3 at,int turn=0,int bloom=0){
        if(kind==0)return null;
        var t=Make(DewLedger.Furniture[kind]+(kind==1?bloom.ToString():""),parent,m=>Furnish(m,kind,bloom),at,true);
        t.localRotation=Quaternion.Euler(0,90*turn,0);
        if(kind==8)HangSwing(t);
        return t;
    }
    static void Furnish(ForestMesh m,int kind,int bloom){
        switch(kind){
        case 1:
            m.Tube(Vector3.zero,Y*.28f,.56f,.71f,Oak,14);
            m.Tube(Y*.28f,Y*.31f,.63f,.61f,Bark,14);
            m.Hoop(Y*.23f,X,Z,.694f,.043f,Beam,1,16);
            for(int k=0;k<13;k++){
                var d=Rad(k*2.4f);
                var at=d*(.13f*Sqrt(k))+Y*.3f;
                var bud=at+Y*(.17f+.13f*bloom+.17f*Sin(k))+.11f*d;
                m.Tube(at,bud,.019f,.012f,Tile,5);
                m.Oval(Vector3.Lerp(at,bud,.5f),V(.12f,.06f,.087f),Leaf,1,7,4);
                if(bloom>0)Blossom(m,bud,.085f+bloom*.021f,k%3==0?Pale:k%3==1?Rose:Gold);
            }
            break;
        case 2:
            m.Tube(Vector3.zero,Y*2.25f,.085f,.048f,Tile);
            m.Tube(Y*2.2f-X*.64f,Y*2.2f+X*.64f,.055f,.066f,Beam);
            for(int j=-2;j<=2;j++){
                var u=Y*2.2f+X*j*.26f;
                var v=u-Y*(.47f+.076f*Abs(j));
                m.Tube(u,v,.011f,.011f,Bark,5);
                m.Tube(v,v-Y*(.71f-.14f*Abs(j)),.061f,.077f,Gold);
                m.Oval(v,Vector3.one*.097f,Mint,3);
            }
            break;
        case 3:
            Frame(m,Vector3.zero,1,.52f,.86f,Bark);
            m.Oval(Y*.61f,V(.51f,.121f,.41f),Mint,1);
            for(int i=-3;i<=3;i++)m.Tube(V(.137f*i,.52f,.35f),V(.15f*i,1.37f-.026f*i*i,.47f),.06f,.08f,Oak);
            break;
        case 4:Tree(m,Vector3.zero,2.9f);break;
        case 5:
            m.Tube(Vector3.zero,Y*2.1f,.071f,.044f,Bark);
            m.Tube(Y*2.04f,Y*2.04f+X*.61f,.057f,.04f,Beam);
            m.Tube(V(.52f,2.05f,0),V(.52f,1.68f,0),.016f,.016f,Gold);
            Lantern(m,V(.52f,1.41f,0),.33f);Blossom(m,Y*2.13f,.28f,Rose);
            break;
        case 6:
            m.Oval(Y*.46f,V(.84f,.79f,.74f),Oak,1);
            m.Oval(Y*.52f-Z*.54f,V(.52f,.55f,.23f),Ink,1);
            m.Oval(Y*.2f-Z*.72f,V(.51f,.13f,.29f),Pale,1);
            for(int j=-1;j<=1;j+=2){
                m.Oval(Y*1.34f+X*j*.21f,V(.164f,.436f,.154f),Pale,1);
                m.Oval(Y*1.38f+X*j*.21f-Z*.105f,V(.1f,.327f,.076f),Rose,1);
            }
            break;
        case 7:
            Frame(m,Vector3.zero,1.77f,.82f,.87f,Bark);
            for(int i=-1;i<=1;i++)m.Box(V(-.45f,.982f+i*.081f,0),V(.51f,.081f,.46f),i<0?Tile:i==0?Rose:Pale);
            m.Box(V(.18f,.881f,-.04f),V(.51f,.022f,.53f),Pale);
            Lantern(m,V(.65f,1.16f,.12f),.22f);
            break;
        case 8:
            for(int i=-1;i<=1;i+=2){
                m.Tube(X*.921f*i,V(i*.84f,2.66f,0),.11f,.093f,Bark);
                // Rope and board pivot together on the crossbar.
                Blossom(m,V(i*.84f,2.66f,-.09f),.244f,Rose,true);
            }
            m.Tube(V(-1.04f,2.64f,0),V(1.04f,2.64f,0),.097f,.081f,Beam);

            break;
        case 9:
            for(int i=0;i<3;i++)m.Tube(Rad(i*2.0944f)*.53f,Y*1.25f,.046f,.07f,Bark);
            var d1=V(.29f,.38f,.879f);
            for(int i=-1;i<=1;i++)m.Tube(Y*1.39f+d1*i*.48f,Y*1.39f+d1*(i+1)*.48f,.128f+.028f*i,.154f+.028f*i,i==0?Tile:Beam,16);
            m.Tube(Y*1.39f+d1*.96f,Y*1.39f+d1*.98f,.15f,.15f,Mint,12,3);
            break;
        case 10:
            m.Tube(Vector3.zero,Y*2.51f,.052f,.037f,Pale);
            for(int i=0;i<16;i++){
                var a=Y*2+Rad(i*PI/8)*1.08f;var b=Y*2+Rad((i+1)*PI/8)*1.08f;
                m.Facet(a,b,Y*2.49f,i%2==0?Sea:Tile,1);
                m.Tube(a,Y*2.49f,.016f,.013f,Pale,6);
                m.Oval(a,Vector3.one*.046f,Gold,3);
            }
            break;
        case 11:
            for(int i=-1;i<=1;i+=2)m.Tube(X*i*.84f,V(.84f*i,1.93f,0),.073f,.06f,Oak);
            for(int j=0;j<2;j++){
                var a=Y*(1.11f+.76f*j);
                m.Tube(a-X*.88f,a+X*.88f,.018f,.018f,Gold);
                for(int i=-1;i<=1;i++){
                    var b=a+X*i*.52f-Y*.27f;
                    m.Box(b,V(.42f,.52f,.04f),Pale);
                    m.Box(b-Z*.024f+Y*.038f,V(.36f,.35f,.014f),C(RainBell.Pigment(i+1+3*j)),11+i+3*j);
                    m.Oval(b+Y*.259f,Vector3.one*.049f,Gold,3);
                }
            }
            break;
        }
    }
}
