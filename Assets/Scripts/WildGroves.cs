using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class WaysideCraft {
    const int Opening=19,Hand=20,Bamboo=21,Crystal=22,Nacre=23;
    void SunDial(){
        Stone(-Y*.234f,V(1.27f,.583f,1.17f),Slate);
        m.Tube(Y*.052f,Y*1.16f,.531f,.341f,Oak,12,Board,fine);
        var d=Y*1.207f;
        m.Tube(d-Y*.162f,d,.854f,.961f,Salt,18,Rock,fine);
        m.Tube(d,d+Y*.048f,.872f,.872f,Night,18,Metal,false);
        Ring(d+Y*.041f,X,Z,.87f,.037f,Gold);
        var post=d+Y*.08f;
        Timber(post,post+Y*.457f,.046f,Gold,false,1,Metal);
        Orb(post+Y*.481f,.094f,Flame);
        Timber(post,post+X*.672f,.027f,Cream,false,1,Hand);
        Orb(post+X*.67f,.063f,Gold,Hand);
        for(int i=0;i<12;i++){
            var r=Rad(i*PI/6);
            var q=post+r*.764f;
            Timber(q,q-r*(i%3==0?.193f:.081f),.038f,i%3==0?Flame:Cream,false,1,Metal);
        }
        if(fine){
            Ring(post-Y*.019f,X,Z,.501f,.019f,Gold);
            for(int i=0;i<3;i++){
                var q=post+Y*(.043f+i*.033f);
                var axis=Quaternion.Euler(0,design*41+i*67,0)*X;
                Ring(q,axis,Y,.287f+i*.094f,.016f,Old);
            }
            var a=post-Y*.033f-X*1.147f;
            var b=post-Y*.033f+X*1.147f;
            for(int i=0;i<24;i++){
                float u=PI*i/24;
                var left=V(1.15f*Cos(u),1.213f+1.15f*Sin(u),-.083f);
                u+=PI/24;
                var right=V(1.15f*Cos(u),1.213f+1.15f*Sin(u),-.083f);
                Timber(left,right,.041f,Gold,false,1,Metal);
                if(i%3==0)Orb(left,.072f,i%2==0?Aqua:Flame);
            }
            for(int s=-1;s<=1;s+=2){
                var q=s==1?b:a;
                Timber(q-Y*1.87f,q,.088f,Bark,true,.683f);
                Orb(q,.096f,Gold,Metal);
            }
        }
        Pebbles(-Y*.181f,1.44f);
    }
    void MoonBloom(){
        // Folded sepals, two whorls of petals and a circle of stamens.
        // The cup opens from the base when either visitor walks up to it.
        Stone(-Y*.173f,V(.839f,.501f,.766f),Slate);
        var origin=Y*1.29f;
        Timber(Y*.093f,origin,.111f,Leaf,true,.781f,Foliage);
        var coral=design==0?C(0xff948d):design==1?C(0xab8bfc):C(0xecae43);
        var tint=design==0?C(0xffe6cf):design==1?C(0xcaedff):C(0xffe680);
        for(int i=0;i<(fine?17:8);i++){
            float a=i*2.39996f;
            var d=Rad(a);
            var side=Vector3.Cross(Y,d);
            var q=Y*(.23f+.093f*Sin(i));
            m.BankLeaf(q,d*(.82f+.463f*Sin(3.62f*i))+Y*m.Range(.57f,1.24f),side*.24f,
                i%3==0?Moss:Leaf,Foliage,true);
        }
        int count=fine?14:8;
        for(int i=0;i<count;i++){
            var d=Rad(i*Tau/count);
            var across=Vector3.Cross(Y,d);
            bool outer=i%2==0;
            int n=fine?7:4;
            float h=outer?.87f:1.047f;
            m.Coat(Opening,n,fine?8:4,(t,a)=>{
                var root=origin+d*(.063f+.114f*t+.594f*t*t)*(outer?1:.672f);
                float span=Pow(Max(0,Sin(t*PI)),.64f);
                var arch=Y*(h*t+.166f*Sin(PI*t));
                float bend=.071f*Cos(a)*Cos(a);
                return root+arch+span*(across*(Cos(a)*(outer?.337f:.28f))+d*(.037f*Sin(a)+bend));
            },(t,a)=>Color.Lerp(coral,tint,Sqrt(t)*.86f));
        }
        var core=origin+Y*.748f;
        Orb(core,.25f,Aqua);
        Ring(core,Y,X,.274f,.018f,Gold);
        for(int i=0;i<(fine?12:5);i++){
            var d=Rad(i*2.4f);
            var a=origin+d*.038f;
            var b=origin+d*.437f+Y*(.677f+.072f*Cos(i));
            Timber(a,b,.014f,Gold,false,1,Fibre);
            Orb(b,.047f,Flame);
        }
        Fan(Z*.327f,.827f,9);
    }
    void Panpipes(){
        for(int s=-1;s<=1;s+=2){
            var point=V(s*1.147f,-.157f,0);
            Timber(point-Y*.91f,point+Y*3.58f,.117f,Bark);
            Stone(point,V(.447f,.521f,.417f),Slate);
            if(!fine)continue;
            for(int k=0;k<3;k++)Ring(point+Y*(3.052f+.055f*k),X,Z,.133f,.021f,Rope,Fibre,12);
            Vine(point+Y*2.721f,1.72f,12);
            Chime(point+Y*3.11f+X*(s*.278f),.139f,Gold);
        }
        var beam=Y*3.154f;
        Timber(beam-X*1.59f,beam+X*1.59f,.133f,Cedar);
        for(int i=-3;i<=3;i++){
            var q=beam+X*(i*.28f);
            var high=q-Y*(.332f+.034f*Cos(i));
            var low=high-Y*(.89f+(.5f+.5f*Cos((i+design)*.68f))*1.078f);
            Timber(q,high,.02f,Rope,false,1,Fibre);
            Color cover=i%2==0?C(0x97a83d):C(0xd5b05b);
            Timber(high,low,.112f,cover,false,1,Bamboo);
            if(!fine)continue;
            for(int j=0;j<3;j++){
                var knot=Vector3.Lerp(low,high,.076f+.415f*j);
                Timber(knot,knot+Y*.049f,.115f,Old,false,1,Bamboo);
            }
            var aperture=high+Z*.117f-Y*.219f;
            m.Oval(aperture,V(.051f,.11f,.018f),Ink,Bamboo,8,4);
            Orb(low-Y*.036f,.063f,i%2==0?Aqua:Flame,Bamboo);
        }
        var sign=Y*3.866f;
        Timber(beam,sign,.063f,Cedar);
        Ring(sign,X,Y,.367f,.04f,Gold);
        m.Quad(sign+V(-.071f,.22f,0),sign+V(.176f,.221f,0),sign+V(.178f,.129f,0),
               sign+V(-.071f,.041f,0),Rose,Silk);
        Orb(sign+V(-.074f,-.102f,0),.108f,Flame);
        Timber(sign-X*.067f-Y*.123f,sign-X*.067f+Y*.176f,.031f,Gold,false,1,Metal);
        Fan(-X*.97f,1.32f);
    }
    void Vein(){
        Stone(-Y*.216f,V(1.243f,.733f,1.036f),Slate);
        var inner=design==0?C(0x4ee4da):design==1?C(0xdd7b54):C(0x8780ec);
        var edge=Color.Lerp(inner,Cream,.67f);
        for(int j=0;j<(fine?13:6);j++){
            var d=Rad(j*2.4f);
            float u=j==0?0:m.Range(.38f,1);
            float h=j==0?2.86f:m.Range(.85f,2.71f)-u*.42f;
            var foot=d*(u*.72f)+Y*(.127f+.096f*Cos(j));
            var up=(Y+d*(u*.57f)).normalized;
            var x=Vector3.Cross(up,j==0?Z:d).normalized;
            var z=Vector3.Cross(x,up);
            var middle=foot+up*(.682f*h);
            var point=foot+up*h;
            float width=j==0?.358f:.136f+.074f*Sin(j*3.177f);
            Vector3 Side(int k)=>(Cos(k*PI/3)*x+Sin(k*PI/3)*z)*width;
            for(int i=0;i<6;i++){
                var a=Side(i);var b=Side(i+1);
                var tint=Color.Lerp(inner,edge,.32f+.223f*Cos(i*3.4f+j*2));
                m.Quad(foot+a*.767f,foot+b*.767f,middle+b,middle+a,tint,Crystal);
                m.Quad(middle+a,middle+b,point+b*.037f,point+a*.037f,
                    Color.Lerp(tint,edge,.56f),Crystal);
                if(i%2==0 && fine)Timber(middle+a,point+a*.034f,.0073f,edge,false,1,Crystal);
            }
            if(j<5)Timber(foot,middle,width*.656f,inner,true,.71f,Crystal);
            Orb(point,.038f,edge);
        }
        Pebbles(-Y*.074f,1.723f);
    }
    void Conch(){
        var basePoint=Y*.779f;
        Stone(-Y*.183f,V(1.168f,.618f,1.003f),Slate);
        // Exponential shell with a flared, rolled lip and recessed throat.
        // A continuous tube keeps both the spiral and its ribs unbroken.
        var outer=design==0?ShellPink:design==1?C(0x75c8e7):C(0xe58d72);
        var pearl=Color.Lerp(outer,Cream,.514f);
        float Angle(float u)=>-.643f+(u-1)*Tau*2.437f;
        Vector3 Center(float u){
            float a=Angle(u),r=.966f*Exp((u-1)*3.511f);
            return basePoint+Y*.351f+Axis(a)*r+Z*(.372f-.661f*u);
        }
        Vector3 Edge(float u,float a){
            float alpha=Angle(u);
            float width=.033f+.491f*Exp((u-1)*3.216f);
            var d=Axis(alpha)*Cos(a)+Z*Sin(a);
            float rib=1+.038f*Sin(174*u+2.5f*Sin(a))+.07f*Cos(5*a);
            return Center(u)+d*(width*rib);
        }
        m.Coat(Nacre,fine?122:37,fine?15:7,Edge,(u,a)=>{
            float v=.5f+.29f*Sin(117*u+3.7f*Sin(a))+.18f*Cos(5*a);
            return Color.Lerp(outer,Cream,v);
        },0,false);
        var last=Center(1);
        var inward=(Center(.997f)-last).normalized;
        int n=fine?24:9;
        for(int k=0;k<n;k++){
            float a=k*Tau/n;
            var b=Edge(1,a);
            var c=Edge(1,(k+1)*Tau/n);
            var lo=last+inward*.218f;
            Timber(b,c,.041f,pearl,false,1,Nacre);
            m.Quad(b,c,lo+(c-last)*.26f,lo+(b-last)*.26f,design==0?Rose:Night,Nacre);
        }
        Orb(last+inward*.142f,.142f,Aqua);
        Stone(basePoint+V(-.216f,.387f,-.36f),V(.693f,.674f,.514f),pearl);
        for(int j=0;j<3;j++){
            var at=V(-.817f-.171f*j,.207f,.323f+.29f*j);
            var prev=at;
            for(int k=1;k<=5;k++){
                var now=at+V(.117f*Sin((j+k)*1.43f)-k*.053f,.21f*k,.037f*Cos(k));
                Timber(prev,now,.076f,outer,true,.801f,Nacre);
                if(k%2==1){
                    var tip=now+V(-.3f,.207f,.152f);
                    Timber(now,tip,.056f,outer,false,.52f,Nacre);
                    Orb(tip,.072f,Aqua);
                }
                prev=now;
            }
        }
        Fan(V(.374f,.067f,.516f),.739f);
    }
}
