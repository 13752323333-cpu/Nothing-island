using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class SatchelArt {
    void Block(int id){
        int c=ParcelLand.Colors[id];
        var kind=(Piece)id;
        // Loose building supplies, matching the colours of the installed work.
        void Brick(float x,float y,float width,float depth,float height,int tone){
            Shape(Shade(tone),x,y,x+depth,y-depth*.5f,x+width+depth,y-depth*.5f+width*.36f,
                x+width+depth,y-depth*.5f+width*.36f+height,x+width,y+width*.36f+height,x,y+height);
            Shape(tone,x,y,x+width,y+width*.36f,x+width,y+width*.36f+height,x,y+height);
            Shape(Light(tone),x,y,x+depth,y-depth*.5f,x+width+depth,y-depth*.5f+width*.36f,x+width,y+width*.36f);
            Line(White,.95f,x+1,y,x+width,y+width*.36f);
        }
        switch(kind){
            case Piece.Cedar:case Piece.Birch:case Piece.Walnut:
                for(int j=0;j<3;j++){
                    float x=j==1?5:9,y=39-j*11;
                    Brick(x,y,14,36,8,c);
                    for(int s=0;s<3;s++)Line(Shade(c),.95f,x+3+s*3,y+s,x+34+s*3,y-15+s);
                    Oval(Shade(c),x+7,y+6,4,2.5f,16);
                    Oval(Light(c),x+7,y+6,2.6f,1.4f,16);
                }
                break;
            case Piece.GreenTile:case Piece.RoseTile:
                for(int j=0;j<3;j++){
                    int x=6+j*13,y=33+j*5;
                    Shape(Shade(c),x,y,x+14,y-23,x+21,y-26,x+26,y-21,x+13,y+4,x,y+4);
                    for(int s=0;s<4;s++)Line(s<2?Light(c):c,3.7f,x+2+3*s,y-4+Abs(s-1)*2,x+15+3*s,y-25+Abs(s-1)*2);
                    Trail(Shade(c),4,x,y+2,x+3,y-2,x+7,y-3,x+11,y-1,x+13,y+3);
                    Trail(Light(c),1.4f,x,y,x+3,y-4,x+7,y-5,x+11,y-3,x+13,y+1);
                }
                break;
            case Piece.RedBrick:case Piece.BlueBrick:case Piece.Paving:
                Brick(8,35,29,19,9,c);
                Brick(10,24,29,19,9,Mix(c,White,1,8));
                if(kind==Piece.Paving)Trail(Shade(c),1,18,22,27,23,29,27,41,28);
                else{
                    Brick(6,15,29,19,9,c);
                    for(int j=0;j<3;j++)Oval(Shade(c),22+j*7,14+j*2.6f,3.7f,1.8f,-20);
                }
                break;
            case Piece.Whitewash:
                Oval(Shade(c),29,45,16,7);
                Shape(c,10,22,48,22,44,46,14,46);
                Oval(Oak,29,23,19,8);Oval(White,29,22,17,6);
                Line(Umber,5,32,34,51,10);Line(Gold,2,31,32,49,10);
                Shape(Light(c),17,42,32,25,42,36);Line(Shade(c),1.5f,17,42,41,36);
                Dot(White,21,28,3);Line(White,3,21,28,21,36);
                break;
            case Piece.Hedge:
                for(int j=0;j<5;j++){
                    int x=14+j*9,y=15+Abs(j-2)*6;
                    Line(Umber,3,32,55,x,y);
                    for(int i=2;i>=0;i--){
                        Leaf(x,y+i*9,x-9,y+i*9-9,5,Shade(c));
                        Leaf(x,y+i*9,x+8,y+i*9-11,6,i==0?Light(c):c);
                    }
                }
                Blossom(38,29,5,White);break;
            case Piece.Glow:
                Gem(Oak,19,38,10,16);Gem(Gold,33,30,13,25);
                Gem(Sun,46,39,11,15);Gleam(29,19,7);Gleam(51,13,5);break;
            case Piece.Rock:case Piece.Chalk:
                Shape(Shade(c),5,41,14,23,34,10,50,19,57,39,40,52,18,51);
                Shape(c,5,41,14,23,32,29,40,52,18,51);
                Shape(Light(c),14,23,34,10,50,19,32,29);
                Trail(c,1.6f,43,23,40,31,47,34,45,43);
                Shape(Light(c),36,48,44,38,55,39,60,47,51,52,40,52);
                Shape(c,36,48,50,44,55,39,60,47,51,52,40,52);break;
            default:
                int earth=kind==Piece.Grass?Umber:c;
                Oval(Shade(earth),32,43,26,10);
                Shape(earth,6,42,18,30,30,18,42,26,57,42,36,48,19,47);
                Shape(Light(earth),6,42,18,30,30,18,42,26,30,28,25,37);
                for(int j=0;j<10;j++)Dot(j%2==0?Shade(earth):Light(earth),15+j*4,36+j*7%11,1+j%3*.45f);
                if(kind==Piece.Grass){
                    Oval(c,30,29,20,8);
                    for(int j=0;j<5;j++)Leaf(16+j*7,31,12+j*9,12+Abs(j-2)*4,4,j%2==0?c:Light(c));
                    Blossom(40,18,5,White);
                }
                break;
        }
    }
    void Roof(int c,float x,float y,float w){
        Shape(Umber,x-w,y-3,x-w+2,y+3,x,y+7,x+w-2,y+3,x+w,y-3);
        Shape(Shade(c),x-w,y-4,x-w*.67f,y-3,x,y-w*.63f,x+w*.67f,y-3,x+w,y-4,x+w-3,y+1,x,y+5,x-w+3,y+1);
        Shape(c,x-w,y-4,x-w*.65f,y-5,x,y-w*.64f,x+w*.68f,y-5,x+w,y-4,x,y+1);
        for(int i=-2;i<=2;i++)Line(Light(c),1,x+i*w*.08f,y-w*.39f,x+i*w*.32f,y-Abs(i)*1.4f);
        Trail(Gold,1.4f,x-w,y-5,x-w*.65f,y-5,x,y-w*.64f,x+w*.65f,y-5,x+w,y-5);
        Dot(Sun,x,y-w*.64f,2);
    }
    void Lantern(float x,float y,float r){
        Line(Gold,1.6f,x,y-r*1.3f,x,y+r*1.5f);
        Box(Russet,x-r*.45f,y-r*1.05f,.9f*r,r*2.1f);
        Oval(Scarlet,x,y,r,r*.92f);
        Oval(Gold,x,y,r*.68f,r*.89f);
        Oval(Sun,x,y,r*.41f,r*.87f);
        Gem(White,x,y,r*.28f,r*.46f);
        Dot(Scarlet,x,y+r*1.34f,r*.22f);
        Line(Russet,2,x,y+1.44f*r,x,y+1.8f*r);
    }
    void Rail(float x,float y,float w,float h,int count){
        Line(Umber,4,x,y+h*.7f,x+w,y+h*.7f);Line(Oak,4,x,y+h*.34f,x+w,y+h*.34f);
        for(int i=0;i<count;i++){
            float p=x+w*i/(count-1);
            Line(Umber,5,p,y+2,p,y+h);
            Line(Gold,2,p-1,y+2,p-1,y+h*.92f);
            Dot(Light(Oak),p,y+1,3);
        }
    }
    void Fixture(Piece type){
        switch(type){
            case Piece.Stairs:
                for(int i=0;i<3;i++){
                    float x=11+i*9,y=40-i*10;
                    Shape(Umber,x-5,y,x+20,y+10,x+32,y+3,x+32,y+11,x+20,y+18,x-5,y+8);
                    Shape(Oak,x-5,y,x+20,y+10,x+20,y+18,x-5,y+8);
                    Shape(Light(Oak),x-5,y,x+20,y+10,x+32,y+3,x+8,y-7);
                    Line(Gold,1,x-4,y,x+20,y+10);
                }break;
            case Piece.Roof:Roof(Teal,32,43,27);Gem(Gold,32,48,4,6);break;
            case Piece.Window:
                Box(Umber,11,10,42,44);Box(Sky,15,14,34,35);Box(Blue,16,16,31,19);
                for(int x=18;x<=48;x+=14){Box(Oak,x-1,13,3,37);Box(Gold,x-1,14,1,36);}
                for(int y=16;y<=46;y+=14)Box(Oak,15,y,34,3);
                Trail(Sun,2,24,31,32,21,40,31,32,41,24,31);Gem(White,32,31,3,4);
                Box(Oak,7,51,50,4);break;
            case Piece.Fence:Rail(10,17,44,34,4);Leaf(27,52,15,39,5);Leaf(28,51,37,34,5);break;
            case Piece.Gate:
                Box(Umber,11,16,42,38);
                for(int i=0;i<6;i++)Box(i<3?0xb95135:0x994332,14+6*i,19,5.1f,33);
                Roof(Teal,32,19,27);Box(Oak,8,52,48,3);
                for(int x=26;x<=39;x+=12){Dot(Umber,x,37,4);Dot(Gold,x,36,3);Dot(Umber,x,37,1.4f);}
                break;
            case Piece.Lantern:
                Box(Umber,12,14,6,42);Box(Gold,13,14,2,40);Box(Oak,8,12,44,5);Line(Gold,1.6f,9,12,51,12);
                Line(Oak,4,16,27,27,16);Lantern(40,32,12);break;
            default:
                bool desk=type==Piece.Desk;
                for(int i=0;i<4;i++){int x=i%2==0?14:46,y=i<2?30:37;Line(Umber,5,x,y,x,y+16);Line(Gold,1.4f,x-1,y,x-1,y+14);}
                if(!desk){Box(Umber,11,15,4,25);Box(Umber,48,15,4,25);Box(Oak,10,16,42,9);Box(Gold,10,16,42,2);}
                Shape(Umber,7,32,57,32,54,40,10,40);
                Shape(Light(Oak),7,33,16,24,48,24,57,33);Box(Oak,8,33,48,4);
                if(desk){Box(Teal,19,26,20,5);Box(White,20,25,19,4);Line(Ink,2,34,28,47,12);Dot(Gold,47,12,2);}
                else Box(Sun,12,30,40,1.5f);
                break;
        }
    }
    void Tree(float x,float y,float s,int kind){
        Line(Umber,6*s,x,y,x,y-23*s);Line(Oak,2*s,x-1*s,y,x-1*s,y-20*s);
        if(kind==0){
            for(int j=0;j<3;j++){
                float r=(23-4*j)*s,cy=y-s*(12+10*j);
                Shape(j==0?Teal:Pine,x,cy-22*s,x+r,cy-1,x+r*.45f,cy,x+r*.62f,cy+4*s,
                    x,cy+2*s,x-r*.71f,cy+5*s,x-r*.55f,cy,x-r,cy+1);
                Shape(j==2?Pale:Jade,x,cy-22*s,x-r,cy+1,x-r*.42f,cy-3*s,x,cy-13*s);
            }
        }else{
            Line(Umber,s*4,x,y-6*s,x+11*s,y-23*s);
            Line(Oak,s*4,x,y-9*s,x-12*s,y-25*s);
            int color=kind==1?0xd67483:0x7ebb6d;
            for(int j=0;j<3;j++){
                float u=x+(j-1)*12*s,v=y-(j==1?39:27)*s;
                Dot(Shade(color),u,v,12*s);
                Dot(color,u-1*s,v-3*s,11*s);
                Oval(Light(color),u-4*s,v-9*s,6*s,3*s,-28);
            }
            for(int j=0;j<4;j++){
                float u=x+(j*8-13)*s,v=y-(25+j*13%16)*s;
                if(kind==1)Blossom(u,v,5*s,White);
                else{Dot(Sun,u,v+3*s,4*s);Dot(Gold,u,v,2.7f*s);}
            }
        }
    }
    void Plant(Piece kind){
        if(kind==Piece.Bed || kind==Piece.Water){
            bool water=kind==Piece.Water;
            Shape(Umber,7,28,32,16,57,28,57,40,32,53,7,40);
            Shape(water?Sky:Oak,7,27,32,15,57,27,32,41);
            for(int j=0;j<4;j++){
                int u=j*6;
                Line(water?Blue:Umber,3,12+u,29+u*.5f,33+u,18+u*.5f);
                Line(water?White:Gold,1,12+u,28+u*.5f,33+u,17+u*.5f);
            }
            if(water){Gem(Sky,30,12,5,9);Dot(White,29,10);Gleam(48,30,6);}
            else{Leaf(27,27,14,12,6);Leaf(27,27,32,9,6,Pale);}
            return;
        }
        if(kind>=Piece.Pine){Tree(32,57,1,(int)kind-33);return;}
        if(kind==Piece.Wheat){
            for(int j=0;j<3;j++){
                int x=j*13+19,y=j==1?9:19;
                Line(Oak,2,30,55,x,y);
                for(int k=0;k<4;k++)Oval(k%2==0?Sun:Gold,x+(k%2==0?-3:3),y+6+k*4,3.6f,7,k%2==0?-32:32);
                Gem(Gold,x,y,3,5);
            }
            Leaf(30,54,12,34,6);Leaf(31,54,50,39,5);return;
        }
        if(kind==Piece.Carrot){
            Leaf(41,22,36,4,7);Leaf(42,21,53,5,6,Pale);Leaf(42,22,59,15,6);
            Shape(Scarlet,10,55,26,20,36,15,47,21,48,33);
            Shape(0xf79a36,10,55,26,20,36,15,45,22,41,30);
            Line(Sun,2,17,42,29,22);Line(Oak,2,29,27,37,34);Line(Oak,2,22,34,28,40);return;
        }
        if(kind==Piece.Pumpkin){
            Trail(Teal,4,29,30,33,13,43,9);Leaf(34,14,13,10,7);
            for(int i=-2;i<=2;i++)Oval(i%2==0?Oak:Scarlet,32+i*7,36,11,19-Abs(i)*2);
            Oval(0xffab37,32,36,9,19);Oval(Sun,29,30,2.2f,8,9);return;
        }
        if(kind==Piece.Berry){
            Leaf(33,22,10,9,9);Leaf(35,22,51,7,8,Pale);
            for(int j=0;j<3;j++){
                int x=j==0?20:j==1?44:32,y=j==2?42:29;
                Dot(Russet,x,y,12);Dot(Scarlet,x-1,y-2,10);Dot(Pink,x-4,y-6,3);Gem(Sun,x,y-9,4,3);
            }return;
        }
        Line(Jade,3,31,54,31,22);Leaf(31,53,10,30,8);Leaf(31,52,55,29,8,Pale);
        if(kind==Piece.Daisy){
            Blossom(31,22,17,White);Dot(Gold,31,22,6);
        }else{
            Oval(Russet,32,21,12,14);Shape(Pink,17,7,31,18,36,7,42,21,35,34,23,31);
            Shape(Scarlet,21,30,34,20,48,8,45,26,36,34,28,34);
        }
    }
    void Plan(int id){
        if(id==2){
            Trail(Umber,7,6,48,16,33,25,27,40,27,49,33,58,48);
            Trail(Gold,3,6,44,16,30,25,24,40,24,49,30,58,44);
            Trail(Oak,2,9,27,21,16,43,16,55,27);
            for(int j=0;j<4;j++){int x=10+j*15,y=j==1||j==2?16:27;Line(Oak,3,x,y,x,y+12);Dot(Sun,x,y,2);}
            Trail(Sky,2,15,50,21,48,31,50,39,47,47,49);Line(Sky,2,24,55,39,55);
        }else if(id>=3 && id<=5){
            Shape(Teal,5,38,33,24,59,38,32,55);
            Shape(id==4?Oak:Jade,5,35,33,21,59,35,32,51);
            if(id==5){Tree(20,38,.56f,1);Tree(42,40,.61f,2);}
            else{
                for(int j=0;j<3;j++){
                    int x=16+j*15;
                    if(id==3){Oval(White,x,30,7,9);Oval(White,x-3,20,2,7,-15);Oval(White,x+3,20,2,7,15);Dot(Ink,x+3,28,1);}
                    else {Leaf(x,34,x-7,19,6);Leaf(x,34,x+7,18,6,Pale);Dot(Scarlet,x,35,5);}
                }
                Rail(10,36,44,16,5);
            }
        }else{
            if(id==0){Box(White,14,24,36,25);Box(Oak,28,33,10,18);Box(Blue,17,32,7,9);}
            Box(Umber,11,49,42,5);Box(Gold,9,48,46,2);
            for(int i=0;i<2;i++){Box(Oak,14+i*31,20,5,29);Box(Gold,15+i*31,21,1,28);}
            if(id==6){
                Roof(Russet,32,39,25);Roof(Teal,32,27,23);Roof(Russet,32,16,17);
            }else if(id==7){
                for(int i=0;i<5;i++)Box(Oak,12+i*9,11,4,14);
                Box(Gold,7,16,50,4);Box(Umber,9,23,46,3);
                for(int i=0;i<4;i++){Leaf(16+i*11,20,21+i*11,10,5);Blossom(15+i*11,23+4*(i%2),6,Pink);}
                Leaf(47,29,36,40,5);
            }else{
                Roof(id==0?Teal:Russet,32,24,27);
                if(id==1){Lantern(32,33,6);Box(Russet,17,42,31,3);}
                else Leaf(17,52,8,36,5);
            }
        }
        Gem(Sun,51,49,9,11);Gem(Teal,51,49,5,7);Dot(White,51,48,1.6f);
    }
}
