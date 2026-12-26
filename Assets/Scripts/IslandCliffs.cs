using UnityEngine;

// Retain the exported seam exactly. The render mesh and the collider are
// both built from the resulting shelves before the mesh becomes unreadable.
internal static class IslandCliffs {
    static readonly float[] Depth={0,.31f,.85f,1.24f,1.77f,2.05f,3.72f,4.07f,4.86f,6.5f,7.04f,7.6f,9.1f,10.9f,11.34f,13.5f,15.3f,17.9f,19.3f};
    static readonly float[] Radius={1,1.008f,1.009f,1.002f,.986f,.992f,.963f,.94f,.945f,.897f,.874f,.889f,.817f,.742f,.708f,.613f,.475f,.284f,.137f};
    static readonly int[] Turf={0x487852,0x97824a,0x47673c,0x897163,0x835844,0x485666};
    static readonly int[] Rock={0x546468,0x82715d,0x465d55,0x776573,0x77554a,0x485870};

    public static void Shape(int id,Place island,ref Vector3[] points,ref Color32[] colors,ref int[] triangles){
        // Seven original strips. Every face has duplicate paint vertices.
        float radius=island.relief.SourceRadius;
        int n=triangles.Length/42;
        if(n<64 || triangles.Length!=n*42)return;
        int rows=Depth.Length;
        var v=new Vector3[n*rows+1];
        var c=new Color32[v.Length];
        var faces=new int[n*((rows-1)*6+3)];
        int f=0;
        foreach(var q in points){
            float r=Mathf.Sqrt(q.x*q.x+q.z*q.z);
            if(Mathf.Abs(r-radius)>.0001f)continue;
            int k=(Mathf.RoundToInt(Mathf.Atan2(q.z,q.x)*n/(2*Mathf.PI))+n)%n;
            if(v[k]==Vector3.zero || q.y>v[k].y)v[k]=q;
        }
        for(int i=0;i<n;i++)if(v[i]==Vector3.zero)return;
        Color baseStone=ForestMesh.C(Rock[id]),moss=ForestMesh.C(Turf[id]);
        for(int i=0;i<n;i++){
            v[i]=island.relief.Warp(v[i]);
            var radial=new Vector3(v[i].x,0,v[i].z);
            var axis=radial.normalized;
            float edge=radial.magnitude;
            float Noise(float scale,float y)=>Mathf.PerlinNoise(43+id*13+axis.x*scale+y,79+axis.z*scale);
            float buttress=Noise(6,.7f)-.5f;
            float spine=Noise(19,3)-.5f;
            float ledge=Noise(37,1.6f);
            float drop=.96f+.47f*buttress+.19f*spine;
            c[i]=moss;
            for(int j=1;j<rows;j++){
                float h=Depth[j],u=h/20;
                float wear=Noise(32,h*.11f)-.5f;
                float split=(buttress*6.4f+spine*3.7f+wear*1.38f)*Mathf.SmoothStep(0,1,h*.43f);
                int k=j*n+i,next=j*n+(i+1)%n;
                float r=Radius[j]*edge+split*(1-u*u);
                // High buttresses under the redwood ridge, a flared shelf
                // under the terraces, scalloped basalt below the tide flats.
                float keel=id==4?1.44f:id==2?1.23f:id==5?.73f:1;
                if(id==3 || id==1)r+=1.73f*Mathf.Sin(h*1.47f)*u*(1-u)*4;
                if(id==5 || id==2)r+=spine*4.1f*Mathf.Sin(u*Mathf.PI);
                float y=v[i].y*(1-u)-h*drop*keel-.41f*wear*Mathf.Min(h,1);
                v[k]=axis*r+Vector3.up*y;
                float shade=(j==4||j==7||j==10||j==14)?.66f:1;
                var pigment=Color.Lerp(baseStone,baseStone*new Color(.53f,.61f,.81f),u);
                float cover=Mathf.Clamp01(1.08f+.62f*ledge-h*.45f);
                c[k]=Color.Lerp(pigment,moss,cover)*((.93f+.36f*wear+.25f*spine)*shade);
                faces[f++]=k;faces[f++]=next;faces[f++]=next-n;
                faces[f++]=k;faces[f++]=next-n;faces[f++]=k-n;
            }
            int last=(rows-1)*n;
            faces[f++]=last+n;faces[f++]=last+(i+1)%n;faces[f++]=last+i;
        }
        v[v.Length-1]=Vector3.down*(id==4?36:id==2?31:id==5?18:24);
        c[c.Length-1]=baseStone*.42f;
        points=v;colors=c;triangles=faces;
    }
}
