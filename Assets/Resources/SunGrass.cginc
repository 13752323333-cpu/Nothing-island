#ifndef KONGLING_SUNGRASS
#define KONGLING_SUNGRASS
// The bright band on a distant slope arrives at the tips of the nearby
// blades in the same phase. Crosswind ripples keep the crests irregular.
float GrassWave(float2 p,float clock){
    float crest=dot(p,float2(.52,.226))-clock*1.78;
    float crosswind=dot(p,float2(-.18,.33));
    return sin(crest+1.48*sin(crosswind+.63*clock)+.49*sin(1.8*crosswind-crest*.33));
}
#endif
