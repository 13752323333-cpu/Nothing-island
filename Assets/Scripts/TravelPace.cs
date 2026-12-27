using static UnityEngine.Mathf;

// Metres per second of player-directed movement. Neither the simulation
// clock nor a remote player's received positions are scaled. A scripted
// current, an automatic rescue and slope clearance keep their own timing.
internal static class TravelPace {
    internal const float Walk=4.8f,Quick=7.1f,Surface=4.2f;
    internal const float Dive=6.55f,DiveQuick=13.2f,Row=2.65f;
    internal const float Cloud=27,CloudQuick=50,Wind=65;
    internal const float NearLanding=9.6f,BellDodge=7.65f;
    internal const float Vertical=.8f;

    internal static float Ground(bool inWater,bool glide,bool fast)=>
        inWater?Surface:glide && fast?Quick:Walk;

    internal static float Air(float aboveFloor,bool fast,float wind){
        float normal=Lerp(9.12f,17.6f,InverseLerp(4,14,aboveFloor));
        normal=Lerp(normal,24.8f,InverseLerp(25,90,aboveFloor));
        return CloudFlight.TargetSpeed(normal,aboveFloor,fast,wind);
    }
    // Limit the stopping distance without taking control of steering.
    internal static float Approach(float speed,float gap)=>
        Min(speed,Max(Walk,Sqrt(24*Max(0,gap))));
}
