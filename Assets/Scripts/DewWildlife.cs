using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class ShoreKin {
    internal static void YoungDeer(ForestMesh m)=>Animal(m,2);
}

internal sealed partial class DewCraft {
    public Transform Pet(int id,Transform parent=null){
        var t=Make(DewLedger.Animals[id],parent,m=>{
            switch(id){
                case 0:ShoreHare.Build(m,false);break;
                case 1:ShoreKin.YoungDeer(m);break;
                case 2:Fox(m);break;
                case 3:RelicWork.AzureFinch(m);break;
                case 4:Owl(m);break;
                case 5:Whale(m,Vector3.zero,1);break;
                case 6:Jelly(m);break;
            }
        });
        t.localScale=Vector3.one*(id==1?.616f:id==5?.48f:id==6?.49f:.4f);
        return t;
    }
    static void Fox(ForestMesh m){
        var fire=C(0xef6729);
        var head=V(0,1.06f,.42f);
        m.Oval(Y*.56f,V(.33f,.372f,.639f),fire,1,14,10);
        m.Oval(head,V(.431f,.351f,.394f),fire,1,14,10);
        m.Oval(V(0,.664f,.46f),V(.26f,.389f,.274f),Pale,1);
        m.Oval(head+Z*.322f-Y*.106f,V(.268f,.156f,.222f),Pale,1);
        m.Oval(head+Z*.53f-Y*.067f,V(.07f,.05f,.048f),Ink,1);
        for(int j=-1;j<=1;j+=2){
            var side=X*j;
            var a=head+side*.24f+Y*.164f;
            m.Tube(a,a+side*.155f+Y*.42f,.186f,.018f,fire);
            m.Tube(a+Z*.151f,a+side*.111f+Y*.361f+Z*.054f,.085f,.011f,Ink);
            m.Iris(head+side*.204f+Z*.331f+Y*.024f,V(.057f,.082f,.049f),Ink,Gold,Pale,1,3);
            for(int k=-1;k<=1;k+=2){
                var q=side*.179f+Z*k*.331f;
                m.Tube(q+Y*.13f,q+Y*.54f,.066f,.116f,fire);
                m.Oval(q+Y*.103f,V(.094f,.113f,.126f),Ink,1);
            }
        }
        var mid=V(.27f,.684f,-.993f);
        m.Tube(V(0,.47f,-.32f),mid,.094f,.265f,fire);
        m.Tube(mid,mid+V(.23f,.45f,-.28f),.265f,.031f,Pale);
    }
    static void Owl(ForestMesh m){
        m.Oval(Y*.23f,V(.45f,.609f,.438f),Bark,1,14,10);
        m.Oval(Y*.186f+Z*.159f,V(.334f,.48f,.342f),Pale,1);
        m.Oval(Y*.731f,V(.513f,.407f,.433f),Oak,1,14,10);
        for(int j=-1;j<=1;j+=2){
            var side=X*j;
            var eye=Y*.775f+side*.201f+Z*.317f;
            m.Oval(eye,Vector3.one*.219f,Pale,1);
            m.Iris(eye+Z*.165f,V(.126f,.142f,.083f),Ink,Gold,Pale,1,3);
            m.Tube(side*.31f+Y*.862f,side*.51f+Y*1.25f,.158f,.01f,Bark);
            for(int i=0;i<5;i++)m.Oval(side*(.506f+.11f*i)+Y*(.43f+.08f*i)-Z*.071f*i,
                V(.201f,.103f,.536f-.036f*i),i%2==0?Beam:Bark,1);
        }
        m.Tube(V(0,.716f,.51f),V(0,.519f,.59f),.097f,.008f,Gold);
    }
    static void Whale(ForestMesh m,Vector3 o,float s){
        Vector3 q=o+Z*.31f*s;
        m.Oval(q,V(.563f,.501f,1.09f)*s,Sea,1,15,10);
        m.Oval(q-Y*.172f*s+Z*.21f*s,V(.522f,.371f,.922f)*s,Mint,1);
        m.Tube(o-Z*.26f*s,o+V(0,.23f,-1.45f)*s,.39f*s,.103f*s,Sea);
        for(int i=-1;i<=1;i+=2){
            var d=X*i*s;
            m.Oval(o+d*.321f+V(0,.26f,-1.46f)*s,V(.424f,.082f,.202f)*s,Sea,1);
            m.Oval(o+d*.546f+V(0,-.107f,.11f)*s,V(.476f,.113f,.247f)*s,Sea,1);
            m.Iris(q+d*.476f+Z*.47f*s,V(.067f,.079f,.071f)*s,Ink,Sea,Pale,1,3);
            for(int j=0;j<5;j++)m.Oval(o+d*.33f+V(0,.384f,.042f+.128f*j)*s,Vector3.one*.033f*s,Mint,3);
        }
    }
    static void Jelly(ForestMesh m){
        m.Oval(Y*.46f,V(.551f,.47f,.551f),C(0x9f95ee),1,14,10);
        m.Hoop(Y*.32f,X,Z,.516f,.064f,Mint,3);
        for(int j=0;j<10;j++){
            var d=Rad(j*.62832f);var a=d*.427f+Y*.31f;
            for(int k=0;k<6;k++){
                var b=a+Y*(-.145f-.053f*Cos(j))+d*(.09f*Sin(j+k*1.43f));
                m.Tube(a,b,.03f,.024f,j%2==0?Rose:Pale,7,2);a=b;
            }
            m.Oval(a,Vector3.one*.066f,Mint,3);
        }
    }
    public Transform Spark(Transform owner)=>Make("雨滴",owner,m=>{
        m.Oval(Vector3.zero,V(.16f,.21f,.16f),Gold,3);
        m.Tube(Y*.033f,Y*.315f,.16f,.009f,Gold,9,3);
        m.Hoop(Vector3.zero,X,Y,.391f,.019f,Mint,3);
        for(int i=0;i<4;i++)m.Oval(Quaternion.Euler(0,0,i*90)*X*.387f,Vector3.one*.053f,Pale,3);
    });
    public Transform Vista(int id){
        if(id==1 || id==4){
            var light=Make("天光 · "+id,root,m=>{
                if(id==1)m.Quad(V(-11,-2.6f,0),V(11,-2.6f,0),V(11,8.4f,0),V(-11,8.4f,0),Pale,1);
                else for(int i=0;i<96;i++){
                    Vector3 Ray(int k)=>Rad(k*PI/48)*(14+1.2f*Sin(k*PI/12))-Y*1.9f;
                    var a=Ray(i);var b=Ray(i+1);
                    m.Quad(a,b,b+Y*15,a+Y*15,Mint,4);
                }
            });
            light.GetComponent<MeshRenderer>().sharedMaterial=aurora;
            return light;
        }
        return Make("天象 · "+id,root,m=>BuildEvent(m,id));
    }
    static void BuildEvent(ForestMesh m,int id){
        for(int i=0;i<(id==6?7:id==5?0:126);i++){
            var p=Rad(i*2.39996f)*m.Range(1,15)+Y*m.Range(.3f,7);
            if(id==0 || id==3 || id==6){
                if(id==3)m.Oval(p,V(.113f,.035f,.182f),i%2==0?Rose:Pale,2,6,4);
                else if(id==0){
                    m.Oval(p,Vector3.one*m.Range(.018f,.068f),i%3==0?Gold:Mint,3,5,3);
                    m.Oval(p+Y*.06f,V(.074f,.029f,.033f),Pale,1,5,3);
                }else if(i<7)m.Hoop(Y*i*.038f,X,Z,1.43f+i*1.13f,.021f,i%2==0?Sea:Mint,3);
            }
        }
        switch(id){
            case 5:
                for(int i=0;i<4;i++)Whale(m,V(3+2*i,-i*1.82f,-6+5*i),1.9f-i*.23f);
                break;
            case 6:
                m.Oval(Y*9,Vector3.one*1.46f,Pale,3);
                m.Hoop(Y*9,X,Y,2.16f,.045f,Mint,3);
                break;
        }
    }
}
