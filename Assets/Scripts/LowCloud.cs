using UnityEngine;
using static UnityEngine.Mathf;

// The lower bank sits under the island landings. It has a rounded, lit
// crown and a flatter, shaded underside. Use one continuous shell so the
// facing term can thin its rim without revealing other shells inside it.
internal static class LowCloud {
    internal static Mesh Shape(Vector3[] source){
        const int slices=48,rows=13;
        int cap=rows*slices;
        var p=new Vector3[cap+2];
        var uv=new Vector2[p.Length];
        var normals=new Vector3[p.Length];
        var faces=new int[rows*slices*6];
        var bounds=new Bounds(source[0],Vector3.zero);
        for(int i=1;i<source.Length;i++)bounds.Encapsulate(source[i]);
        var extent=bounds.extents;
        int write=0;
        void Triangle(int a,int b,int c){
            faces[write++]=a;faces[write++]=b;faces[write++]=c;
        }
        Vector3 ShapePoint(float x,float z,float h){
            float crown=Clamp01(.569f+.142f*Sin(5.53f*x+.429f)
                +.093f*Cos(9.6f*z-2.16f*x)+.077f*Sin(12.42f*x+6.41f*z));
            float y=h<0?.318f*h:h*crown;
            return bounds.center+Vector3.Scale(extent,new Vector3(
                x*.957f,y,z*.903f));
        }
        p[cap]=ShapePoint(0,0,-1);
        p[cap+1]=ShapePoint(0,0,1);
        uv[cap+1]=Vector2.up;
        normals[cap]=Vector3.down;normals[cap+1]=Vector3.up;
        for(int j=0;j<rows;j++){
            float angle=PI*((j+1f)/(rows+1)-.5f);
            float h=Sin(angle),r=Cos(angle);
            for(int k=0;k<slices;k++){
                float a=2*PI*k/slices;
                int i=j*slices+k,next=j*slices+(k+1)%slices;
                // The radial profile stays monotone. Estimate optical thickness
                // from its smooth envelope, not the tangent of each ripple.
                float edge=.895f+.091f*Sin(5*a)+.047f*Cos(8*a+1.13f);
                float spread=r*Lerp(1,edge,r);
                p[i]=ShapePoint(Cos(a)*spread,Sin(a)*spread,h);
                uv[i]=new Vector2(r,.5f+.5f*h);
                normals[i]=new Vector3(Cos(a)*r,1.35f*h,1.235f*Sin(a)*r).normalized;
                if(j==0)Triangle(cap,i,next);
                else {
                    Triangle(i-slices,i,next);
                    Triangle(i-slices,next,next-slices);
                }
                if(j==rows-1)Triangle(i,cap+1,next);
            }
        }
        var mesh=new Mesh{name="Cloud",vertices=p,triangles=faces,uv=uv};
        mesh.normals=normals;
        mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }
}
