using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Resolve settings from animated joints after banking and posing. The
// portrait, local player and water reflection each own their transforms.
internal sealed class DewDress {
    readonly bool portrait;
    public DewDress(bool portrait=false){this.portrait=portrait;}
    readonly Transform[] pieces=new Transform[4];
    readonly int[] showing={-1,-1,-1,-1};
    SkinnedMeshRenderer wings,face;
    int effect=-1,outfit=-1;
    Transform collar;
    Transform earrings;
    TravelerRig model;
    public Vector3 Wrist {get;private set;}
    public Quaternion WristFrame {get;private set;}
    public Vector3 Crown {get;private set;}
    public void Pose(Spirit body,DewCraft art,DewLedger data,int preview=-1,int sample=-1,int costume=-1){
        var worn=data.worn;
        var rig=body.CostumeRig;
        if(rig!=model){
            model=rig;wings=face=null;effect=outfit=-1;
            for(int i=0;i<showing.Length;i++)showing[i]=-2;
            foreach(var skin in rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(skin.name=="Wings")wings=skin;
                if(skin.name=="Face")face=skin;
            }
        }
        int look=costume<0?data.outfit:costume;
        if(outfit!=look){
            outfit=look;
            rig.wardrobe.Dress(look,body.Male);
            DewCraft.Release(collar);
            collar=look==0?null:art.Collar(look,body);
            if(showing[3]<0)showing[3]=-2;
        }
        if(collar){
            // A brooch includes its own shoulder mantle. Give it priority
            // over the built-in yoke without changing the selected relic.
            bool visible=(preview>=6 && preview<9?preview:worn[2])<0;
            if(collar.gameObject.activeSelf!=visible)collar.gameObject.SetActive(visible);
            if(visible)collar.SetPositionAndRotation(rig.neck.bone.position,rig.chest.Frame);
        }
        int makeup=sample<0?data.makeup:sample;
        if(makeup!=effect){
            effect=makeup;
            MaterialPropertyBlock pigment=null;
            if(effect==1){
                pigment=new MaterialPropertyBlock();
                pigment.SetFloat("_Rose",1);
            }
            if(face)face.SetPropertyBlock(pigment,0);
            DewCraft.Release(earrings);
            earrings=effect==1 || effect==3 || effect==4?art.Ornament(8+effect,body):null;
        }
        for(int i=0;i<4;i++){
            int id=preview>=0 && preview/3==i?preview:worn[i];
            if(id==showing[i])continue;
            showing[i]=id;
            if(i==3){
                DewCraft.Release(pieces[3]);
                pieces[3]=id<9?null:art.WingJewel(id,body);
                if(wings){
                    MaterialPropertyBlock tint=null;
                    if(id>=0 || outfit>0){
                        tint=new MaterialPropertyBlock();
                        Color c=id>=0?C(DewLedger.Hues[id]):TravelOutfit.All[outfit].wing;
                        c.a=id>=0?.83f:.69f;
                        tint.SetColor("_WingDye",c);
                    }
                    wings.SetPropertyBlock(tint,0);
                }
            }else{
                DewCraft.Release(pieces[i]);pieces[i]=id<0?null:art.Ornament(id,body);
            }
        }
        if(portrait || pieces[0]){
            var arm=rig.sides[0];
            var hand=arm.palm.bone.position;
            var elbow=arm.forearm.bone.position;
            Wrist=Vector3.Lerp(hand,elbow,.16f);
            var up=(elbow-hand).normalized;
            WristFrame=Quaternion.LookRotation(Vector3.ProjectOnPlane(arm.forearm.Frame*Vector3.forward,up),up);
            if(pieces[0])pieces[0].SetPositionAndRotation(Wrist,WristFrame);
        }
        if(portrait || pieces[1] || earrings){
            var head=rig.head.bone.position;
            var axis=rig.head.Frame;
            if(portrait)Crown=head+axis*(new Vector3(0,.299f,.013f)*DewCraft.HeadScale(body));
            if(pieces[1])pieces[1].SetPositionAndRotation(head,axis);
            if(earrings)earrings.SetPositionAndRotation(head,axis);
        }
        if(pieces[2])pieces[2].SetPositionAndRotation(rig.neck.bone.position,rig.chest.Frame);
        if(pieces[3]){
            var rotation=rig.chest.Frame;
            var clasp=rig.neck.bone.position+rotation*new Vector3(0,-.098f,body.Male?-.168f:-.149f);
            pieces[3].SetPositionAndRotation(clasp,rotation*Quaternion.Euler(0,180,0));
        }
    }
}

// An isolated portrait camera lets the player inspect a bracelet without
// changing the equipped item, the real traveler, or the world camera.
internal sealed class DewPortrait : System.IDisposable {
    readonly Spirit model;
    readonly Camera lens;
    readonly DewDress dress=new DewDress(true);
    readonly DewSwarm swarm=new DewSwarm();
    public readonly RenderTexture image;
    Texture2D swatches;
    internal Texture2D OutfitIcons=>swatches?swatches:swatches=SatchelArt.OutfitIcons();
    Transform friend,display,cloth;
    Bounds displayBounds;
    int pet=-1,displayId=-1;
    float displayAngle=float.NaN;
    public DewPortrait(bool male){
        model=new Spirit(male);
        foreach(var t in model.root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=24;
        lens=new GameObject("试衣镜").AddComponent<Camera>();
        lens.cullingMask=1<<24;lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=new Color(.065f,.21f,.25f);
        lens.nearClipPlane=.019f;lens.farClipPlane=19;lens.fieldOfView=32;
        image=new RenderTexture(720,816,24){name="试穿",antiAliasing=2};
        lens.targetTexture=image;lens.enabled=false;
    }
    void CloseCase(){
        displayAngle=float.NaN;
        if(display && display.gameObject.activeSelf)display.gameObject.SetActive(false);
        if(cloth && cloth.gameObject.activeSelf)cloth.gameObject.SetActive(false);
    }
    public void Inspect(DewCraft art,int item,float angle){
        // The standalone piece is still until the player turns or changes
        // it. Reuse the last image, unless the render target was lost.
        if(displayId==item && angle==displayAngle && image.IsCreated()){
            lens.enabled=false;return;
        }
        displayAngle=angle;
        lens.enabled=true;model.root.gameObject.SetActive(false);
        if(friend)friend.gameObject.SetActive(false);
        swarm.Hide();
        if(!cloth)cloth=art.Velvet(lens.transform);
        cloth.gameObject.SetActive(true);
        if(displayId!=item){
            DewCraft.Release(display);
            displayId=item;display=item>=9?art.WingJewel(item,model):art.Ornament(item,model,true);
            display.SetParent(art.root,false);display.localScale=Vector3.one;
            displayBounds=display.GetComponent<MeshFilter>().sharedMesh.bounds;
        }
        display.gameObject.SetActive(true);
        var e=displayBounds.extents;
        float radius=Max(Max(e.x,e.z),e.y);
        float distance=Max(.12f,radius*(item==4?5.52f:item==3?4.65f:4.94f));
        var focus=Vector3.down*40;
        var tilt=Quaternion.Euler(item<3?26:item==3?32:13,0,item==4?-14:0);
        var turn=Quaternion.Euler(0,angle+(item<3?63:item==4?-64:-9),0);
        var rotation=tilt*turn;
        display.SetPositionAndRotation(focus-rotation*displayBounds.center,rotation);
        lens.transform.SetPositionAndRotation(focus+new Vector3(0,-distance*.029f,distance),Quaternion.Euler(0,180,0));
    }
    public void Show(DewCraft art,DewLedger data,int item,float angle,float t,bool full,bool equipped){
        CloseCase();
        lens.enabled=true;
        model.root.gameObject.SetActive(true);
        if(friend)friend.gameObject.SetActive(false);
        var at=Vector3.down*40;
        int slot=item/3;
        bool closeWrist=!full && slot==0;
        model.Put(at,closeWrist?0:angle,0,0,closeWrist?1.1f:t,at.y);
        if(closeWrist){
            // Lift the forearm away from the dress so a full turn of the
            // macro camera cannot take it through the torso or sleeve.
            var arm=model.CostumeRig.sides[0];
            arm.arm.Rotate(Quaternion.Euler(-36,0,-39));
            arm.forearm.Rotate(Quaternion.Euler(-27,0,0));
            arm.palm.Rotate(Quaternion.identity);
        }
        dress.Pose(model,art,data,equipped?-1:item);
        swarm.Hide();
        Vector3 center=at+Vector3.up*1.03f,offset=new Vector3(0,.07f,3.99f);
        var up=Vector3.up;
        if(!full)switch(slot){
            case 0:
                center=dress.Wrist;
                up=dress.WristFrame*Vector3.up;
                offset=dress.WristFrame*Quaternion.Euler(0,-angle,0)*new Vector3(-.189f,.042f,.048f);
                break;
            case 1:
                center=dress.Crown-Vector3.up*(.081f*DewCraft.HeadScale(model));
                offset=new Vector3(item==4?.65f:.08f,.28f,1.28f)*DewCraft.HeadScale(model);
                break;
            case 2:
                center=model.CostumeRig.neck.bone.position+Vector3.up*.023f;
                offset=new Vector3(.166f,.265f,1.45f);
                break;
            case 3:
                center=model.CostumeRig.neck.bone.position+Vector3.down*.136f;
                offset=new Vector3(.18f,.11f,-1.58f);
                break;
        }
        lens.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset,up));
    }
    internal static void OutfitFrame(Spirit traveler,bool detail,out Vector3 center,out Vector3 offset){
        // Compensate for the hover pose and the two rigs' different heights.
        center=traveler.root.position;
        center.y=traveler.CostumeRig.neck.bone.position.y-(detail?.168f:traveler.Male?.472f:.453f);
        float distance=detail?(traveler.Male?2.56f:2.48f):(traveler.Male?3.89f:3.72f);
        offset=new Vector3(0,.076f,distance);
    }
    public void Outfit(DewCraft art,DewLedger data,int id,float angle,float t,bool detail=false){
        CloseCase();
        lens.enabled=true;
        model.root.gameObject.SetActive(true);
        if(friend)friend.gameObject.SetActive(false);
        swarm.Hide();
        var at=Vector3.down*40;
        model.Put(at,angle,0,0,t,at.y);
        dress.Pose(model,art,data,costume:id);
        OutfitFrame(model,detail,out var center,out var offset);
        lens.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
    }
    public void Makeup(DewCraft art,DewLedger data,int sample,float angle,float t){
        CloseCase();
        lens.enabled=true;
        model.root.gameObject.SetActive(true);
        if(friend)friend.gameObject.SetActive(false);
        var at=Vector3.down*40;
        model.Put(at,angle,0,0,t,at.y);
        dress.Pose(model,art,data,-1,sample);
        var center=dress.Crown-Vector3.up*(.175f*DewCraft.HeadScale(model));
        var offset=new Vector3(0,.023f,1.46f)*DewCraft.HeadScale(model);
        lens.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
        swarm.Preview(art,sample,center,t,DewCraft.HeadScale(model));
    }
    public void Companion(DewCraft art,int id,float t){
        CloseCase();
        lens.enabled=true;model.root.gameObject.SetActive(false);swarm.Hide();
        if(pet!=id){
            DewCraft.Release(friend);friend=art.Pet(id);pet=id;
            friend.gameObject.layer=24;
        }
        friend.gameObject.SetActive(true);
        var at=Vector3.up*1900;
        var facing=Quaternion.Euler(0,(id==5?51:21)+12*Sin(t*1.3f),0);
        var bounds=friend.GetComponent<MeshFilter>().sharedMesh.bounds;
        var size=Vector3.Scale(bounds.size,friend.localScale);
        var center=bounds.center;
        if(id==4)center.y+=.291f;
        friend.SetPositionAndRotation(at-facing*Vector3.Scale(center,friend.localScale),facing);
        var offset=new Vector3(0,.16f,1)*Max(size.x*2.53f,size.y*2.33f,size.z*2.27f);
        lens.transform.SetPositionAndRotation(at+offset,Quaternion.LookRotation(-offset));
    }
    public void Hide(){if(lens)lens.enabled=false;swarm.Hide();CloseCase();}
    public void Dispose(){
        Hide();if(lens){lens.targetTexture=null;IslandResources.Free(lens.gameObject);}
        if(swatches)IslandResources.Free(swatches);
        if(image){image.Release();IslandResources.Free(image);}
        DewCraft.Release(model.root);DewCraft.Release(friend);DewCraft.Release(display);swarm.Dispose();
    }
}
