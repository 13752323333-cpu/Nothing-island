using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    // The cavity, the two lips and their soft edges share one continuous
    // mesh. Each shape is evaluated back on the cheek, even in profile.
    const int lipRows=16,lipColumns=36;
    static Vector3 speechPivot=>H-Y*.132f;
    SkinnedMeshRenderer expression;
    Vector3 inflection;

    Vector3 LipPoint(float u,float t,float jaw,float rounded,float grin){
        float f=u*2-1;
        float core=Max(0,1-f*f);
        float taper=Pow(core,.69f);
        float width=id==0?.036f:id==1?.038f:id==2?.052f:id==3?.041f:id==4?.049f:id==5?.04f:.046f;
        float x=f*width*(1+.063f*grin-.187f*rounded);
        float smile=id==3?.0072f:id==4?-.001f:id==1?.0019f:elder?.0044f:.0038f;
        float y=-.132f+(smile+.0058f*grin)*f*f+(id==6?.002f*f:0);
        y+=.0018f*Sin(PI*Abs(f)*2)*core;
        float step=t*lipRows;
        float open=(.002f+.0185f*jaw+.014f*rounded)*taper;
        float lower=Clamp01(1-step*.25f),upper=Clamp01((step-12)*.25f);
        float bow=.0033f*Hill((Abs(f)-.31f)/.21f);
        y+=open*(Clamp01((step-4)/8)-.79f)+((.0056f+bow)*upper-.0083f*lower)*taper;
        float edge=lower+upper;
        float roll=Sin(PI*edge);
        float z=(elder?.00129f:.00081f)+taper*(.0045f*(1-edge)+.0039f*roll+.0042f*rounded);
        return OnSkin(x,y,z);
    }

    Color LipTone(float u,float t){
        float f=Abs(2*u-1);
        int row=RoundToInt(t*lipRows);
        var tone=Color.Lerp(skin,Dye(elder?0x9c5949:0xad4143),female?.75f:.59f);
        var shade=Color.Lerp(Dye(0x391922),tone,.15f);
        if(row<4 || row>12){
            float edge=Abs(row-8)*.125f;
            var lip=row<4?Color.Lerp(tone,skin,.21f):tone*.97f;
            float glint=row==2?.19f*Hill((f-.24f)/.31f):0;
            return Color.Lerp(lip,skin,Clamp01(glint+.68f*Pow(edge,6)+.3f*f*f));
        }
        if(row>=10)return Color.Lerp(shade,Dye(0xe8b598),
            (row==11?.72f:.15f)*(1-SmoothStep(0,1,InverseLerp(.45f,.84f,f))));
        if(row==5 || row==6)return Color.Lerp(shade,tone,(1-f*f)*.44f);
        return shade;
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
            var weights=new BoneWeight[rest.Length];
            for(int i=0;i<rest.Length;i++)weights[i].weight0=1;
            mesh.bindposes=new[]{Matrix4x4.identity};
            mesh.boneWeights=weights;
            expression=piece.gameObject.AddComponent<SkinnedMeshRenderer>();
            expression.rootBone=piece;
            expression.bones=new[]{piece};
            expression.localBounds=new Bounds(Z*.152f,new Vector3(.22f,.18f,.23f));
            expression.sharedMesh=mesh;
            expression.sharedMaterial=material;
            expression.quality=SkinQuality.Bone1;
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
