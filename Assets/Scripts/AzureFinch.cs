using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    // A small forest songbird. The forked streamers, head plume and seven
    // spots on each folded wing identify it in evening light and in flight.
    internal static void AzureFinch(ForestMesh m){
        var cobalt=C(0x174079);var sky=C(0x4bb8dd);
        var velvet=C(0x0c2143);var cream=C(0xffe1b1);var mint=C(0x9af3ef);
        var neck=new Vector3(0,.936f,.231f);
        int torso=m.Mark;
        m.Enamel(22,42,(u,v)=>{
            float a=PI*(u-.5f);
            float r=Max(.001f,Cos(a));
            var d=Rad(v*Tau);
            return Y*(.596f+.447f*Sin(a))+Z*(.167f*Sin(a)-.066f)+
                new Vector3(.382f*r*d.x,0,.54f*r*d.z);
        },(u,v)=>{
            float mask=Sin(Tau*v)+.224f*Cos(10*PI*v)+.36f*(.64f-u);
            return Color.Lerp(Color.Lerp(cobalt,sky,u),cream,SmoothStep(0,1,InverseLerp(.163f,.527f,mask)));
        },Plume,true);
        // A full ruff under the bill, feathered in curved rows.
        m.Oval(Y*.664f+Z*.282f,new Vector3(.281f,.312f,.278f),cream,Plume,17,11);
        for(int i=0;i<12;i++){
            float a=i/11f*2.291f-1.143f;
            var d=Z*Cos(a)+X*Sin(a);
            var root=neck+d*.232f-Y*.141f;
            Leaf(m,root,root+d*.169f-Y*.176f,root+d*.067f-Y*(.289f+.069f*Cos(a*2)),
                (X*Cos(a)-Z*Sin(a))*.074f,d*.032f,Peach,Ivory,Plume,false,9);
        }
        var head=neck+Z*.113f+Y*.076f;
        m.Enamel(24,48,(u,v)=>{
            float h=PI*(u-.5f),r=Max(.0001f,Cos(h));
            return head+new Vector3(.397f*r*Cos(Tau*v),.355f*Sin(h),.369f*r*Sin(Tau*v));
        },(u,v)=>{
            float sun=Sin(Tau*v);
            float cap=u+.138f*sun;
            var crown=Color.Lerp(cobalt,sky,SmoothStep(0,1,cap-.093f));
            return Color.Lerp(cream,crown,SmoothStep(0,1,InverseLerp(.431f,.561f,cap)));
        },Plume,true);
        for(int j=-2;j<=2;j++){
            float w=j*.056f;
            var root=head+X*w+Y*.31f-Z*.031f;
            var tip=root+X*(j*.092f)+Y*(.254f-.046f*Abs(j))+Z*(-.162f+.054f*j);
            Leaf(m,root,root+Y*.297f+Z*.064f,tip,X*.055f,Z*.026f,cobalt,j%2==0?Jade:sky,Plume,true,13);
        }
        for(int s=-1;s<=1;s+=2){
            var x=X*s;
            var cheek=head+x*.254f+Z*.168f-Y*.056f;
            m.Oval(cheek,new Vector3(.142f,.117f,.126f),Ivory,Plume,13,8);
            for(int n=0;n<5;n++){
                var a=cheek+x*.063f-Z*(.082f*n)-Y*(.052f-.031f*n);
                Leaf(m,a,a+x*.119f-Z*.065f,a+x*.118f-Z*.286f+Y*(.063f+.036f*n),Y*.049f,x*.036f,
                    n<2?Ivory:velvet,n%2==1?mint:sky,Plume,false,8);
            }
            var brow=head+x*.131f+Z*.302f+Y*.128f;
            Line(m,u=>brow+x*(.174f*u)+Y*(.039f*Sin(PI*u)-.008f*u)-Z*(.136f*u),
                .021f,.009f,Ivory,Plume,11,6);
        }
        m.Weight(torso,4);
        for(int s=-1;s<=1;s+=2){
            var x=X*s;
            int face=m.Mark;
            var eye=head+x*.206f+Z*.277f+Y*.047f;
            m.Oval(eye,new Vector3(.119f,.127f,.076f),velvet,Plume,14,10);
            m.Iris(eye+Z*.028f,new Vector3(.088f,.103f,.069f),Black,Heart,Ivory,Glaze,Moon);
            m.Weight(face,7);
            // Broad primaries overlap the coverts. Their hinges track the
            // main wing in the depth pass as well as the colour pass.
            int wing=m.Mark;
            var joint=x*.293f+Y*.691f+Z*.118f;
            m.Oval(joint+x*.037f-Y*.055f-Z*.175f,new Vector3(.141f,.216f,.338f),cobalt,Plume,15,9);
            for(int k=0;k<9;k++){
                float f=k/8f;
                var root=joint+x*(.087f*f)-Z*(.061f*f)+Y*(.069f-.19f*f);
                var end=x*(.511f+.057f*Sin(f*PI))+Y*(.289f+.423f*(1-f))-Z*(.846f-.212f*f);
                var mid=Vector3.Lerp(root,end,.49f)+x*.171f+Y*.066f;
                Leaf(m,root,mid,end,Y*.074f+Z*.031f,x*.041f,cobalt,k%2==0?sky:mint,Plume,true,12);
            }
            for(int j=0;j<7;j++){
                float a=j/6f;
                var p=joint+x*(.147f+.073f*Sin(a*PI))-Z*(a*.457f)+Y*(.013f*Sin(a*7)-.017f);
                m.Oval(p,Vector3.one*(.018f+.014f*a),j==2?Gold:Ivory,Lining,8,5);
            }
            m.Weight(wing,5);
            int tail=m.Mark;
            for(int k=0;k<3;k++){
                float t=k*.4f;
                var root=x*(.068f+t*.107f)+Y*.553f-Z*.342f;
                var tip=x*(.381f-.31f*t)+Y*(.656f-.296f*t)-Z*(1.774f-.744f*t);
                var bend=root+x*.248f-Y*.342f-Z*.682f;
                Leaf(m,root,bend,tip,x*.093f+Y*.055f,Y*.041f,cobalt,k==0?mint:sky,Plume,true,21);
                if(k==0){
                    var p=tip+Z*.121f-Y*.064f;
                    m.Oval(p,new Vector3(.063f,.026f,.129f),Azure,Glaze,8,5);
                    m.Oval(p+Y*.026f,Vector3.one*.029f,Gold,Gilt,8,5);
                }
            }
            m.Weight(tail,6);
            var heel=x*.137f+Y*.069f;
            Rail(m,heel,heel+Y*.241f+Z*.03f,.024f,Brass,Timber,7);
            for(int k=-1;k<=1;k++){
                var tip=heel+X*(k*.064f)+Z*(.174f-.026f*Abs(k))-Y*.049f;
                Line(m,u=>Vector3.Lerp(heel,tip,u)+Y*.029f*Sin(PI*u),.024f,.011f,Brass,Timber,7);
                Rail(m,tip,tip-Y*.019f+Z*.036f,.01f,Black,Timber,6);
            }
        }
        for(int s=-1;s<=1;s+=2){
            int beak=m.Mark;
            float half=s;
            m.Enamel(11,13,(u,v)=>{
                float width=.127f*Pow(Max(.001f,1-u),.75f);
                float h=.783f+.01f*Sin(u*PI);
                return new Vector3(width*Cos(PI*v),.978f+.018f*half+width*.73f*half*Sin(PI*v)-.064f*u*u,
                    h-.154f+.239f*u);
            },(u,v)=>Color.Lerp(Brass,half>0?Heart:Peach,u),Glaze);
            m.Weight(beak,s==1?8:9);
        }
    }
}
