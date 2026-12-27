using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    // Clione has a clear mantle. Keep the digestive glands in the opaque
    // mesh and the skin and swimming lobes together on one translucent pass.
    void Angel(){
        var amber=C(0xff832e);var lemon=C(0xffd87d);
        Bud(Body,-Y*.087f,V(0,.162f,.014f),Y*.503f,X,.094f,.081f,amber,lemon,21,15,-32-Glow);
        for(int s=-1;s<=1;s+=2){
            Bud(Body,V(s*.031f,.43f,0),V(s*.102f,.68f,.061f),V(s*.034f,.783f,.012f),
                X,.066f,.068f,lemon,amber,15,12,-32-Glow);
            Bud(Body,V(s*.043f,.047f,.031f),V(s*.13f,.24f,.069f),V(s*.04f,.371f,0),
                X,.054f,.068f,lemon,amber,14,11);
        }
    }

    internal static ForestMesh ClearAngel(){
        var m=new ForestMesh(812,Detail.Distant);
        var art=new ReefAnimal(m,true,Snow,Snow,Snow);
        var glass=C(0xa1c7f7);var tip=C(0xffb370);
        var ribs=new[]{
            Section(-1.05f,-.193f,0,0),Section(-.882f,-.138f,.1f,.077f),
            Section(-.582f,-.043f,.211f,.183f),Section(-.246f,.01f,.232f,.2f),
            Section(.146f,.018f,.19f,.174f),Section(.456f,.01f,.135f,.113f),
            Section(.61f,0,.198f,.156f),Section(.758f,0,.143f,.106f),Section(.813f,0,0,0)};
        m.Coat(Body,53,28,(t,a)=>{
            var row=CrossSection(ribs,t);
            float f=1+.019f*Cos(13*a+2*t);
            return V(row.z*Cos(a)*f,row.x,row.y-row.w*Sin(a)*f);
        },(t,a)=>Mix(Mix(tip,glass,Ramp(.018f,.201f,t)),Snow,.096f+.071f*Sin(a*13)));
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float x,float y,float z)=>V(s*x,y,z);
            art.Limb(Body,At(.099f,.645f,0),At(.207f,.824f,.02f),At(.216f,1,.13f),X,
                t=>Vector2.one*Lerp(.078f,.004f,t),(t,a)=>Mix(glass,Snow,t),19,12);
            Vector3 Lobe(float u,float f){
                float w=Pow(1-.986f*f*f,.96f);
                return At(.1f+f*.618f+.052f*w*Sin(PI*u),.258f+.164f*f+(u-.5f)*w*(.392f+.25f*f),
                    .115f*Sin(f*PI+.228f)-.166f*f*f+.055f*w*Sin(PI*u)+.008f*Cos(29*u)*f);
            }
            m.Web(Wing,27,18,Lobe,(u,t)=>Mix(glass,Snow,
                .386f*Pow(Abs(2*u-1),6)+.106f*Pow(Abs(Cos(28*u)),8)));
        }
        m.ReefSpecies(8);
        return m;
    }

    void Octopus(){
        var apricot=C(0xf3ad9c);var plum=C(0x784574);var peach=C(0xffb99b);
        var orchid=C(0xc77c8e);
        // Mantle, head and web form a single surface from the folded skirt
        // to the upper pole. Eight separate arms continue past its scallops.
        Vector3 Skirt(float a){
            float rib=Pow(.5f+.5f*Cos(8*a),2);
            return Rad(a)*(.512f+.139f*rib+.053f*Sin(3*a))-
                Y*(.606f+.094f*rib+.061f*Sin(a+.19f));
        }
        var rings=new[]{
            Section(-.619f,0,.457f,.476f),Section(-.356f,0,.369f,.359f),
            Section(-.094f,.016f,.318f,.341f),Section(.076f,.023f,.284f,.261f),
            Section(.294f,-.038f,.331f,.321f),Section(.552f,-.071f,.284f,.254f),
            Section(.733f,-.082f,.151f,.134f),Section(.788f,-.081f,0,0)};
        m.Coat(Body,44,64,(t,a)=>{
            if(t==0)return -Y*.256f;
            var row=CrossSection(rings,t);
            var p=V(row.z*Cos(a),row.x,row.y-row.w*Sin(a));
            return Vector3.Lerp(Skirt(-a),p,Ramp(.023f,.297f,t));
        },(t,a)=>Mix(Mix(Mix(plum,orchid,Ramp(0,.17f,t)),apricot,Ramp(.21f,.72f,t)),
            Bone,.59f*(1-Ramp(0,.039f,t))+.07f*Cos(8*a)),0);
        Ellipse(-Y*.206f,V(.33f,.241f,.339f),plum,Body,17);
        for(int i=0;i<8;i++){
            float a=i*Tau/8;
            var ray=Rad(a);var right=Rad(a+PI*.5f);
            Vector3 Arm(float t){
                var elbow=Skirt(a);
                var q=Vector3.Lerp(ray*.224f-Y*.289f,elbow,Ramp(0,.64f,t));
                float u=Ramp(.52f,1,t);
                return q+u*(ray*(.13f+.072f*Cos(i*7.1f))-Y*(.091f+.084f*Sin(i))+
                    right*(.094f*Sin(i*3.79f)))+Y*.069f*u*u*u;
            }
            Cord(Bell,Arm,right,t=>Lerp(.099f,.009f,t),
                (t,b)=>Mix(orchid,peach,.5f-.35f*Cos(b)+.24f*t),21,9);
            for(int j=0;j<7;j++){
                float t=.36f+.086f*j;
                var p=Arm(t)-Y*Lerp(.08f,.01f,t);
                Ellipse(p,V(.028f,.016f,.029f)*(1.25f-.8f*t),Bone,Bell,7);
            }
        }
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float x,float y,float z)=>V(s*x,y,z);
            var eye=At(.239f,.046f,.167f);
            Ellipse(eye,V(.081f,.081f,.088f),orchid,Body,14);
            Lens(eye+At(.056f,0,.031f),At(.76f,.035f,.672f),.052f,C(0x49345e),Body,.827f);
            Limb(Wing,At(.151f,.343f,-.045f),At(.422f,.622f,.152f),At(.659f,.813f,-.071f),Z,
                t=>new Vector2(.219f,.069f)*BellCurve(t)*(.51f+.835f*t),
                (t,a)=>Mix(orchid,peach,.32f+.46f*t+.118f*Cos(3*a)),24,18);
        }
    }
}
