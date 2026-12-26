using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class DewCraft {
    public Transform Ornament(int id,Spirit spirit){
        Color gem=C(DewLedger.Hues[id]);
        var t=Make(DewLedger.Clothes[id],spirit.root,m=>{
            if(id<3){
                // The jewel faces outwards on the left wrist.
                m.Hoop(Vector3.zero,X,Z,.053f,.007f,Gold,1);
                for(int j=0;j<12;j++){
                    var q=Rad(j*PI/6)*.054f;
                    if(id==1 && j%3==0)Blossom(m,q,.023f,gem,true);
                    else m.Oval(q,Vector3.one*(j%2==0?.015f:.011f),j%2==0?gem:Pale,1);
                }
                if(id==2)m.Hoop(Y*.034f,X,Z,.054f,.006f,gem,1);
                m.Oval(X*.066f,V(.019f,.027f,.024f),gem,1);
            }else if(id<6){
                float r=.226f;
                m.Hoop(Vector3.zero,X,Z,r,.012f,Gold,1);
                for(int k=0;k<16;k++){
                    var d=Rad(k*PI/8);
                    var q=d*r;
                    if(id==3)Blossom(m,q,.048f,k%2==0?gem:Rose,true);
                    if(id==4){
                        var top=q+d*.038f+Y*(k%2==0?.127f:.073f);
                        m.Tube(q,top,.013f,.004f,Gold);
                        m.Oval(top,V(.016f,.031f,.016f),Mint,1);
                    }
                    if(id==5 && Abs(d.x)>.68f){
                        m.Tube(q,q+Y*.124f,.009f,.006f,Bark);
                        Blossom(m,q+Y*(k%2==0?.115f:.051f),.057f,gem,true);
                        m.Oval(q-Y*.065f,V(.014f,.048f,.015f),Gold,3);
                    }
                }
            }else{
                // Layered scalloped collar, with a gold edge and clasp.
                Vector3 Fold(int k,float f){
                    var d=Rad(k*PI/20);
                    return d*(.115f+.124f*f)+Y*(.018f-f*(.117f+.036f*Cos(k*PI/2)+.17f*Max(0,-d.z)));
                }
                for(int k=0;k<40;k++){
                    var a=Fold(k,1);var b=Fold(k+1,1);
                    m.Quad(Fold(k,0),Fold(k+1,0),b,a,Color.Lerp(gem,Pale,.084f*(k%4)),1);
                    m.Tube(a,b,.009f,.009f,Gold,6);
                    if(k%4==0)m.Oval(a-Y*.021f,Vector3.one*.015f,Pale,3);
                }
                Blossom(m,V(0,-.083f,.201f),.057f,Pale,true);
            }
        });
        t.gameObject.layer=spirit.root.gameObject.layer;
        return t;
    }
}

// Resolve positions from animated bones after the flight bank. Keeping
// these meshes under the avatar also respects the close-up camera mask.
internal sealed class DewDress {
    readonly Transform[] pieces=new Transform[3];
    readonly int[] showing={-1,-1,-1,-1};
    SkinnedMeshRenderer wings,face;
    int faceLook=-1;
    TravelerRig model;
    public Vector3 Wrist {get;private set;}
    public Vector3 Crown {get;private set;}
    public void Pose(Spirit body,DewCraft art,DewLedger data,int preview=-1,int sample=-1){
        var worn=data.worn;
        var rig=body.CostumeRig;
        if(rig!=model){
            model=rig;wings=face=null;showing[3]=faceLook=-1;
            foreach(var skin in rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(skin.name=="Wings")wings=skin;
                if(skin.name=="Face")face=skin;
            }
        }
        int makeup=sample<0?data.makeup:sample;
        if(makeup!=faceLook && face){
            faceLook=makeup;
            MaterialPropertyBlock pigment=null;
            if(makeup>0){
                pigment=new MaterialPropertyBlock();
                pigment.SetVector("_Flower",new Vector4(makeup,body.Male?.529f:.494f,body.Male?.182f:.176f,0));
            }
            face.SetPropertyBlock(pigment,0);
        }
        for(int i=0;i<4;i++){
            int id=preview>=0 && preview/3==i?preview:worn[i];
            if(id==showing[i])continue;
            showing[i]=id;
            if(i==3){
                if(wings){
                    MaterialPropertyBlock tint=null;
                    if(id>=0){
                        tint=new MaterialPropertyBlock();
                        Color c=C(DewLedger.Hues[id]);c.a=.83f;
                        tint.SetColor("_WingDye",c);
                    }
                    wings.SetPropertyBlock(tint,0);
                }
            }else{
                DewCraft.Release(pieces[i]);pieces[i]=id<0?null:art.Ornament(id,body);
            }
        }
        var arm=rig.sides[0];
        var hand=arm.palm.bone.position;
        var elbow=arm.forearm.bone.position;
        Wrist=Vector3.Lerp(hand,elbow,.16f);
        var root=body.root;
        if(pieces[0])pieces[0].SetPositionAndRotation(Wrist,
            Quaternion.FromToRotation(root.up,(elbow-hand).normalized)*root.rotation);
        var neck=rig.neck.bone.position;
        var axis=Quaternion.FromToRotation(root.up,(rig.head.bone.position-neck).normalized)*root.rotation;
        Crown=rig.head.bone.position+axis*new Vector3(0,.299f,.013f);
        if(pieces[1])pieces[1].SetPositionAndRotation(Crown,axis);
        if(pieces[2])pieces[2].SetPositionAndRotation(neck,axis);
    }
}

// An isolated portrait camera lets the player inspect a bracelet without
// changing the equipped item, the real traveler, or the world camera.
internal sealed class DewPortrait : System.IDisposable {
    readonly Spirit model;
    readonly Camera lens;
    readonly DewDress dress=new DewDress();
    public readonly RenderTexture image;
    Transform friend;
    int pet=-1;
    public DewPortrait(bool male){
        model=new Spirit(male);
        foreach(var t in model.root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=24;
        lens=new GameObject("试衣镜").AddComponent<Camera>();
        lens.cullingMask=1<<24;lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=new Color(.065f,.21f,.25f);
        lens.nearClipPlane=.019f;lens.farClipPlane=8;lens.fieldOfView=32;
        image=new RenderTexture(480,544,24){name="试穿",antiAliasing=2};
        lens.targetTexture=image;lens.enabled=false;
    }
    public void Show(DewCraft art,DewLedger data,int item,float angle,float t,bool full,bool equipped){
        lens.enabled=true;
        model.root.gameObject.SetActive(true);
        if(friend)friend.gameObject.SetActive(false);
        var at=Vector3.up*1900;
        model.Put(at,angle,0,0,t,at.y);
        dress.Pose(model,art,data,equipped?-1:item);
        int slot=item/3;
        Vector3 center=at+Vector3.up*1.03f,offset=new Vector3(0,.07f,3.99f);
        if(!full)switch(slot){
            case 0:center=dress.Wrist;offset=new Vector3(-.54f,.077f,.183f);break;
            case 1:center=dress.Crown-Vector3.up*.1f;offset=new Vector3(.1f,.32f,1.78f);break;
            case 2:center=Vector3.Lerp(dress.Crown,at,.246f);offset=new Vector3(.25f,.25f,2.14f);break;
            case 3:offset=new Vector3(.44f,.24f,-4.48f);break;
        }
        lens.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
    }
    public void Makeup(DewCraft art,DewLedger data,int sample,float angle,float t){
        lens.enabled=true;
        model.root.gameObject.SetActive(true);
        if(friend)friend.gameObject.SetActive(false);
        var at=Vector3.up*1900;
        model.Put(at,angle,0,0,t,at.y);
        dress.Pose(model,art,data,-1,sample);
        Vector3 center=dress.Crown-Vector3.up*.247f,offset=new Vector3(0,.025f,1.23f);
        lens.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
    }
    public void Companion(DewCraft art,int id,float t){
        lens.enabled=true;model.root.gameObject.SetActive(false);
        if(pet!=id){
            DewCraft.Release(friend);friend=art.Pet(id);pet=id;
            friend.gameObject.layer=24;
        }
        friend.gameObject.SetActive(true);
        var at=Vector3.up*1900;
        var facing=Quaternion.Euler(0,(id==5?51:21)+12*Sin(t*1.3f),0);
        var bounds=friend.GetComponent<MeshFilter>().sharedMesh.bounds;
        var size=Vector3.Scale(bounds.size,friend.localScale);
        friend.SetPositionAndRotation(at-facing*Vector3.Scale(bounds.center,friend.localScale)+Vector3.up*.023f*Sin(t*3),facing);
        var offset=new Vector3(0,.16f,1)*Max(size.x*2.53f,size.y*2.33f,size.z*2.27f);
        lens.transform.SetPositionAndRotation(at+offset,Quaternion.LookRotation(-offset));
    }
    public void Hide(){if(lens)lens.enabled=false;}
    public void Dispose(){
        Hide();if(lens){lens.targetTexture=null;IslandResources.Free(lens.gameObject);}
        if(image){image.Release();IslandResources.Free(image);}
        DewCraft.Release(model.root);DewCraft.Release(friend);
    }
}
