#ifndef KONGLING_SONG_WHALE
#define KONGLING_SONG_WHALE
// A travelling dorsoventral stroke. Flippers have a slower opposing lift,
// including the markings at their edge so that speckles cannot detach.
float3 SongWhaleStroke(float3 p,float t){
    float tail=smoothstep(.2,3.9,-p.z);
    float fin=smoothstep(1.,2.45,abs(p.x))*(1.-smoothstep(1.75,2.82,-p.z));
    float a=t*1.93+p.z*.67;
    p.y+=.68*tail*sin(a)+fin*(.45*sin(t*1.73-abs(p.x)*.81)+.26);
    p.z+=.135*tail*cos(a)*cos(a);
    p.x+=.067*tail*sin(a*.67);
    return p;
}
#endif
