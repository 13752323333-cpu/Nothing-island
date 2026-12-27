using UnityEngine;
using static UnityEngine.Mathf;

// Mesh calibration in metres stays separate from the illustrated scale
// seen at the normal third-person camera distance. No camera-dependent
// scaling, so an animal never changes size as the player approaches.
internal static class WildSize {
    internal static float Model(int id)=>id switch{
        0=>.39f,1=>.454f,2=>.389f,3=>.061f,4=>.182f,5=>1.225f,6=>.247f,
        7=>.138f,8=>.195f,9=>.063f,10=>.196f,_=>1
    };
    static float Display(int id)=>(AnimalKind)id switch{
        AnimalKind.Hare=>1.28f,AnimalKind.Deer=>1.14f,AnimalKind.Fox=>1.1f,
        AnimalKind.Finch=>2.1f,AnimalKind.Owl=>1.42f,
        AnimalKind.Frog=>1.9f,AnimalKind.Hedgehog=>1.34f,
        AnimalKind.Snail=>2f,AnimalKind.Swift=>1.35f,_=>1
    };
    internal static float Pet(int id)=>Model(id)*Display(id);
    internal static float Rabbit=>Pet(0);
    internal static float Kit=>Rabbit*.76f;
    internal static float Returned(int site)=>site==0?Kit:site==3?.31f:1;
    internal static float Shore(int site)=>site==0?Rabbit:site==3?Pet(3):site==6?Pet(1):Kit;
    internal static float Pen(int id,int meals,bool fromWild){
        // The care level still starts at zero for an adopted adult.
        float young=id>=3?.82f:.76f;
        return Pet(id)*(fromWild?1:Lerp(young,1,meals/3f));
    }
    // The lens, ink and food targets follow the same scale as the body.
    internal static float Centre(int id)=>Display(id)*(id switch{
        0=>.154f,1=>.463f,2=>.295f,3=>.051f,4=>.109f,_=>0
    });
    internal static float Radius(int id)=>Display(id)*(id switch{
        0=>.26f,1=>.535f,2=>.552f,3=>.106f,4=>.244f,5=>2.17f,_=>.171f
    });
    internal static float Nose(int id)=>Display(id)*(id switch{
        0=>.221f,1=>.435f,2=>.437f,3=>.058f,4=>.132f,5=>1.97f,_=>.093f
    });
    internal static float Forest(int kind,float variation){
        float size=Clamp(1+(variation-1)*.52f,.84f,1.12f);
        return size*Pet((int)AnimalKind.Frog+kind);
    }
    internal static float ForestCentre(int kind,float scale)=>scale*(kind==3?0:kind==0?.237f:kind==1?.341f:.312f);
    internal static float ForestRadius(int kind,float scale)=>scale*(kind==3?1.13f:kind==0?.463f:.71f);
    internal static float Grip(float radius)=>Clamp(radius,.12f,.97f);
}
