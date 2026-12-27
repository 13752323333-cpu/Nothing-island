using UnityEngine;
using static UnityEngine.Mathf;

// World dimensions in metres. Model-space coordinates stay untouched for
// skinning, UVs and authored joints. The game and every pet use the same
// conversion. An ink target remains easy to select at a distance.
internal static class WildSize {
    internal const float Rabbit=.39f,Kit=.251f,Fawn=.454f,Songbird=.061f;
    internal static float Returned(int site)=>site==0?Kit:site==3?.31f:1;
    internal static float Shore(int site)=>site==0?Rabbit:site==3?Songbird:site==6?Fawn:Kit;
    internal static float Pet(int id)=>id switch{
        0=>Rabbit,1=>Fawn,2=>.389f,3=>Songbird,4=>.182f,5=>1.225f,_=>.247f
    };
    // The lens tracks the chest, not the foot pivot. Juveniles change
    // these values along with their growing skeleton.
    internal static float Centre(int id)=>id switch{
        0=>.154f,1=>.463f,2=>.295f,3=>.051f,4=>.109f,_=>0
    };
    internal static float Radius(int id)=>id switch{
        0=>.26f,1=>.535f,2=>.552f,3=>.106f,4=>.244f,5=>2.17f,_=>.171f
    };
    internal static float Nose(int id)=>id switch{
        0=>.221f,1=>.435f,2=>.437f,3=>.058f,4=>.132f,5=>1.97f,_=>.093f
    };
    internal static float Forest(int kind,float variation){
        float size=Clamp(1+(variation-1)*.52f,.84f,1.12f);
        return size*(kind switch{0=>.138f,1=>.195f,2=>.063f,_=>.196f});
    }
    internal static float ForestCentre(int kind,float scale)=>scale*(kind==3?0:kind==0?.237f:kind==1?.341f:.312f);
    internal static float ForestRadius(int kind,float scale)=>scale*(kind==3?1.13f:kind==0?.463f:.71f);
    internal static float Grip(float radius)=>Clamp(radius,.12f,.97f);
}
