using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class DewCraft {
    // Body and both articulated pairs of wings share one draw call. The
    // two festival colours beat at slightly different rates.
    public Transform Moth(int color,bool portrait){
        if(!silkWings[color]){
            silkWings[color]=new Material(jewels);
            silkWings[color].SetFloat("_Flutter",1+color);
        }
        var glow=color==0?C(0xffb232):color==1?C(0xff6a9d):C(0x37e2cf);
        var tip=color==0?C(0xfff49c):color==1?C(0xffdfbd):C(0xbcfaff);
        var frame=color==0?Gilt:color==1?Apricot:Silver;
        var insect=Make("引路蝶 · "+color,root,m=>{
            m.Oval(Vector3.zero,V(.0058f,.031f,.0066f),Bronze,Alloy,10);
            m.Bead(Y*.028f,.0066f,Gilt,Alloy);
            for(int s=-1;s<=1;s+=2){
                var side=X*s;
                m.Arc(Y*.028f,Y*.046f+side*.004f,Y*.053f+side*.019f,.0015f,Gilt,.35f,10);
                m.Bead(Y*.053f+side*.019f,.0028f,tip,Ember);
                for(int k=0;k<2;k++){
                    bool upper=k==0;
                    var joint=Y*(upper?.008f:-.008f)+side*.003f;
                    var a=upper?Y*.054f+side*.041f:side*.088f-Y*.008f;
                    var b=upper?Y*.072f+side*.111f:side*.066f-Y*.054f;
                    var c=upper?Y*.011f+side*.093f:side*.04f-Y*.068f;
                    var d=upper?Y*.002f+side*.06f:side*.018f-Y*.062f;
                    Vector3 Edge(float t){
                        float u=1-t;
                        var point=a*(u*u*u)+b*(3*t*u*u)+c*(3*t*t*u)+d*(t*t*t);
                        return point*(1+.025f*Sin(PI*8*t))+Z*(upper?.003f:0);
                    }
                    Vector3 Wing(float t,float u)=>Vector3.Lerp(joint,Edge(t),u)+Z*(Sin(PI*u)*.007f);
                    const int count=24;
                    for(int i=0;i<count;i++){
                        float t=(float)i/count,v=(i+1f)/count;
                        m.Facet(joint,Wing(t,.58f),Wing(v,.58f),glow,Butterfly);
                        m.Quad(Wing(t,.58f),Wing(t,.91f),Wing(v,.91f),Wing(v,.58f),
                            Color.Lerp(glow,tip,.61f+.32f*Sin(t*PI*8)),Butterfly);
                        m.Quad(Wing(t,.91f),Edge(t),Edge(v),Wing(v,.91f),frame,Alloy);
                        if(i%6==0){
                            m.Arc(joint,Wing(t,.5f)+Z*.006f,Edge(t),.00125f,frame,.58f,8);
                            m.Bead(Wing(t+.124f,.802f)+Z*.0012f,.0036f,tip,Ember);
                        }
                    }
                    m.Wire(Edge,.0017f,frame,24);
                    m.Arc(joint,Wing(1,.5f)+Z*.006f,Edge(1),.0012f,frame);
                }
            }
        },finish:silkWings[color]);
        if(portrait)insect.gameObject.layer=24;
        return insect;
    }
}

internal sealed class DewSwarm : System.IDisposable {
    readonly Transform[] wings=new Transform[2];
    int look;
    public void Hide(){
        foreach(var t in wings)if(t && t.gameObject.activeSelf)t.gameObject.SetActive(false);
    }
    public void Dispose(){
        for(int i=0;i<wings.Length;i++){
            DewCraft.Release(wings[i]);wings[i]=null;
        }
        look=0;
    }
    void Ready(DewCraft craft,int effect,bool portrait){
        if(look==effect)return;
        Dispose();look=effect;
        wings[0]=craft.Moth(effect==2?0:1,portrait);
        if(effect==4)wings[1]=craft.Moth(2,portrait);
    }
    public void Preview(DewCraft craft,int effect,Vector3 center,float time,float size){
        if(effect!=2 && effect!=4){Hide();return;}
        Ready(craft,effect,true);
        for(int i=0;i<wings.Length;i++){
            var t=wings[i];if(!t)continue;
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            int s=i==0?1:-1;
            var at=center+new Vector3(s*(.259f+.01f*Sin(time*2)),.114f-i*.246f+.031f*Cos(time*2.7f+i),.083f)*size;
            t.SetPositionAndRotation(at,Quaternion.Euler(13,8*Sin(time*2.4f),s*(19+9*Sin(3*time))));
            t.localScale=Vector3.one*(size*(i==0?.8f:.69f));
        }
    }
    public void Fly(DewCraft craft,int effect,Vector3 perch,Vector3 toward,Camera camera,float time,float dt){
        Ready(craft,effect,false);
        var eye=camera.transform.rotation;
        var right=eye*Vector3.right;
        // When the flower is behind the camera, lead from the side of
        // the view. A turn back towards the flower restores its real depth.
        var screen=camera.WorldToViewportPoint(toward);
        if(screen.z<1.8f || screen.x<.12f || screen.x>.88f || screen.y<.2f || screen.y>.84f){
            bool left=Vector3.Dot(toward-camera.transform.position,right)<0;
            float depth=Max(2.3f,camera.transform.InverseTransformPoint(perch).z);
            toward=camera.ViewportToWorldPoint(new Vector3(left?.18f:.82f,.56f,depth));
        }
        for(int i=0;i<wings.Length;i++){
            var t=wings[i];if(!t)continue;
            float f=time*2.7f+PI*i;
            var at=toward+right*(.19f*Sin(f)+.095f*i)+Vector3.up*(.116f*Cos(1.46f*f)+.17f*i);
            if(!t.gameObject.activeSelf || (t.position-at).sqrMagnitude>64 || camera.transform.InverseTransformPoint(t.position).z<1.25f){
                t.gameObject.SetActive(true);t.position=perch;
            }
            t.position=Vector3.Lerp(t.position,at,1-Exp(-dt*(i==0?6.5f:4.8f)));
            t.rotation=eye*Quaternion.Euler(12*Sin(f),180+16*Sin(f*1.17f),21*Sin(f*.92f));
            t.localScale=Vector3.one*(i==0?1.58f:1.22f);
        }
    }
}

public sealed partial class IslandGame {
    readonly DewSwarm butterflies=new DewSwarm();
    int flowerGuide=-1;
    void GuideButterfly(float dt,bool roam){
        if(!roam || grove.Island<0 || dew.makeup!=2 && dew.makeup!=4){
            flowerGuide=-1;
            butterflies.Hide();return;
        }
        if(Seeking && MarkedHere){
            // A marked lock has priority over incidental blooms. The
            // butterflies and Y must agree even at the rim of the island.
            flowerGuide=MissingPatch(current,dew.Suggested(current));
            if(flowerGuide>=0 && (dew.shoots[grove.Patch(flowerGuide)]>0 ||
               (grove.At(flowerGuide)-p).sqrMagnitude>(dew.makeup==4?26*26:18*18)))flowerGuide=-1;
        }else flowerGuide=grove.Guide(dew,p,tracking,flowerGuide);
        var eye=view.transform.rotation;
        var perch=p+Vector3.up*1.55f+eye*Vector3.right*.68f;
        var to=perch;
        if(flowerGuide>=0){
            var target=grove.At(flowerGuide);
            int type=DewLedger.Species(flowerGuide);
            var top=target+Vector3.up*(type==2?1.84f:type==3?1.31f:1.45f);
            var gap=top-p-Vector3.up*1.42f;
            if(gap.sqrMagnitude<3.6f*3.6f)to=top;
            else{
                // Hover a few steps ahead, remaining visible as the
                // traveller walks. Do not cross terrain or collect for them.
                to=p+Vector3.up*1.42f+gap.normalized*3.6f;
                to.y=Max(to.y,IslandContact.Surface(to,.71f)+.88f);
            }
        }
        butterflies.Fly(craft,dew.makeup,perch,to,view,clock,dt);
    }
}
