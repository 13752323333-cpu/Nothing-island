using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal static partial class RelicWork {
    // The owner sits behind a moon window. The narrow opening through the
    // centre stays empty, even when the hanging threads sway.
    internal static Mesh ShadeSeat(Font script){
        var m=new ForestMesh(4721,ForestMesh.Detail.Close);
        LandingSeat(m,script,true);
        var window=Y*1.591f+Z*.841f;
        m.SeaRing(window,X,Y,1.142f,.084f,Bark,Timber,76,10);
        m.SeaRing(window-Z*.067f,X,Y,1.145f,.019f,Brass,Gilt,76,7);
        m.SeaRing(window-Z*.047f,X,Y,1.049f,.026f,Teal,Glaze,76,7);
        float bound=.891f;
        for(int i=-1;i<=1;i+=2){
            var post=X*(i*.982f)+Z*.831f;
            Turning(m,post,1,Wood,Timber,16,(-.135f,.071f),(.023f,.09f),(.173f,.127f),(.223f,.084f),
                (.34f,.047f),(.98f,.061f),(1.121f,.107f),(1.167f,.072f));
            Band(m,post+Y*.206f,.107f,.016f,Gold,Gilt,20);
            var start=window+X*(i*1.075f);
            for(int k=0;k<5;k++){
                float a=.29f+.129f*k;
                var top=window+X*(i*Cos(a)*1.118f)+Y*(1.12f*Sin(a));
                var bottom=top-Y*(.545f+.189f*Sin(k*.73f));
                Rail(m,top,bottom,.008f,Gold,Braid,6);
                m.Oval(bottom,new Vector3(.026f,.107f,.029f),k%2==0?Teal:Jade,Glaze,11,6);
            }
            Tassel(m,start-X*(.053f*i),.435f,.09f*i);
            Line(m,t=>post+Y*(.54f+.48f*Sin(t*PI))+X*(t*-.68f*i),.035f,.021f,Maple,Timber,17);
        }
        for(int k=-6;k<=6;k++){
            float x=k*.134f;
            float top=Sqrt(bound*bound-x*x)+.161f;
            float bot=.408f+.086f*Cos(4.59f*k);
            var l=window+X*x;
            Vector3 Along(float t)=>l+Y*Lerp(top,bot,t)+Z*(.046f*Sin(PI*t));
            Line(m,Along,.012f,.009f,Gold,Braid,10);
            for(int j=0;j<3;j++){
                var pos=Along(.2f+.29f*j);
                m.Oval(pos,new Vector3(.029f,.054f,.031f),j==2?Jade:Teal,Glaze,11,6);
            }
            m.Oval(Along(1),Vector3.one*.026f,Gold,Gilt,9,6);
        }
        // The left needle is still caught in the last open stitch.
        for(int i=-1;i<=1;i+=2){
            float s=i;
            var start=X*(.743f+.056f*s)+Y*.759f-Z*.159f;
            var direction=Y*.672f-X*(s*.246f)+Z*(s*.037f);
            m.Tube(start,start+direction,.005f,.019f,Brass,9,Gilt,false);
            m.Oval(start+direction,Vector3.one*.033f,Teal,Glaze,10,6);
        }
        var topknot=window+Y*1.133f-Z*.091f;
        m.Oval(topknot,Vector3.one*.132f,Teal,Glaze,17,9);
        Seal(m,topknot-Z*.123f,X,Y,.133f,Gold);
        InkSilk(m,5);
        var mesh=m.Bake("月窗下的空椅");
        var b=mesh.bounds;b.Expand(1.62f);mesh.bounds=b;
        return mesh;
    }
}
