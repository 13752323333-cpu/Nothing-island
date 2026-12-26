using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    static float S(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
    static float Sin(float a)=>Mathf.Sin(a);
    static float Cos(float a)=>Mathf.Cos(a);
    float Channel(float t){
        t=Mathf.Clamp01(t);
        return (isle%2==0?1:-1)*(isle==6?7.5f:6+isle)*Sin(t*Mathf.PI)+3*Sin(t*Tau);
    }
    float Bed(float z){
        float t=Mathf.Clamp01((z-18)/54);
        return -40-4*(isle%3)-18*S(0,.48f,t)+9*S(.6f,1,t);
    }
    Vector3 Route(float t){
        float z=18+t*54;
        return new Vector3(Channel(t),Bed(z),z);
    }
    // One half-width for the vault, portal rims, side columns and kelp.
    const float CaveRadius=9.75f;
    float Ground(float x,float z){
        float r=Mathf.Sqrt(x*x+z*z);
        float n=Mathf.PerlinNoise(.031f*x+18+isle,22+z*.032f)-.5f;
        float micro=Mathf.PerlinNoise(.14f*x+39,.14f*z+21)-.5f;
        float ridge=Sin(x*.121f+Cos(z*.132f))+Cos(z*.174f+x*.065f);
        float h;
        switch(isle){
            case 0: // quiet concentric dune terraces
                h=-49+13*Cos(.145f*r)+n*16+ridge*2;break;
            case 1: // weathered fault staircases
                float terrace=3.4f+2*Sin(.089f*z+x*.036f)+n*5;
                float shelf=Mathf.Floor(terrace);
                h=-72+(shelf+S(.65f,1,terrace-shelf))*6+ridge*1.75f;break;
            case 2: // two deep trenches, divided by a narrow spine
                float g=(Mathf.Abs(x-10*Sin(z*.071f))-31)/12;
                h=-37-42*Mathf.Exp(-g*g)+ridge*5+n*19;break;
            case 3: // long, petal-shaped tidal furrows
                h=-51+15*Cos(x*.148f+z*.042f+3*Sin(.071f*z))+11*Sin(.078f*r)+n*16;break;
            case 4: // sheltered mounds with a deep channel between them
                h=-59+35*Mathf.Pow(Mathf.Clamp01(.36f+n+.22f*ridge),2)+8*Cos(r*.12f);break;
            case 6: // winding, reed-filled gullies
                h=-51+16*Sin(.142f*x+1.8f*Sin(.12f*z))+17*n+ridge*2;break;
            default: // nested impact bowls and a sinuous central ridge
                float bowl=Mathf.Sqrt((Mathf.Abs(x)-46)*(Mathf.Abs(x)-46)+z*z);
                h=-39-41*Mathf.Exp(-bowl*bowl*.0018f)+7*Cos(bowl*.25f)+n*14;break;
        }
        // Meandering sand waves perpendicular to the local current.
        float drift=Sin(.079f*z+isle)+.34f*Cos(x*.18f);
        float ripple=(.118f+.15f*micro)*Sin(x*1.07f+.52f*z+drift*2.6f+3*n)+.06f*Sin(z*.47f+x*.62f);
        h=Mathf.Clamp(h+micro*3+ripple,-85,-17);
        float lane=1-S(CaveRadius+3,CaveRadius+16,Mathf.Abs(x-Channel((z-18)/54)));
        float ramp=Bed(z)+12*(1-S(-56,-5,z));
        h=Mathf.Lerp(h,ramp+(1-S(-15,-9,z))*(micro*2+ripple),lane*S(-76,-47,z)*(1-S(75,94,z)));
        // Leave a shelf between the descent and the ruin. A camera behind a
        // small swimmer must not land under the uphill side of the path.
        float landing=Bed(-26)+12*(1-S(-56,-5,-26));
        float brush=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z+26)*.81f);
        h=Mathf.Lerp(landing+.23f*micro+.11f*n+.32f*ripple,h,S(9,16,brush));
        // A continuous rising bank bounds swimming, even above the tunnel.
        float lip=r+1.6f*Sin(x*.21f)+2*Sin(.19f*z);
        return Mathf.Lerp(h,6+ridge,S(86,Radius,lip));
    }
    Vector3 Bottom(float x,float z)=>new Vector3(x,Ground(x,z),z);
    // A winding, through-swimmable shell. Inner vault, outer cap and both
    // portal rims have matching solid triangles. The seafloor is continuous.
    void Tunnel(ForestMesh m){
        const int runs=54,arcs=32;
        Vector3 V(int k,int j,bool outer){
            float t=k/(float)runs;
            float a=(j/(float)arcs*1.26f-.13f)*Mathf.PI;
            float room=S(.21f,.46f,t)*(1-S(.58f,.8f,t));
            float joint=Mathf.PerlinNoise(Cos(a)*3+8+isle,15*t+Sin(a)*2)-.5f;
            float r=CaveRadius+room*4+.5f*Sin(19*t+isle)+.47f*Cos(a*7+k*.42f)+joint*1.44f;
            float h=10+room*6+.76f*Sin(24*t+a*6)+.52f*Sin(a*5-isle)+joint*2;
            // Both shells and the portal caps sample this same section.
            // Profile changes taper out below the swimming channel.
            float roof=S(.36f,.96f,Sin(a));
            float side=Cos(a);
            float skew=0;
            switch(isle){
                case 0: // ribbed flutes
                    h+=roof*(1.62f*Cos(a*18)+.73f*Sin(t*49));break;
                case 1: // shelved stone
                    r+=S(.25f,.61f,Sin(a))*1.55f;
                    h+=roof*(1.02f+Mathf.Floor(Mathf.Abs(side)*5)*.62f);break;
                case 2: // double nave and a deep seam
                    h+=roof*(1.32f-3.31f*Cos(7*side));break;
                case 3: // scalloped ceiling
                    h+=roof*(.72f+1.41f*Sin(a*9+t*23));skew=1.63f*roof*Sin(t*14);break;
                case 4: // open, high square galleries
                    r+=roof*2.5f;h+=roof*(1+2.67f*Mathf.Abs(side));break;
                case 5: // fractured ridge
                    h+=roof*(1.23f+1.26f*Cos(a*13+t*8));skew=roof*(3.21f*Sin(9*t));break;
                case 6: // folded canopy
                    h+=roof*(1.3f+2.41f*side);skew=roof*2.94f;break;
            }
            if(outer){r+=7.6f+1.8f*Cos(k*.47f+j*.31f);h+=10+3*Sin(j*.69f+t*14)+joint*3;}
            float relief=outer?1.94f*Sin(a*3+isle)+.87f*Cos(a*7+isle)+joint*2.1f:0;
            return Route(t)+new Vector3(Cos(a)*r+skew,Sin(a)*h,relief);
        }
        m.Vault(runs,arcs,V,stone,false);
        m.Vault(runs,arcs,V,stone*1.24f,true);
        for(int j=0;j<arcs;j++){
            var rock=stone*(.95f+.08f*Cos(j*.41f));
            m.Quad(V(0,j,false),V(0,j+1,false),V(0,j+1,true),V(0,j,true),rock,0,true);
            m.Quad(V(runs,j,false),V(runs,j,true),V(runs,j+1,true),V(runs,j+1,false),rock,0,true);
        }
        for(int k=2;k<runs-1;k+=3){
            int row=6+Mathf.RoundToInt(1.6f*Sin(k*2.13f+isle));
            WallGarden(m,V(k,row,false),1,k+isle);
            WallGarden(m,V(k+1,arcs-row,false),-1,k*.47f+isle);
        }
        for(int k=0;k<runs;k+=2){
            float t=k/(float)runs;
            for(int side=-1;side<=1;side+=2){
                var a=Route(t)+X*side*(CaveRadius-1.38f+Sin(k*.74f)*.62f);
                float h=m.Range(.5f,3.7f);
                m.Tube(a-Y,a+Y*h+X*side*.72f,.84f,.12f,stone*1.22f,7,0,true);
                // Offset steps in the mineral crust break up the repeated cones.
                m.FootShade(a,1.46f);
                var peak=a+Y*h+X*side*.72f;
                for(int j=0;j<(k%4==0?2:1);j++){
                    float u=.26f+.34f*j+.078f*Cos(k*3+side);
                    float r=.83f*(1-u)+.18f;
                    var ledge=Vector3.Lerp(a-Y,peak,u)+Z*Sin(k+j*2.4f)*r*.53f;
                    m.SeaCup(ledge,r*1.46f,j+k,stone,Color.Lerp(stone,bud,.32f));
                }
                if(k%6==2)m.Oval(peak,new Vector3(.15f,.23f,.15f),bud,4,8,5);
                var b=V(k,arcs/2+side*(2+k%4),false)+Y;
                m.Tube(b,b-Y*m.Range(1.3f,3.6f),.63f,.05f,stone,7,0,true);
                if(k%3==0){
                    var u=Route(t)+X*side*(CaveRadius-3.15f);
                    m.Tube(u-Y,u+Y*1.1f,.35f,.23f,stone,7,2,true);
                    ShellLamp(m,u+1.1f*Y,.46f);
                }
            }
        }
        Portal(m,0);
        Portal(m,1);
        Grotto(m,Route(.54f));
    }
}
