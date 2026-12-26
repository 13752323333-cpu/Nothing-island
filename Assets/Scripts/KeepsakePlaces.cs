using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;

internal sealed partial class Keepsakes {
    enum Area { Island, Sea, Haven }
    sealed class Patch {
        public readonly Area area;
        public readonly int id,chapter;
        public readonly Vector3 origin;
        public readonly float radius;
        public readonly List<Site> sites=new List<Site>();
        public bool ready,visible;
        public Patch(Area area,int id,int chapter,Vector3 origin,float radius){
            this.area=area;this.id=id;this.chapter=chapter;this.origin=origin;this.radius=radius;
        }
        public bool Sky=>area==Area.Haven;
        public Vector3 Center(Vector3 p)=>Sky?CloudFlight.Nearest(origin,p):origin;
    }

    readonly List<Patch> patches=new List<Patch>();
    void ChartWorld(){
        var map=world.chart;
        for(int i=0;i<map.islands.Length;i++){
            var a=map.islands[i];
            patches.Add(new Patch(Area.Island,i,i,a.P,a.s));
        }
        patches.Add(new Patch(Area.Island,HiddenCove.Index,HiddenCove.Index,HiddenCove.Center,HiddenCove.Size));
        for(int i=0;i<DeepSea.Names.Length;i++)
            patches.Add(new Patch(Area.Sea,i,SeaStart+i,DeepSea.Center(i),DeepSea.Radius));
        for(int i=0;i<CloudHavens.Places.Length;i++)
            patches.Add(new Patch(Area.Haven,i,SkyStart+i,CloudHavens.Places[i],CloudHavens.Radius[i]));
    }

    const int Solid=1<<IslandContact.Layer;
    static readonly Vector3 Up=Vector3.up;
    enum Mount { Stone, Timber, Hook, Hanging, Table, Floor, Slab, Lectern }
    // Authored in chapter order. Locate a flat shoulder beside the chosen
    // landmark, never roll an item or aim its model at the viewer.
    void SetPlaces(Patch patch,Vector3 center){
        int id=patch.id;
        int first=patch.chapter*PerChapter;
        bool diving=patch.area==Area.Sea;
        void Put(Vector3 p,Mount kind,float yaw,float size){
            int index=first+patch.sites.Count;
            patch.sites.Add(new Site(p-center,index,size,kind,Quaternion.Euler(0,yaw,0)));
        }
        void Room(float x,float y,float z,Mount kind,float size=.8f,float yaw=0){
            var house=world.stories.shelters.Anchor(id);
            Put(house.TransformPoint(x,y,z),kind,house.eulerAngles.y+yaw,size);
        }
        void Bank(float x,float z,Mount kind=Mount.Stone,float yaw=0,float size=1){
            var target=center+new Vector3(x,0,z);
            bool cove=patch.area==Area.Island&&id==HiddenCove.Index;
            bool field=patch.area==Area.Island&&!cove;
            for(int attempt=0;attempt<580;attempt++){
                var q=target+Rad(attempt*2.4f)*(.61f*Mathf.Sqrt(attempt));
                if(field){
                    bool Blocks(Vector3 spawn){
                        spawn.y=q.y;
                        return (q-spawn).sqrMagnitude<14*14;
                    }
                    if(Blocks(world.chart.Home(id)))continue;
                    bool close=false;
                    foreach(var seed in world.chart.seeds)if(Blocks(seed.P)){close=true;break;}
                    if(close)continue;
                }
                if(field&&(world.trees.paths.LowCover(id,q)||world.pools.At(q)!=null||
                   (q-world.stories.spots[id]).sqrMagnitude<15))continue;
                // Start the support probe above the local ridge, even where
                // the island centre is far below the shelf.
                if(field){
                    q.y=world.chart.islands[id].Floor(q);
                    if(q.y< -90)continue;
                }
                if(!Physics.Raycast(q+Up*(diving?-1:6),Vector3.down,out var hit,diving?92:13,Solid,QueryTriggerInteraction.Ignore))continue;
                if(hit.normal.y<.75f || (field&&hit.collider.name!="Field"+id))continue;
                var p=hit.point;
                if(patch.Sky && Mathf.Abs(p.y-center.y)>2.4f)continue;
                if(diving && (p.y>center.y-6 || (z>=16 && z<75 &&
                  Mathf.Abs(p.x-sea.Passage(Mathf.Clamp01((z-18)/54)).x)<17)))continue;
                if(Physics.CheckCapsule(p+Up*.8f,p+Up*1.9f,.58f,Solid,QueryTriggerInteraction.Ignore))continue;
                if(patch.sites.Exists(site=>site!=null&&(p-center-site.offset).sqrMagnitude<16))continue;
                Put(p,kind,yaw,diving?size*1.24f:size);
                return;
            }
            Debug.LogError("No safe footing for "+Stories[first+patch.sites.Count].title);
            // Reserve the index even if an edited environment removed its support.
            patch.sites.Add(null);
        }
        const Mount wood=Mount.Timber,hook=Mount.Hook,baseRock=Mount.Slab,desk=Mount.Lectern;
        switch(patch.chapter){
        case 0: // Slow clock by the door, porch light, chair, hourglass, tea and bell
            Bank(5,-4,wood,76);Bank(-9,-13,hook);Room(-1.64f,.01f,-2.61f,Mount.Floor,.84f,-16);
            Bank(17,28);Room(.44f,.807f,1.68f,Mount.Table,.63f);Bank(-6,2,hook,-60);break;
        case 1: // Pressed flowers on the book stack
            Room(-.404f,1.154f,1.53f,Mount.Table,.49f,8);Bank(20,-13,wood,25);
            Bank(-9,-25,desk);Bank(-15,8,wood,-38);Bank(8,18,desk,12);Bank(28,25,hook,34);break;
        case 2:
            Bank(-24,-10,wood,-42);Bank(-8,-16,hook,-45);Bank(11,-7,baseRock,68);
            Bank(-18,22,desk,-58);Room(1.96f,3.91f,.15f,Mount.Hanging,.98f,80);Bank(27,13,wood,50);break;
        case 3:
            Room(-1.7f,0,-1.62f,Mount.Floor,1,-13);Bank(6,11,wood);Bank(-18,8,baseRock);
            Bank(6,-14,wood,71);Room(.41f,.807f,1.68f,Mount.Table,.48f);Bank(-23,-21,desk,-140);break;
        case 4:
            Put(world.stories.TeaTable,Mount.Table,0,.84f);Room(.37f,.807f,1.68f,Mount.Table,.51f);
            Bank(-14,5,baseRock,-75);Bank(14,-20,desk,55);Bank(-17,-22,wood,-100);Bank(16,28,wood,47);break;
        case 5:
            Room(.89f,0,-4.25f,desk,.78f,-155);Bank(17,-23,hook,135);Bank(-31,11,wood,-58);
            Bank(-9,-30,desk,-155);Bank(19,21,hook,21);Bank(-17,28,desk,-38);break;
        case 6:
            Bank(13,-8,wood,62);Bank(-17,3,baseRock);Bank(-16,-17,hook,-120);
            Bank(4,15,baseRock);Bank(-8,21,desk);Bank(21,7,hook,65);break;
        // One resting place per sea story, along the flanks of the descent,
        // on the far shelf and on either side of the cave approach.
        case 7:
            Bank(-24,-24,baseRock);Bank(29,-32,hook,85);Bank(44,4);
            Bank(-32,15,baseRock,-65);Bank(37,42);Bank(-38,53);break;
        case 8:
            Bank(24,-22,desk,105);Bank(-29,-43);Bank(43,0,desk,81);
            Bank(-31,9);Bank(36,37,desk,35);Bank(-41,48,baseRock);break;
        case 9:
            Bank(-25,3,baseRock);Bank(25,-28,hook,90);Bank(-37,-31,desk);
            Bank(43,11);Bank(33,41,hook,35);Bank(-40,43,hook,-27);break;
        case 10:
            Bank(-32,7,hook,-69);Bank(31,-20,baseRock);Bank(-32,-29,desk);
            Bank(42,20);Bank(-45,34);Bank(27,49,desk,40);break;
        case 11:
            Bank(24,-14);Bank(-23,-23,hook);Bank(43,-6,wood,-90);
            Bank(-40,6);Bank(-30,39,baseRock);Bank(32,44,wood,40);break;
        case 12:
            Bank(-24,-16,baseRock,-90);Bank(25,-26,wood,90);Bank(41,18,hook,80);
            Bank(-37,34,hook);Bank(31,49);Bank(-36,-42);break;
        case 13:
            Bank(25,9,baseRock);Bank(-35,0,hook);Bank(33,-33);
            Bank(-23,-25,desk);Bank(41,37);Bank(-40,42,hook,-40);break;
        case 14:
            Bank(-12,10,hook);Bank(9,15);Bank(17,2,wood,80);Bank(-17,-7,desk);
            Bank(11,-11,hook);Bank(-5,-15,hook,172);break;
        case 15:
            Bank(-13,8);Bank(18,-5,wood);Bank(-19,-11,hook);Bank(9,22,desk,34);
            Bank(-17,18,wood);Bank(8,-15,wood,143);break;
        case 16:
            Bank(11,4,desk);Bank(-10,-9);Bank(-19,7,baseRock);
            Bank(17,-11,wood,120);Bank(-7,18,baseRock);Bank(8,18,hook);break;
        case 17:
            Bank(19,6,wood,110);Bank(-14,12,hook);Bank(-8,-12,desk,170);
            Bank(8,20,wood,45);Bank(13,-14,hook);Bank(-22,-5);break;
        }
        if(diving){
            for(int end=0;end<2;end++){
                int index=DockId(id,end);
                var mount=end==0?Mount.Lectern:id==0?Mount.Hook:Mount.Timber;
                patch.sites.Add(new Site(sea.Relic(end)-center,index,1.38f,mount,Quaternion.identity));
            }
        }
        patch.ready=true;
    }
}
