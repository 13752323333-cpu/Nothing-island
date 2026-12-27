using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    // The cavity, the two lips and their soft edges share one continuous
    // mesh. Each shape is evaluated back on the cheek, even in profile.
    const int lipRows=16,lipColumns=36;
    float MouthY=>id switch{0=>.138f,1=>.151f,2=>.154f,3=>.116f,4=>.145f,5=>.147f,_=>.143f};
    float LipWidth=>id switch{0=>.046f,1=>.058f,2=>.073f,3=>.056f,4=>.075f,5=>.075f,_=>.066f};
    Vector3 speechPivot=>H-Y*MouthY;
    SkinnedMeshRenderer expression;
    Vector3 inflection;

    Vector3 LipPoint(float u,float t,float jaw,float rounded,float grin){
        float f=u*2-1;
        float core=Max(0,1-f*f);
        float taper=Pow(core,id==3?.584f:.69f);
        float x=f*LipWidth*(1+.063f*grin-.187f*rounded);
        float smile=id==3?.0053f:id==4?-.0084f:id==1?.0041f:id==5?.014f:id==2?.013f:.0082f;
        float y=-MouthY+(smile+.0058f*grin)*f*f+(id==6?.002f*f:0);
        y+=(id==3?.0003f:id==6?.0001f:.00084f)*Sin(PI*Abs(f)*2)*core;
        float step=t*lipRows;
        float open=((id==3?.0366f:id==4?.0049f:id==6?.0031f:.004f)+.0185f*jaw+.014f*rounded)*taper;
        float lower=Clamp01(1-step*.25f),upper=Clamp01((step-12)*.25f);
        float bow=(id==3?.0001f:female?.0017f:.0012f)*Hill((Abs(f)-.31f)/.21f);
        y+=open*(Clamp01((step-4)/8)-.79f)+((.0079f+bow)*upper-.0119f*lower)*taper*(id==3?.561f:id==0?.78f:id==6?.692f:id==4?1.074f:1);
        float edge=lower+upper;
        float roll=Sin(PI*edge);
        float z=(elder?.00148f:.00107f)+taper*(.0041f*(1-edge)+.0024f*roll+.0042f*rounded);
        return OnSkin(x,y,z);
    }

    Color LipTone(float u,float t){
        float f=Abs(2*u-1);
        int row=RoundToInt(t*lipRows);
        var tone=Color.Lerp(skin,Dye(elder?0x944536:id==3?0xda5047:id==4?0x703f32:0xa44842),
            id==3?.441f:id==0?.486f:id==4?.481f:id==6?.244f:.489f);
        var shade=Color.Lerp(Dye(id==3?0x441922:0x572b24),tone,id==3?.061f:.163f);
        if(row<4 || row>12){
            float edge=Abs(row-8)*.125f;
            var lip=row<4?Color.Lerp(tone,skin,.184f):tone*.883f;
            float glint=row==2?.237f*Hill((f-.211f)/.36f):0;
            return Color.Lerp(lip,skin,Clamp01(glint+.68f*Pow(edge,6)+.3f*f*f));
        }
        if(row>=10 && id==3)return Color.Lerp(shade,Dye(0xffedd0),
            .994f*(1-SmoothStep(0,1,InverseLerp(.45f,.84f,f))));
        if(row==5 || row==6)return Color.Lerp(shade,id==3?Dye(0xeb7465):tone,(1-f*f)*(id==3?.907f:.16f));
        return shade;
    }

    static SkinnedMeshRenderer BindFeature(Transform piece,Mesh mesh,Material material,Bounds bounds){
        var weights=new BoneWeight[mesh.vertexCount];
        for(int i=0;i<weights.Length;i++)weights[i].weight0=1;
        mesh.bindposes=new[]{Matrix4x4.identity};
        mesh.boneWeights=weights;
        var renderer=piece.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.rootBone=piece;
        renderer.bones=new[]{piece};
        renderer.localBounds=bounds;
        renderer.sharedMesh=mesh;
        renderer.sharedMaterial=material;
        renderer.quality=SkinQuality.Bone1;
        return renderer;
    }

    void BindSmile(Material mat){
        var lip=new VillageMesh();
        lip.Surface(lipRows,lipColumns,(u,t)=>LipPoint(u,t,0,0,0),skin,Skin,LipTone,false);
        lip.Place(head,speechPivot,"唇",mat,(piece,mesh,material)=>{
            var rest=mesh.vertices;
            var delta=new Vector3[rest.Length];
            void Shape(string label,float jaw,float round,float grin){
                for(int i=0;i<rest.Length;i++){
                    float u=(i%(lipColumns+1))/(float)lipColumns;
                    float t=(i/(lipColumns+1))/(float)lipRows;
                    delta[i]=LipPoint(u,t,jaw,round,grin)-speechPivot-rest[i];
                }
                mesh.AddBlendShapeFrame(label,100,delta,null,null);
            }
            Shape("开口",1,0,0);
            Shape("圆唇",0,1,0);
            Shape("微笑",0,0,1);
            expression=BindFeature(piece,mesh,material,new Bounds(Z*.152f,new Vector3(.22f,.18f,.23f)));
        });
    }

    // Pause at punctuation. Start each reply from its own first
    // syllable so a button press cannot leave the last sentence on the lips.
    internal float Speak(string line,float age,bool showing,float dt){
        float units=age*(elder?5.32f:id==3?6.87f:6.14f);
        int word=(int)units;
        float wide=0,round=0,grin=.03f,voice=0;
        if(string.IsNullOrEmpty(line) && inflection==V(0,0,grin))return 0;
        if(!string.IsNullOrEmpty(line)){
            grin=showing?.463f:elder?.654f:.87f;
            if(word<line.Length){
                char c=line[word];
                if(!char.IsPunctuation(c) && !char.IsWhiteSpace(c)){
                    float arc=Sin(PI*(units-word));
                    float peak=.17f+.83f*arc;
                    if("我过哦火说河多回风活口屋不出路如书竹木故果乎湖".IndexOf(c)>=0)round=peak;
                    else if("没慢半把别门怕碰飞".IndexOf(c)>=0)wide=.37f*arc*arc;
                    else wide=peak*(.709f+.24f*Sin(word*8.012f+id));
                    voice=1;
                }
            }
        }
        var target=V(wide,round,grin);
        inflection=Vector3.Lerp(inflection,target,1-Exp(-dt*28));
        if((inflection-target).sqrMagnitude<.000025f)inflection=target;
        for(int k=0;k<3;k++){
            float amount=inflection[k]*100;
            if(Abs(expression.GetBlendShapeWeight(k)-amount)>.025f)expression.SetBlendShapeWeight(k,amount);
        }
        return voice;
    }
}
