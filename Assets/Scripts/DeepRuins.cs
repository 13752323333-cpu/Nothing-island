using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    void Sanctuary(ForestMesh m,ForestMesh bed){
        var o=altar;
        var marble=Color.Lerp(stone,C(0xcfd9b7),.46f);
        var brass=C(0xb99156);
        void Pillar(Vector3 a,float h,float r,bool broken=false){
            int n=isle==1?4:9;
            m.Tube(a-Y*2,a+Y*.54f,r*1.56f,r*1.48f,marble,n,2);
            m.Tube(a+Y*.49f,a+Y*h,r,r*.8f,marble,n,2);
            m.Tube(a+Y*.79f,a+Y*1.05f,r*1.17f,r*1.17f,brass,n,5,false);
            // Fine bronze flutes, raised collars and dripping waterweed.
            for(int j=0;j<n;j++){
                var d=Rad((j+.5f)*Tau/n)*Cos(Mathf.PI/n);
                m.Tube(a+d*r+Y*1.04f,a+d*(r*.81f)+Y*(h-.36f),.057f*r,.038f*r,brass,4,5,false);
            }
            if(broken)return;
            m.SeaRing(a+Y*1.12f,X,Z,r*1.15f,.044f*r,brass,5,16,4);
            m.SeaRing(a+Y*(h-.51f),X,Z,r*1.12f,.08f*r,brass,5,16,4);
            var b=a+Y*h;
            m.Tube(b-Y*.78f,b-Y*.61f,r*1.13f,r*1.13f,light,n,4,false);
            m.Tube(b-Y*.45f,b+Y*.34f,r,r*1.59f,marble,n,2);
            m.Tube(b+Y*.35f,b+Y*.61f,r*1.59f,r*1.59f,brass,n,5,false);
            for(int k=0;k<4;k++){
                var q=b+Rad(k*1.57f)*r*1.46f;
                m.StemArc(q,q+X*.35f-Y,q-Y*m.Range(1,3),.084f,.026f,green,5,3);
            }
        }
        void Arch(Vector3 a,float r,float h){
            Vector3 P(float u)=>a+X*r*Cos(u)+Y*(h+r*Sin(u));
            Pillar(a+X*r,h,.77f);Pillar(a-X*r,h,.77f);
            for(int j=0;j<17;j++){
                float u=j*Mathf.PI/17;
                m.Tube(P(u),P(u+.19f),1.07f,1.06f,marble*m.Range(.71f,1.14f),7,2);
                m.Tube(P(u)-Z,P(u+.19f)-Z,.073f,.073f,j%3==0?light:brass,5,4,false);
            }
        }
        void Lantern(Vector3 p,float r){
            RegisterLamp(p,r);
            m.Tube(p-Y*r,p-Y*r*.77f,r,r*.9f,brass,8,5,false);
            m.Tube(p+Y*r*.74f,p+Y*r*1.34f,r*1.32f,r*.16f,stone,8,2,false);
            m.Oval(p,new Vector3(.72f,.97f,.72f)*r,light,17,16,10);
            m.SeaRing(p+Y*(r*.61f),X,Z,r*.68f,r*.068f,brass,5,16,5);
            m.SeaRing(p-Y*(r*.61f),X,Z,r*.68f,r*.068f,brass,5,16,5);
            for(int k=0;k<6;k++){
                var q=p+Rad(k*Tau/6)*r*.81f;
                m.StemArc(q-Y*r*.92f,q+Rad(k*Tau/6)*r*.27f,q+Y*r*.78f,r*.062f,r*.046f,brass,5,5);
            }
        }
        // A sunken processional road leads from the spring to the ruins.
        for(int k=0;k<27;k++){
            float z=-46+k*2.35f;
            if(z> -41 && z< -17){
                // The eye follows two strands of light across the clearing.
                for(int side=-1;side<=1;side+=2){
                    float width=isle==TideMoment.Ship?8:4.6f;
                    var bead=Bottom(side*(width+.35f*Sin(z)),z);
                    m.Oval(bead+Y*.35f,Vector3.one*.083f,light,4);
                }
                continue;
            }
            var q=Bottom(0,z);
            for(int j=-1;j<=1;j++){
                if(m.Range(0,1)<.19f)continue;
                m.Box(q+X*j*2.19f+Y*m.Range(-.16f,.03f),new Vector3(2.12f,.32f,2.19f),marble*m.Range(.64f,1.05f),2,false);
            }
            for(int s=-1;s<=1;s+=2){
                var p=q+X*s*3.84f;
                if(k%4==0 && k<12)Pillar(p,m.Range(2,6),.44f,true);
                if(k%3==0){
                    m.Tube(p-Y*.48f,p+Y*.59f,.29f,.2f,marble,7,2,false);
                    ShellLamp(m,p+Y*.59f,.35f);
                }else m.Oval(p+Y*.19f,Vector3.one*.088f,light,4,6,4);
            }
        }
        for(int i=0;i<3;i++){
            float r=9-i*1.07f;
            m.Tube(o+Y*(i*.38f-.5f),o+Y*(i*.38f),r,r,marble,32,2);
            m.SeaRing(o+Y*(i*.38f+.04f),X,Z,r-.25f,.06f,i==2?bud:brass,5,46);
        }
        if(isle==0){
            var q=o+Y*8.38f;
            m.SeaRing(q,X,Y,7.77f,.95f,marble,2,54);
            m.SeaRing(q-Z*.71f,X,Y,7.12f,.097f,light,4,64);
            for(int k=0;k<24;k++){
                var v=X*Cos(k*Tau/24)+Y*Sin(k*Tau/24);
                var b=q+v*7.8f;
                m.Tube(b,b+v*(k%3==0?3:1.53f),.57f,.05f,brass,6,5,false);
                m.Oval(b-Z*.91f,Vector3.one*.2f,light,4);
            }
            for(int s=-1;s<=1;s+=2){
                Pillar(o+X*s*8.94f,10,.81f);Lantern(o+X*s*8.94f+Y*12,1.35f);
            }
        }else if(isle==1){
            Arch(o+Z*2,4.9f,9);
            for(int s=-1;s<=1;s+=2){
                var b=o+X*s*9;
                Pillar(b-Z*2,12,.85f);Pillar(b+Z*3,14,.85f);
                for(int row=0;row<5;row++){
                    var q=b+Y*(1.1f+row*2.01f);
                    m.Box(q,new Vector3(6.32f,.34f,2.2f),marble,2);
                    for(int j=-5;j<=5;j++){
                        var book=q+X*j*.51f+Y*.9f;
                        if(m.Range(0,1)<.25f)continue;
                        m.Box(book,new Vector3(.41f,m.Range(1.12f,1.55f),1.39f),Color.Lerp(stone,brass,m.Range(.1f,.9f)),2,false);
                        m.Box(book-Z*.71f,new Vector3(.32f,.115f,.08f),bud,4,false);
                    }
                }
            }
            var clock=o+Y*11.1f-Z*.1f;
            m.SeaRing(clock,X,Y,3.18f,.22f,brass,5,48);
            for(int j=0;j<12;j++){
                var d=X*Cos(j*Tau/12)+Y*Sin(j*Tau/12);
                m.Tube(clock+d*2.41f,clock+d*3,.097f,.13f,light,6,4,false);
            }
            m.Tube(clock,clock+new Vector3(-1.66f,1.46f,0),.154f,.066f,light,7,4,false);
            m.Tube(clock,clock+new Vector3(1.33f,.68f,0),.154f,.066f,light,7,4,false);
        }else if(isle==2){
            Arch(o,6.7f,7.54f);
            for(int s=-1;s<=1;s+=2){
                Arch(o+X*s*16,5.7f,8.5f);
                for(int k=0;k<6;k++){
                    var q=o+X*s*(21+k*3.54f);
                    m.Box(q+Y*(14-k*.66f),new Vector3(3.6f,1.65f,5.31f),marble,2);
                    if(k%2==0)m.Tube(q-Y*39,q+Y*(14-k*.66f),1.58f,1.12f,marble,9,2);
                }
                for(int j=0;j<29;j++){
                    float f=j/28f;
                    var a=o+X*s*(10-10*f)+Y*(12.7f-5*Sin(f*1.6f))+Z*(Sin(f*10)*1.34f-2);
                    m.Oval(a,Vector3.one*(j%3==0?.32f:.163f),j%3==0?light:bud,4);
                }
            }
        }else if(isle==3){
            for(int j=0;j<3;j++){
                var q=o+Z*(j*7-4);float h=13-j*2.24f;
                for(int s=-1;s<=1;s+=2){
                    var b=q+X*5.43f*s;Pillar(b,h,.73f);
                    m.StemArc(b+Y*h,b+X*2*s+Y*h,b+X*3.6f*s+Y*(h+1.67f),.74f,.097f,brass,8,5,true);
                    for(int k=0;k<4;k++){
                        var u=b-X*s*(1.6f+k*.78f)+Y*(h-.3f);
                        var v=u-Y*m.Range(1,3.6f);
                        m.Tube(u,v,.035f,.035f,brass,4,5,false);
                        Lantern(v,.37f);
                    }
                }
                m.Box(q+Y*h,new Vector3(13,.83f,1.32f),marble,2);
                m.Box(q+Y*(h-1.62f),new Vector3(14,.38f,.63f),bud,2);
            }
        }else if(isle==4){
            for(int s=-1;s<=1;s+=2){
                var q=o+X*8.31f*s;
                float h=s==1?14:10;
                Pillar(q,h,1.85f);
                Lantern(q+Y*(h+2.4f),2.47f);
                for(int k=0;k<6;k++){
                    var b=o+X*s*6.52f+Z*(k*4-14);
                    Pillar(b,3,.55f);Lantern(b+Y*4.41f,.87f);
                }
            }
            m.Box(o+Y*9,new Vector3(16,1.24f,3),marble,2);
            for(int j=-6;j<=6;j++)m.Box(o+Y*10+X*j*1.1f,new Vector3(.63f,1.35f,2.8f),stone,2);
        }else if(isle==6){
            for(int j=0;j<4;j++){
                var entry=o+Z*(j*5-6);
                Arch(entry,4.9f,8.6f-j*.65f);
                for(int s=-1;s<=1;s+=2){
                    var a=entry+X*s*7;
                    Pillar(a,5.7f,.65f,true);
                    Lantern(a+Y*6,.46f);
                    for(int k=0;k<7;k++)Frond(m,a+Rad(k*2.4f)*1.6f,X*s,6+.41f*k,.42f,green,.27f);
                }
            }
        }else{
            var q=o+Y*8.8f;
            for(int j=0;j<4;j++){
                var v=Rad(j*.61f);
                m.SeaRing(q,v,Y,8.52f-j*.97f,j==0?.49f:.18f,j==0?marble:light,j==0?2:4,56);
                for(int k=-1;k<=1;k+=2){
                    var b=q+v*(8.52f-j*.97f)*k;
                    m.Oval(b,Vector3.one*.74f,bud,4,10,8);
                }
            }
            for(int j=0;j<12;j++){
                var b=o+Rad(j*Tau/12+.26f)*11;
                float h=m.Range(6,17);
                m.Tube(b-Y,b+Y*h,1.13f,.69f,stone,5,0);
                m.Tube(b+Y*h,b+Y*(h+2.1f),.69f,.01f,light,5,4);
            }
        }
        Encrust(m,bed);
        // The glowing relics themselves never obstruct a swimmer.
        m.Oval(o+Y*4,Vector3.one*.51f,light,10,16,10);
        m.SeaRing(o+Y*4,X,Y,1.28f,.058f,bud,4);
    }
}
