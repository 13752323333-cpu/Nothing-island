using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // Match the actual diagonal of each triangle in SeaBed. Ground() alone
    // samples the continuous noise, which floats small props above the sand.
    internal Vector3 OnSand(float x,float z){
        int u=FloorToInt(x),v=FloorToInt(z);
        int i=bedStart+(v+bedStride/2)*bedStride+u+bedStride/2;
        float a=p[i].y,b=p[i+1].y,c=p[i+bedStride].y,d=p[i+bedStride+1].y;
        float s=x-u,t=z-v;
        float h=Abs(a-d)<Abs(b-c)?
            (s>t?a+(b-a)*s+(d-b)*t:a+(d-c)*s+(c-a)*t):
            (s+t<1?a+(b-a)*s+(c-a)*t:d+(c-d)*(1-s)+(b-d)*(1-t));
        return new Vector3(x,h,z);
    }
    internal void SetKeel(Quaternion rotation){
        for(int i=0;i<p.Count;i++){
            p[i]=rotation*p[i];
            normals[i]=rotation*normals[i];
        }
    }
}

public sealed partial class DeepSea {
    // Keep the line to the landmark open. The little approach to each memory
    // follows a local feature instead of placing seven objects in an aisle.
    static readonly Vector2[] Moorings={
        new Vector2(-1.84f,-27.42f),new Vector2(2.36f,-25.84f),new Vector2(-.87f,-26.91f),
        new Vector2(-2.22f,-24.62f),new Vector2(1.61f,-27.12f),new Vector2(0,-25),new Vector2(-.81f,-26.12f)
    };
    Quaternion keel;
    Vector3 shelter,letterPin;
    MooringLine letterLine;
    void LandingSite(ForestMesh m,ForestMesh bed){
        Vector2 at=Moorings[isle];
        anchor=bed.OnSand(at.x,at.y);
        Vector3 Here(float x,float z)=>bed.OnSand(anchor.x+x,anchor.z+z);
        Color lime=Color.Lerp(stone,C(0xcad3b6),.36f);
        Color patina=Color.Lerp(C(0x558887),green,.38f);
        void Bank(float x,float z,float r,float h,int blades){
            Vector3 o=Here(x,z);
            m.Outcrop(o-Y*(.39f*h+.13f),r,h*1.35f+.13f,Color.Lerp(stone,lime,m.Range(.02f,.46f)),isle,r>.54f);
            bed.FootShade(o,r*1.62f);
            for(int j=0;j<blades;j++){
                float spin=2.4f*j+x;
                Vector3 d=Rad(spin)*r*m.Range(.66f,1.36f);
                var basePoint=Here(x+d.x,z+d.z)-Y*.09f;
                float height=m.Range(.31f,.99f)*Min(1.5f,r*1.38f);
                for(int k=0;k<4;k++)
                    Frond(m,basePoint,Rad(spin+1.57f*k),height*m.Range(.6f,1.24f),height*.071f,
                        Color.Lerp(green,bud,m.Range(.03f,.36f)),m.Range(.42f,.73f));
            }
        }
        void Slab(float x,float z,float yaw,float w,float l,float height){
            var b=Here(x,z);
            var across=Rad(yaw)*w*.5f;
            var along=Vector3.Cross(across,Y).normalized*l*.5f;
            // Worn leading corners and a narrow split in one shoulder.
            // Reuse the bevel as the collision surface, including its skirt.
            var rim=new[]{
                new Vector2(-1,-.68f),new Vector2(-1,.64f),new Vector2(-.79f,.96f),
                new Vector2(.46f,1),new Vector2(.52f,.79f),new Vector2(.735f,.99f),
                new Vector2(.94f,.83f),new Vector2(1,-.57f),new Vector2(.76f,-.95f),
                new Vector2(-.44f,-1),new Vector2(-.84f,-.93f)
            };
            int count=rim.Length;
            var lip=new Vector3[count];var shoulder=new Vector3[count];
            float phase=3.18f*x+2.17f*z+isle;
            for(int j=0;j<count;j++){
                float v=Sin(phase+j*4.31f);
                float sign=Sin(phase)<0?1:-1;
                var d=(across*rim[j].x+along*rim[j].y)*((.99f+.024f*v)*sign);
                var q=Here(x+d.x,z+d.z);
                lip[j]=Vector3.Lerp(b,q,.91f+.039f*v)+Y*(height-.014f+.011f*v);
                shoulder[j]=q+Y*(height-.073f+.019f*Cos(phase+j*2.27f));
            }
            var cap=b+Y*height;
            Color wear=Color.Lerp(lime,patina,.29f);
            for(int j=0;j<count;j++){
                int k=(j+1)%count;
                var a=lip[j];var c=lip[k];var u=shoulder[j];var v=shoulder[k];
                m.Facet(cap,a,c,lime*(.85f+.034f*Cos(j+phase)),2,true);
                m.Quad(a,u,v,c,wear*(.84f+.11f*Sin(phase+j)),2,true);
                m.Quad(u,u-Y*.41f,v-Y*.41f,v,stone*.71f,2,true);
            }
            bed.FootShade(b,w*.92f);
        }
        void Post(Vector3 a,float h,float r){
            var b=a+Y*h;
            m.Tube(a-Y*.36f,b,r,r*.79f,teak,10,2);
            m.Tube(b-Y*.19f,b-Y*.102f,r*.89f,r*.9f,patina,12,5);
            m.SeaRing(b-Y*.263f,X,Z,r*.87f,.024f,bronze,5);
            bed.FootShade(a,r*3.8f);
        }
        switch(isle){
            case TideMoment.Shell:
                // A pocket of flat sand against a crescent of limestone.
                bed.FootShade(anchor,3.84f);
                for(int j=0;j<7;j++){
                    float angle=-.56f+.54f*j;
                    float r=m.Range(.53f,1.23f);
                    Bank(3.48f*Cos(angle),2.73f*Sin(angle),r,r*(.6f+.27f*Sin(angle)),6);
                }
                Bank(-3.55f,-1.56f,.71f,.36f,7);
                break;
            case TideMoment.Letter:
                // The current has carried a sealed letter into the remains
                // of a sorting rack. Its lower shelf is buried on one side.
                var left=Here(-1.23f,.93f);
                var right=Here(1.64f,1.23f);
                Post(left,1.49f,.123f);Post(right,2.29f,.163f);
                for(int j=0;j<3;j++){
                    float h=.29f+.275f*j;
                    var d=Y*h;
                    m.Tube(left+d,right+d+Y*(.08f*j),.126f,.109f,oak,6,2);
                }
                Cable(m,left+Y*1.24f,right+Y*2.03f,-Y*.75f+Z*.11f,.034f,patina,5);
                // A chipped porcelain eye on the forward side catches the
                // bottle's old binding. Keep the span clear of the shelves.
                letterPin=right+Y*1.88f-X*.043f-Z*.237f;
                m.Tube(right+Y*1.88f,letterPin,.068f,.046f,patina,8,5,false);
                m.SeaRing(letterPin,X,Y,.107f,.033f,bronze,5,18,6);
                letterPin-=X*.094f;
                Slab(-.34f,.01f,.094f,2.48f,1.73f,.145f);
                Bank(1.78f,.49f,.87f,.55f,7);Bank(-1.85f,1.26f,.67f,.46f,9);
                Bank(2.79f,.79f,.41f,.26f,5);
                bed.FootShade(anchor,2.56f);
                break;
            case TideMoment.Ship:
                // Ground the broken keel across the actual port/starboard
                // depth change. The lantern stays vertical on its hook.
                var span=Here(5.38f,0)-Here(-5.38f,0);
                float slope=Atan2(span.y,span.x)*Rad2Deg;
                keel=Quaternion.Euler(0,-7.6f,Clamp(slope-3.1f,-5.3f,-1.73f));
                bed.FootShade(anchor,6.96f);
                for(int j=0;j<6;j++){
                    float x=j<3?-6.68f+j*1.37f:4.18f+(j-3)*1.58f;
                    Bank(x,-2.87f+.046f*x*x,.85f+.36f*Cos(j),.76f+.5f*Sin(j*1.57f),5);
                }
                for(int j=0;j<5;j++){
                    Vector3 a=Here(-6.91f+.57f*j,-3.61f-.14f*j);
                    Vector3 b=Here(-4.58f+.47f*j,-2.15f-.28f*j);
                    m.Tube(a-Y*.023f,b+Y*.034f,.096f,.134f,j%2==0?teak:oak,5,2);
                }
                break;
            case TideMoment.Bubbles:
                // Two broken posts and the mouth of the old lock directly
                // below its key. The opening above it stays clear to the sky.
                Slab(.18f,.014f,-.16f,2.14f,1.57f,.171f);
                m.Tube(anchor-Y*.16f,anchor+Y*.29f,.736f,.65f,patina,20,5);
                m.SeaRing(anchor+Y*.283f,X,Z,.58f,.061f,bronze,5);
                m.Oval(anchor+Y*.305f,new Vector3(.167f,.027f,.325f),C(0x283040),5,12,4);
                Post(Here(-1.51f,1.06f),1.37f,.206f);
                Post(Here(1.57f,1.18f),.62f,.218f);
                Bank(-1.82f,.24f,.88f,.54f,9);Bank(2.24f,1.32f,1.17f,.56f,7);
                break;
            case TideMoment.Pearl:
                bed.FootShade(anchor,3.93f);
                // A broken fan of steps leads back to the lighthouse.
                for(int k=0;k<8;k++){
                    float a=k*.56f-.27f;
                    var q=Rad(a)*(2.26f+.17f*Cos(5*a));
                    Slab(q.x,q.z,a+1.57f,1.19f,1.41f,.092f+.046f*Cos(k*1.94f));
                }
                Bank(-2.92f,-1.54f,.96f,.62f,7);Bank(3.19f,.09f,1.06f,.81f,9);
                Bank(3.21f,1.74f,.69f,.42f,6);
                break;
            case TideMoment.Whale:
                // Leave the whale's turning circle entirely open. The two
                // fans of reef recede to either side of its feeding ground.
                for(int s=-1;s<=1;s+=2)
                    for(int j=0;j<5;j++)Bank(s*(15.8f+Sin(3*j)),j*3.17f-7,1.67f,1.24f+.6f*Cos(j),7);
                break;
            case TideMoment.Door:
                shelter=Here(.19f,4.25f);
                bed.FootShade(Here(-1.91f,0),1.73f);bed.FootShade(Here(1.91f,0),1.73f);
                bed.FootShade(shelter,2.38f);
                for(int k=-3;k<=3;k++)
                    Slab(.19f*Sin(1.34f*k),k*.91f,.079f*Sin(7*k),2.02f-.27f*Cos(k),.81f,.121f+.026f*Cos(k));
                Bank(-2.29f,-.39f,.677f,.392f,7);Bank(2.47f,.84f,.823f,.53f,6);
                break;
        }
        // A few worn fragments at the foot of larger forms. Keep open sand
        // in front, particularly at the forward breach of the wreck.
        if(isle==TideMoment.Whale)return;
        for(int j=0;j<37;j++){
            float a=m.Range(-.85f,4.14f);
            var d=Rad(a)*m.Range(1.95f,4.76f);
            if(isle==TideMoment.Ship)d.x*=1.83f;
            if(isle==TideMoment.Door && Abs(d.x)<1.57f)continue;
            var q=Here(d.x,d.z);
            float r=m.Range(.053f,.237f);
            m.Outcrop(q-Y*r*.391f,r,r*m.Range(.71f,1.26f),j%4==0?lime:stone,isle,false);
            // Shell grit gathers against the lee of each larger chip.
            // Keep its pattern independent of the RNG used for the gardens.
            if(r<.093f)continue;
            var flow=new Vector3(isle%2==0?1:-1,0,.38f).normalized;
            var cross=Vector3.Cross(flow,Y);
            Color shell=Color.Lerp(lime,C(0xf5dfc4),.57f);
            for(int k=1;k<=8;k++){
                float curl=Sin(k*38.73f+j*3.12f);
                float size=r*(.28f+.11f*curl)*(1-k*.055f);
                var dx=flow*r*(.66f+.37f*k+curl*.43f)+cross*r*Cos(j*7.1f+k*2.12f)*1.19f;
                var point=Here(d.x+dx.x,d.z+dx.z)-Y*size*.092f;
                m.Oval(point,new Vector3(size*1.32f,size*.52f,size*.81f),
                    k%3==0?shell:Color.Lerp(stone,bud,.13f+.075f*curl),0,6,3);
            }
        }
    }
}
