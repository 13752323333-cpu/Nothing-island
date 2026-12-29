using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    // Move the lens around the same short boom when the player comes to a
    // stop directly in front of someone. Never rotate the controls, the
    // capsule or the pose sent to the other traveller.
    readonly WitnessLens witnessLens=new WitnessLens();
    Vector3 ObserveNearby(Vector3 pivot,ref Vector3 back,float distance,float step){
        int id=-1;
        Vector3 subject=pivot;
        if(!aloft && !ride.Active && !duel.Active && trial==null && transfer<0 &&
            (!ritual.Talking || ritual.AtKey) && passage.Cover<.09f){
            if(LocalPrompt && !visitShore.SteppingOut){
                // At a stop, show both faces even if the traveller's wings
                // covered the resident on approach. Keep manual orbit free.
                id=90+villagers.Index;
                var actor=villagers.Actor;
                subject=actor.Foot+Vector3.up*(actor.scale*1.73f);
            }else if(deep.Active && deep.Story.InReach){
                id=70+deep.Isle;
                subject=deep.Encounter;
            }else if(current>=0 && kin.Island==current && visitShore.Site>=0 && !visitShore.SteppingOut){
                int site=visitShore.Site;
                id=current*9+site;
                subject=id==0?kin.Witness(site).Point:
                    kin.Sites[site]+Vector3.up*(site==3?1.35f:site==6?1.26f:site==8?.81f:1.06f);
            }else if(ByCaches && !takingPhoto && !dewOpen && !study.Showing){
                int slot=caches.InFrame(dew,p);
                if(slot>=0){
                    id=WitnessLens.FirstChest+current*DewLedger.CacheCount+slot;
                    subject=caches.boxes[slot].Foot+Vector3.up*.79f;
                }
            }
        }
        // Keep ordinary interactions and manual orbit in charge. At rest
        // the same gentle framing also shows a nearby animal bearing ink.
        if(id<0 && wash.Revealed && CanSeekInk && !aloft && !deep.Active && wash.Host.Body &&
            wash.Host.Body!=buddy && (wash.Host.Point-pivot).sqrMagnitude<6*6){
            id=80;subject=wash.Host.Point;
        }
        bool manual=MouseLooking||Input.GetKey(KeyCode.LeftArrow)||
            Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.DownArrow);
        float speed=Max(travelSpeed,Abs(up));
        float dt=menu||journalOpen?0:step;
        // Keep both ends of the boom on the correct side of the water.
        var offset=witnessLens.Sample(pivot,back,subject,distance,dt,id,speed,manual,out var direction,out float lens);
        back=direction;
        view.fieldOfView=lens;
        return offset;
    }
}

internal sealed class WitnessLens {
    internal const int FirstChest=100;
    int previous=-1;
    internal bool BesideResident=>previous>=90 && previous<97 && zoom>.118f;
    float swivel,pitch,zoom,hand;
    Vector3 lead;
    bool decided;
    int side;
    public void Clear(){
        previous=-1;swivel=pitch=zoom=hand=0;
        lead=Vector3.zero;decided=false;
    }
    // If an orbit crosses a trunk, favour a smaller angle or the opposite
    // shoulder. Normal camera collision still sweeps the final interpolated ray.
    static float Clearance(Vector3 pivot,Vector3 back,float distance,float turn){
        float free=distance;
        for(int i=1;i<=3;i++){
            Vector3 dir=Quaternion.AngleAxis(turn*(i/3f),Vector3.up)*back;
            free=Min(free,IslandContact.Reach(pivot,dir,distance,.27f));
        }
        return free;
    }
    float residentBend;
    // A clear boom does not guarantee that the traveller can see past
    // a lantern post or a door jamb. Check the face and the chest from
    // both shoulders before committing, once per undisturbed approach.
    void PortraitSide(Vector3 pivot,Vector3 back,float distance,Vector3 subject,float delta,float bend){
        float best=float.NegativeInfinity;
        float tilt=Clamp(.16f-back.y,-.17f,.23f);
        var face=subject+Vector3.up*.291f;
        int preferred=delta<0?-1:1;
        for(int i=0;i<8;i++){
            int sign=(i%2==0?1:-1)*preferred;
            float arc=(i/2) switch{0=>bend,1=>bend*.784f,2=>Min(64,bend+11),_=>bend*.61f};
            float turn=Clamp(delta-sign*arc,-66,66);
            var dir=(Quaternion.AngleAxis(turn,Vector3.up)*back+Vector3.up*tilt).normalized;
            float length=IslandContact.CameraReach(pivot,dir,distance);
            if(length<1.49f)continue;
            var eye=pivot+dir*length;
            if(Physics.Linecast(eye,face,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
            var gaze=face-eye;
            float angle=Vector3.Angle(gaze,pivot-eye);
            float space=Clearance(pivot,back,distance,turn);
            float merit=length+.53f*space+.113f*Min(22,angle)-i*.043f;
            if(Physics.SphereCast(eye,.153f,gaze.normalized,out _,gaze.magnitude,1<<IslandContact.Layer,
                QueryTriggerInteraction.Ignore))merit-=3;
            if(Physics.Linecast(eye,subject-Vector3.up*.34f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                merit-=1.71f;
            if(space<1.62f)merit-=2.31f;
            if(merit<=best)continue;
            best=merit;
            side=sign;
            residentBend=arc;
        }
        if(float.IsNegativeInfinity(best))residentBend=0;
    }
    public Vector3 Sample(Vector3 pivot,Vector3 back,Vector3 subject,float distance,float dt,
            int id,float speed,bool manual,out Vector3 direction,out float field){
        if(dt>0){
            if(id!=previous){
                decided=false;previous=id;
                if(id<0)hand=0;
            }
            hand=manual?2.35f:Max(0,hand-dt);
            Vector3 gap=subject-pivot;
            Vector3 flat=new Vector3(gap.x,0,gap.z);
            Vector3 front=new Vector3(-back.x,0,-back.z);
            float d=flat.magnitude;
            bool can=id>=0 && speed<1.6f && hand<=0 && d>.47f && d<12 &&
                Abs(gap.y)<Min(3.2f,d+1.1f) && front.sqrMagnitude>.3f;
            float amount=0,turn=0,tilt=0;
            Vector3 sight=Vector3.zero;
            if(can){
                float delta=Vector3.SignedAngle(front,flat,Vector3.up);
                // A chest sits much lower than a witness. Favour an
                // elevated shoulder angle inside the narrow rock shelter.
                bool resident=id>=90 && id<97;
                bool chest=id>=FirstChest;
                float bend=chest?Lerp(44,30,InverseLerp(1.18f,2.78f,d)):Lerp(61,33,InverseLerp(1.4f,5.6f,d));
                if(!decided && Abs(delta)<bend && speed<.94f){
                    side=delta>=0?1:-1;
                    float best=Clearance(pivot,back,distance,-side*bend+delta);
                    if(best<distance-.32f && Abs(delta)<21 &&
                        Clearance(pivot,back,distance,side*bend+delta)>best+.49f)side=-side;
                    if(resident)PortraitSide(pivot,back,distance,subject,delta,bend);
                    decided=!resident || residentBend>0;
                }
                if(decided){
                    amount=SmoothStep(0,1,InverseLerp(1.6f,.25f,speed))*
                        SmoothStep(0,1,InverseLerp(57,31,Abs(delta)))*
                        SmoothStep(0,1,InverseLerp(.47f,1.18f,d));
                    if(resident)bend=residentBend;
                    turn=Clamp(delta-side*bend,-66,66)*amount;
                    // The first hare sits below the lip of the bridge. Rise
                    // over it as we stop, keeping the player in the frame.
                    float height=id==0?Clamp(.19f-.18f*gap.y,.24f,.64f):chest?.39f:.16f;
                    tilt=Clamp(height-back.y,-.17f,id==0?.56f:.23f)*amount;
                    sight=Vector3.ClampMagnitude(gap*.49f,1.84f)*amount;
                    sight.y-=.135f*amount;
                }
            }
            float blend=1-Exp(-dt*(amount>0?4.48f:manual?22:11));
            swivel=Lerp(swivel,turn,blend);
            pitch=Lerp(pitch,tilt,blend);
            zoom=Lerp(zoom,amount,blend);
            lead=Vector3.Lerp(lead,sight,blend);
        }
        field=62-zoom*8.2f;
        direction=(Quaternion.AngleAxis(swivel,Vector3.up)*back+Vector3.up*pitch).normalized;
        return lead;
    }
}
