using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The face is a hollow-looking seed. The mantle unfolds into a wing pair.
// Each shade shares one baked pair and one face with its siblings.
internal sealed class InkMasks : System.IDisposable {
    readonly Transform[] face=new Transform[3],wings=new Transform[6];
    readonly Material ink;
    readonly Transform[] drops=new Transform[3];
    readonly Mesh mask,wing,drop;
    readonly Material pool;
    readonly MeshRenderer[] wet=new MeshRenderer[3];
    readonly MaterialPropertyBlock stroke=new MaterialPropertyBlock();
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    public InkMasks(){
        Color midnight=C(0x171329),indigo=C(0x483569),gold=C(0xe9a477),red=C(0xff7260);
        ink=new Material(Resources.Load<Shader>("ShoreKin"));
        ink.SetFloat("_Ease",1);
        ink.SetColor("_Tint",red);
        var m=new ForestMesh(428);
        m.Oval(Vector3.zero,new Vector3(.58f,.68f,.57f),midnight,1,19,14);
        m.Oval(-Z*.23f-Y*.27f,new Vector3(.48f,.47f,.49f),indigo,1);
        m.Hoop(-Z*.25f,X,Y,.87f,.032f,gold,1,36);
        for(int s=-1;s<=1;s+=2){
            var side=s*X;
            var a=side*.28f+.37f*Y;var b=.58f*side+.68f*Y-Z*.16f;
            m.Tube(a,b,.245f,.119f,midnight,11,1,false);
            m.Tube(b,side*.61f+Y*1.1f-Z*.22f,.118f,.005f,indigo,9,1,false);
            var eye=side*.19f+Z*.545f+Y*.037f;
            m.Oval(eye,new Vector3(.09f,.142f,.054f),red,3);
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
        }
        wing=w.Bake("逆雨 · 翅");
        drop=new ForestMesh(421).InkDrop();
        pool=new Material(Resources.Load<Shader>("InkBlot"));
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
                int s=k==0?1:-1;o.localScale=new Vector3(s,1,1);o.localPosition=s*X*.39f;
            }
            face[i].gameObject.SetActive(false);
        }
    }
    public void Show(InkDuel duel,Vector3 player,Vector3 eye){
        ink.SetFloat("_WindTime",duel.Age);
        for(int i=0;i<3;i++){
            var body=face[i];
            var foe=duel.Foes[i];
            bool active=duel.Active && i<duel.Count && foe.Hearts>0;
            bool liquid=duel.Wild || duel.Chapter==0;
            if(body.gameObject.activeSelf!=(active && !liquid))body.gameObject.SetActive(active && !liquid);
            var blot=drops[i];
            if(blot.gameObject.activeSelf!=(active && liquid))blot.gameObject.SetActive(active && liquid);
            if(!active)continue;
            if(liquid){
                float phase=duel.Age*2.4f+i*1.37f;
                float pulse=1+.035f*Sin(phase)+.12f*foe.Warning-foe.Flash;
                float scale=duel.Count==1?.98f:duel.Protected && i==0?1.12f:.79f;
                blot.position=foe.Position;
                if((eye-blot.position).sqrMagnitude>.0001f)
                    blot.rotation=Quaternion.LookRotation(eye-blot.position)*Quaternion.Euler(0,9*Cos(phase),11*Sin(phase));
                blot.localScale=Vector3.one*(scale*pulse*SmoothStep(.01f,1,duel.Age*1.68f));
                stroke.SetColor("_Hue",C(InkMood.Hue[duel.Wild?duel.Mood:InkMood.Fear]));
                stroke.SetFloat("_Flow",duel.Age+i*2.58f);
                stroke.SetFloat("_Warning",duel.Lull>0?0:foe.Warning);
                stroke.SetFloat("_Flash",foe.Flash*3.5f);
                wet[i].SetPropertyBlock(stroke);
                continue;
            }
            Vector3 to=player+Y-foe.Position;
            if(to.sqrMagnitude>.001f)body.rotation=Quaternion.LookRotation(to);
            body.position=foe.Position;
            float size=duel.Sky && i==0?1.64f:duel.Chapter==5?.66f:.82f;
            body.localScale=Vector3.one*(size*(1+.16f*foe.Warning-foe.Flash)*SmoothStep(.01f,1,duel.Age*1.51f));
            float flap=Sin(duel.Age*5.31f+i)*24+foe.Warning*38;
            wings[i*2].localRotation=Quaternion.Euler(0,7,flap);
            wings[i*2+1].localRotation=Quaternion.Euler(0,-7,-flap);
        }
    }
    public void Dispose(){
        foreach(var f in face)if(f)Object.Destroy(f.gameObject);
        foreach(var blot in drops)if(blot)Object.Destroy(blot.gameObject);
        Object.Destroy(drop);Object.Destroy(pool);
        Object.Destroy(mask);Object.Destroy(wing);Object.Destroy(ink);
    }
}
