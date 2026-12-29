#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using System;

public sealed partial class IslandGame {
    void BeastShots(Vector3 start,Transform lens,Action pose,Action<bool,bool,int> step,
        Action<string,Action> picture,bool reel){
        void Look(Vector3 at,float distance,float azimuth,float elevation,float fov){
            lens.position=at+new Vector3(Sin(azimuth)*distance,elevation,-Cos(azimuth)*distance);
            lens.LookAt(at);view.fieldOfView=fov;
        }
        void Empty(){}
        for(int id=1;id<=3;id++){
            var mark=new InkThreat(InkWeight.Great,(InkForm)id);
            p=start;pose();
            signs.ClearField();signs.Sync(new InkArts(dew));
            duel.Begin(InkDuel.Roaming,p+forward*6.78f,p,forward,signs.Gear,InkMood.Fear,0,mark);
            duel.Carry(signs);
            var point=duel.Lair;
            string label=((InkForm)id).ToString();
            bool warned=false,landed=false;
            int contact=-1;
            for(int frame=0;frame<341;frame++){
                step(contact>=0 && frame>=contact+3,false,0);
                if(duel.Struck && contact<0)contact=frame;
                if(frame==118){
                    Look(point+Vector3.up*1.92f,id==2?7.65f:7.37f,.098f,1.69f,id==2?51:47);
                    picture(label+"Front",Empty);
                }else if(frame==139){
                    Look(point+Vector3.up*1.88f,9.22f,1.064f,1.66f,id==2?48:42);
                    picture(label+"Side",Empty);
                }else if(frame==165){
                    Look(point+Vector3.up*1.99f+duel.BeastAxis*.92f,4.98f,-.31f,.4f,52);
                    picture(label+"Head",Empty);
                }else if(!warned && duel.Charge>=.68f){
                    warned=true;
                    Look(p+Vector3.up*1.45f+forward*2.21f,7.02f,-.36f,1.62f,53);
                    picture(label+"Lock",null);
                }else if(contact>=0 && frame==contact+8){
                    landed=true;
                    Look(p+Vector3.up*1.45f+forward*2.21f,7.02f,-.36f,1.62f,53);
                    picture(label+"Land",null);
                }
            }
            if(!duel.Giant || !warned || !landed)throw new InvalidOperationException("Giant did not strike");
            Debug.Log($"Beast inspection {label}, lair {point-p}, head {duel.Foes[0].Position-p}, {duel.Forecast.Move} to {duel.Forecast.To-p}.");
        }
        foreach(string name in new[]{"BlackTide","Undertow","SpellPrism"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader || UnityEditor.ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException(name+" shader");
        }
        Debug.Log("Giant ink portraits passed");
    }
}
#endif
