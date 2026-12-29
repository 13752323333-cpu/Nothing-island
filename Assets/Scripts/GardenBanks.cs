using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Each shoreline tuft has its own vertices. Keep its random draws even
// when it would fill a boat, so no other patch or flower moves.
internal sealed partial class ForestMesh {
    internal void OmitTuft(int start){
        int count=p.Count-start;
        if(count<=0)return;
        p.RemoveRange(start,count);normals.RemoveRange(start,count);
        colors.RemoveRange(start,count);grain.RemoveRange(start,count);uv.RemoveRange(start,count);
        if(leafBases!=null && leafBases.Count>start)leafBases.RemoveRange(start,leafBases.Count-start);
        void Trim(System.Collections.Generic.List<int> faces){
            int n=faces.Count;
            while(n>=3 && faces[n-1]>=start)n-=3;
            faces.RemoveRange(n,faces.Count-n);
        }
        Trim(ids);Trim(hard);
    }
}

internal sealed partial class WaterGarden {
    // The islands and their pools are built before the two boats are
    // spawned. Reserve a strip along each keel, including oar clearance.
    bool InsideHull(Vector3 point,float radius){
        if(id>1)return false;
        var q=point+origin-WildAtlas.Region.Berth(id);
        q.y=0;
        var x=Vector3.Cross(Y,WildAtlas.Region.Shoreward(id));
        q-=x*Clamp(Vector3.Dot(x,q),-1.41f,1.41f);
        return q.sqrMagnitude<radius*radius;
    }
    // Plant on the actual shoreline, not on a perfect ellipse. Several small
    // patches with clear gaps frame the view from both sides of the lagoon.
    void ShoreThickets(MeshCollider field,IslandPools.Pool lake,ForestMesh m,ForestMesh fine){
        for(int j=0;j<26;j++){
            float angle=j*Tau/26+.096f*id;
            var outwards=Rad(angle);var along=Vector3.Cross(Y,outwards);
            if(Abs(outwards.x)<.39f)continue;
            float lo=.61f,hi=1.39f;
            for(int k=0;k<9;k++){
                float mid=(lo+hi)*.5f;
                var sample=lake.At(angle,mid);
                if(!field.Raycast(new Ray(sample+Y*22,-Y),out var r,60) || r.point.y>lake.level)hi=mid;
                else lo=mid;
            }
            var p=lake.At(angle,hi)-origin;
            int n=j%3==0?5:3;
            var green=id==5?C(0x4990a1):id==3?C(0x64856d):id==1?C(0x9b973f):leaf;
            for(int k=0;k<n;k++){
                var at=p+along*fine.Range(-.81f,.81f)+outwards*fine.Range(-.17f,.73f);
                int first=m.VertexCount,leaves=fine.VertexCount;
                float h=fine.Range(.38f,.87f)*(1.14f+.43f*Cos(j*1.71f));
                // Offsetting the bank sample can move a clump onto a steep
                // shelf. Find the bed under this root, even below the water.
                float bed=field.Raycast(new Ray(origin+at+Y*22,-Y),out var ground,60)
                    ?ground.point.y-origin.y:at.y;
                if(j%3!=1){
                    var foot=at+Y*Min(-.72f,bed-at.y-.16f);
                    var tip=at+Y*h;
                    float a=m.Range(.54f,1.16f);
                    m.Sweep(new[]{foot,at,tip-Y*h*.29f,tip},new[]{a*.71f,a,a*.87f,a*.42f},
                        Color.Lerp(Stone,green,.32f),12,1,false,.145f);
                    var lip=tip-Y*h*.093f;
                    if(id!=5)m.Tube(lip,tip+Y*.037f,a*.49f,a*.34f,Color.Lerp(Stone,green,.74f),12,0,false);
                    at=tip;
                }else at.y=bed;
                if(k==0 && j%3==0 && id!=5){
                    int start=fine.VertexCount;
                    for(int b=0;b<7;b++){
                        var d=Rad(b*2.4f);
                        var tip=at+d*.82f+Y*fine.Range(.94f,1.78f);
                        fine.StemArc(at-Y*.18f,at+Y,tip,.047f,.012f,Bark,5,2);
                        for(int i=0;i<11;i++){
                            var u=Rad(i*2.4f+b);
                            var a=Vector3.Lerp(tip,at+Y*.72f,fine.Range(.016f,.81f));
                            var tint=i%4==0?flower:id==3?leaf:green;
                            Leaf(fine,a,u*.53f+Y*fine.Range(-.21f,.31f),Vector3.Cross(u,Y)*.17f,tint*fine.Range(.67f,1.21f));
                        }
                    }
                    fine.RootFrom(start,at,1.46f);
                }
                // A folded basal rosette and tall seeds break the rock silhouette.
                for(int b=0;b<15;b++){
                    var d=Rad(b*2.39996f+j*.56f);
                    var side=Vector3.Cross(Y,d);
                    var a=at+d*.096f-Y*.15f;
                    float len=fine.Range(.26f,.96f);
                    var mid=a+d*len*.4f+Y*len*.86f;
                    var tip=a+d*len+Y*len*fine.Range(.36f,1.3f);
                    var w=side*len*(id==1?.048f:.089f);
                    var tint=green*fine.Range(.62f,1.39f);
                    fine.BankLeaf(a,tip-a,w,tint,3,true);
                    if(b%7!=0)continue;
                    var spike=mid+Y*fine.Range(.21f,.94f);
                    int start=fine.VertexCount;
                    fine.Tube(a,spike,.014f,.009f,green,4,3,false);
                    for(int t=0;t<6;t++){
                        var dir=Rad(Tau*t/6);
                        Leaf(fine,spike,dir*.109f+Y*.159f,Vector3.Cross(Y,dir)*.062f,flower,3);
                    }
                    fine.RootFrom(start,a,spike.y-a.y);
                }
                if(InsideHull(at,2.29f)){m.OmitTuft(first);fine.OmitTuft(leaves);}
            }
        }
    }
    // Sample the cooked field directly. Tree canopies, jetty decks and roofs
    // above the bank are not soil. Scatter only on the dry side of each shore.
    void Banks(Meadow world,MeshCollider field,IslandPools.Pool lake,ForestMesh m,ForestMesh fine){
        ShoreThickets(field,lake,m,fine);
        foreach(var pond in world.pools.all){
            if(pond.isle!=id || pond.spring)continue;
            bool primary=pond==lake;
            int groups=primary?128:pond.mirror&&id==5?72:24;
            for(int j=0;j<groups;j++){
                float angle=j*2.39996f+id;
                float r=fine.Range(1.03f,primary?1.73f:1.24f);
                var p=pond.At(angle,r);
                if(pond.stream)p.x+=pond.rx*(.53f*Sin((p.z-pond.z)/pond.rz*4.8f)+.21f*Sin((p.z-pond.z)/pond.rz*8.4f));
                if(world.pools.At(p)!=null||!field.Raycast(new Ray(p+Y*34,-Y),out var hit,72))continue;
                if(hit.normal.y<.58f || (hit.point-world.chart.Home(id)).sqrMagnitude<7)continue;
                var q=hit.point-origin-Y*.052f;
                int first=m.VertexCount,leaves=fine.VertexCount;
                float h=fine.Range(.36f,.97f);
                if(j%4==0 && primary){
                    var d=Rad(angle);
                    float a=h*.47f;
                    m.Sweep(new[]{q-Y*.33f,q+d*a*.12f,q+d*a*.21f+Y*(a*.62f),q+d*a*.36f+Y*a},
                        new[]{a*.68f,a,a*.93f,a*.55f},Stone,7,1,false,.19f);
                }
                var grass=id==3?C(0x708264):id==1?C(0xa89942):leaf;
                for(int k=0;k<8;k++){
                    var dir=Rad(angle+2.4f*k);
                    float scale=h*fine.Range(.47f,1.14f);
                    var side=Vector3.Cross(Y,dir);
                    if(id==5 && k<3){
                        var n=q+dir*scale*.21f;
                        var top=n+(Y+dir*.45f)*scale;
                        fine.Sweep(new[]{n,top,top+Y*scale*.27f},new[]{scale*.091f,scale*.074f,.001f},
                            k==1?flower:leaf,5,k==1?4:6);
                    }else{
                        float width=id==1?.037f:id==2?.15f:.096f;
                        fine.BankLeaf(q,(dir*fine.Range(.31f,.86f)+Y*fine.Range(.4f,.91f))*scale,side*scale*width,
                            grass*fine.Range(.59f,1.09f),3,true);
                    }
                }
                if(j%3!=1){
                    if(InsideHull(q,1.38f)){m.OmitTuft(first);fine.OmitTuft(leaves);}
                    continue;
                }
                var tip=q+Y*h;
                int start=fine.VertexCount;
                fine.Tube(q,tip,.016f,.009f,grass,4,3,false);
                if(id==1){
                    fine.Tube(tip,tip+Y*(h*.28f),.053f,.019f,C(0xffd483),6,3,false);
                }else if(id==4){
                    fine.Sweep(new[]{tip-Y*.04f,tip,tip+Y*.08f},new[]{.17f,.18f,.061f},C(0xdb7439),9,5);
                    fine.Tube(tip-Y*.051f,tip-Y*.036f,.058f,.16f,flower,9,4,false);
                }else{
                    for(int k=0;k<5;k++){
                        var d=Rad(k*Tau/5);
                        Leaf(fine,tip,(d+Y*.75f)*.13f,Vector3.Cross(Y,d)*.058f,flower);
                    }
                }
                fine.RootFrom(start,q,h);
                if(InsideHull(q,1.38f)){m.OmitTuft(first);fine.OmitTuft(leaves);}
            }
        }
        // Clear the centre of each dive route, with floating leaves along the rim.
        for(int j=0;j<48;j++){
            float a=Floor(j/8)*1.047f+fine.Range(-.32f,.32f);
            var q=lake.At(a,fine.Range(.54f,.85f))-origin+Y*.058f;
            float r=fine.Range(.11f,.32f);
            fine.LilyPad(q,r,id==5?leaf:Color.Lerp(leaf,C(0x3f8157),.64f),a);
            if(j%4==1)for(int k=0;k<9;k++){
                var d=Rad(k*Tau/9);
                Leaf(fine,q,(d*.13f+Y*fine.Range(.11f,.24f)),Vector3.Cross(Y,d)*.062f,flower,9);
            }
        }
        for(int j=0;j<76;j++){
            var q=lake.At(j*2.4f,fine.Range(.54f,1.28f))-origin+Y*fine.Range(.47f,4.88f);
            float r=fine.Range(.011f,.038f);
            fine.Tube(q-Y*r,q+Y*r,r*.97f,r*.46f,flower,4,10,false);
        }
    }
}
