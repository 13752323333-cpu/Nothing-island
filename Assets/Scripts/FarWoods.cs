using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class IslandWoods {
    // Sample the annulus in metres. A sparse grid keeps roots apart without
    // testing each tree against the rest of the forest. All tiers and hulls
    // use the existing species, with new seeds isolated from the old grove.
    void GrowFoothills(Chart chart,List<Place> props){
        string[] species={"Fir","Elder","Maple","Cherry","Laurel","Maple"};
        for(int id=0;id<chart.islands.Length;id++){
            var land=chart.islands[id];
            var random=new System.Random(3405+id*127);
            float Roll()=> (float)random.NextDouble();
            float pitch=id==4?14:id==2?11.8f:id==5?14.5f:9.8f;
            var roots=new HashSet<Vector2Int>();
            Vector2Int Cell(Vector3 q)=>new Vector2Int(FloorToInt(q.x/5.8f),FloorToInt(q.z/5.8f));
            foreach(var a in props){
                if(a.isle==id && (a.n==species[id] || a.n=="Elder"))roots.Add(Cell(a.P));
            }
            bool Vacant(Vector3 p){
                var cell=Cell(p);
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                    if(roots.Contains(new Vector2Int(cell.x+x,cell.y+z)))return false;
                return true;
            }
            int n=CeilToInt(land.s*1.21f/pitch);
            for(int j=-n;j<=n;j++)for(int k=-n;k<=n;k++){
                float x=(k+.87f*(Roll()-.5f))*pitch,z=(j+.87f*(Roll()-.5f))*pitch;
                float r=Sqrt(x*x+z*z);
                if(r<land.s*.468f || r>land.relief.Coast(x,z)-6.8f)continue;
                var q=land.P+new Vector3(x,0,z);
                if(paths.Blocked(id,q,1.42f))continue;
                q.y=land.Floor(q);
                float green=PerlinNoise(96+.034f*x+id*18,65+.033f*z);
                float size=.73f+.53f*Roll();
                Place Plant(string name,Vector3 at,float width,float height){
                    var a=new Place{n=name,isle=id,x=at.x,y=at.y,z=at.z,s=width,h=height,r=360*Roll()};
                    props.Add(a);return a;
                }
                if(green+Roll()*.35f>.528f && Vacant(q)){
                    var a=Plant(species[id],q,size,size*(.87f+.35f*Roll()));
                    variants.Add(a,id==0?random.Next(3):3+(id-1)*Forms+random.Next(Forms));
                    roots.Add(Cell(q));
                }else if(Roll()<.42f){
                    float span=.48f+Roll()*1.42f;
                    Plant("Stone",q-Vector3.up*.13f,span,span*(.6f+.71f*Roll()));
                }
                if(id==5)continue;
                int count=green>.51f?6:2;
                for(int i=0;i<count;i++){
                    var p=q+Rad(k*2.4f+i*2.11f)*(.96f+Roll()*4.62f);
                    p.y=land.Floor(p);
                    if(p.y< -75)continue;
                    float h=.63f+.74f*Roll();
                    Plant(i==0 && green>.62f?(id==3?"Mistcap":"Honeycap"):i%3==1?"Fern":"Sedge",p,h,h);
                }
            }
        }
    }
}
