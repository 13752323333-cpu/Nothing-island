using UnityEngine;
using static UnityEngine.Mathf;

// One field per Blender island, evaluated in its undeformed local coordinates.
// Shore mapping stays one-to-one along each ray. Ground queries invert it.
internal sealed class IslandRelief {
    // Horizontal metres only. Keep the old bridge, ponds and porches at
    // their authored scale. Leave the same proportion of open air between shores.
    internal const float CoreScale=1.32f, Reach=2, Scale=CoreScale*Reach;
    internal float SourceRadius=>radius;
    const float GroveCore=60, GroveBand=16;
    float Extra=>radius*(CoreScale-1);
    // All 155 old-growth pivots fit inside 102 m. Preserve the baked
    // height/shadow atlas, and keep the seed and spring clearings intact.
    float Shoulder=>id==0?102:radius*CoreScale*.747f;
    internal Vector4 GroveSpread=>new Vector4(GroveCore,Extra/(GroveBand+Extra),Extra,0);

    // The first island has an authored height map and root shadow mask.
    // Expand the hills between the last pond and the scalloped lip. Keep the
    // inverse identical in GroveSpace.cginc, the motor and the cooked roots.
    float Spread(float distance)=>distance+Extra*Clamp01((distance-GroveCore)/GroveBand);
    float Unspread(float distance)=>distance-Clamp((distance-GroveCore)*GroveSpread.y,0,Extra);
    internal Vector2 GrovePoint(float x,float z){
        float d=Sqrt(x*x+z*z);
        return new Vector2(x,z)*(d>GroveCore?Unspread(d)/d:1);
    }
    internal static void SpaceIslands(Chart map){
        void Translate(Place a,Place origin){
            a.x+=origin.x*(Scale-1);
            a.z+=origin.z*(Scale-1);
        }
        foreach(var a in map.props){
            if(a.isle>=0)Translate(a,map.islands[a.isle]);
            else if(a.n!="Cloud")Translate(a,a);
        }
        for(int j=0;j<map.seeds.Length;j++)Translate(map.seeds[j],map.islands[j/3]);
        foreach(var land in map.islands)Translate(land,land);
        // Move the two boxed-in seeds to the south bank and the windmill
        // meadow before the terrain masks and lanes are cut. Keep their IDs.
        void OnBank(int slot,float x,float z){
            var seed=map.seeds[slot];
            seed.x=x;seed.z=z;
            seed.y=map.islands[0].Floor(seed.P)+1.06f;
        }
        OnBank(0,-.6f,-28.5f);
        OnBank(1,-27.5f,9);
    }

    const int Pitch=161,Half=80,Sectors=512;
    readonly float[] lift=new float[Pitch*Pitch],rim=new float[Sectors+1];
    readonly float radius,start,maxRim;
    readonly int id;
    internal int Index=>id;
    static float Ramp(float lo,float hi,float x)=>SmoothStep(0,1,InverseLerp(lo,hi,x));
    static float Hill(float x,float z)=>Exp(-x*x-z*z);

    IslandRelief(Chart map,int index){
        var land=map.islands[index];
        id=index;radius=land.s;
        // The old grove has a baked shadow atlas. Only stretch its grass lip
        // beyond the last mapped tree. Elsewhere sculpt whole coves and points.
        start=id==0?radius*.968f:id==5?radius*.732f:Min(32,radius*.69f);
        for(int j=0;j<Sectors;j++){
            float a=j*(PI*2/Sectors);
            float scallop=.023f*Sin(9*a+id)+.013f*Cos(14*a-id);
            float r;
            switch(id){
                case 0:r=.024f+.018f*Sin(5*a)+.019f*Cos(3*a)+scallop*.4f;break;
                case 1:r=.15f*Cos(2*a-1.16f)+.064f*Sin(3*a)+scallop;break;
                case 2:r=.15f*Sin(3*a+.56f)+.08f*Sin(2*a)+scallop;break;
                case 3:r=.116f*Cos(5*a+.44f)+.061f*Sin(2*a)+scallop;break;
                case 4:r=.14f*Sin(2*a-.54f)+.096f*Cos(3*a)+scallop;break;
                default:r=.142f*Cos(2*a)-.078f*Sin(4*a)+scallop;break;
            }
            rim[j]=radius*(id==0?1:CoreScale)*(1+Clamp(r,id==0?0:-.173f,id==0?.061f:.203f));
        }
        rim[Sectors]=rim[0];
        maxRim=Max(rim)+.021f;
        var hut=TrailShelters.Site(map,id)-land.P;
        var home=map.Home(id)-land.P;
        for(int j=0;j<Pitch;j++)for(int k=0;k<Pitch;k++){
            float x=k-Half,z=j-Half,d=Sqrt(x*x+z*z);
            if(d>radius+2)continue;
            // Keep the spawn, cottage foundations, pool beds and light seeds
            // at their authored elevations, with smooth shoulders around them.
            float mask=Ramp(.245f,.56f,d/radius);
            void Clear(float px,float pz,float inner,float blend){
                float dx=x-px,dz=z-pz;
                mask=Min(mask,Ramp(inner,inner+blend,Sqrt(dx*dx+dz*dz)));
            }
            Clear(hut.x,hut.z,8,12);
            Clear(home.x,home.z,9,12);
            if(id==0){Clear(-16,18,6,9);Clear(0,-13,11,12);}
            foreach(var seed in map.seeds){
                if(Abs(seed.x-land.x)>radius+10 || Abs(seed.z-land.z)>radius+10)continue;
                Clear(seed.x-land.x,seed.z-land.z,10.5f,14);
            }
            foreach(var lake in map.pools.all){
                if(lake.isle!=id)continue;
                float edge=lake.Radius(land.x+x,land.z+z);
                mask=Min(mask,Ramp(1.22f,1.22f+11/Min(lake.rx,lake.rz),edge));
            }
            float h=Height(x/radius,z/radius,d/radius);
            // Sample the same glade as the final field after coast expansion.
            if(mask>0 && OpenCountry.HasDowns(id)){
                var point=Stretch(new Vector3(x,0,z));
                float scale=radius*Scale;
                float clearing=OpenCountry.Glade(id,scale,point.x,point.z);
                float low=1.3f+.94f*Sin(.048f*x+.037f*z)+.88f*Cos(.072f*z-.034f*x);
                low-=.61f*land.Terrain(x,z,d);
                // The plinth and entrance stairs have fixed world elevations.
                float yard=HearthMap.LotDistance(id,land.x+point.x,land.z+point.z);
                h=Lerp(h,low,clearing*.94f*Ramp(7,14,yard));
            }
            // Low hummocks run through the clearings too. Keep ledges, the
            // spring crossing and the exported seam at their exact elevations.
            float verge=Ramp(.73f,2.1f,Abs(x-1.47f*Sin(.32f*z)));
            float texture=Ramp(0,2,radius-d)*(.26f+.74f*verge);
            if(id==0)texture*=Ramp(11,15,Sqrt(x*x+(z+13)*(z+13)));
            lift[j*Pitch+k]=mask*(h+.86f*(PerlinNoise(x*.086f+43,z*.09f+51)-.5f))
                +texture*Humus(x,z,id);
        }
    }
    internal static float Humus(float x,float z,int id)=>
        .153f*(PerlinNoise(x*.43f+17+id*4,z*.49f+13)-.5f)
        +.061f*(PerlinNoise(x*.82f+73,z*.84f+81+id*7)-.5f);
    float Height(float u,float v,float r){
        switch(id){
            case 0: // A wall of mist with two saddles overlooking the grove.
                float wall=Ramp(.44f,.84f,r);
                return wall*(7.5f+4*Sin(u*6+v*3)+3*Cos(v*8-u*2))+
                    10*Hill((u+.54f)*4,(v-.55f)*4)-3*Ramp(.88f,1,r);
            case 1: // Birch valley curves between a high west bank and low east pasture.
                float creek=u+.19f*Sin(v*5);
                return 9.3f*Ramp(.14f,.68f,Abs(creek))*(1-.38f*u)+
                    2.7f*Sin(v*6+u*2)-2.25f*Hill(creek*5,0);
            case 2: // Twin spurs, separated by a winding ravine.
                float x=u-.19f*Sin(v*4);
                return 16*Hill((x-.50f)*3.8f,(v-.42f)*1.54f)+
                    13*Hill((x+.53f)*4,(v-.13f)*1.4f)-4*Hill(x*4,(v-.44f)*1.7f)+1.9f*Sin(8*v);
            case 3: // Three broad curved terraces rise towards the cherry ridge.
                float ledge=v+.39f*u*u+.11f*Sin(u*5);
                return 3.9f*Ramp(.06f,.21f,ledge)+4.3f*Ramp(.39f,.52f,ledge)
                    +4.6f*Ramp(.71f,.86f,ledge)-2*Ramp(.37f,.78f,-v);
            case 4: // Steep redwood massif split by a narrow pass.
                return 22*Hill((u-.38f)*2.57f,(v-.57f)*2.61f)+
                    14*Hill((u+.52f)*3.64f,(v-.48f)*2.5f)+6*Hill((u-.74f)*4,(v+.36f)*2.33f);
            default: // Wind-scoured, mostly low rim with one lonely headland.
                return -3.4f*Ramp(.53f,.94f,r)+1.3f*Sin(13*u+v*5)+
                    11*Hill((u+.47f)*4.36f,(v-.68f)*4.6f);
        }
    }
    public float Rise(float x,float z){
        float u=Clamp(x+Half,0,Pitch-1.001f),v=Clamp(z+Half,0,Pitch-1.001f);
        int i=(int)v*Pitch+(int)u;
        u-=(int)u;v-=(int)v;
        return Lerp(Lerp(lift[i],lift[i+1],u),Lerp(lift[i+Pitch],lift[i+Pitch+1],u),v);
    }
    // World-space shoulders are modelled at metre scale. Only the mapping
    // of the original perimeter changes, never the scale of a prop.
    public float Foothills(float x,float z)=>FarTrails.Height(id,x,z,Shoulder,radius*Scale);
    public float Coast(float x,float z)=>Reach*CoreCoast(x,z);
    float CoreCoast(float x,float z){
        float edge=Rim(x,z);
        return id==0?Spread(edge):edge;
    }
    float Rim(float x,float z){
        float f=Atan2(z,x)*(Sectors/(PI*2));
        if(f<0)f+=Sectors;
        int i=Min((int)f,Sectors-1);
        return Lerp(rim[i],rim[i+1],f-i);
    }
    public bool Source(ref float x,ref float z,ref float distance){
        if(distance>Shoulder){
            if(distance>Reach*(maxRim+(id==0?Extra:0)))return false;
            float edge=CoreCoast(x,z);
            if(distance>edge*Reach+.02f)return false;
            float inner=Shoulder+(distance-Shoulder)*((edge-Shoulder)/(edge*Reach-Shoulder));
            x*=inner/distance;z*=inner/distance;distance=inner;
        }
        if(id==0 && distance>GroveCore){
            float r0=Unspread(distance);
            x*=r0/distance;z*=r0/distance;distance=r0;
        }
        if(distance<=start)return true;
        if(distance>maxRim)return false;
        float end=Rim(x,z);
        if(distance>end+.02f)return false;
        float r=start+(distance-start)*(radius-start)/(end-start);
        x*=r/distance;z*=r/distance;distance=r;
        return true;
    }
    public Vector3 Warp(Vector3 p){
        p.y+=Rise(p.x,p.z);
        p=Stretch(p);
        if(p.x*p.x+p.z*p.z>Shoulder*Shoulder)p.y+=Foothills(p.x,p.z);
        return p;
    }
    Vector3 Stretch(Vector3 p){
        float d2=p.x*p.x+p.z*p.z;
        if(d2>start*start){
            float d=Sqrt(d2);
            float s=(start+(d-start)*(Rim(p.x,p.z)-start)/(radius-start))/d;
            p.x*=s;p.z*=s;
        }
        if(id==0 && d2>GroveCore*GroveCore){
            float d=Sqrt(p.x*p.x+p.z*p.z);
            float factor=Spread(d)/d;
            p.x*=factor;p.z*=factor;
        }
        float inner=p.x*p.x+p.z*p.z;
        if(inner>Shoulder*Shoulder){
            inner=Sqrt(inner);
            float edge=CoreCoast(p.x,p.z);
            float d=Shoulder+(inner-Shoulder)*((edge*Reach-Shoulder)/(edge-Shoulder));
            p.x*=d/inner;p.z*=d/inner;
        }
        return p;
    }
    public static void Apply(Chart map){
        for(int i=0;i<map.islands.Length;i++)map.islands[i].relief=new IslandRelief(map,i);
        void Move(Place a,int index){
            var land=map.islands[index];
            var q=land.relief.Warp(a.P-land.P)+land.P;
            a.x=q.x;a.y=q.y;a.z=q.z;
        }
        foreach(var a in map.props)if(a.isle>=0)Move(a,a.isle);
        for(int j=0;j<map.seeds.Length;j++)Move(map.seeds[j],j/3);
        foreach(var land in map.islands)land.s*=Scale;
    }
}
