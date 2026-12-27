using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // A nest is one draw. Each chick carries its own foothold in UV1 and
    // its model scale in UV0.y, so the small branch and nest share a pose.
    internal void SeatChick(int first,Vector3 foot,float scale,float yaw){
        var turn=Quaternion.Euler(0,yaw,0);
        for(int k=first;k<Mark;k++){
            p[k]=foot+turn*(p[k]*scale);
            normals[k]=turn*normals[k];
            uv[k]=new Vector2(uv[k].x,scale);
            grain[k]=new Vector2(foot.x,foot.y);
        }
    }
}

// A fledgling still has a short tail, a wide pale gape and fine tufts
// over the first pennaceous feathers. The cream wing bars remain visible
// in the second clutch after the young leave the nest for the branch.
internal sealed class YoungFinch:CreatureArt {
    const int Down=-21,Hard=-22,Iris=-23,Glint=-24,Chin=-25;
    static readonly Color Buff=ForestMesh.C(0xd5b488),Face=ForestMesh.C(0x9d795a),
        Wing=ForestMesh.C(0x443936),Foot=ForestMesh.C(0xb37450),Gap=ForestMesh.C(0xf2cc7c);
    internal YoungFinch(ForestMesh mesh):base(mesh,true){}
    internal static float Yaw(int island,int index)=>island==3?(index==0?151:index==1?181:223):158+index*28;
    internal void Build(int island,int index,Color accent){
        int start=m.Mark;
        bool nest=island==3;
        var mantle=Color.Lerp(ForestMesh.C(nest?0x8d7861:0x78634e),accent,.213f);
        var belly=Color.Lerp(Buff,accent,.055f);
        var dark=Color.Lerp(Wing,accent,.114f);
        TrunkSkin(Down,0,19,23,(u,a)=>{
            float streak=.056f*Sin(13*a+u*5)+.029f*Cos(21*a-u*4);
            return Color.Lerp(belly,mantle,Ramp(-.51f,.33f,Sin(a))+streak);
        },Rib(-.243f,.201f,-.243f,.201f,0),
          Rib(-.203f,.274f,-.171f,.103f,.107f),Rib(-.107f,.341f,-.089f,.051f,.159f),
          Rib(-.041f,.369f,.038f,.056f,.173f),Rib(-.039f,.384f,.164f,.121f,.152f),
          Rib(-.02f,.401f,.201f,.232f,.137f),Rib(.021f,.412f,.194f,.334f,.11f),
          Rib(.069f,.389f,.069f,.389f,0));
        Loft(Down,0,18,23,(u,a)=>{
            float side=Sin(a);
            var cap=Color.Lerp(Face,mantle,Ramp(-.14f,.68f,side));
            cap=Color.Lerp(cap,dark,.59f*Ramp(.21f,0,Abs(side-.071f)));
            return Color.Lerp(belly,cap,Ramp(-.68f,-.31f,side));
        },Section(-.092f,.37f,0,0),Section(-.048f,.386f,.103f,.112f),
          Section(.045f,.387f,.142f,.149f),Section(.134f,.365f,.135f,.134f),
          Section(.208f,.351f,.087f,.089f),Section(.243f,.344f,0,0));
        m.Pelt(start,V(.062f,-.11f,-1),nest?.041f:.029f);
        for(int i=-2;i<=2;i++){
            Feather(Down,0,V(i*.026f,.233f,-.182f),V(i*.035f,.19f,-.323f),
                V(i*.038f,.18f,nest?-.347f:-.43f),X*.032f,dark,Color.Lerp(Face,Bone,.42f));
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<5;i++){
                float h=.272f-.023f*i;
                var axis=V(.004f*s,.036f,-.018f);
                Feather(Down,0,V(.14f*s,h+.04f,.052f),V((.222f-.006f*i)*s,h-.006f,-.125f),
                    V((.109f+.009f*i)*s,h-.051f,-.311f+.023f*i),axis,dark,mantle,7);
            }
            for(int row=0;row<2;row++){
                for(int j=0;j<5;j++){
                    float z=.064f-.087f*row,h=.314f-.024f*j-.03f*row;
                    Feather(Down,0,V(.119f*s,h+.033f,z+.032f),V(.213f*s,h,z-.025f),
                        V(.18f*s,h-.038f,z-.087f),V(0,.023f,-.015f),row==0?mantle:dark,Bone,6);
                }
            }
            var eye=V(.123f*s,.388f,.144f);
            var turn=Quaternion.Euler(0,61*s,0);
            Ellipse(eye,V(.032f,.032f,.013f),Face,Down,11,turn);
            var pupil=eye+turn*Z*.009f;
            Ellipse(pupil,V(.024f,.024f,.014f),ForestMesh.C(0x231912),Iris,13,turn);
            Pearl(pupil+turn*V(-.005f,.007f,.012f),.0041f,Snow,Glint,6);
            Stem(V(s*.106f,.413f,.161f),V(s*.129f,.427f,.132f),V(s*.136f,.432f,.064f),
                .009f,.002f,Color.Lerp(Face,Bone,.5f),Down);
            var ankle=V(.066f*s,.022f,.02f);
            Stem(V(.083f*s,.106f,-.025f),V(.067f*s,.062f,-.073f),ankle,.014f,.01f,Foot,Hard);
            for(int toe=-1;toe<=1;toe++){
                var tip=V(.067f*s+.034f*toe,nest?.004f:-.019f,.1f-.017f*Abs(toe));
                Stem(ankle,ankle+Z*.042f+Y*.009f,tip,.008f,.005f,Foot,Hard,5);
                Stem(tip,tip-Y*.012f+Z*.008f,tip-Y*.018f,.005f,.001f,Wing,Hard,5);
            }
            Stem(V(s*.082f,.326f,.199f),V(s*.059f,.334f,.24f),V(s*.015f,.336f,.309f),
                .014f,.004f,Gap,Hard);
        }
        Loft(Hard,0,9,12,(t,a)=>Color.Lerp(Face,Wing,t),
            Section(.176f,.35f,0,0),Section(.207f,.36f,.075f,.042f),
            Section(.264f,.352f,.041f,.023f),Section(.331f,.331f,0,0));
        Loft(Chin,0,8,12,(t,a)=>Color.Lerp(Gap,Face,t),
            Section(.176f,.307f,0,0),Section(.216f,.309f,.069f,.017f),
            Section(.28f,.321f,.035f,.012f),Section(.323f,.325f,0,0));
        float size=nest?(index==1?.949f:index==0?.804f:.782f)*.526f:(index==1?1.091f:.866f)*.153f;
        float yaw=Yaw(island,index);
        m.SeatChick(start,RelicWork.ChickFoot(island,index),size,yaw);
    }
}
