using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ForestMesh {
    // A tapered spine with a dark band and an ivory end. Two intersecting
    // strips read as a needle even at a grazing angle, with five faces per
    // strip instead of an individually tessellated cone for every quill.
    internal void Needle(Vector3 root,Vector3 direction,Vector3 normal,float width,
        Color baseTint,Color band,Color tip,int finish,int joint,bool near){
        var axis=Vector3.Cross(normal,direction).normalized;
        if(axis.sqrMagnitude<.5f)return;
        for(int plane=0;plane<(near?2:1);plane++){
            if(plane!=0)axis=Vector3.Cross(direction,axis).normalized;
            int start=p.Count;
            void End(float t,float w,Color color){
                int i=Point(root+t*direction+w*width*axis,normal,color,finish);
                uv[i]=new Vector2(finish,joint);
            }
            End(0,1,baseTint);End(0,-1,baseTint);
            End(.51f,.77f,band);End(.51f,-.77f,band);
            End(.793f,.52f,tip);End(.793f,-.52f,tip);
            End(1,0,tip);
            for(int j=start;j<start+4;j+=2){
                Face(j,j+2,j+1,false);Face(j+2,j+3,j+1,false);
            }
            Face(start+4,start+6,start+5,false);
        }
    }
}

internal sealed partial class WoodlandAnimal {
    void Hedgehog(){
        var soot=C(0x241f1c);var umber=C(0x4e4035);var wheat=C(0xb9a178);
        var fawn=C(0x907551);var buff=C(0xc8b58f);var pad=C(0x4f3d31);
        var ebony=C(0x1c1918);
        var spine=new[]{
            Section(-.552f,.275f,0,0),Section(-.471f,.286f,.192f,.168f),
            Section(-.278f,.319f,.272f,.236f),Section(-.083f,.342f,.292f,.239f),
            Section(.115f,.349f,.254f,.213f),Section(.251f,.373f,.188f,.183f),
            Section(.328f,.38f,.154f,.158f),Section(.424f,.36f,.12f,.107f),
            Section(.516f,.321f,.081f,.072f),Section(.591f,.303f,.046f,.041f),
            Section(.628f,.302f,0,0)
        };
        Vector3 Skin(float t,float a){
            var r=CrossSection(spine,t);
            return V(r.z*Cos(a),r.y+r.w*Sin(a),r.x);
        }
        Color Hide(float t,float a){
            float v=Sin(a);
            var fur=Color.Lerp(wheat,umber,Ramp(-.83f,-.13f,v));
            fur=Color.Lerp(fur,fawn,Ramp(.414f,.57f,t)*Ramp(-.7f,.07f,v));
            fur=Color.Lerp(fur,buff,.33f*Ramp(.43f,.97f,v));
            return Color.Lerp(fur,soot,Ramp(.613f,.915f,t+.038f*Cos(a*4)));
        }
        int first=m.VertexCount;
        m.Coat(Down,close?37:18,close?38:17,Skin,Hide);
        if(close)m.Pelt(first,-Z-Y*.57f,.041f);
        first=m.VertexCount;
        Ellipse(V(0,.306f,.61f),V(.045f,.035f,.034f),ebony,Glass,15);
        if(close)for(int s=-1;s<=1;s+=2){
            var nose=V(.026f*s,.308f,.632f);
            Ellipse(nose,V(.01f,.006f,.006f),soot,Down,9,Quaternion.Euler(0,21*s,19*s));
        }
        m.BindJoint(first,Snout);
        // Jittered rows sweep towards the rump. The hairline clears the
        // ear cups and curves forwards along the centre of the forehead.
        int rows=close?30:13;
        for(int j=0;j<rows;j++){
            float u=.026f+.564f*j/(rows-1);
            var rib=CrossSection(spine,u);
            int count=RoundToInt((close?58:29)*rib.z/.263f)+4;
            for(int k=0;k<count;k++){
                float a=-.561f+(PI+1.122f)*(k+m.Range(.05f,.95f))/count;
                float t=u+m.Range(-.012f,.012f);
                if(t>.409f+.176f*Sin(a)+.018f*Cos(9*a))continue;
                var normal=V(Cos(a),Sin(a),-.88f*Ramp(.284f,0,t)+.38f*Ramp(.399f,.54f,t)).normalized;
                var root=Skin(t,a)-normal*.01f;
                float length=m.Range(.076f,.124f)*(1-.49f*Ramp(.39f,.58f,t));
                var rake=(normal*.631f-Z+V(m.Range(-.25f,.25f),.213f+m.Range(-.24f,.24f),0)).normalized;
                var end=Color.Lerp(buff,C(0xe3d7c1),m.Range(-.15f,.84f));
                m.Needle(root,rake*length,normal,(close?.0048f:.0125f)*m.Range(.69f,1.23f),
                    Color.Lerp(umber,wheat,m.Range(.32f,.97f)),soot,end,Spine,Quill,close);
            }
        }
        for(int s=-1;s<=1;s+=2){
            var pupil=V(.105f*s,.401f,.447f);
            Eye(pupil,V(.847f*s,.247f,.538f),.022f,.02f,.011f,soot,C(0x4a3424),Down,EyeLid);
            var ear=V(.166f*s,.448f,.296f);
            var turn=Quaternion.Euler(-6,56*s,-13*s);
            m.Coat(Down,close?16:8,close?18:10,(t,a)=>{
                float w=Sin(PI*t),r=Cos(PI*t);
                float z=-.024f*r-.028f*Pow(Max(0,-r),3);
                return ear+turn*V(.05f*w*Cos(a),.064f*w*Sin(a),z);
            },(t,a)=>Color.Lerp(umber,soot,Ramp(.501f,.83f,t)),Ear);
            if(close){
                Bristle(V(0,.272f,.595f),V(s*.039f,.255f,.571f),V(s*.096f,.276f,.475f),.0021f,soot,Down,0);
                for(int j=0;j<6;j++){
                    var muzzle=V(s*(.061f+.005f*j),.32f-.0086f*j,.555f-.016f*j);
                    Bristle(muzzle,muzzle+V(s*.08f,.026f-.004f*j,.018f),
                        muzzle+V(s*(.158f-.007f*j),.057f-j*.021f,-.036f),.0013f,j%2==0?umber:buff,Down,0);
                }
            }
            for(int k=-1;k<=1;k+=2){
                first=m.VertexCount;
                var paw=V(.16f*s,.034f,k*.263f);
                Bud(Down,paw+V(-.013f*s,.247f,.034f),paw+V(.012f*s,.104f,-.047f),
                    paw-Y*.016f,X,.052f,.065f,umber,pad,12,10);
                Ellipse(paw+Z*.022f,V(.049f,.031f,.071f),pad,Down,10);
                if(close)for(int j=-2;j<=2;j++){
                    var toe=paw+V(.021f*j,-.019f,.081f-.009f*Abs(j));
                    Ellipse(toe,V(.012f,.013f,.029f),pad,Down,7);
                    Bud(Down,toe,toe+Z*.033f,toe+Z*.041f-Y*.009f,X,.006f,.006f,umber,wheat,6,6);
                }
                m.BindJoint(first,Paw,k*s);
            }
        }
    }
}
