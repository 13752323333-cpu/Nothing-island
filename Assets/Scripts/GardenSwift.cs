using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal {
    void Swift(){
        var brown=C(0x433a35);var ink=C(0x211f23);var ash=C(0x76685b);
        var pearl=C(0xc1b39a);var horn=C(0x322c29);
        // Dark, continuous bullet-shaped spine and a pale throat patch.
        Loft(Down,0,34,28,(t,a)=>{
            var body=Color.Lerp(ink,brown,.36f+.49f*Sin(a));
            float bib=Ramp(.52f,.82f,t)*Ramp(-.16f,-.85f,Sin(a));
            return Color.Lerp(body,pearl,bib);
        },Section(-.384f,.019f,0,0),Section(-.297f,.011f,.041f,.035f),
            Section(-.172f,.012f,.076f,.057f),Section(-.042f,.012f,.107f,.09f),
            Section(.074f,.009f,.108f,.097f),Section(.131f,.017f,.092f,.083f),
            Section(.205f,.02f,.083f,.068f),Section(.261f,.011f,.061f,.043f),
            Section(.288f,.006f,0,0));
        Bud(Bill,V(0,.008f,.223f),V(0,.012f,.284f),V(0,-.009f,.315f),X,.056f,.018f,horn,ink);
        for(int s=-1;s<=1;s+=2){
            Eye(V(.071f*s,.035f,.228f),V(.81f*s,.11f,.535f),.017f,.016f,.008f,ink,
                C(0x573b29),Down,EyeLid);
            Vector3 Wrist(float t)=>V(s*(.067f+.91f*t),.047f+.057f*Sin(t*PI),.093f+.071f*Sin(PI*t)-.264f*t*t);
            // Sickle planform. The narrow outer primaries curve backward.
            Limb(Down,Wrist(0),V(.653f*s,.129f,.181f),V(1.141f*s,.028f,-.263f),
                Z,t=>new Vector2(.074f,.025f)*Sqrt(4*t*(1-t))*(1.21f-.799f*t),
                (t,a)=>Color.Lerp(brown,ink,t),24,12,Wing);
            int count=close?17:10;
            for(int j=0;j<count;j++){
                float u=j/(count-1f);
                float hand=Ramp(.32f,1,u);
                var origin=Wrist(.032f+u*.799f);
                var tip=V(s*(.135f+1.01f*u),.011f+.033f*Sin(PI*u),
                    -.174f+.109f*Sin(u*PI)-.119f*u*u+.017f*Cos(6*u));
                var shaft=Vector3.Lerp(origin,tip,.5f)+V(.026f*s,.026f,.015f);
                var edge=Vector3.Cross(Y,tip-origin).normalized*(close?.056f:.095f)*Lerp(1,.42f,hand);
                Feather(Spine,Wing,origin,shaft,tip,edge,ash,Color.Lerp(brown,ink,.54f+hand*.3f),10);
                if(!close)continue;
                var end=Vector3.Lerp(origin,tip,.655f);
                Feather(Down,Wing,origin-Z*.021f,Vector3.Lerp(origin,end,.48f)+Y*.031f,
                    end+Y*.021f,X*.053f,brown,j%3==1?ash:brown,8);
            }
            // The two outer pairs form the fork, with shorter coverts at the centre.
            for(int j=0;j<5;j++){
                float t=j/4f;
                var root=V(.029f*s,.016f,-.192f);
                var end=V(s*(.012f+.083f*t),.023f,-.403f-.137f*t*t);
                Feather(Spine,Fork,root,(root+end)*.5f+Y*.017f,end,X*.022f,brown,ink,11);
            }
        }
    }
#if UNITY_EDITOR
    internal static void Validate(Mesh mesh,int kind,bool near){
        var pos=mesh.vertices;var normals=mesh.normals;var data=mesh.uv;
        var faces=mesh.triangles;
        if(near)WildlifeChecks.Size(kind+7,pos,data);
        int joints=0,shortFaces=0;
        for(int i=0;i<pos.Length;i++){
            if(!float.IsFinite(pos[i].sqrMagnitude) || !float.IsFinite(normals[i].sqrMagnitude) || normals[i].sqrMagnitude<.3f)
                throw new System.InvalidOperationException("Invalid wildlife vertex "+mesh.name+" "+i);
            joints|=1<<RoundToInt(data[i].y);
        }
        int expected=kind switch { 0=>(1<<Hind)|(1<<Wrist)|(1<<Throat),1=>(1<<Paw)|(1<<Ear)|(1<<Quill),
            2=>(1<<Shell)|(1<<Foot)|(1<<Feelers),_=>(1<<Wing)|(1<<Fork) };
        for(int j=0;j<faces.Length;j+=3){
            var a=pos[faces[j]];var b=pos[faces[j+1]];var c=pos[faces[j+2]];
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-19f)shortFaces++;
        }
        Debug.Log("Creature mesh "+mesh.name+" triangles "+faces.Length/3+" joints "+joints+" collapsed "+shortFaces);
        if((joints&expected)!=expected || shortFaces>0 || faces.Length/3>(near?27000:6500))
            throw new System.InvalidOperationException("Wildlife topology "+mesh.name);
    }
#endif
}
