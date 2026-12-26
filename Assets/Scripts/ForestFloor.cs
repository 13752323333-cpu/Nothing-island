using UnityEngine;
using static UnityEngine.Mathf;

// The Blender fan has 241 faces even at its centre and separate vertices for
// adjacent paint colours. Retain the actual coastline. Inside it, grow the ring
// count with circumference. Each edge belongs to both the visible and solid bed.
internal static class ForestFloor {
    const float Tau=2*PI;
    internal static void Build(Place land,ref Vector3[] points,ref Color32[] colors,ref int[] faces,bool outlier=false){
        const int count=241;
        var rim=new Vector3[count];
        float radius=land.relief.SourceRadius;
        foreach(var q in points){
            if(Abs(q.x*q.x+q.z*q.z-radius*radius)>.022f)continue;
            int i=(RoundToInt(Atan2(q.z,q.x)*count/Tau)+count)%count;
            rim[i]=outlier?q:land.relief.Warp(q);
        }
        foreach(var v in rim)if(v==Vector3.zero)throw new System.IO.InvalidDataException("Incomplete field rim");
        float extent=outlier?radius:land.s;
        Vector3 Ground(float angle,float r){
            var direction=ForestMesh.Rad(angle);
            if(outlier){
                var point=direction*r;
                point.y=land.Terrain(point.x,point.z,r)+IslandRelief.Humus(point.x,point.z,1);
                return point;
            }
            float d=Spread(r,extent,land.relief.Coast(direction.x,direction.z));
            var q=direction*d;
            float x=q.x,z=q.z;
            land.relief.Source(ref x,ref z,ref d);
            q.y=land.Terrain(x,z,d)+land.relief.Rise(x,z)+land.relief.Foothills(q.x,q.z);
            return q;
        }
        Grid(rim,extent,outlier?1.15f:.68f,Ground,out points,out faces);
        // Terrain colour is sampled in world space. Vertex tint is reserved
        // for the waterline, which IslandPools also uses to build its surface.
        colors=new Color32[points.Length];
        for(int k=0;k<colors.Length;k++)colors[k]=new Color32(87,128,75,255);
    }

    // Advance the side with the next half-angle. This stitches unequal
    // vertex counts without a T junction, including the wrap at zero radians.
    internal static void Grid(Vector3[] rim,float radius,float spacing,System.Func<float,float,Vector3> sample,
                              out Vector3[] points,out int[] faces){
        int rows=CeilToInt(radius/spacing);
        int n=rim.Length;
        int Sides(int row){
            if(row==rows)return n;
            int ideal=Max(7,RoundToInt(Tau*row*.91f));
            return ideal<n?ideal:Min(n*3,n*RoundToInt((float)ideal/n));
        }
        int length=1;
        for(int row=1;row<=rows;row++)length+=Sides(row);
        var p=new Vector3[length];
        var t=new int[3*(2*length-2-n)];
        int pos=0;
        void Face(int a,int b,int c){
            t[pos++]=a;t[pos++]=b;t[pos++]=c;
        }
        p[0]=sample(0,0);
        int start=1,previous=0;
        for(int row=1;row<=rows;row++){
            int count=Sides(row);
            float r=row*radius/rows;
            for(int i=0;i<count;i++)p[start+i]=row==rows?rim[i]:sample(i*Tau/count,r);
            if(row==1){
                for(int i=0;i<count;i++)Face(0,start+i,start+(i+1)%count);
            }else{
                int a=0,b=0;
                while(a<previous || b<count){
                    int u=start-previous+a%previous,v=start+b%count;
                    if((2*b+1)*previous<=(2*a+1)*count){
                        Face(u,v,start+(b+1)%count);b++;
                    }else{
                        Face(u,v,start-previous+(a+1)%previous);a++;
                    }
                }
            }
            start+=count;previous=count;
        }
        points=p;faces=t;
    }

    static float Spread(float r,float radius,float coast)=>r+(coast-radius)*Max(0,(r-20)/(radius-20));

    // The seventh island uses an authored pond and a separate rock shell.
    // Give the upper skin the same smooth bed, wear and wetness as the others.
    internal static void Cove(Vector3[] rim,ForestMesh mesh){
        Vector3 Ground(float angle,float r){
            var q=ForestMesh.Rad(angle)*Spread(r,HiddenCove.Size,HiddenCove.Coast(angle));
            q.y=HiddenCove.Height(q.x,q.z);
            return q;
        }
        Grid(rim,HiddenCove.Size,.68f,Ground,out var p,out var t);
        var data=new Vector2[p.Length];
        for(int i=0;i<p.Length;i++){
            var v=p[i];
            data[i]=new Vector2(Max(0,.16f-v.y),IslandPaths.Cove.Wear(v+HiddenCove.Center));
        }
        mesh.AddSoil(p,t,data,ForestMesh.C(0x315c45),ForestMesh.C(0x909753));
    }

    // Place each exported clump by its base, once, after resolving all pond
    // intersections. Sagging fronds and stems keep their authored proportions.
    internal static void RootPlants(Chart chart,IslandContact contact){
        var fields=new MeshCollider[chart.islands.Length];
        for(int i=0;i<fields.Length;i++)fields[i]=contact.Field(i);
        foreach(var a in chart.props){
            if(a.isle<0 || (a.n!="Fern" && a.n!="Sedge" && a.n!="Mistcap" && a.n!="Honeycap"))continue;
            var ray=new Ray(a.P+Vector3.up*12,Vector3.down);
            if(!fields[a.isle].Raycast(ray,out var hit,30))continue;
            a.y=hit.point.y-.015f;
            if(a.n=="Sedge" && hit.normal.y>.5f)a.tilt=Quaternion.FromToRotation(Vector3.up,hit.normal);
        }
    }
}

internal sealed partial class ForestMesh {
    internal void AddSoil(Vector3[] points,int[] faces,Vector2[] mask,Color dark,Color light){
        int offset=p.Count;
        var n=new Vector3[points.Length];
        for(int k=0;k<faces.Length;k+=3){
            int a=faces[k],b=faces[k+2],c=faces[k+1];
            var normal=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
            n[a]+=normal;n[b]+=normal;n[c]+=normal;
            Face(offset+a,offset+b,offset+c,true);
        }
        for(int i=0;i<points.Length;i++){
            var q=points[i];
            float canopy=Mathf.PerlinNoise(81+.31f*q.x,71+.31f*q.z);
            var tint=Color.Lerp(dark,light,canopy);
            int id=Point(q,n[i].normalized,tint,0);
            grain[id]=mask[i];
        }
    }
}
