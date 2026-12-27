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
                case 0:new WildRabbit(m,true).Build();break;
                case 1:ShoreKin.YoungDeer(m);break;
                case 3:RelicWork.AzureFinch(m);break;
                default:new DewFriends(m).Make(id);break;
            }
        },finish:id==6?bell:null);
        t.localScale=Vector3.one*WildSize.Pet(id);
        if(id<3)t.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
        return t;
    }
    public Transform Spark(Transform owner)=>Make("雨滴",owner,m=>{
        m.Oval(Vector3.zero,V(.16f,.21f,.16f),Gold,3);
        m.Tube(Y*.033f,Y*.315f,.16f,.009f,Gold,9,3);
        m.Hoop(Vector3.zero,X,Y,.391f,.019f,Mint,3);
        for(int i=0;i<4;i++)m.Oval(Quaternion.Euler(0,0,i*90)*X*.387f,Vector3.one*.053f,Pale,3);
    });
    public Transform Vista(int id){
        if(id==5){
            var family=new GameObject("鲸群").transform;
            family.SetParent(root,false);
            for(int i=0;i<4;i++){
                var whale=Pet(5,family);
                whale.localPosition=V(3+2*i,-i*1.82f,-6+5*i);
                whale.localScale=Vector3.one*(1.9f-i*.23f);
            }
            return family;
        }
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
        for(int i=0;i<(id==6?7:126);i++){
            var p=Rad(i*2.39996f)*m.Range(1,15)+Y*m.Range(.3f,7);
            if(id==0 || id==3 || id==6){
                if(id==3)m.Oval(p,V(.113f,.035f,.182f),i%2==0?Rose:Pale,2,6,4);
                else if(id==0){
                    m.Oval(p,Vector3.one*m.Range(.018f,.068f),i%3==0?Gold:Mint,3,5,3);
                    m.Oval(p+Y*.06f,V(.074f,.029f,.033f),Pale,1,5,3);
                }else if(i<7)m.Hoop(Y*i*.038f,X,Z,1.43f+i*1.13f,.021f,i%2==0?Sea:Mint,3);
            }
        }
        if(id==6){
            m.Oval(Y*9,Vector3.one*1.46f,Pale,3);
            m.Hoop(Y*9,X,Y,2.16f,.045f,Mint,3);
        }
    }
}
