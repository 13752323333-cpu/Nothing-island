using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal {
    void Swift(){
        var pearl=C(0xfaf0da);var teal=C(0x196271);var navy=C(0x233358);var mist=C(0x80b8c7);
        Limb(Down,V(0,.035f,-.514f),V(0,-.028f,.027f),V(0,.039f,.397f),X,
            t=>new Vector2(.139f,.145f)*Sqrt(4*t*(1-t))*(.58f+.72f*t),
            (t,a)=>Color.Lerp(pearl,Color.Lerp(teal,navy,t),SmoothStep(0,1,Sin(a)+.21f)),19,22);
        var head=V(0,.061f,.284f);
        Ellipse(head,V(.134f,.138f,.174f),teal,Down,18);
        Ellipse(head+V(0,-.059f,.032f),V(.128f,.099f,.146f),pearl,Down,16);
        Bud(Bill,head+Z*.117f,head+Z*.23f,head+Z*.276f-Y*.035f,X,.062f,.043f,C(0xe69943),C(0x563534));
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            Eye(head+V(.103f*s,.021f,.084f),V(.75f*s,.14f,.68f),.032f,.037f,.021f,navy,
                C(0xb6753b),Down,EyeLid);
            var at=V(.07f*s,.027f,.113f);
            int first=m.VertexCount;
            var wrist=at+V(.517f*s,.074f,.032f);
            var tip=at+V(1.074f*s,.026f,-.469f);
            Bud(Down,at-Z*.119f,wrist-Z*.08f,tip,Z,.124f,.043f,teal,mist,17,10);
            int count=close?11:7;
            for(int k=0;k<count;k++){
                float v=k/(float)(count-1);
                var origin=Vector3.Lerp(at,wrist,v);
                var end=V(s*(.177f+.97f*v),.014f+.059f*Sin(v*PI),-.299f-.196f*v*v+.17f*Sin(PI*v));
                var shaft=(origin+end)*.5f+V(.042f*s,.07f,.026f);
                var feather=Color.Lerp(mist,navy,.37f+.57f*v);
                Bud(Spine,origin,shaft,end,X,close?.083f:.136f,.021f,pearl,feather,10,8,Wing);
                if(close){
                    Stem(origin-Y*.008f,shaft-Y*.01f,end,.008f,.0018f,pearl,Spine,5);
                    Bud(Down,origin,origin+V(.009f*s,.038f,-.128f),Vector3.Lerp(origin,end,.61f)+Y*.057f,
                        X,.074f,.02f,teal,mist,8,7,Wing);
                }
            }
            m.BindJoint(first,Wing);
            first=m.VertexCount;
            for(int j=0;j<4;j++){
                float t=j/3f;
                var foot=V(.042f*s,0,-.293f);
                Bud(Spine,foot,foot+V(.035f*s,.018f,-.357f),V(s*(.048f+.195f*t),.071f,-.573f-.477f*t*t),
                    X,.059f,.019f,navy,Color.Lerp(mist,pearl,t),11,7,Fork);
            }
            m.BindJoint(first,Fork);
        }
    }
#if UNITY_EDITOR
    internal static void Validate(Mesh mesh,int kind,bool near){
        var pos=mesh.vertices;var normals=mesh.normals;var data=mesh.uv;
        var faces=mesh.triangles;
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
