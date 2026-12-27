using UnityEngine;
using Cell=UnityEngine.Vector3Int;
using K=Piece;

internal sealed partial class ParcelLand {
    // Local front is -Z. The entry tile is the pivot so a blueprint can
    // face a path without forcing a particular orientation on the shore.
    void Pattern(Order cmd,Edit edit){
        edit.label="搭好"+Name(cmd.kind);
        void Add(int x,int y,int z,K k,int rot=0,int level=0){
            Cell q=cmd.a+Turn(new Cell(x,y,z),cmd.turn);
            int dir=k>=K.Hare && k<=K.Owl?0:(cmd.turn+rot)&3;
            edit.Put(q,new TileData(k,dir,level,time));
        }
        void Deck(int radius,int depth,int level,K plank){
            for(int x=-radius;x<=radius;x++)for(int z=0;z<depth;z++)Add(x,level,z,plank);
        }
        void Posts(int radius,int depth,int height){
            for(int x=-radius;x<=radius;x+=radius*2)for(int z=0;z<=depth;z+=depth)
                for(int y=1;y<=height;y++)Add(x,y,z,K.Walnut);
        }
        void Gables(int height,int radius,int length){
            for(int z=-1;z<=length;z++)for(int d=-radius;d<=radius;d++)
                Add(d,height+radius-Mathf.Abs(d),z,d==0?K.GreenTile:K.Roof,d<0?1:3);
        }
        switch(cmd.kind){
            case K.Cottage:
                Deck(3,6,0,K.Cedar);
                Add(0,0,-1,K.Stairs);Add(1,0,-1,K.Stairs);
                for(int y=1;y<=3;y++){
                    for(int x=-3;x<=3;x++){
                        if(x<0 || x>1)Add(x,y,0,y==2 && x==-2?K.Window:K.Whitewash);
                        Add(x,y,5,y==2 && Mathf.Abs(x)<2?K.Window:K.Whitewash);
                    }
                    for(int z=1;z<5;z++)for(int s=-1;s<=1;s+=2)
                        Add(3*s,y,z,y==2 && (z==2 || z==3)?K.Window:K.Whitewash,1);
                }
                Posts(3,5,3);Deck(3,6,4,K.Birch);Gables(4,4,6);
                for(int d=-2;d<=2;d++)for(int y=5;y<8-Mathf.Abs(d);y++){
                    var facing=d==0 && y==6?K.Window:y==5?K.Walnut:K.Whitewash;
                    Add(d,y,0,facing);Add(d,y,5,facing);
                }
                Add(0,1,0,K.Gate);Add(-2,1,3,K.Bench,3);Add(1,1,4,K.Desk);
                for(int x=-1;x<=2;x++)Add(x,3,-1,K.Roof);
                Add(-1,0,-1,K.Cedar);Add(2,0,-1,K.Cedar);
                Add(-1,1,-1,K.Lantern);Add(2,1,-1,K.Lantern);
                Add(2,1,4,K.Lantern);Add(2,1,1,K.Tulip);break;
            case K.Pavilion:
                Deck(2,5,0,K.Birch);Posts(2,4,3);Gables(4,3,5);
                for(int i=-1;i<=1;i++){Add(i,1,4,K.Bench);Add(i,4,0,K.Cedar);Add(i,4,4,K.Cedar);}
                Add(0,0,-1,K.Stairs);Add(1,0,-1,K.Stairs);
                Add(-1,1,1,K.Lantern);Add(1,1,2,K.Desk);break;
            case K.Bridge:
                for(int z=0;z<11;z++){
                    int step=Mathf.Min(z,10-z);
                    for(int x=-1;x<=1;x++){
                        Add(x,Mathf.Min(1,step),z,step<2?K.Stairs:K.Cedar,z>5?2:0);
                        if(Mathf.Abs(x)==1)Add(x,Mathf.Min(1,step)+1,z,step==2||step==4?K.Lantern:K.Fence,1);
                    }
                }
                break;
            case K.Pen:
                Deck(3,7,0,K.Grass);
                for(int x=-3;x<=3;x++){
                    if(x!=0 && x!=1)Add(x,1,0,K.Fence);
                    Add(x,1,6,K.Fence);
                }
                for(int i=1;i<=5;i++){Add(-3,1,i,K.Fence,1);Add(3,1,i,K.Fence,1);}
                Add(0,1,0,K.Gate);Add(-1,1,3,K.Hare);Add(1,1,4,K.Hare);
                Add(0,0,-1,K.Stairs);Add(1,0,-1,K.Stairs);break;
            case K.Garden:
                Deck(3,6,0,K.Earth);
                for(int x=-3;x<=3;x++)for(int z=0;z<6;z++){
                    if(x==0)Add(x,0,z,K.Paving);
                    else if(Mathf.Abs(x)==2)Add(x,1,z,K.Water);
                    else Add(x,1,z,(K)((int)K.Wheat+(z/2+(x>0?1:0))%4),0,1);
                }
                Add(0,0,-1,K.Stairs);break;
            case K.Grove:
                for(int x=-4;x<=4;x+=4)for(int z=0;z<=4;z+=4){
                    Add(x,0,z,K.Grass);Add(x,1,z,x==0?K.Peach:z==0?K.Pear:K.Pine);
                }
                break;
            case K.Tower:
                Deck(2,5,0,K.Paving);Posts(2,4,8);Deck(2,5,8,K.Cedar);
                for(int i=-2;i<=2;i++){
                    Add(i,9,4,K.Fence);if(i!=0)Add(i,9,0,K.Fence);
                    if(Mathf.Abs(i)<2){Add(-2,9,i+2,K.Fence,1);Add(2,9,i+2,K.Fence,1);}
                }
                for(int x=-2;x<=2;x+=4)for(int z=0;z<=4;z+=4)Add(x,10,z,K.Lantern);
                Add(0,9,3,K.Bench);break;
            case K.Gazebo:
                Posts(2,4,3);
                for(int x=-2;x<=2;x++)for(int z=0;z<=4;z++){
                    if(Mathf.Abs(x)==2 || z==0 || z==4)Add(x,0,z,K.Chalk);
                    if(Mathf.Abs(x)==2 || z%2==0 || (x+z)%2==0)Add(x,4,z,K.Hedge);
                    if((x+z)%2==0)Add(x,5,z,x==0?K.Daisy:K.Tulip);
                }
                Add(0,1,4,K.Bench);
                break;
        }
    }
}
