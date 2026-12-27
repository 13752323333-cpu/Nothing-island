#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;

internal static class WildlifeChecks {
    // Measure actual vertices. Bounds include animation padding, ears
    // contribute to height, and the long brush is not a fox's body.
    internal static void Size(int id,Vector3[] p,Vector2[] tags){
        float scale=id<7?WildSize.Pet(id):WildSize.Forest(id-7,1);
        float rump=float.PositiveInfinity,shoulder=0,back=float.NegativeInfinity;
        float front=float.PositiveInfinity;
        var box=new Bounds(p[0],Vector3.zero);
        for(int i=0;i<p.Length;i++){
            var q=p[i];box.Encapsulate(q);
            if(id==0 && tags[i].y==55 || id==2 && tags[i].y==11)continue;
            if(id==1 && tags[i].x==-7 && q.z>.14f && q.z<.27f)shoulder=Mathf.Max(shoulder,q.y);
            if(id==9 && tags[i].y==12){front=Mathf.Min(front,q.z);back=Mathf.Max(back,q.z);}
            rump=Mathf.Min(rump,q.z);
        }
        var extent=box.size*scale;
        float body=(box.max.z-rump)*scale;
        void Within(float value,float low,float high,string part){
            if(!(value>=low && value<=high))
                throw new InvalidOperationException($"{(AnimalKind)id} {part} {value:F4} m, expected {low}–{high} m");
        }
        switch(id){
            case 0:Within(body,.38f,.42f,"body");break;
            case 1:Within(shoulder*scale,.55f,.60f,"shoulder");break;
            case 2:Within(body,.62f,.72f,"body");Within(extent.z-body,.33f,.5f,"tail");break;
            case 3:Within(body,.14f,.163f,"length");Within(extent.x,.248f,.27f,"span");break;
            case 4:Within(extent.x,.53f,.58f,"span");break;
            case 5:Within(body,4.1f,4.4f,"length");break;
            case 6:Within(extent.x,.27f,.33f,"bell");break;
            case 7:Within(body,.08f,.13f,"length");break;
            case 8:Within(body,.19f,.30f,"length");break;
            case 9:Within((back-front)*scale,.033f,.045f,"shell");break;
            case 10:Within(body,.152f,.18f,"length");Within(extent.x,.42f,.48f,"span");break;
        }
        Debug.Log($"Animal size {(AnimalKind)id} {extent.ToString("F3")} m, length {body:F3} m");
    }
    static void Small(Mesh skin,int nest=-1,int slot=0){
        try{
            bool bird=nest>=0;
            var v=skin.vertices;var n=skin.normals;var tag=skin.uv;var index=skin.triangles;
            float scale=bird?WildSize.Returned(nest):LanternBeetle.Length;
            var turn=bird?Quaternion.Euler(0,-YoungFinch.Yaw(nest,slot),0):Quaternion.identity;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            int pieces=0;
            for(int k=0;k<v.Length;k++){
                var p=turn*v[k];
                if(!float.IsFinite(p.sqrMagnitude) || !float.IsFinite(n[k].sqrMagnitude) || n[k].sqrMagnitude<.42f)
                    throw new InvalidOperationException("Invalid small animal vertex "+skin.name);
                if(bird){
                    pieces|=1<<(-Mathf.RoundToInt(tag[k].x)-21);
                    if(!(tag[k].y>.11f && tag[k].y<.51f))
                        throw new InvalidOperationException("Nest scale lost");
                }else{
                    pieces|=1<<Mathf.RoundToInt(tag[k].x);
                    if(tag[k].y==17)continue; // The antennae extend past the beetle's head.
                }
                low=Mathf.Min(low,p.z);high=Mathf.Max(high,p.z);
            }
            for(int j=0;j<index.Length;j+=3){
                var p=v[index[j]];
                if(Vector3.Cross(v[index[j+1]]-p,v[index[j+2]]-p).sqrMagnitude<1e-20f)
                    throw new InvalidOperationException("Collapsed face "+skin.name+" "+j/3);
            }
            float size=scale*(high-low);
            Debug.Log($"Wildlife {skin.name} {size:F4} m, surfaces {pieces}, {index.Length/3} triangles");
            int expected=bird?31:(1<<8)|(1<<9)|(1<<10)|(1<<11);
            if((pieces&expected)!=expected || !(bird?size>.079f && size<.148f:size>.009f && size<.019f))
                throw new InvalidOperationException("Anatomy or length "+skin.name);
        }finally{UnityEngine.Object.DestroyImmediate(skin);}
    }
    [MenuItem("Kongling/Check Wildlife")]
    internal static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run wildlife checks in edit mode.");
        // Also validates all articulated joints before the eight baked
        // woodland meshes are uploaded and their CPU copies released.
        foreach(var name in new[]{"ShoreKin","MoonBell","ForestFriends","Wilding","Briar","IslandWood","Undersea","MoonVeil","Tide"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Wildlife shader "+name);
        }
        using var models=new ForestFriends();
        foreach(int pet in new[]{0,1,2,3,4,5,6}){
            var source=new ForestMesh(714);
            if(pet==0)new WildRabbit(source).Build();
            else if(pet==1)new VelvetDeer(source).Build();
            else if(pet==3)RelicWork.AzureFinch(source);
            else new DewFriends(source).Make(pet);
            var mesh=source.Bake("Wildlife check");
            try{
                var p=mesh.vertices;
                var n=mesh.normals;
                var skin=mesh.uv;
                Size(pet,p,skin);
                var faces=mesh.triangles;
                int left=0,right=0,bell=0,fringe=0,arms=0;
                for(int i=0;i<p.Length;i++){
                    if(!float.IsFinite(p[i].sqrMagnitude) || !float.IsFinite(n[i].sqrMagnitude)
                            || n[i].sqrMagnitude<.4f || skin[i].x>=0)
                        throw new InvalidOperationException($"Pet {pet}, invalid vertex {i}");
                    if(skin[i].y==40)bell++;
                    if(skin[i].y==41)fringe++;
                    if(skin[i].y==42)arms++;
                    if(skin[i].x==-2){
                        if(p[i].x<0)left++;else right++;
                    }
                }
                bool anatomy=pet==6?left+right==0 && bell>1000 && fringe>1000 && arms>1000:
                    left>0 && right==left;
                if(!anatomy || faces.Length>3*33000)
                    throw new InvalidOperationException("Missing eyes or jelly anatomy, or mesh budget exceeded "+pet);
                for(int i=0;i<faces.Length;i+=3){
                    var a=p[faces[i]];var b=p[faces[i+1]];var c=p[faces[i+2]];
                    if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-18f)
                        throw new InvalidOperationException($"Pet {pet}, collapsed face {i/3}");
                }
                Debug.Log($"Wildlife {DewLedger.Animals[pet]} passed with {faces.Length/3} triangles");
            }finally{UnityEngine.Object.DestroyImmediate(mesh);}
        }
        Small(ForestFriends.Beetle());
        foreach(int island in new[]{3,5})for(int i=0;i<3;i++){
            var nest=new ForestMesh(421,ForestMesh.Detail.Distant);
            new YoungFinch(nest).Build(island,i,ForestMesh.C(0x458688));
            Small(nest.Bake($"Fledgling {island}/{i}"),island,i);
        }
        Debug.Log("Wildlife passed, eleven adult shapes, four distance models, one beetle and six fledglings.");
    }
}
#endif
