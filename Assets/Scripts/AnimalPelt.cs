using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // A few tapered guard hairs give the silhouette soft edges up close.
    // Every hair inherits its root's normal, surface and articulation.
    internal void Pelt(int first,Vector3 comb,float length,int spacing=1){
        int end=p.Count;
        for(int j=first;j<end;j+=spacing){
            var normal=normals[j];
            if(normal.y<-.8f || normal.sqrMagnitude<.9f)continue;
            var tangent=Vector3.ProjectOnPlane(comb+Rad(Range(0,6.28f))*.38f,normal);
            if(tangent.sqrMagnitude<.007f)continue;
            var along=tangent.normalized;
            var side=Vector3.Cross(normal,along);
            float size=length*Range(.58f,1.22f);
            var at=p[j]+along*(size*Range(-.24f,.23f))-normal*(size*.088f);
            var tip=at+size*(along+normal*Range(.25f,.65f)+side*Range(-.16f,.16f));
            var width=side*(size*Range(.071f,.147f));
            var tint=(Color)colors[j];
            var edge=Color.Lerp(tint,Color.white,Range(.02f,.19f));
            int i=p.Count;
            Point(at-width,normal,tint,0);
            Point(at+width,normal,tint,0);
            Point(tip,(normal+along*.19f).normalized,edge,0);
            for(int k=i;k<=i+2;k++){uv[k]=uv[j];grain[k]=grain[j];}
            Face(i,i+2,i+1,false);
        }
    }
}
