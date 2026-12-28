using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;
using K=Piece;

// Keep the bearing planes independent of the weathered outer surface.
// Ridge caps also depend on the two sloping pieces one course below.
internal sealed partial class ForestMesh {
    internal void Bearing(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
        int i=Point(a,Vector3.up,Color.white,8);
        Point(b,Vector3.up,Color.white,8);Point(c,Vector3.up,Color.white,8);Point(d,Vector3.up,Color.white,8);
        Hull(i,i+1,i+2);Hull(i,i+2,i+3);
    }
    internal void Joinery(Vector3 center,Vector3 size,Color tint,int type,bool solid){
        float cut=Mathf.Min(.022f,.16f*Mathf.Min(size.x,Mathf.Min(size.y,size.z)));
        Chamfer(center,size*.5f,cut,tint,type,solid);
    }
}

internal static partial class ParcelArt {
    // IslandWood surface codes. The first three encode the long grain axis.
    const int GrainX=12,GrainY=13,GrainZ=14,Stone=15,Limewash=16,Glaze=17,Clay=18,Grains=19;
    static int Sawn(Vector3 d)=>Abs(d.y)>=Max(Abs(d.x),Abs(d.z))?GrainY:Abs(d.x)>=Abs(d.z)?GrainX:GrainZ;

    // Unlike the chunk RNG this stays stable when painting or removing a neighbour.
    static float MixSeed(int key){
        unchecked {
            uint x=(uint)key;
            x^=x>>16;x*=0x7feb352d;x^=x>>15;x*=0x846ca68b;x^=x>>16;
            return (x&65535)/65535f;
        }
    }

    static void MaterialCell(ForestMesh mesh,ParcelLand land,Cell q,TileData tile,Vector3 foot){
        int open=0;
        for(int i=0;i<6;i++)if(!land.Get(q+ParcelLand.Sides[i]).Block)open|=1<<i;
        if(open==0)return;
        int seed=unchecked(q.x*73856093^q.y*19349663^q.z*83492791);
        var k=tile.kind;
        var color=Tint(k);
        if((k==K.GreenTile||k==K.RoseTile)&&(open&16)!=0&&Ridge(mesh,land,q,foot,color))return;
        bool post=(open&15)==15;
        bool stock=post && (open&16)!=0 && (k==K.Paving||k==K.RedBrick||k==K.BlueBrick||k==K.GreenTile||k==K.RoseTile);
        bool wood=k==K.Cedar||k==K.Birch||k==K.Walnut;
        bool freeform=post && (k==K.Grass||k==K.Earth||k==K.Rock||k==K.Sand||k==K.Chalk||k==K.Hedge||k==K.Glow);
        for(int i=0;i<6;i++){
            if((open&(1<<i))==0)continue;
            Vector3 normal=ParcelLand.Sides[i];
            var u=i<4?Vector3.Cross(Y,normal):X;
            var v=Vector3.Cross(normal,u);
            var mid=foot+Y*.5f+normal*.5f;
            mesh.Bearing(mid-(u+v)*.5f,mid+(u-v)*.5f,mid+(u+v)*.5f,mid+(v-u)*.5f);
            if(stock || freeform || (post&&wood)){
                // A neighbour hides its entire interface, including the corners
                // around a rounded foot. Close these reveals on our side.
                if(i==0)for(int sign=-1;sign<=1;sign+=2){
                    if((open&(sign<0?32:16))!=0)continue;
                    var rim=foot+Y*(.5f+.499f*sign);
                    mesh.Quad(rim-(X+Z)*.5f,rim+(X-Z)*.5f,rim+(X+Z)*.5f,rim+(Z-X)*.5f,color*.81f,wood?GrainY:Stone);
                }
                continue;
            }
            if(wood && (tile.turn&1)!=0){var old=u;u=v;v=-old;}
            var face=new Surface(mesh,mid,u,v,normal,seed+i*7919);
            switch(k){
                case K.Cedar:case K.Birch:case K.Walnut:face.Boards(color);break;
                case K.RedBrick:case K.BlueBrick:case K.Paving:face.Bond(color,k==K.Paving);break;
                case K.GreenTile:case K.RoseTile:face.Pantiles(color);break;
                case K.Whitewash:face.Plaster(color,open);break;
                default:face.Outcrop(k,color);break;
            }
        }
        if(stock)Stock(mesh,foot,k,color,seed,tile.turn);
        if(freeform)Boulder(mesh,foot,k,color,seed,open);
        if(post&&wood){
            // A single load of lumber becomes a banded log when stacked.
            if((open&16)!=0){
                bool across=(tile.turn&1)==0;
                for(int row=0;row<4;row++)for(int board=-1;board<=1;board++){
                    if(row==3 && board!=0)continue;
                    var center=foot+(across?Z:X)*(board*.332f)+Y*(.125f+row*.25f);
                    float length=.855f+.14f*MixSeed(seed+row*3+board);
                    mesh.Joinery(center,across?V(length,.245f,.325f):V(.325f,.245f,length),
                        color*(.8f+.32f*MixSeed(seed+board*11+row)),across?GrainX:GrainZ,false);
                }
            }else{
                mesh.Tube(foot,foot+Y,.497f,.48f,color,12,GrainY,false);
                for(int j=0;j<2;j++){
                    var band=foot+Y*(j==0?.094f:.906f);
                    mesh.Tube(band-Y*.027f,band+Y*.027f,.508f,.508f,Dark,12,2,false);
                    for(int f=0;f<4;f++)
                        mesh.Oval(band+(Vector3)ParcelLand.Sides[f]*.507f,Vector3.one*.023f,Gold,7,6,3);
                }
            }
        }
    }

    static bool Ridge(ForestMesh m,ParcelLand land,Cell q,Vector3 foot,Color color){
        // Only cap two opposing slopes, never a free-standing tiled wall.
        bool Slopes(Cell across,int turn){
            if(land.Get(q-across).Block || land.Get(q+across).Block)return false;
            var left=land.Get(q+Cell.down-across);
            var right=land.Get(q+Cell.down+across);
            return left.kind==K.Roof && left.turn==turn && right.kind==K.Roof && right.turn==turn+2;
        }
        Cell dir;
        if(Slopes(Cell.right,1))dir=Cell.right;
        else if(Slopes(Cell.forward,0))dir=Cell.forward;
        else return false;
        Vector3 cross=dir,along=Vector3.Cross(cross,Y);
        var crest=foot+Y*.63f;
        var e=along*.5f;
        var a=foot-cross*.5f;var b=foot+cross*.5f;
        if(!land.Get(q+Cell.down).Block)m.Quad(a-e,b-e,b+e,a+e,Dark,Sawn(along),true);
        for(int s=-1;s<=1;s+=2){
            var gutter=foot+cross*(.5f*s);
            var slope=crest-gutter;
            var normal=(Y*.5f+cross*(s*.63f)).normalized;
            var across=Vector3.Cross(slope,normal).normalized;
            new Surface(m,(gutter+crest)*.5f,across,slope,normal,q.y+s).Pantiles(color);
            if(s<0)m.Bearing(gutter-e,gutter+e,crest+e,crest-e);
            else m.Bearing(crest-e,crest+e,gutter+e,gutter-e);
            var end=e*s;
            if(!land.Get(q+Cell.RoundToInt(along*s)).Block){
                m.Facet(foot-cross*(.5f*s)+end,foot+cross*(.5f*s)+end,crest+end,Oak,Sawn(along),true);
                m.Tube(crest+end,crest+end*1.14f,.153f,.146f,color,12,Glaze,false);
                m.Tube(crest+end*1.14f,crest+end*1.19f,.105f,.08f,Gold,10,7,false);
                for(int j=-1;j<=1;j+=2)m.Tube(foot+cross*(.5f*j)+end,crest+end,.043f,.048f,Dark,7,Sawn(cross),false);
            }
        }
        m.Tube(crest-e,crest+e,.14f,.14f,color,12,Glaze,true);
        for(int i=-1;i<=1;i++)
            m.Tube(crest+along*(i*.333f-.019f),crest+along*(i*.333f+.019f),.16f,.16f,color*1.21f,12,Glaze,false);
        return true;
    }

    // A local frame on an exposed wall, soffit or walking surface.
    readonly struct Surface {
        readonly ForestMesh m;
        readonly Vector3 p,u,v,n;
        readonly int seed;
        internal Surface(ForestMesh mesh,Vector3 center,Vector3 right,Vector3 up,Vector3 normal,int key){
            m=mesh;p=center;u=right;v=up;n=normal;seed=key;
        }
        Vector3 P(float x,float y,float h=0)=>p+u*x+v*y+n*h;
        float Noise(int i)=>MixSeed(unchecked(seed+3571*i));
        void Base(Color c,int kind)=>m.Quad(P(-.5f,-.5f),P(.5f,-.5f),P(.5f,.5f),P(-.5f,.5f),c,kind);

        // Recessed joints and sloping arrises. No hidden back or touching end caps.
        void Relief(float l,float r,float b,float t,float cut,float height,Color c,int kind,int key){
            float w=cut*(.75f+.45f*Noise(key)),s=cut*(.72f+.52f*Noise(key+1));
            var a=P(l,b,-.001f);var d=P(l,t,-.001f);var e=P(r,b,-.001f);var f=P(r,t,-.001f);
            var A=P(l+w,b+s,height);var B=P(r-s,b+w,height);
            var C=P(r-w,t-s,height);var D=P(l+s,t-w,height);
            m.Quad(A,B,C,D,c,kind);
            m.Quad(a,e,B,A,c*.81f,kind);m.Quad(e,f,C,B,c*.82f,kind);
            m.Quad(f,d,D,C,c*1.04f,kind);m.Quad(d,a,A,D,c*.91f,kind);
        }
        internal void Boards(Color color){
            int kind=Sawn(u);
            Base(color*.69f,kind);
            for(int j=0;j<4;j++){
                float y=j*.25f-.5f;
                var c=color*(.88f+.21f*Noise(j+25));
                Relief(-.499f,.499f,y+.002f,y+.248f,.006f,.007f+.005f*Noise(j),c,kind,j);
            }
        }
        internal void Bond(Color color,bool paving){
            Base(paving?color*.52f:Color.Lerp(color,White,.35f)*.81f,Limewash);
            int rows=paving?3:5;
            float gap=paving?.008f:.005f;
            for(int row=0;row<rows;row++){
                float low=row/(float)rows-.5f;
                int count=(row&1)==0?2:3;
                float x=-.5f;
                for(int i=0;i<count;i++){
                    int key=row*7+i;
                    float end=i==count-1?.5f:(i*.5f+(count==2?0:-.25f))+(Noise(key)-.5f)*(paving?.26f:.024f);
                    var c=color*(.8f+.32f*Noise(key+66));
                    Relief(x+gap,end-gap,low+gap,low+1f/rows-gap,paving?.022f:.012f,
                        .009f+Noise(key+91)*(paving?.013f:.008f),c,paving?Stone:Clay,key);
                    x=end;
                }
            }
        }
        internal void Plaster(Color color,int open){
            Base(color,Limewash);
            if(n.y!=0)return;
            // Exposed jambs and sill plates frame a continuous run of plaster.
            for(int s=-1;s<=1;s+=2){
                if((open&(s<0?32:16))!=0)Relief(-.5f,.5f,.444f*s-.055f,.444f*s+.055f,.008f,.026f,Oak,Sawn(u),s);
                int index=System.Array.IndexOf(ParcelLand.Sides,Cell.RoundToInt(u*s));
                if((open&(1<<index))!=0)Relief(.452f*s-.047f,.452f*s+.047f,-.5f,.5f,.009f,.036f,Dark,GrainY,s);
            }
        }
        internal void Pantiles(Color color){
            Base(color*.51f,Glaze);
            // Roll, valley, roll. The lip of each course overlaps the next.
            for(int row=0;row<3;row++){
                float y=row/3f-.5f;
                for(int col=0;col<4;col++){
                    var c=color*(.82f+.25f*Noise(4*row+col));
                    float x=col*.25f-.5f;
                    for(int j=0;j<4;j++){
                        float a=x+j*.0625f,b=a+.0625f;
                        float h=j==2?.006f:(j==1||j==3?.021f:.056f);
                        float g=j==1?.006f:(j==3?.056f:.021f);
                        var left=P(a,y,h+.019f);var right=P(b,y,g+.019f);
                        m.Quad(left,right,P(b,y+1f/3,g),P(a,y+1f/3,h),c,Glaze);
                        m.Quad(P(a,y,row==0?0:h),P(b,y,row==0?0:g),right,left,c*.78f,Glaze);
                    }
                }
            }
            m.Quad(P(-.5f,.5f),P(.5f,.5f),P(.5f,.5f,.033f),P(-.5f,.5f,.033f),color,Glaze);
            for(int s=-1;s<=1;s+=2)
                m.Tube(P(.49f*s,-.5f,.032f),P(.49f*s,.5f,.032f),.045f,.044f,color,7,Glaze,false);
        }
        internal void Outcrop(K k,Color color){
            bool turf=k==K.Grass,bush=k==K.Hedge;
            var c=turf && n.y<1?Tint(K.Earth):color;
            int kind=k==K.Sand||turf||k==K.Earth?Grains:k==K.Glow?20:bush?5:Stone;
            // Keep rim vertices on the shared plane, even between unlike materials.
            var center=P(Noise(71)*.38f-.19f,Noise(72)*.38f-.19f,
                (bush?.096f:n.y==0?.049f:.016f)*Noise(73)+.002f);
            var a=P(-.5f,-.5f);var b=P(.5f,-.5f);var d=P(.5f,.5f);var e=P(-.5f,.5f);
            m.Facet(a,b,center,c*.91f,kind);m.Facet(b,d,center,c,kind);
            m.Facet(d,e,center,c*1.03f,kind);m.Facet(e,a,center,c*.97f,kind);
            if(turf && n.y==0){
                var last=P(-.5f,.34f,.012f);
                for(int j=1;j<=6;j++){
                    float x=j/6f-.5f;
                    var next=P(x,.26f+Noise(j)*.17f,.015f);
                    m.Quad(last,next,P(x,.5f,.006f),P(x-1f/6,.5f,.006f),color*.89f,5);
                    last=next;
                }
            }
            if(bush||turf&&n.y>0)Foliage(color,bush);
            if(k==K.Glow)Crystal(p,n,u,v,seed,m);
        }
        internal void Foliage(Color c,bool hedge,int count=0){
            if(count==0)count=hedge?17:6;
            for(int j=0;j<count;j++){
                float x=Noise(j+120)*.93f-.465f,y=Noise(j+150)*.93f-.465f;
                var root=P(x,y,hedge?.009f:-.007f);
                var col=Color.Lerp(c,Lime,Noise(j+33)*.65f)*(.72f+.43f*Noise(j));
                for(int s=-1;s<=1;s+=2){
                    var tip=root+u*(s*(hedge?.113f:.054f))+v*(.088f*Noise(j+22))+
                        n*((hedge?.125f:.041f)+.074f*Noise(j+5));
                    var cross=Vector3.Cross(tip-root,u+v*s).normalized*(hedge?.069f:.022f);
                    var heart=(root+tip)*.5f;
                    m.Quad(root,heart+cross,tip,heart-cross,col,5);
                }
            }
        }
    }

    // Stock laid out by itself shows the actual cut ends and cavities.
    // Covered courses use the bonded wall mesh instead.
    static void Stock(ForestMesh m,Vector3 foot,K k,Color c,int seed,int turn){
        var along=(turn&1)==0?X:Z;
        var across=(turn&1)==0?Z:-X;
        if(k==K.GreenTile||k==K.RoseTile){
            for(int row=0;row<6;row++)for(int col=-1;col<=1;col++){
                var p=foot+across*(col*.317f)+Y*(.16f*row+.002f);
                if(row>0 && col==0)for(int side=-1;side<=1;side+=2){
                    var size=along*.067f+X*Abs(across.x)*.95f+Z*Abs(across.z)*.95f+Y*.028f;
                    m.Joinery(p+along*(side*.31f)-Y*.011f,size,Oak,Sawn(across),false);
                }
                float len=.455f+.042f*MixSeed(seed+col+row*7);
                var tone=c*(.88f+.21f*MixSeed(seed+row*9+col));
                Vector3 Edge(int j,float r)=>p+(across*Cos(j*PI/6)+Y*Sin(j*PI/6))*r;
                for(int j=0;j<6;j++){
                    var a=Edge(j,.155f);var b=Edge(j+1,.155f);
                    var d=Edge(j,.12f);var e=Edge(j+1,.12f);
                    var w=along*len;
                    m.Quad(a-w,b-w,b+w,a+w,tone,Glaze);
                    m.Quad(e-w,d-w,d+w,e+w,tone*.54f,Glaze);
                    for(int s=-1;s<=1;s+=2)m.Quad(a+w*s,b+w*s,e+w*s,d+w*s,tone*1.16f,Glaze);
                }
            }
        }else{
            bool slab=k==K.Paving;
            int rows=slab?4:5;
            for(int i=0;i<rows;i++)for(int j=-1;j<=1;j+=2){
                bool x=((i+turn)&1)==0;
                float length=.927f+.07f*MixSeed(seed+i*17+j);
                var center=foot+Y*((i+.5f)/rows)+(x?Z:X)*(.244f*j);
                m.Joinery(center,x?V(length,.96f/rows,.477f):V(.477f,.96f/rows,length),
                    c*(.77f+.31f*MixSeed(seed+i*11+j)),slab?Stone:Clay,false);
                if(i!=rows-1||slab)continue;
                for(int h=-2;h<=2;h++){
                    var socket=center+Y*(.48f/rows)+(x?X:Z)*(.18f*h);
                    m.Tube(socket,socket+Y*.003f,.063f,.057f,c*.38f,9,Clay,false);
                }
            }
        }
    }
    // A lone rock, sand bank or clump of sod has its own outline. At a
    // covered end keep the shoulder broad enough to meet the next layer.
    static void Boulder(ForestMesh m,Vector3 foot,K k,Color color,int seed,int open){
        bool hedge=k==K.Hedge,turf=k==K.Grass,glow=k==K.Glow,sand=k==K.Sand;
        bool soil=turf||k==K.Earth||sand;
        int kind=hedge?5:soil?Grains:Stone;
        var wall=turf?Tint(K.Earth):glow?C(0x71534b):color;
        bool crown=(open&16)!=0;
        int count=soil?12:9;
        float Noise(int j)=>MixSeed(seed+j*1877+(int)k*741);
        Vector3 Rim(int j,int ring){
            j%=count;
            float f=Noise(j*4+ring),lump=Noise(j+107);
            float a=(j+.28f*f+.17f*ring)*2*PI/count;
            float h=ring==0?0:ring==1?.21f+.22f*f:ring==2?.62f+.27f*f:.99f;
            float radius=(ring==0?.49f:ring==1?.508f:ring==2?.425f:.31f)+.095f*(lump-.52f);
            if(turf){
                radius=.433f+.092f*f;
                if(ring==2)h=.67f+.184f*lump;
            }else if(sand && crown){
                h=ring==0?0:ring==1?.16f+.15f*f:ring==2?.53f+.18f*f:.982f;
                radius=(1-.78f*h)*(.5f+.087f*lump);
            }else if(k==K.Earth){
                radius=(.53f-.19f*h)*(.84f+.29f*f);
            }else if(k==K.Chalk){
                radius=(ring==3?.36f:.47f)*(.89f+.22f*lump);
                if(ring==3 && crown)h-=.125f*(1+Cos(a));
            }else if(k==K.Rock||glow){
                if(ring==3 && crown)h-=.21f*(1+Sin(a));
                radius+=.083f*(f-.5f);
            }
            if(!crown&&ring==3){radius=.495f;h=1;}
            if(glow&&crown)h*=.38f;
            return foot+Rad(a)*radius+Y*h;
        }
        for(int j=0;j<count;j++){
            for(int ring=0;ring<3;ring++){
                var c=(turf && ring==2?color:wall)*(.72f+.34f*Noise(j*7+ring));
                var a=Rim(j,ring);var b=Rim(j,ring+1);
                var d=Rim(j+1,ring);var e=Rim(j+1,ring+1);
                m.Facet(a,b,e,c,kind);m.Facet(a,e,d,c*(.86f+.19f*Noise(j)),kind);
            }
            if(crown)m.Facet(foot+Y*(glow?.35f:1),Rim(j+1,3),Rim(j,3),glow?wall:color,kind);
            if((open&32)!=0)m.Facet(foot,Rim(j,0),Rim(j+1,0),wall,kind);
        }
        if(turf && crown){
            for(int j=0;j<9;j++){
                var root=foot+Rad(j*2.4f)*(.043f*j)+Y*.971f;
                for(int i=0;i<6;i++){
                    var dir=Rad(j+i*2.4f);
                    var tip=root+dir*.092f+Y*(.13f+.104f*Noise(j*7+i));
                    var cross=Vector3.Cross(Y,dir)*.034f;
                    m.Facet(root-cross,tip,root+cross,Color.Lerp(Leaf,Lime,Noise(j+i)),5);
                }
            }
        }
        if(hedge){
            for(int j=0;j<16;j++){
                var r=Rad(j*2.4f);
                var center=foot+r*(j<12?.353f:.201f)+Y*(j<12?.16f+.34f*(j%3):.934f);
                var c=Color.Lerp(Leaf,Lime,.52f*Noise(j));
                m.Oval(center,V(.221f,.22f,.232f),c,5,7,4);
                new Surface(m,center+r*.184f,Vector3.Cross(Y,r)*.34f,Y*.36f,r,seed+j*45).Foliage(c,true,5);
            }
        }else if(glow&&crown){
            for(int j=0;j<8;j++){
                var r=Rad(j*2.4f);
                var root=foot+r*(j==0?0:.266f)+Y*.196f;
                var end=root+Y*(j==0?.685f:.24f+.21f*Noise(j))+r*(j==0?0:.119f);
                var c=Color.Lerp(C(0xd48a37),C(0xffcf67),Noise(j));
                m.Tube(root,end,j==0?.201f:.117f,j==0?.149f:.086f,c,6,20,false);
                m.Tube(end,end+(end-root).normalized*.154f,j==0?.149f:.086f,0,c*1.22f,6,20,false);
            }
        }else if(!hedge&&!turf){
            for(int j=0;j<8;j++){
                float size=(sand?.041f:.079f)+Noise(j)*.068f;
                var at=foot+Rad(j*2.4f)*.472f+Y*(size*.39f);
                m.Oval(at,V(size,size*.59f,size*.88f),wall*(.76f+.39f*Noise(37+j)),kind,6,3);
            }
        }
    }
    static void Crystal(Vector3 center,Vector3 n,Vector3 u,Vector3 v,int seed,ForestMesh m){
        for(int j=-1;j<=1;j++){
            var root=center+u*(.19f*j)-n*.064f;
            var end=root+n*(.115f+MixSeed(seed+j)*.066f)+v*(j*.046f);
            var col=Color.Lerp(Gold,White,MixSeed(seed+j*14));
            m.Tube(root,end,.094f,.067f,col,5,20,false);
            m.Tube(end,end+n*.076f,.067f,0,col,5,20,false);
        }
    }
}
