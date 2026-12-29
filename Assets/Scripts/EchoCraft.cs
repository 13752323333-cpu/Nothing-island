using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    // Four welded rings give the translucent bell a scalloped, curled lip.
    // The gills and the high spots are vertex paint, no extra materials.
    internal void BellCap(Vector3 at,float radius,Color dye,int kind,bool large){
        int n=large?20:10;
        int start=p.Count;
        float bias=at.x+at.z;
        var pale=Color.Lerp(dye,Color.white,.55f);
        for(int i=0;i<n;i++){
            float a=i*PI*2/n;
            var dir=Rad(a);
            var r=radius*(1+.054f*Sin(3*a+bias));
            float tip=(i&1)==0?1:.92f;
            var edge=at+r*(dir*tip+Vector3.up*(.023f+.091f*Sin(4*a+bias)));
            var stripe=(i&1)==0?pale:dye*.74f;
            Point(at+radius*(dir*.13f-Vector3.up*.13f),-Vector3.up,stripe,kind);
            Point(edge,(dir-Vector3.up).normalized,pale,kind);
            Point(edge+radius*Vector3.up*.08f,dir,dye*1.23f,kind);
            Point(at+r*(dir*.71f+Vector3.up*(.45f+.031f*Sin(a*3))),(.83f*dir+Vector3.up).normalized,dye*.72f,kind);
        }
        int peak=Point(at+Vector3.up*(radius*.64f),Vector3.up,pale,kind);
        for(int i=0;i<n;i++){
            int a=start+4*i,b=start+4*((i+1)%n);
            for(int k=0;k<3;k++){
                Face(a+k,a+k+1,b+k,false);
                Face(b+k,a+k+1,b+k+1,false);
            }
            Face(a+3,peak,b+3,false);
            if(!large || i%2!=0)continue;
            var tip=p[a+3];var d=(p[a+2]-tip)*.45f;
            var side=Vector3.Cross(Vector3.up,d).normalized*(radius*.052f);
            var spot=tip+d*.7f+Vector3.up*(.027f*radius);
            Quad(spot-d*.58f,spot+side,spot+d*.58f,spot-side,pale,kind);
        }
    }

    // Split the shoulder across facets, like light through imperfect glass.
    // A six-sided core supports the large spires. Tiny chips stay decorative.
    internal void EchoShard(Vector3 root,Vector3 tip,float radius,Color dye,int kind,bool solid){
        var axis=(tip-root).normalized;
        var side=Vector3.Cross(axis,Vector3.right).normalized;
        var depth=Vector3.Cross(axis,side);
        var crown=Vector3.Lerp(root,tip,.764f);
        float phase=root.z+root.x*.43f;
        Vector3 Ray(int k){
            float a=k*PI/3+phase;
            return (side*Cos(a)+depth*Sin(a))*radius;
        }
        Vector3 Cut(Vector3 radial)=>crown+radial*.91f+axis*Vector3.Dot(radial,depth)*.68f;
        var clear=Color.Lerp(dye,Color.white,.58f);
        for(int j=0;j<6;j++){
            var a=Ray(j);var b=Ray(j+1);
            float lit=.74f+.24f*Sin(j*2.6f+phase);
            var l=Cut(a);var r=Cut(b);
            var normal=FacetNormal(b-a,r-(root+a));
            int k=Point(root+a,normal,dye*.33f,kind);
            Point(root+b,normal,dye*(lit*.57f),kind);
            Point(r,normal,clear*lit,kind);
            Point(l,normal,dye*lit,kind);
            Face(k,k+1,k+2,solid);Face(k,k+2,k+3,solid);
            Facet(l,r,tip,clear*(.47f+lit*.67f),kind,solid);
            Facet(root,root+b,root+a,dye*.39f,kind,solid);
        }
    }

    // A folded relief cut from a single sheet, with a central vein.
    internal void Quill(Vector3 baseAt,Vector3 point,Vector3 width,Vector3 ridge,Color dye,int kind){
        var mid=Vector3.Lerp(baseAt,point,.54f);
        var keel=mid+ridge;
        var left=mid-width;var right=mid+width;
        Facet(baseAt,left,keel,dye*.61f,kind);
        Facet(baseAt,keel,right,dye*.78f,kind);
        Facet(keel,left,point,dye,kind);
        Facet(keel,point,right,Color.Lerp(dye,Color.white,.34f),kind);
    }
}
