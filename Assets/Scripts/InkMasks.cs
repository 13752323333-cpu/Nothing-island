using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The face is a hollow-looking seed. The mantle unfolds into a wing pair.
// Each shade shares one baked pair and one face with its siblings.
internal sealed partial class InkMasks : System.IDisposable {
    readonly Transform[] face=new Transform[3],wings=new Transform[6];
    readonly Material ink;
    InkFootprint trace;
    readonly InkSculpture[] giants=new InkSculpture[4];
    readonly Transform[] drops=new Transform[3];
    readonly Mesh mask,wing,drop;
    readonly Material pool;
    readonly MeshRenderer[] wet=new MeshRenderer[3];
    readonly MaterialPropertyBlock stroke=new MaterialPropertyBlock();
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    // Width, twist, lift and orbital rate. The silhouette is different
    // before a shot starts charging, even with no colour cues.
    static Vector4 Folds(int mood)=>mood switch{
        InkMood.Anger=>new Vector4(1.19f,-.77f,.64f,1.58f),
        InkMood.Alone=>new Vector4(.91f,1.17f,.16f,.53f),
        InkMood.Haste=>new Vector4(.97f,.31f,.43f,2.7f),
        InkMood.Envy=>new Vector4(1.21f,-.87f,.12f,-1.02f),
        InkMood.Blame=>new Vector4(.69f,1.81f,.046f,.95f),
        InkMood.Grief=>new Vector4(1.1f,-.19f,-.56f,.37f),
        _=>new Vector4(.82f,.44f,.55f,1.46f)
    };
    readonly float[] pressure=new float[3];
    float lastAge=-1;
    public InkMasks(){
        Color midnight=C(0x171329),indigo=C(0x483569),gold=C(0xe9a477),red=C(0xff7260);
        ink=new Material(Resources.Load<Shader>("ShoreKin"));
        ink.SetFloat("_Ease",1);
        ink.SetColor("_Tint",red);
        var m=new ForestMesh(428);
        m.Oval(Vector3.zero,new Vector3(.58f,.68f,.57f),midnight,1,19,14);
        m.Oval(-Z*.23f-Y*.27f,new Vector3(.48f,.47f,.49f),indigo,1);
        m.Hoop(-Z*.25f,X,Y,.87f,.026f,gold,1,48);
        m.Hoop(-Z*.271f,X,Y,.94f,.014f,indigo,1,48);
        for(int k=0;k<13;k++){
            float turn=2*PI*k/13;
            var d=Y*Cos(turn)+X*Sin(turn);
            var gem=d*.913f-Z*.252f;
            m.Tube(gem-d*.061f,gem,.002f,.056f,gold,5,1,false);
            m.Tube(gem,gem+d*(k==0?.312f:.129f),.056f,.002f,red,5,3,false);
        }
        // A swept crest and enamel brow set the story masks apart from
        // the loose stains that drift above individual animals.
        for(int j=0;j<3;j++){
            var jewel=Z*(.593f-j*.051f)+Y*(.18f+j*.122f);
            m.Oval(jewel,new Vector3(.04f,.091f,.024f),j==1?red:gold,3,7,5);
        }
        for(int s=-1;s<=1;s+=2){
            var side=s*X;
            var a=side*.28f+.37f*Y;var b=.58f*side+.68f*Y-Z*.16f;
            m.Tube(a,b,.245f,.119f,midnight,11,1,false);
            m.Tube(b,side*.61f+Y*1.1f-Z*.22f,.118f,.005f,indigo,9,1,false);
            var tip=side*.61f+Y*1.1f-Z*.22f;
            m.Arc(a+Z*.143f,.83f*side+Y*.718f+Z*.122f,tip,.038f,gold,.22f,22);
            m.Arc(b+Z*.013f,side*.83f+Y*.81f,side*.93f+Y*.769f-Z*.15f,.072f,indigo,.04f);
            m.Arc(.105f*side+.19f*Y+Z*.533f,.37f*side+.39f*Y+Z*.38f,
                .61f*side+.52f*Y+Z*.123f,.037f,gold,.17f,18);
            var eye=side*.19f+Z*.545f+Y*.037f;
            m.Oval(eye,new Vector3(.09f,.142f,.054f),red,3);
            m.Oval(eye+Z*.048f,new Vector3(.023f,.093f,.023f),C(0xffe797),3,8,6);
            m.Arc(eye-Y*.168f,side*.36f-Y*.258f+Z*.44f,side*.53f-Y*.062f+Z*.27f,.029f,gold,.27f,18);
            m.Arc(eye-Y*.235f-Z*.033f,.284f*side-Y*.34f+Z*.49f,
                side*.48f-Y*.246f+Z*.33f,.013f,red,.17f);
            for(int j=0;j<3;j++){
                float h=.348f+j*.15f;
                var at=side*(.274f+j*.04f)-Y*h+Z*(.46f-.16f*j);
                m.Bead(at,.032f-j*.006f,j==0?red:gold,3);
            }
            m.Quad(eye-.118f*side+.05f*Y,eye+side*.13f+.135f*Y,eye+Y*.24f,eye-.17f*side+.17f*Y,midnight,1);
            for(int j=0;j<4;j++){
                var v=side*(.16f+j*.105f);
                m.Tube(v-Y*.35f,v*1.34f-Y*(1.46f-j*.19f)-Z*.55f,.134f,.001f,j%2==0?indigo:midnight,7,2,false);
            }
        }
        m.Quad(Z*.59f-Y*.45f,Z*.58f+X*.085f-Y*.23f,Z*.595f-Y*.073f,Z*.58f-X*.085f-Y*.23f,gold,1);
        mask=m.Bake("逆雨 · 墨核");
        var w=new ForestMesh(524);
        for(int k=0;k<7;k++){
            float u=k/6f;
            var mid=new Vector3(.68f-u*.26f,.39f-u*.75f,-.12f);
            var tip=new Vector3(1.64f-u*.67f,1.01f-u*1.73f,-.48f-u*.63f);
            var ridge=mid+Z*.147f;
            Color feather=Color.Lerp(indigo,midnight,u);
            w.Quad(Y*.14f,mid+Y*.192f,tip,ridge,feather,2);
            w.Quad(-Y*.16f,ridge,tip,mid-Y*.107f,midnight,2);
            w.Tube(ridge,tip,.022f,.002f,k==0?gold:indigo,5,2,false);
            var pin=Vector3.Lerp(ridge,tip,.68f);
            var top=Vector3.Lerp(mid+Y*.192f,tip,.57f)+Z*.029f;
            var basePoint=Vector3.Lerp(mid-Y*.107f,tip,.37f)+Z*.028f;
            w.Tube(top,pin,.012f,.021f,k%2==0?gold:red,5,2,false);
            w.Tube(basePoint,pin,.009f,.021f,k%2==0?gold:red,5,2,false);
            w.Tube(pin,tip,.025f,.002f,gold,5,2,false);
            w.Oval(Vector3.Lerp(pin,ridge,.257f),new Vector3(.039f,.054f,.041f),red,3,7,5);
        }
        wing=w.Bake("逆雨 · 翅");
        drop=new ForestMesh(421).InkDrop();
        pool=new Material(Resources.Load<Shader>("InkBlot"));
        lacquer=new Material(Resources.Load<Shader>("RainRelief"));
        Transform Part(Transform parent,Mesh shape){
            var go=new GameObject(shape.name);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=shape;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=ink;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }
        for(int i=0;i<3;i++){
            drops[i]=Part(null,drop);
            wet[i]=drops[i].GetComponent<MeshRenderer>();
            wet[i].sharedMaterial=pool;
            drops[i].gameObject.SetActive(false);
            face[i]=Part(null,mask);
            for(int k=0;k<2;k++){
                var o=wings[2*i+k]=Part(face[i],wing);
                oldWings[2*i+k]=o.GetComponent<MeshRenderer>();
                int s=k==0?1:-1;o.localScale=new Vector3(s,1,1);o.localPosition=s*X*.39f;
            }
            face[i].gameObject.SetActive(false);
        }
    }
    public void Show(InkDuel duel,Vector3 player,Vector3 eye){
        float elapsed=duel.Age-lastAge;
        bool reset=lastAge<0 || elapsed<0 || elapsed>.22f;
        lastAge=duel.Active?duel.Age:-1;
        ink.SetFloat("_WindTime",duel.Age);
        if(duel.Guardian)SetLacquer(duel);
        int form=duel.Active && duel.Giant && duel.Foes[0].Hearts>0?(int)duel.Threat.Form:0;
        if(form>0){trace??=new InkFootprint();trace.Draw(duel);}
        else trace?.Hide();
        for(int i=1;i<giants.Length;i++){
            if(i==form && duel.Morph>.005f){
                giants[i]??=new InkSculpture((InkForm)i);
                giants[i].Pose(duel);
            }else giants[i]?.Hide();
        }
        for(int i=0;i<3;i++){
            var body=face[i];
            var foe=duel.Foes[i];
            bool active=duel.Active && i<duel.Count && foe.Hearts>0 && (!duel.Giant || duel.Morph<.84f);
            bool liquid=duel.Wild || duel.Giant || duel.Chapter==0 || duel.Guardian && duel.Chapter==1;
            if(body.gameObject.activeSelf!=(active && !liquid))body.gameObject.SetActive(active && !liquid);
            var blot=drops[i];
            if(blot.gameObject.activeSelf!=(active && liquid))blot.gameObject.SetActive(active && liquid);
            if(!active){pressure[i]=0;DressShade(duel,i,false,0,0);continue;}
            float warning=duel.Lull>0?0:foe.Warning;
            // Open slowly, release quickly. The straight HUD forecast
            // stays on the actual lock point throughout the recoil.
            float tension=pressure[i]=reset?warning:MoveTowards(pressure[i],warning,elapsed*5.4f);
            float recoil=Max(0,tension-warning);
            DressShade(duel,i,true,tension,recoil);
            float shock=Clamp01(foe.Flash/.28f);
            if(liquid){
                float phase=duel.Age*2.4f+i*1.37f;
                float pulse=1+.035f*Sin(phase)+.073f*tension-.14f*shock;
                float arch=.18f*tension-.217f*recoil-.16f*shock;
                float scale=duel.Count==1?.98f:duel.Protected && i==0?1.12f:.79f;
                if(duel.Giant)scale*=1-SmoothStep(0,1,duel.Morph/.84f);
                else if(duel.Guardian)scale*=duel.Chapter==0?1.58f:1.18f;
                else if(duel.Threat.Deep)scale*=1.23f;
                blot.position=foe.Position;
                if((eye-blot.position).sqrMagnitude>.0001f)
                    blot.rotation=Quaternion.LookRotation(eye-blot.position)*Quaternion.Euler(-11*tension+17*recoil,9*Cos(phase),11*Sin(phase)+shock*18);
                blot.localScale=new Vector3(1-.39f*arch,1+arch,1-.24f*arch)*(scale*pulse*SmoothStep(.01f,1,duel.Age*1.68f));
                stroke.SetVector("_Stroke",Folds(duel.Mood));
                stroke.SetColor("_Hue",C(InkMood.Hue[duel.Wild?duel.Mood:InkMood.Fear]));
                stroke.SetFloat("_Flow",duel.Age+i*2.58f);
                stroke.SetFloat("_Warning",warning);
                stroke.SetFloat("_Flash",foe.Flash*3.5f);
                wet[i].SetPropertyBlock(stroke);
                continue;
            }
            Vector3 to=player+Y-foe.Position;
            float beat=duel.Age*5.31f+i;
            if(to.sqrMagnitude>.001f)
                body.rotation=Quaternion.LookRotation(to)*Quaternion.Euler(12*tension-18*recoil-10*shock,0,4*Sin(beat*.47f));
            body.position=foe.Position;
            float size=duel.Guardian && i==0?1.51f:duel.Sky && i==0?1.64f:duel.Chapter==5?.66f:.82f;
            body.localScale=Vector3.one*(size*(1+.126f*tension-.18f*shock)*SmoothStep(.01f,1,duel.Age*1.51f));
            float flap=Sin(beat)*Lerp(24,7,tension)+tension*33-56*recoil;
            float sweep=11+13*Sin(beat-.63f)+21*tension-33*recoil;
            float pitch=8*Cos(beat-.34f)+18*shock;
            wings[i*2].localRotation=Quaternion.Euler(pitch,sweep,flap);
            wings[i*2+1].localRotation=Quaternion.Euler(pitch,-sweep,-flap);
        }
    }
    public void Dispose(){
        trace?.Dispose();FreeGarb();
        foreach(var shape in giants)shape?.Dispose();
        foreach(var f in face)if(f)IslandResources.Free(f.gameObject);
        foreach(var blot in drops)if(blot)IslandResources.Free(blot.gameObject);
        IslandResources.Free(drop);IslandResources.Free(pool);
        IslandResources.Free(mask);IslandResources.Free(wing);IslandResources.Free(ink);
    }
}
