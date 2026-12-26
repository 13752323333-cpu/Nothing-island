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
                h=-72+Mathf.Floor(terrace)*6+ridge*1.75f;break;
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
        h=Mathf.Clamp(h+micro*3,-85,-17);
        float lane=1-S(10,23,Mathf.Abs(x-Channel((z-18)/54)));
        float ramp=Bed(z)+12*(1-S(-56,-5,z));
        h=Mathf.Lerp(h,ramp+(1-S(-15,-9,z))*micro*2,lane*S(-76,-47,z)*(1-S(75,94,z)));
        // Leave a shelf between the descent and the ruin. A camera behind a
        // small swimmer must not land under the uphill side of the path.
        float shelf=Bed(-26)+12*(1-S(-56,-5,-26));
        float brush=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z+26)*.81f);
        h=Mathf.Lerp(shelf+.39f*micro,h,S(9,16,brush));
        // A continuous rising bank bounds swimming, even above the tunnel.
        float lip=r+1.6f*Sin(x*.21f)+2*Sin(.19f*z);
        return Mathf.Lerp(h,6+ridge,S(86,Radius,lip));
    }
    Vector3 Bottom(float x,float z)=>new Vector3(x,Ground(x,z),z);
    void Basin(ForestMesh m){
        for(int x=-112;x<112;x+=2)for(int z=-112;z<112;z+=2){
            if(x*x+z*z>112*112)continue;
            var a=Bottom(x,z);var b=Bottom(x,z+2);var c=Bottom(x+2,z+2);var d=Bottom(x+2,z);
            Color sand=Color.Lerp(stone,C(0xabcba5),.3f+.17f*Cos(z*.11f)+.1f*Sin(x*.14f));
            m.Facet(a,b,c,sand,1,true);m.Facet(a,c,d,sand,1,true);
        }
        for(int i=0;i<216;i++){
            var a=Rad(i*2.39996f)*m.Range(21,94);
            if(Mathf.Abs(a.x-Channel((a.z-18)/54))<19 && a.z> -78)continue;
            var b=Bottom(a.x,a.z)-Y*3;
            float h=m.Range(3,19)*(isle==1||isle==5?1.5f:1);
            float r=m.Range(1.4f,6.7f);
            var peak=b+Y*h+Rad(i)*m.Range(.1f,3.4f);
            m.Tube(b,peak,r,r*.74f,stone*m.Range(.62f,1.22f),isle==1?6:9,0,true);
            m.Tube(peak,peak+Y*(isle==5?8:r*.43f),r*.75f,r*.09f,stone*1.3f,7,0,true);
        }
        // Water ceiling and distant scattering shell.
        m.Oval(Y*-32,new Vector3(187,164,187),Color.white,8,32,20);
        m.Quad(new Vector3(-127,0,-127),new Vector3(-127,0,127),
               new Vector3(127,0,127),new Vector3(127,0,-127),Color.white,9);
    }

    // A winding, through-swimmable shell. Inner vault, outer cap and both
    // portal rims have matching solid triangles. The seafloor is continuous.
    void Tunnel(ForestMesh m){
        const int runs=36,arcs=22;
        Vector3 V(int k,int j,bool outer){
            float t=k/(float)runs;
            float a=(j/(float)arcs*1.26f-.13f)*Mathf.PI;
            float room=S(.21f,.46f,t)*(1-S(.58f,.8f,t));
            float r=7+room*4+.5f*Sin(19*t+isle)+.47f*Cos(a*7+k*.6f);
            float h=10+room*6+Sin(24*t+j)+.52f*Sin(a*5-isle);
            if(outer){r+=7.6f+1.8f*Cos(k*1.24f+j*.44f);h+=10+3*Sin(j*2+t*14);}
            return Route(t)+new Vector3(Cos(a)*r,Sin(a)*h,0);
        }
        for(int k=0;k<runs;k++)for(int j=0;j<arcs;j++){
            var rock=stone*m.Range(.81f,1.13f);
            m.Quad(V(k,j,false),V(k+1,j,false),V(k+1,j+1,false),V(k,j+1,false),rock,0,true);
            m.Quad(V(k,j,true),V(k,j+1,true),V(k+1,j+1,true),V(k+1,j,true),rock*1.24f,0,true);
            if(k==0)m.Quad(V(0,j,false),V(0,j+1,false),V(0,j+1,true),V(0,j,true),rock,0,true);
            if(k==runs-1)m.Quad(V(runs,j,false),V(runs,j,true),V(runs,j+1,true),V(runs,j+1,false),rock,0,true);
        }
        for(int k=0;k<runs;k++){
            float t=k/(float)runs;
            for(int side=-1;side<=1;side+=2){
                var a=Route(t)+X*side*(5.62f+Sin(k*.74f)*.62f);
                float h=m.Range(.5f,3.7f);
                m.Tube(a-Y,a+Y*h+X*side*.72f,.84f,.12f,stone*1.22f,7,0,true);
                if(k%2==0)m.Oval(a+Y*h+X*side*.72f,new Vector3(.19f,.38f,.19f),bud,4);
                var b=V(k,arcs/2+side*(2+k%4),false)+Y;
                m.Tube(b,b-Y*m.Range(1.3f,3.6f),.63f,.05f,stone,7,0,true);
                if(k%3==0){
                    var u=Route(t)+X*side*3.85f;
                    m.Tube(u-Y,u+Y*1.1f,.35f,.23f,stone,7,2,true);
                    m.Oval(u+1.31f*Y,Vector3.one*.25f,light,4);
                }
            }
        }
        // Mark both ends from the outside. These arches trace the openings
        // without narrowing the usable interior.
        for(int end=0;end<2;end++){
            float t=end;var gate=Route(t)+Z*(2*end-1)*.26f;
            Vector3 PointAt(float a)=>gate+X*(8.3f*Cos(a))+Y*(11.4f*Sin(a));
            for(int k=0;k<22;k++){
                var a=PointAt(k*Mathf.PI/22);
                var b=PointAt((k+1)*Mathf.PI/22);
                m.Tube(a,b,.41f,.42f,stone*1.61f,8,2,false);
                m.Tube(a-Z*.39f,b-Z*.39f,.088f,.088f,bud,6,4,false);
                if(k%2==1)m.Oval(a-Z*.57f,Vector3.one*(k==11?.56f:.24f),light,4);
            }
            for(int j=0;j<10;j++){
                var k=gate+Z*(end*2-1)*j*1.24f+Y;
                for(int s=-1;s<=1;s+=2)m.Oval(k+X*s*2.24f,Vector3.one*.12f,bud,4);
            }
        }
        // A low inlaid dais leaves the central line open for the player.
        var o=Route(.54f);
        for(int j=0;j<3;j++)m.Tube(o+Y*(j*.29f-.29f),o+Y*(j*.29f+.03f),4-j*.6f,4-j*.6f,stone*1.6f,24,2,true);
        m.Hoop(o+Y*.68f,X,Z,2.47f,.06f,bud,4,42);
        m.Hoop(o+Y*4,X,Y,3.48f,.21f,stone*1.7f,2,42);
        for(int j=0;j<12;j++){
            var a=o+Y*4+3.49f*(X*Cos(Tau*j/12)+Y*Sin(Tau*j/12));
            m.Oval(a,Vector3.one*.217f,j%3==0?light:bud,4);
        }
        var center=o+Y*4;
        for(int k=0;k<12;k++){
            float a=Tau*k/12;
            var v=X*Cos(a)+Y*Sin(a);
            var b=center+v*3.51f;
            if(isle==0){
                m.Oval(b+v*.71f,new Vector3(.34f,.34f,.26f),bud,4,8,5);
                m.Tube(b,b+v*1.67f,.24f,.01f,green,6,3,false);
            }else if(isle==1){
                m.Tube(b-v*.72f,b,.069f,.14f,light,8,4,false);
                m.Box(b+v*.59f,Vector3.one*.61f,stone*1.67f,2,false);
            }else if(isle==2){
                if(k%6==0)Coral(m,b-Y*2,Y*1.61f+v*.42f,.32f,3);
            }else if(isle==3){
                Frond(m,b,v,1.14f,.5f,bud,1.24f);
                if(k<6)m.StemArc(b+Y*3,b+Y*1.5f+X,b,.057f,.023f,light,5,4);
            }else if(isle==4){
                if(k>0 && k<6){
                    var hook=b+Y*3;
                    m.Tube(hook,b,.052f,.052f,green,5,3,false);
                    m.Oval(hook-Y*1.6f,new Vector3(.33f,.58f,.33f),light,4);
                }
            }else{
                m.Tube(b,b+v*1.73f,.56f,.03f,bud,4,4,false);
            }
        }
        if(isle==1){
            m.Tube(center,center+X*1.87f+Y*1.44f,.17f,.062f,light,7,4,false);
            m.Tube(center,center-X*1.62f+Y*.34f,.18f,.047f,bud,7,4,false);
        }
        if(isle==5)m.Hoop(center,X,(Y+Z).normalized,2.55f,.038f,light,4);
        m.Oval(center,Vector3.one*.59f,light,10,18,12);
    }
}
