using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// These checks also run in batch mode without the islands or a user save.
public static class TravelerChecks {
    internal static void RequireResources(){
        foreach(var shader in new[]{"Traveler","TravelerDawn"}){
            var s=Resources.Load<Shader>(shader);
            if(!s || ShaderUtil.ShaderHasError(s))throw new InvalidDataException("Check shader "+shader);
        }
        if(!Resources.Load<Texture2D>("Travelers/Glade"))throw new FileNotFoundException("Travelers/Glade");
        foreach(string name in new[]{"Muguet","Rowan"}){
            string folder="Travelers/"+name+"/";
            foreach(string part in new[]{"Figure","Top","Bottom"})
                if(!Resources.Load<GameObject>(folder+part))throw new FileNotFoundException(folder+part+".fbx");
            foreach(string paint in new[]{"Face","Iris","Hair","Body","Wing"}){
                var map=Resources.Load<Texture2D>(folder+paint);
                if(!map)throw new FileNotFoundException(folder+paint);
            }
        }
    }

    [MenuItem("Kongling/Player/Verify traveler assets")]
    public static void VerifyAssets(){
        RequireResources();
        foreach(string name in new[]{"Muguet","Rowan"}){
            string folder="Travelers/"+name+"/";
            var skins=new[]{"Figure","Top","Bottom"}.SelectMany(part=>
                Resources.Load<GameObject>(folder+part).GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
            if(skins.Length!=7 || skins.Any(s=>s.bones.Length!=66 || s.bones.Any(b=>!b)))
                throw new InvalidDataException("Incomplete skeleton "+name);
            int count=0;
            foreach(var r in skins){
                var mesh=r.sharedMesh;
                if((r.name=="Face" || r.name=="Body") &&
                    !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                    throw new InvalidDataException("Missing jaw shading "+name+"/"+r.name);
                if((r.name=="Face" || r.name=="Body") &&
                    !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
                    throw new InvalidDataException("Missing detail UVs "+name+"/"+r.name);
                for(int i=0;i<mesh.subMeshCount;i++)count+=(int)mesh.GetIndexCount(i)/3;
            }
            if(count!=(name=="Muguet"?251522:205504))throw new InvalidDataException("Geometry "+name+" "+count);
            if(name=="Muguet")
                foreach(string part in new[]{"Body","Hair"})
                    if(skins.Single(s=>s.name==part).sharedMesh.GetBlendShapeIndex("Gather locks")<0)
                        throw new InvalidDataException("Missing collar motion "+part);
            if(skins.Single(s=>s.name=="Wings").sharedMesh.subMeshCount!=2)
                throw new InvalidDataException("Missing wing veins");
            foreach(string paint in new[]{"Face","Iris","Hair","Body","Wing"}){
                var map=Resources.Load<Texture2D>(folder+paint);
                if(!map || map.width<(paint=="Body"?4096:1024))throw new InvalidDataException(folder+paint);
            }
            var top=skins.Single(s=>s.name=="Top");
            var bottom=skins.Single(s=>s.name=="Bottom");
            if(skins.Single(s=>s.name=="Body").sharedMesh.GetBlendShapeIndex("Seated hips")<0 ||
               (name=="Rowan" && bottom.sharedMesh.GetBlendShapeIndex("Seated hips")<0) ||
               top.sharedMesh.GetBlendShapeIndex("Lap fold")<0 || (name=="Muguet" &&
               (bottom.sharedMesh.GetBlendShapeIndex("Half fold")<0 || bottom.sharedMesh.GetBlendShapeIndex("Lap fold")<0)))
                throw new InvalidDataException("Missing seated drape "+name);
            Debug.Log(name+" verified. "+count+" triangles, 66 bones, 5 textures, 2 replaceable garments.");
        }
    }

    // A second instance must reuse all seven meshes and their material slots,
    // but never inherit the preview's pose, wardrobe visibility or joints.
    static void VerifySharedModel(Spirit actor){
        var peer=new Spirit(null,true,actor.Male);
        try{
            var current=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>().ToDictionary(s=>s.name);
            var copy=peer.root.GetComponentsInChildren<SkinnedMeshRenderer>();
            if(copy.Length!=7 || current.Count!=copy.Length)throw new InvalidDataException("Traveler parts");
            var skeleton=copy.Single(s=>s.name=="Body").bones;
            var portrait=copy.Single(s=>s.name=="Face");
            float first=portrait.GetBlendShapeWeight(portrait.sharedMesh.GetBlendShapeIndex("Open smile"));
            if(Mathf.Abs(first-94)>.01f)throw new InvalidDataException("Unexpected initial smile "+first);
            foreach(var part in copy){
                var reference=current[part.name];
                if(!part.enabled || part.sharedMesh!=reference.sharedMesh ||
                   !part.sharedMaterials.SequenceEqual(reference.sharedMaterials) ||
                   part.transform.localScale!=reference.transform.localScale ||
                   part.transform.parent.localScale!=reference.transform.parent.localScale ||
                   !part.bones.Select(b=>b.name).SequenceEqual(reference.bones.Select(b=>b.name)) ||
                   part.bones.Any(b=>!skeleton.Contains(b) || b.IsChildOf(actor.root)))
                    throw new InvalidDataException("Traveler instance mismatch "+part.name);
            }
            peer.Wardrobe.SetVisible(TravelerSlot.Top,false);
            peer.Wardrobe.SetVisible(TravelerSlot.Bottom,false);
            if(!current["Top"].enabled || !current["Bottom"].enabled)
                throw new InvalidDataException("Shared wardrobe visibility");
        }finally{UnityEngine.Object.DestroyImmediate(peer.root.gameObject);}
    }

    static void VerifyWardrobe(Spirit actor){
        var all=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>();
        var body=all.Single(s=>s.name=="Body");
        var rest=body.bones.ToDictionary(t=>t.name);
        var wardrobe=actor.Wardrobe;
        string path=actor.Male?"Travelers/Rowan/":"Travelers/Muguet/";
        string other=actor.Male?"Travelers/Muguet/":"Travelers/Rowan/";
        int nodes=actor.root.GetComponentsInChildren<Transform>(true).Length;
        foreach(var slot in new[]{TravelerSlot.Top,TravelerSlot.Bottom}){
            var opposite=slot==TravelerSlot.Top?TravelerSlot.Bottom:TravelerSlot.Top;
            var item=all.Single(s=>s.name==slot.ToString());
            var kept=all.Single(s=>s.name==opposite.ToString());
            var original=item.sharedMesh;
            var otherMesh=kept.sharedMesh;
            var model=body.sharedMesh;
            void Binding(){
                if(!body.enabled || body.sharedMesh!=model || !kept.enabled || kept.sharedMesh!=otherMesh ||
                   item.rootBone!=body.rootBone || item.bones.Length!=rest.Count ||
                   item.bones.Any(b=>b!=rest[b.name]) || item.sharedMaterial!=body.sharedMaterial ||
                   actor.root.GetComponentsInChildren<Transform>(true).Length!=nodes)
                    throw new InvalidDataException("Garment binding "+path+slot);
            }
            Binding();
            wardrobe.SetVisible(slot,false);
            if(wardrobe.Visible(slot) || item.enabled)throw new InvalidDataException("Hide "+slot);
            Binding();
            if(wardrobe.TryEquip(slot,Resources.Load<GameObject>(other+slot)) ||
               wardrobe.TryEquip(slot,Resources.Load<GameObject>(path+opposite)) ||
               item.sharedMesh!=original || item.enabled)throw new InvalidDataException("Unsafe garment swap");
            var change=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(path+slot));
            var copy=UnityEngine.Object.Instantiate(original);
            var cloth=new Material(body.sharedMaterial);
            try{
                change.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh=copy;
                if(!wardrobe.TryEquip(slot,change,cloth) || !item.enabled ||
                   item.sharedMesh!=copy || item.sharedMaterial!=cloth)
                    throw new InvalidDataException("Replacement "+slot);
                wardrobe.Restore(slot);
                if(item.sharedMesh!=original || !item.enabled)throw new InvalidDataException("Restore "+slot);
                Binding();
            }finally{
                UnityEngine.Object.DestroyImmediate(change);
                UnityEngine.Object.DestroyImmediate(copy);
                UnityEngine.Object.DestroyImmediate(cloth);
            }
        }
        // Switch the top at rest and keep the current lap correction.
        var shirt=all.Single(s=>s.name=="Top");
        var hem=all.Single(s=>s.name=="Bottom");
        float Fold(SkinnedMeshRenderer cloth,string key="Lap fold")=>
            cloth.GetBlendShapeWeight(cloth.sharedMesh.GetBlendShapeIndex(key));
        float mid=0;
        for(int i=0;i<100;i++){
            actor.Put(Vector3.zero,0,0,i>=12?2:0,i/60f,0);
            if(!actor.Male)mid=Mathf.Max(mid,Fold(hem,"Half fold"));
        }
        wardrobe.Restore(TravelerSlot.Top);
        wardrobe.Restore(TravelerSlot.Bottom);
        string lap=actor.Male?"Seated hips":"Lap fold";
        if(Fold(shirt)<99 || Fold(hem,lap)<99 || Fold(body,"Seated hips")<99 || (!actor.Male && mid<85))
            throw new InvalidDataException("Drape lost on seated swap");
        for(int i=100;i<156;i++)actor.Put(Vector3.zero,0,0,0,i/60f,0);
        if(Fold(shirt)>.01f || Fold(hem,lap)>.01f || Fold(body,"Seated hips")>.01f ||
           (!actor.Male && Fold(hem,"Half fold")>.01f))
            throw new InvalidDataException("Drape retained after rising");
        // A raised knee only lifts the petals. Replacing the lower garment
        // in midair must preserve the pose without activating a seated fit.
        actor.Put(Vector3.up*.55f,0,3,0,3.1f,0,hopping:true);
        float Lift()=>Fold(hem,actor.Male?"Seated hips":"Half fold");
        float raised=Lift();
        wardrobe.Restore(TravelerSlot.Bottom);
        if((actor.Male?raised>.01f:raised<20) || Mathf.Abs(Lift()-raised)>.01f ||
           Fold(shirt)>.01f || Fold(body,"Seated hips")>.01f)
            throw new InvalidDataException("Knee clearance lost on moving swap");
        actor.Put(Vector3.zero,0,0,0,4,0);
        if(Lift()>.01f)throw new InvalidDataException("Raised hem after landing");
        Debug.Log(path+"independent slots, live bones, replacement, rollback and restore verified");
    }

    static void TestHover(Spirit actor,int hz,float speed){
        var origin=Vector3.zero;
        float min=100,max=0;
        int frames=hz*5;
        var previous=new Vector3[2];
        float travel=0;
        int lead=actor.Male?0:1;
        for(int i=0;i<=frames;i++){
            float t=12+(float)i/hz;
            origin.z=speed*i/hz;
            actor.Put(origin,0,speed,0,t,0);
            var front=actor.Sole(lead)-origin;
            var back=actor.Sole(1-lead)-origin;
            min=Mathf.Min(min,Mathf.Min(front.y,back.y));max=Mathf.Max(max,Mathf.Min(front.y,back.y));
            if(front.z<back.z+.027f)throw new InvalidDataException("Legs exchanged on glide "+front+" "+back);
            for(int side=0;side<2;side++){
                var foot=actor.Sole(side);
                if(i!=0 && speed>0){
                    float v=(foot.z-previous[side].z)*hz;
                    travel=Mathf.Max(travel,Mathf.Abs(speed-v));
                    if(v<speed*.68f)throw new InvalidDataException("Foot pinned during glide "+v);
                }
                previous[side]=foot;
            }
            if((actor.root.position-origin).sqrMagnitude>1e-9f)throw new InvalidDataException("Motor interfered");
        }
        if(min<.079f || max>.225f || max-min<.02f)
            throw new InvalidDataException("Hover height "+min+".."+max);
        Debug.Log($"Hover {hz} Hz at {speed} m/s, sole clearance {min:F3}..{max:F3}, speed deviation {travel:F3}");
    }

    static void TestFlight(Spirit actor,int hz){
        // Measure along the body axes, so leaning into a turn cannot
        // disguise crossed knees or a pair of feet spreading sideways.
        var glide=actor.root.Find("Glide");
        var bones=glide.GetComponentsInChildren<Transform>().Where(t=>
            t.name.StartsWith("Shin.") || t.name.StartsWith("Foot.") || t.name.StartsWith("Toes."))
            .ToDictionary(t=>t.name);
        Vector3 Separation(string joint)=>glide.InverseTransformPoint(bones[joint+".R"].position)
                                        -glide.InverseTransformPoint(bones[joint+".L"].position);
        float min=1,max=0,front=1,furthest=0;
        Vector3 p=Vector3.zero;
        for(int i=0;i<=hz*10;i++){
            float t=(float)i/hz;
            float speed=Mathf.Clamp((t-1)*3.7f,0,12)*Mathf.Clamp01((9-t)*.5f);
            float yaw=70*Mathf.Sin(1.7f*t);
            p+=Quaternion.Euler(0,yaw,0)*Vector3.forward*(speed/hz);
            p.y=Mathf.Clamp(t-2,0,1)*Mathf.Clamp(8-t,0,1)*2;
            actor.Put(p,yaw,speed,p.y>0?1:0,t,0);
            var knee=Separation("Shin");
            var ankle=Separation("Foot");
            var toes=Separation("Toes");
            float lead=ankle.z*(actor.Male?-1:1);
            if(!(knee.x>.09f && knee.x<.155f && ankle.x>.055f && ankle.x<.127f &&
                 toes.x>.04f && toes.x<.125f && lead>.085f && lead<.24f))
                throw new InvalidDataException($"Flight at {t:F3}s, knee {knee:F3}, ankle {ankle:F3}, toes {toes:F3}");
            min=Mathf.Min(min,ankle.x);max=Mathf.Max(max,ankle.x);front=Mathf.Min(front,lead);
            furthest=Mathf.Max(furthest,lead);
        }
        Debug.Log($"Flight {hz} Hz, ankle spacing {min:F3}..{max:F3} m, lead {front:F3}..{furthest:F3} m");

        // Measure travel in the leaning rig, independent of body bob and
        // forward speed. Both feet should travel even on a fast straight.
        var left=bones["Foot.L"];
        var right=bones["Foot.R"];
        foreach(float speed in new[]{0f,10f}){
            int delay=Mathf.RoundToInt(Spirit.FlightSwingPeriod*.5f*hz);
            var history=new (Quaternion l,Quaternion r)[delay];
            float peakL=0,peakR=0,offset=0;
            Vector2 minZ=Vector2.one*10,maxZ=-minZ;
            for(int i=0;i<6*hz;i++){
                float time=(float)i/hz;
                actor.Put(new Vector3(0,2,speed*time),0,speed,1,12+speed+time,0);
                var z=new Vector2(glide.InverseTransformPoint(left.position).z,glide.InverseTransformPoint(right.position).z);
                minZ=Vector2.Min(minZ,z);maxZ=Vector2.Max(maxZ,z);
                ref var old=ref history[i%delay];
                if(i>=delay){
                    float l=Quaternion.Angle(left.localRotation,old.l);
                    float r=Quaternion.Angle(right.localRotation,old.r);
                    peakL=Mathf.Max(peakL,l);
                    peakR=Mathf.Max(peakR,r);
                    offset=Mathf.Max(offset,Mathf.Abs(l-r));
                }
                old=(left.localRotation,right.localRotation);
            }
            var range=maxZ-minZ;
            string result=$"Foot swing {hz} Hz, {speed} m/s, L {peakL:F2}, R {peakR:F2} degrees, delta {offset:F2}, travel {range:F3} m";
            Debug.Log(result);
            if(!(peakL>10 && peakL<17 && peakR>10 && peakR<17 && offset>2 && offset<10 &&
                 range.x>.14f && range.x<.29f && range.y>.14f && range.y<.29f))
                throw new InvalidDataException(result);
        }
    }

    // Use the actual joint centres, including each model's bind angles.
    // Local rotation speed excludes camera motion and banking of the root.
    static void TestArms(Spirit actor){
        const int hz=60;
        var glide=actor.root.Find("Glide");
        var joints=glide.GetComponentsInChildren<Transform>().ToDictionary(b=>b.name);
        var arms=new[]{"L","R"}.Select(s=>new[]{joints["UpperArm."+s],joints["Forearm."+s],
            joints["Hand."+s],joints["Middle."+s]}).ToArray();
        var previous=new Quaternion[2,3];
        float time=80;
        foreach(string phase in new[]{"Idle","Flight","Cast"}){
            float wrist=0,straight=180,bent=0,side=0,peak=0;
            int frames=hz*(phase=="Idle"?30:phase=="Flight"?10:9);
            time+=2;
            for(int f=0;f<frames;f++){
                float t=f/(float)hz;
                bool fly=phase=="Flight";
                if(phase=="Idle" && f%(5*hz)==0)actor.Cue((SpiritGestures.Gesture)(f/(5*hz)));
                if(phase=="Cast")actor.PreviewCast(1f/hz,f%hz==0 && f/hz<7?f/hz:-1);
                float yaw=fly?65*Mathf.Sin(t*1.45f):0;
                float speed=fly?5+5*Mathf.Sin(t*1.1f):0;
                actor.Put(fly?Vector3.up*2:Vector3.zero,yaw,speed,fly?1:0,time+t,0);
                for(int i=0;i<2;i++){
                    var arm=arms[i];
                    var upper=arm[1].position-arm[0].position;
                    var fore=arm[2].position-arm[1].position;
                    float elbow=Vector3.Angle(upper,fore);
                    straight=Mathf.Min(straight,elbow);bent=Mathf.Max(bent,elbow);
                    wrist=Mathf.Max(wrist,Vector3.Angle(fore,arm[3].position-arm[2].position));
                    side=Mathf.Max(side,Mathf.Abs(glide.InverseTransformDirection(upper.normalized).x));
                    for(int j=0;j<3;j++){
                        Quaternion q=arm[j].localRotation;
                        if(f>0)peak=Mathf.Max(peak,Quaternion.Angle(previous[i,j],q)*hz);
                        previous[i,j]=q;
                    }
                }
            }
            time+=frames/(float)hz;
            string sample=$"Arm {phase}: elbow {straight:F1}..{bent:F1}, wrist {wrist:F1}, lateral {side:F3}, speed {peak:F1} deg/s";
            Debug.Log(sample);
            float speedLimit=phase=="Cast"?435:phase=="Idle"?155:35;
            float wristLimit=phase=="Flight"?16:24;
            if(!(straight>12 && bent<120 && wrist<wristLimit && peak<speedLimit &&
                 (phase!="Flight" || side<.89f)))throw new InvalidDataException(sample);
        }
    }

    static void TestCast(Spirit actor,int hz){
        var glide=actor.root.Find("Glide");
        var bones=glide.GetComponentsInChildren<Transform>().ToDictionary(b=>b.name);
        Vector3 Hand(string side)=>glide.InverseTransformPoint(bones["Hand."+side].position);
        float dt=1f/hz;
        foreach(int sign in new[]{0,3}){
            // Cast out of a steady glide. Compare the peak of the stroke
            // and the recovered pose with the starting wrist positions.
            var origin=Vector3.up*2;
            Vector3 left=default,right=default;
            float reach=0,balance=0,rise=0,opening=0;
            for(int i=-hz;i<=hz;i++){
                actor.PreviewCast(dt,i==0?sign:-1);
                actor.Put(origin,0,0,1,34+sign+i*dt,0);
                if(i==-1){left=Hand("L");right=Hand("R");}
                if(i<0)continue;
                if((actor.root.position-origin).sqrMagnitude>1e-9f)throw new InvalidDataException("Cast moved root");
                reach=Mathf.Max(reach,Hand("L").z-left.z);
                balance=Mathf.Max(balance,Vector3.Distance(Hand("R"),right));
                float height=Mathf.Min(Hand("L").y-left.y,Hand("R").y-right.y);
                if(height>rise){rise=height;opening=Hand("R").x-Hand("L").x;}
            }
            float recovery=Mathf.Max(Vector3.Distance(Hand("L"),left),Vector3.Distance(Hand("R"),right));
            string result=$"Cast {sign} at {hz} Hz, reach {reach:F3}, support {balance:F3}, rise {rise:F3}, opening {opening:F3}, recovery {recovery:F3}";
            Debug.Log(result);
            // The normal strike drives one hand forward. Frost sweeps both
            // hands overhead, so its defining motion is a simultaneous rise.
            bool stroke=sign==0?reach>.32f && balance>.065f && balance<.15f:rise>.36f && opening>.65f;
            if(!stroke || !(recovery<.32f))throw new InvalidDataException(result);
        }

        // The bell also requests a greeting after each duel shot. Make
        // sure it cannot hold the striking hand up between rapid casts.
        int interval=Mathf.RoundToInt(.48f*hz);
        int hits=0;
        for(int i=-hz;i<=2*interval+hz;i++){
            bool shot=i>=0 && i<=2*interval && i%interval==0;
            actor.PreviewCast(dt,shot?0:-1,true);
            actor.Put(Vector3.zero,0,0,i>=0?3:0,44+i*dt,0);
            if(i>=0 && i%interval==Mathf.RoundToInt(.23f*hz) && Hand("L").z>.32f)hits++;
        }
        if(hits!=3 || Hand("L").z>.26f)throw new InvalidDataException($"Duel recovery at {hz} Hz: {hits} strokes, {Hand("L")}");
        actor.PreviewCast(0);
    }

    // Track the same face in head space through a turn. Only the authored
    // eyelid, brow and smile deltas may change its outline during skinning.
    static void VerifyPortrait(SkinnedMeshRenderer renderer,Mesh pose){
        var mesh=renderer.sharedMesh;
        int index=Array.FindIndex(renderer.bones,b=>b.name=="Head");
        if(index<0 || mesh.boneWeights.Any(w=>w.boneIndex0!=index || w.weight0<.99999f))
            throw new InvalidDataException("Face must follow the head");
        var skull=renderer.bones[index];
        var bind=skull.localToWorldMatrix*mesh.bindposes[index];
        var scale=bind.lossyScale;
        if(Mathf.Abs(scale.x-scale.y)>.00001f || Mathf.Abs(scale.x-scale.z)>.00001f)
            throw new InvalidDataException("Non-uniform head scale "+scale);
        var expected=mesh.vertices;
        var delta=new Vector3[expected.Length];
        for(int k=0;k<mesh.blendShapeCount;k++){
            if(mesh.GetBlendShapeFrameCount(k)!=1)throw new InvalidDataException("Unexpected facial target");
            float weight=renderer.GetBlendShapeWeight(k)/mesh.GetBlendShapeFrameWeight(k,0);
            if(weight==0)continue;
            mesh.GetBlendShapeFrameVertices(k,0,delta,null,null);
            for(int i=0;i<expected.Length;i++)expected[i]+=weight*delta[i];
        }
        var drawn=pose.vertices;
        var world=renderer.transform.localToWorldMatrix;
        for(int i=0;i<expected.Length;i++){
            var diff=world.MultiplyPoint3x4(drawn[i])-bind.MultiplyPoint3x4(expected[i]);
            if(!(diff.sqrMagnitude<1e-8f))throw new InvalidDataException("Face drift at vertex "+i);
        }
    }

    static void TestMouth(Spirit actor,SkinnedMeshRenderer face,Mesh mesh,int hz){
        int key=face.sharedMesh.GetBlendShapeIndex("Open smile");
        float Opening()=>face.GetBlendShapeWeight(key);
        float last=94,peakRate=0;
        int contacts=0,held=0;
        bool sealedLips=false;
        for(int i=0;i<=14*hz;i++){
            float t=i/(float)hz;
            bool flying=t>=6;
            var p=Vector3.up*(2*Mathf.SmoothStep(0,1,t-6));
            actor.Put(p,23*Mathf.Sin(t*.6f),flying?6:0,flying?1:0,t,0);
            float opening=Opening();
            if(!(opening>=0 && opening<=100) || (i==0 && Mathf.Abs(opening-94)>.01f))
                throw new InvalidDataException($"Mouth at {t:F3}: {opening}");
            peakRate=Mathf.Max(peakRate,Mathf.Abs(opening-last)*hz);
            bool contact=opening<.01f;
            if(contact && !sealedLips){
                if(flying!=(contacts==1))throw new InvalidDataException("Unexpected lip contact at "+t);
                contacts++;
            }
            if(contact)held++;
            if(contact!=sealedLips || (last>=50)!=(opening>=50)){
                face.BakeMesh(mesh,true);
                VerifyPortrait(face,mesh);
            }
            sealedLips=contact;
            last=opening;
        }
        string result=$"Lip motion {hz} Hz, contacts {contacts}, held {held/(float)hz:F2}s, peak {peakRate:F1} %/s";
        if(contacts!=2 || held<1.6f*hz || last<75 || peakRate>245)throw new InvalidDataException(result);
        Debug.Log(result);
    }

    // Look along the hand itself so the check survives turns and arm roll.
    // A relaxed hand curls towards its thumb pad, little finger closing last.
    static void VerifyFingers(Transform[] joints){
        var wrist=joints[0].position;
        var down=(joints[2].position-wrist).normalized;
        var across=joints[3].position-joints[1].position;
        var inside=Vector3.Cross(across,down).normalized;
        if(Vector3.Dot(inside,joints[4].position-wrist)<0)inside=-inside;
        float previous=0;
        for(int i=5;i<joints.Length;i+=2){
            var segment=joints[i+1].position-joints[i].position;
            float bend=Mathf.Atan2(Vector3.Dot(segment,inside),Vector3.Dot(segment,down))*Mathf.Rad2Deg;
            if(!(bend>previous && bend<90))
                throw new InvalidDataException("Lost finger curve at "+joints[i].name+" "+bend);
            previous=bend;
        }
    }

    public static void VerifyMotion(Spirit actor){
        TestArms(actor);
        foreach(int hz in new[]{30,60,120}){
            TestHover(actor,hz,0);TestHover(actor,hz,3.7f);TestHover(actor,hz,6.1f);TestHover(actor,hz,8.65f);
            TestFlight(actor,hz);
            TestCast(actor,hz);
        }
        var skins=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>();
        var eyes=skins.Single(r=>r.name=="Iris");
        var face=skins.Single(r=>r.name=="Face");
        float Shape(SkinnedMeshRenderer r,string key)=>r.GetBlendShapeWeight(r.sharedMesh.GetBlendShapeIndex(key));
        var bones=actor.root.GetComponentsInChildren<Transform>().ToDictionary(t=>t.name);
        var digits=new[]{"Hand","Index","Middle","Little","ThumbTip","IndexMid","IndexTip",
                         "MiddleMid","MiddleTip","RingMid","RingTip","LittleMid","LittleTip"};
        var hands=new[]{".L",".R"}.Select(side=>digits.Select(id=>bones[id+side]).ToArray()).ToArray();
        float smile=0,softest=100,blink=0,brow=0,right=0,left=0;
        int frames=0;
        var mesh=new Mesh();
        try{
            foreach(int hz in new[]{30,60,120})TestMouth(actor,face,mesh,hz);
            for(int k=0;k<=660;k++){
                float t=k/60f;
                float speed=k<60||k>=420?0:6;
                float turn=k<=60?0:k<120?(k-60)*1.2f:k<240?72-(k-120)*.9f:-36;
                var pos=Vector3.forward*Mathf.Clamp((t-1)*6,0,36);
                actor.Put(pos,turn,speed,0,t,0);
                foreach(var hand in hands)VerifyFingers(hand);
                float close=Shape(face,"Blink");
                float openness=Shape(face,"Open smile");
                if(k<60 && openness<62)throw new InvalidDataException("Closed mouth at rest "+openness);
                if(Mathf.Abs(close-Shape(eyes,"Blink"))>.01f)throw new InvalidDataException("Blink mismatch");
                blink=Mathf.Max(blink,close);
                if(k>=60 && k<=445){
                    right=Mathf.Max(right,Shape(eyes,"Side glance"));
                    left=Mathf.Max(left,Shape(eyes,"Other glance"));
                    smile=Mathf.Max(smile,openness);
                    softest=Mathf.Min(softest,openness);
                    brow=Mathf.Max(brow,Shape(face,"Curious"));
                }
                if(k%80!=0)continue;
                foreach(var r in skins){
                    r.BakeMesh(mesh,true);
                    if(mesh.vertexCount!=r.sharedMesh.vertexCount || !(mesh.bounds.size.sqrMagnitude<12))
                        throw new InvalidDataException("Invalid skin "+r.name);
                    if(r==face)VerifyPortrait(face,mesh);
                    if(r.name=="Body"){
                        float y=float.PositiveInfinity;
                        var matrix=r.transform.localToWorldMatrix;
                        foreach(var vertex in mesh.vertices)y=Mathf.Min(y,matrix.MultiplyPoint3x4(vertex).y);
                        if(y<.062f || y>.231f)throw new InvalidDataException("Actual skin height "+y);
                    }
                }
                frames++;
            }
        }finally{UnityEngine.Object.DestroyImmediate(mesh);}
        Debug.Log($"Expression peaks {blink:F1} blink, {smile:F1} smile, {brow:F1} brow, {left:F1}/{right:F1} gaze, {frames} poses baked");
        if(blink<99 || smile<87 || smile-softest<2 || brow<25 || right<20 || left<20)throw new InvalidDataException("Missing facial motion");
        SpiritGestureChecks.Verify(actor);
    }

    static void VerifySwim(bool male){
        var actor=new Spirit(male,LumenShots.PreviewWater(0));
        try{
            var bones=actor.root.GetComponentsInChildren<Transform>().ToDictionary(t=>t.name);
            var glide=bones["Glide"];
            var hair=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Hair");
            var dress=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Body");
            float highest=0,lowest=1,highestReach=0;
            float Locks(SkinnedMeshRenderer skin)=>skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("Gather locks"));
            for(int i=0;i<=420;i++){
                float t=i/60f;
                float depth=2*Mathf.Clamp01(t-1)*Mathf.Clamp01(6-t);
                var p=new Vector3(0,-depth,0);
                actor.Put(p,0,depth*1.5f,0,t,0);
                var ankle=glide.InverseTransformPoint(bones["Foot.R"].position)
                         -glide.InverseTransformPoint(bones["Foot.L"].position);
                if(!(ankle.x>.054f && ankle.x<.127f && ankle.z*(male?-1:1)>.04f))
                    throw new InvalidDataException("Swimming leg line "+ankle.ToString("F3"));
                highest=Mathf.Max(highest,ankle.x);lowest=Mathf.Min(lowest,ankle.x);
                highestReach=Mathf.Max(highestReach,bones["Hand.L"].position.z);
                if(!male && (Mathf.Abs(Locks(hair)-Locks(dress))>.01f ||
                    (i>135 && i<290 && Locks(hair)<96) || (i==420 && Locks(hair)>2)))
                    throw new InvalidDataException("Loose ribbon at frame "+i);
            }
            if(highestReach<.32f)throw new InvalidDataException("Swimming arm reach "+highestReach);
            Debug.Log($"Swimming, ankle spacing {lowest:F3}..{highest:F3} m, reach {highestReach:F3} m");
        }finally{UnityEngine.Object.DestroyImmediate(actor.root.gameObject);}
    }

    [MenuItem("Kongling/Player/Verify both hovering travelers")]
    public static void Run(){
        VerifyAssets();
        foreach(bool male in new[]{false,true}){
            VerifySwim(male);
            var actor=new Spirit(male);
            try{
                VerifySharedModel(actor);
                VerifyWardrobe(actor);
                VerifyMotion(actor);
                actor.SetAppearance(!male);actor.Put(Vector3.zero,0,0,0,1,0);
                if(actor.Male==male || actor.root.GetComponentsInChildren<SkinnedMeshRenderer>().Length!=7)
                    throw new InvalidDataException("Traveler switch");
            }finally{UnityEngine.Object.DestroyImmediate(actor.root.gameObject);}
        }
        Debug.Log("Both traveler rigs passed");
    }
}
