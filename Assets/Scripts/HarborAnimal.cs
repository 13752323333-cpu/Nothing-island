using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    // A pair at each end of the quay shares the same mesh. Body, appendages
    // and the exposed mouth of the shell have separate stroke weights.
    internal static ForestMesh Harbor(int species,Color bud,Color light,Color leaf){
        var model=new ForestMesh(species+405,Detail.Distant);
        var art=new ReefAnimal(model,true,bud,light,leaf);
        switch(species){
            case 0:art.Hermit();break;
            case 1:art.Angel();break;
            case 2:art.Moray();break;
            case 3:art.Glide();break;
            case 4:art.Puffer();break;
            case 5:art.Octopus();break;
            case 6:art.Dragon();break;
            default:throw new System.ArgumentOutOfRangeException(nameof(species));
        }
        model.ReefSpecies(7+species);
        return model;
    }

    void Whelk(){
        // Grow the whorls along an inclined axis. The first turns double
        // back inside the aperture to leave a pearly lip and a dark throat.
        var axis=V(.23f,.678f,-.69f).normalized;
        var down=Vector3.ProjectOnPlane(-Z,axis).normalized;
        var rim=Vector3.Cross(axis,down);
        var foot=V(-.057f,.137f,.124f)-rim*.202f;
        const int rings=164;
        float Turn(float t)=>Max(0,t*rings-8)*.149f;
        Vector3 Shape(float t,float a){
            float j=t*rings,w=Turn(t);
            var ray=rim*Cos(w)+down*Sin(w);
            float k=Exp(-.105f*w);
            var c=foot+1.021f*(1-k)*axis+ray*(k*.202f);
            float open=Ramp(0,7,j);
            float flare=1+.049f*Cos(8*a+.23f*Sin(6*w))+.022f*Sin(37*w+.38f*Cos(3*a));
            float h=k*flare*open*(1-.038f*Ramp(8,13,j))*(1-Ramp(.945f,1,t));
            return c+(ray*(.556f*Cos(a))+axis*(.502f*Sin(a)))*h+
                down*(.192f*(1-Ramp(2,8,j)));
        }
        var clay=C(0x965536);var milk=C(0xffeaca);var slate=C(0x596371);
        Color Shell(float t,float a){
            float j=t*rings,w=Turn(t);
            float ridges=.5f+.5f*Cos(8*a+.23f*Sin(6*w));
            float stripes=Sin(14*w+3*Cos(3*a)+.9f*Cos(7*a));
            float edge=Abs(Sin(a-.381f));
            var band=Mix(clay,milk,.21f+.47f*ridges+.19f*stripes);
            band=Mix(band,slate,.72f*Ramp(.48f,.1f,edge)+.13f);
            band*=.88f+.12f*Sin(25*w+Cos(a*7));
            return Mix(Mix(C(0x291b26),milk,Ramp(3,7,j)),band,Ramp(9,12,j));
        }
        m.Coat(Body,rings,40,Shape,Shell,-32-Armor);
    }

    void Hermit(){
        Whelk();
        var rust=C(0xa63523);var persimmon=C(0xef7545);var sand=C(0xf8c597);
        Loft(Body,0,23,22,(t,a)=>Mix(sand,rust,.14f+Ramp(-.6f,.94f,Sin(a))*.77f),
            Section(-.15f,.085f,0,0),Section(.084f,.057f,.264f,.18f),Section(.353f,.062f,.297f,.183f),
            Section(.55f,.091f,.17f,.12f),Section(.634f,.066f,0,0));
        void Segment(int kind,Vector3 a,Vector3 b,float width,float tip,Color paint){
            var axis=Abs((b-a).normalized.x)<.87f?X:Y;
            var loop=(b-a).normalized*width*.5f;
            Limb(kind,a-loop,(a+b)*.5f+Y*.012f,b+loop*.63f,axis,
                t=>new Vector2(1,.87f)*Lerp(width,tip,t)*(.77f+.3f*BellCurve(t)),
                (t,w)=>Mix(paint,sand,.15f+.68f*Ramp(.34f,.12f,t)+.16f*Sin(4*w)),9,9);
        }
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float x,float y,float z)=>V(s*x,y,z);
            for(int j=0;j<2;j++){
                var hip=At(.181f,.037f,.21f+.14f*j);
                var knee=At(.597f+.074f*j,.198f-.056f*j,.07f+.37f*j);
                var ankle=At(.745f+.037f*j,-.039f,.031f+.52f*j);
                var toe=At(.806f-.09f*j,-.335f,.039f+.64f*j);
                int leg=j==0?Body:Bell;
                Segment(leg,hip,knee,.071f,.061f,rust);
                Segment(leg,knee,ankle,.062f,.041f,persimmon);
                Limb(leg,ankle+Y*.023f,ankle+At(.108f,-.085f,.019f),toe,Z,
                    t=>Vector2.one*Lerp(.045f,.002f,t),(t,a)=>Mix(persimmon,Dark,t*t),11,7);
            }
            var elbow=At(.364f,-.026f,.619f);
            var heel=At(.405f,-.108f,.789f);
            float l=s>0?1:.71f;
            Vector3 Claw(float x,float y,float z)=>heel+l*At(x,y,z);
            Segment(Wing,At(.134f,.039f,.401f),elbow,.105f*l,.094f*l,rust);
            Segment(Wing,elbow,heel,.116f*l,.139f*l,persimmon);
            Bud(Wing,Claw(.018f,.035f,-.09f),Claw(.02f,-.014f,.134f),Claw(-.081f,0,.278f),
                X,.137f*l,.115f*l,persimmon,rust,13,14);
            for(int k=-1;k<=1;k+=2){
                var u=Claw(-.024f,.064f*k,.123f);
                Limb(Wing,u,Claw(-.084f,.129f*k,.298f),Claw(-.152f,.013f*k,.43f),X,
                    t=>new Vector2(.068f,.057f)*l*(1-t*t),
                    (t,a)=>Mix(rust,Bone,Ramp(.2f,.95f,t)),12,9);
            }
            for(int j=0;j<8;j++){
                var p=Claw(.092f-.006f*j,.051f+.02f*Cos(j*1.41f),.009f+.023f*j);
                Pearl(p,.017f*l,sand,Wing,6);
            }
            var eye=At(.111f,.281f,.626f);
            Segment(Body,At(.069f,.137f,.497f),eye,.046f,.033f,sand);
            Lens(eye,At(.54f,.23f,.82f),.053f,C(0x888861));
            Bristle(At(.122f,.13f,.53f),At(.293f,.431f,.856f),At(.583f,.352f,1.223f),.012f,sand,Body,0);
            Bristle(At(.054f,.145f,.583f),At(.026f,.432f,.729f),At(.124f,.438f,.854f),.014f,rust,Body,0);
            for(int i=0;i<3;i++)
                Bud(Body,At(.094f,.063f,.537f),At(.061f,.027f,.653f),At(.01f,.044f*i,.659f),X,
                    .034f,.024f,rust,sand,6,6);
        }
    }
}
