// Match IslandRelief.GrovePoint in the canopy shadow and root passes.
float4 _GroveSpread;
float2 GroveUV(float2 p){
    float d=length(p);
    float extra=clamp((d-_GroveSpread.x)*_GroveSpread.y,0,_GroveSpread.z);
    return p*((1-extra/max(d,.001))/160)+.5;
}
