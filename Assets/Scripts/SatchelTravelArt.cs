using UnityEngine;
using static UnityEngine.Mathf;
using I=IslandItems;

internal sealed partial class SatchelArt {
    void Eye(float x,float y,int c=Ink){
        Oval(c,x,y,3,4);Dot(White,x-1,y-1.6f,1.15f);
    }
    void Animal(int k,bool friend){
        if(k==5){
            Shape(Blue,42,35,50,29,49,18,57,24,60,19,56,37,43,45);
            Oval(Blue,27,37,22,16,-6);Oval(White,26,43,19,10,-8);Oval(Sky,21,30,13,7,-14);
            Oval(Blue,34,44,6,10,-44);Eye(17,36);
            Leaf(28,18,16,10,4,Sky);Leaf(28,18,39,7,4,Sky);Dot(White,27,8,2);
        }else if(k==6){
            for(int i=-2;i<3;i++){
                float x=32+i*7;
                Trail(i%2==0?Sky:Pink,2.7f,x,30,x+3,39,x-2,45,x+1,53-Abs(i)*3);
                Dot(Sun,x+1,53-Abs(i)*3,1.8f);
            }
            Oval(Indigo,32,27,21,16);Oval(Sky,32,25,20,16);Oval(Blue,32,28,15,13);
            Oval(White,24,16,7,3,-24);Eye(25,30);Eye(40,30);Dot(Pink,18,33,2);Dot(Pink,46,33,2);
        }else if(k>=3){
            int c=k==3?Sky:0xbe92be;
            if(k==4)Shape(Shade(c),10,11,32,20,54,11,49,37,15,37);
            else{Leaf(24,21,23,6,4);Leaf(25,20,11,12,5,Sky);}
            Oval(Shade(c),32,34,22,21);Oval(c,32,31,20,20);
            Oval(White,32,41,13,12);
            for(int j=-1;j<=1;j+=2){
                int x=32+j*9;
                Dot(k==4?Sun:White,x,29,k==4?10:8);
                if(k==4)Dot(Umber,x,29,7);
                Eye(x,29);Oval(k==3?Blue:Indigo,32+j*18,42,6,11,-j*26);
            }
            Gem(Gold,32,35,5,5);Gem(Gold,32,47,3,3);
        }else{
            int c=k==0?0xffeed6:k==1?0xc08043:0xf6773c;
            for(int sign=-1;sign<2;sign+=2){
                int u=32+sign*12;
                if(k==0){
                    Oval(c,u,19,7,15,sign*12);Oval(Pink,u,17,3.5f,10,sign*12);
                }else if(k==1){
                    Oval(c,u+sign*8,24,10,5,-sign*24);Oval(Pink,u+sign*8,24,6,2,-sign*24);
                    Trail(Oak,3.7f,u,20,u+sign*4,11,u+sign*2,5);Line(Gold,2.6f,u+sign*3,13,u+sign*11,8);
                }else{
                    Shape(c,u-sign*9,22,u+sign*10,8,u+sign*8,33);Shape(Umber,u,21,u+sign*8,13,u+sign*6,27);
                }
            }
            Oval(Shade(c),32,36,21,18);Oval(c,32,35,21,18);
            if(k==2)Shape(White,9,34,20,38,32,45,43,38,55,34,52,45,32,55,12,45);
            if(k==1)for(int i=0;i<3;i++)Dot(White,26+i*6,24-i%2*3,1.6f);
            if(k==0){Oval(Pink,17,42,4,2);Oval(Pink,47,42,4,2);}
            Eye(23,35);Eye(41,35);Oval(White,32,43,k==1?10:8,7);
            Shape(k==0?Russet:Ink,28,41,36,41,32,45);
            Trail(Umber,1,29,46,32,45,35,46);
        }
        if(friend){
            Trail(Teal,5,19,49,32,55,45,49);
            Trail(Jade,1.6f,19,48,32,53,45,48);
            Gem(Gold,32,54,5,6);Dot(White,31,53,1.5f);Gleam(52,12,6);
        }
    }
    void Furniture(int id){
        switch(id){
            case 0:
                Box(Oak,9,28,46,24);Box(Teal,13,32,38,15);Box(Gold,6,26,52,6);Box(Gold,29,31,6,8);
                Trail(Jade,5,32,7,32,24);Shape(Pale,21,16,32,27,43,16);break;
            case 1:
                for(int i=0;i<3;i++){Line(Jade,2,20+i*11,40,15+i*15,22-i%2*10);Blossom(15+i*15,22-i%2*10,10,i==0?White:i==1?Pink:Sun);}
                Leaf(24,42,6,30,7);Leaf(33,43,56,31,7);
                Shape(Oak,12,38,53,38,48,55,17,55);Box(Gold,10,35,45,6);
                for(int i=0;i<4;i++)Line(Umber,1.6f,19+i*8,42,20+i*8,53);break;
            case 2:
                Trail(Gold,2,10,18,32,6,54,18);Box(Umber,8,17,48,6);Box(Gold,8,16,48,2);
                for(int j=0;j<5;j++){
                    float x=14+9*j,h=15+(j*13)%14;
                    Line(Sun,1.2f,x,20,x,36);
                    Line(j%2==0?Pine:Oak,5.6f,x,27,x,26+h);
                    Line(j%2==0?Pale:Gold,1.6f,x-1,26,x-1,25+h);Dot(Sun,x,29+h);
                }break;
            case 3:
                Oval(Oak,32,26,15,19);Oval(Gold,32,26,11,15);
                for(int i=0;i<3;i++)Line(Umber,2,26+i*6,14,26+i*6,35);
                Box(Umber,15,35,34,9);Box(Jade,17,34,30,6);
                for(int x=17;x<=47;x+=30)Line(Oak,4,x,26,x,55);
                break;
            case 4:Tree(32,57,1,2);Letter(35,31,15);break;
            case 5:Line(Oak,2,32,5,32,17);Lantern(32,27,17);Leaf(31,11,15,6,5);break;
            case 6:
                Oval(Oak,32,39,26,16);Oval(Umber,32,35,23,13);
                Oval(White,25,22,4,12,-15);Oval(White,39,22,4,12,15);Oval(White,32,33,13,10);
                Dot(Ink,26,32,1.7f);Dot(Ink,38,32,1.7f);Dot(Pink,32,34);
                Trail(Gold,5,9,39,21,46,39,48,54,39);Leaf(48,41,57,25,5);Blossom(48,42,7,Pink);break;
            case 7:Fixture(Piece.Desk);Gem(Sun,18,20,4,6);break;
            case 8:
                Trail(Oak,4,7,10,30,13,56,8);Line(Gold,2.5f,17,12,17,42);Line(Gold,2.5f,47,10,47,42);
                Leaf(8,39,53,48,12,Jade);Leaf(14,9,30,5,5);Blossom(47,11,6,White);break;
            case 9:
                Trail(Oak,4,18,55,32,26,46,55);Line(Gold,2,32,26,32,53);Line(Umber,10,12,35,47,17);
                Line(Gold,14,24,28,47,17);Oval(Teal,50,16,7,12,-25);Oval(Sky,51,16,5,9,-25);
                Gleam(16,15,8);break;
            case 10:
                Line(Oak,4,33,18,33,55);Shape(Indigo,6,32,15,18,32,10,49,18,58,32,43,29,32,34,21,29);
                Shape(0xaa91ce,6,32,15,18,32,10,21,29,14,28);Shape(Blue,32,10,49,18,58,32,43,29);
                Trail(Gold,2,6,32,17,28,32,34,45,28,58,32);Gleam(33,20,9);break;
            case 11:
                Box(Oak,7,11,50,41);Box(Sun,10,14,44,35);Box(Blue,13,17,38,27);Dot(Sun,24,25,5);
                Shape(Pine,13,40,29,29,33,32,42,22,51,35,51,44,13,44);Shape(Jade,13,35,34,40,51,32,51,44,13,44);
                Blossom(50,46,8,Pink);break;
        }
    }
    void Letter(float x,float y,float w){
        Box(Oak,x-w,y-w*.65f,2*w,w*1.4f);Box(White,x-w,y-w*.65f,2*w,w*1.23f);
        Trail(Gold,1.7f,x-w,y-w*.55f,x,y+w*.18f,x+w,y-w*.55f);Dot(Russet,x,y+w*.11f,w*.22f);
    }
    void Dress(int id){
        int c=DewLedger.Hues[id];
        switch(id/3){
            case 0:
                for(int i=0;i<13;i++){
                    float a=i*PI*2/13;
                    float x=32+Cos(a)*20,y=31+Sin(a)*18;
                    Dot(Shade(c),x,y,5.1f);Dot(c,x,y-1,4.1f);Dot(White,x-1,y-2,1.8f);
                }
                if(id==1)Blossom(44,46,11,Pink);
                else {Gem(Gold,34,48,8,12);Gem(c,34,48,5,8);Gleam(33,46,4);}
                break;
            case 1:
                if(id==4){
                    Box(Oak,13,20,38,11);Box(Gold,13,20,38,7);
                    for(int i=0;i<6;i++)Line(Gold,3,15+i*6,29,18+i*6,49-i%2*3);
                    Leaf(22,20,45,9,7,Sun);Blossom(20,22,8,c);
                }else if(id==3){
                    Trail(Gold,4,10,29,18,41,32,45,46,41,54,29);
                    for(int i=0;i<5;i++){
                        int x=12+i*10,y=23+Abs(i-2)*5;
                        Leaf(x,y,x-6,9+Abs(i-2)*4,4);Blossom(x,y,8,c);
                    }
                    Gem(Sky,32,45,4,7);
                }else{
                    Line(Gold,3,9,53,41,11);Line(Sun,3,24,55,53,18);
                    Leaf(43,26,23,10,7);Blossom(43,20,12,c);Blossom(28,30,9,White);Gem(c,48,42,4,9);
                }break;
            case 2:
                Shape(Shade(c),22,10,42,10,51,19,58,50,42,55,32,45,20,54,6,50,13,19);
                Shape(c,22,12,32,24,20,51,8,48,15,20);Shape(c,42,12,32,24,43,51,56,48,49,20);
                Trail(Gold,2,8,48,18,51,32,24,44,51,56,48);
                Trail(Light(c),4,21,11,32,22,43,11);Gem(Sun,32,23,5,7);
                if(id==6)Leaf(17,42,19,28,5,Pale);
                if(id==7)Blossom(46,41,7,Pink);
                if(id==8)Gleam(17,39,8);break;
            default:Wing(c);break;
        }
    }
    void Wing(int c){
        for(int s=-1;s<=1;s+=2){
            Shape(Shade(c),32,28,32+12*s,15,32+27*s,8,32+25*s,26,32+12*s,37,32,39);
            Leaf(32,36,32+26*s,9,9,c);
            Leaf(32,35,32+18*s,55,8,c);
            Trail(Sun,1.2f,32,35,32+16*s,25,32+25*s,10);
            Dot(White,32+16*s,24,2.4f);Dot(Light(c),32+10*s,44,2);
        }
        Gem(Gold,32,34,4,10);
    }
    void Bloom(int id){
        if(id<4){
            int c=DewLedger.Petal[id];
            Trail(Pine,3.2f,19,54,31,32,38,12);
            Leaf(25,45,8,27,8);Leaf(29,39,55,32,7,Pale);
            if(id==0){Blossom(39,19,16,c);Blossom(21,28,8,Pink);}
            if(id==1){Leaf(31,31,21,8,8,c);Leaf(33,28,52,12,7,c);Gleam(39,10,6);}
            if(id==2){
                for(int j=0;j<4;j++)Gem(c,34+(j%2==0?7:-6),12+j*6,5,7);
                Gleam(46,10,6);
            }
            if(id==3){Leaf(28,39,12,12,9,Teal);Leaf(28,39,33,5,10,c);Leaf(28,39,55,16,9,c);Dot(White,35,28,2);}
            Trail(Gold,2.4f,15,41,27,50,31,46);Line(Scarlet,2.5f,20,48,14,56);return;
        }
        if(id==4){
            Oval(Pink,33,22,21,16);Oval(White,33,22,17,12);Blossom(32,20,9,Pink);
            Oval(Umber,31,43,24,13);Oval(Gold,31,40,24,11);Oval(Russet,31,39,20,9);Oval(Scarlet,30,37,18,7);
        }else if(id==5){Wing(Gold);Gleam(13,10,6);Gleam(48,20,6);}
        else if(id==6){
            for(int x=19;x<46;x+=25){
                Trail(Gold,2,x,19,x-4,10,x+1,6,x+5,10,x,28);
                Gem(Sun,x,30,10,14);Gem(Teal,x,30,7,10);Gem(Sky,x,48,5,9);
                Gleam(x-3,29,5);
            }
        }else{Letter(32,35,23);Leaf(34,19,16,8,6);Blossom(39,17,10,Pink);Blossom(24,18,7,White);}
    }
    void Tool(int id){
        switch(id){
            case I.Bell:
                Trail(Gold,3,25,14,27,7,33,5,38,8,39,15);
                Oval(Umber,32,33,21,19);Oval(Gold,32,30,20,19);Oval(Sun,26,26,10,12,-22);
                Shape(Gold,19,20,11,35,7,40,57,40,52,35,45,20);Oval(Umber,32,40,25,7);
                Dot(Gold,32,43,5);Dot(White,31,41,2);Gem(Teal,32,28,7,9);Dot(Pale,32,27,3);
                Trail(Scarlet,3,33,12,46,9,55,13);Trail(Russet,3,32,12,49,16,54,25);break;
            case I.Compass:
                Dot(Umber,32,33,25);Dot(Gold,32,31,25);Dot(Teal,32,31,22);Dot(Pine,32,31,15);
                for(int j=0;j<8;j++)Dot(Sun,32+19*Sin(j*PI/4),31+19*Cos(j*PI/4),j%2==0?2:1);
                Shape(Russet,14,49,25,24,50,13,39,38);Shape(White,14,49,25,24,39,38);Shape(Scarlet,25,24,50,13,39,38);
                Dot(Gold,32,31,4);Dot(White,31,30,2);break;
            case I.Chart:case I.Florist:case I.Ink:case I.Trails:
                int c=id==I.Chart?Blue:id==I.Trails?0xb45256:id==I.Florist?Pine:Indigo;
                Box(Umber,11,11,43,45);Box(White,14,10,39,43);Box(c,10,7,43,43);Box(Shade(c),10,7,8,43);
                for(int i=0;i<5;i++)Box(Sun,9,11+8*i,9,2);
                Trail(Gold,1,21,10,50,10,50,47,21,47,21,10);
                if(id==I.Florist){Leaf(28,41,46,30,5);Blossom(34,22,10,Pink);}
                else if(id==I.Chart){Shape(Jade,23,39,30,25,35,31,41,21,48,39);Dot(Sun,29,18,4);Trail(White,1,27,41,42,41);}
                else if(id==I.Ink){Gem(0x9387d6,35,29,11,15);Gem(White,35,29,5,9);Dot(Ink,35,29,3);}
                else{Letter(35,30,12);Blossom(42,35,6,Pink);}
                break;
            case I.Camera:
                Box(Oak,9,21,48,30);Box(Gold,7,17,50,8);Box(Umber,19,11,15,9);Box(Teal,8,25,48,22);
                Dot(Gold,32,35,15);Dot(Indigo,32,35,12);Dot(Blue,32,35,9);Dot(Sky,29,32,6);Dot(White,26,30,2.7f);Gleam(49,14,8);break;
            case I.Memories:
                Leaf(31,52,7,26,10);Leaf(33,52,57,26,10,Pale);
                Gem(Gold,32,30,13,23);Gem(Sun,32,29,9,18);Gleam(32,26,9);Gleam(12,17,6);Gleam(54,13,4);break;
            case I.Erase:
                Line(Umber,7,17,53,43,14);Line(Gold,3,15,52,42,13);
                Shape(Blue,12,14,27,12,40,16,52,25,56,40,43,29,28,21);
                Trail(White,2,12,14,27,12,40,16,52,25,56,40);Gleam(47,12,6);break;
            case I.Paint:
                Line(Oak,8,13,52,39,24);Line(Gold,2,11,51,38,23);
                Shape(Jade,23,28,44,7,57,19,37,42);Shape(Sun,21,30,29,22,43,35,35,44);
                Trail(Pine,2,34,21,44,11,48,18,53,15);Gem(Sky,49,42,5,9);break;
            case I.Tend:
                Oval(Gold,40,22,14,14);Oval(Teal,40,22,10,10);
                Shape(Jade,22,23,52,23,54,49,25,49,11,25,15,20,25,33);Box(Pine,24,28,29,21);
                Line(Gold,5,8,25,19,18);Gem(Sky,10,35,4,7);Blossom(39,38,9,White);break;
            case I.Follow:
                for(int j=0;j<4;j++)Oval(j%2==0?Gold:Sun,11+j*14,16+Abs(1.5f-j)*8,5.8f,7.4f,(j-1.5f)*16);
                Oval(Gold,32,40,16,14);Oval(Gold,23,46,10,8);Oval(Gold,41,46,10,8);Gem(Teal,32,41,6,8);break;
            case I.Breed:
                Dot(Pink,22,27,14);Dot(Scarlet,42,27,14);Shape(Scarlet,9,32,30,24,54,34,32,56);
                Leaf(32,46,19,27,6,White);Leaf(32,46,45,27,6,Pale);Gleam(48,11,7);break;
            case I.Port:
                Oval(Sky,32,47,27,7);Shape(Umber,9,39,50,35,42,49,24,56);Oval(Jade,29,38,23,8);
                Tree(21,39,.6f,0);Box(White,32,23,18,15);Roof(Teal,41,23,14);Box(Oak,38,30,6,8);break;
            case Bag:
                Trail(Oak,4,20,17,24,7,39,7,44,17);Box(Umber,11,18,42,36);Box(Oak,14,13,36,40);
                Box(Teal,16,32,32,19);Box(Jade,16,33,32,4);
                Shape(Gold,9,16,14,11,50,11,55,16,47,27,32,32,17,27);Gem(Teal,32,28,7,9);Gem(Sun,32,28,4,5);break;
            case Dew:
                Shape(Sky,32,5,49,31,49,44,32,53,15,44,15,31);Dot(Sky,32,38,18);Oval(White,25,32,4,8,23);Gleam(42,38,7);break;
            case Food:Plant(Piece.Wheat);break;
            case Lock:
                Dot(Gold,32,24,16);Dot(Teal,32,24,10);Box(Oak,11,24,42,30);Box(Sun,11,24,42,24);
                Dot(Umber,32,34,5);Box(Umber,30,35,4,10);break;
            case Star:Gleam(32,32,28);break;
        }
    }
}
