using UnityEngine;
using static UnityEngine.Mathf;

internal abstract partial class CreatureArt {
    protected void WingFan(int s,int joint,Vector3 shoulder,float span,float chord,
                         Color tip,Color covert,Color bar){
        // The innermost vanes attach to the ulna and form a straight
        // trailing edge. Longer, more widely spaced flights form the hand.
        var reach=Vector3.right*s*span;
        Vector3 Wrist(float u)=>shoulder+reach*(.64f*u)+Z*(.113f*chord*Sin(u*PI))
            +Y*(.084f*span*Sin(PI*u*.84f));
        for(int j=0;j<15;j++){
            float u=j/14f;
            float wrist=Ramp(.37f,1,u);
            var root=Wrist(.084f+u*.82f);
            var end=shoulder+reach*(.084f+.91f*u)+Y*(span*(.05f+.047f*Sin(u*4)-.082f*(1-u)))-
                Z*(chord*(1-.71f*wrist+.046f*Sin(PI*u)));
            var mid=Vector3.Lerp(root,end,.5f)+Y*(.043f*span)-Z*(.11f*chord*wrist);
            var across=Vector3.Cross(Y,end-root).normalized*(span*Lerp(.073f,.052f,wrist));
            Feather(-11,joint,root,mid,end,across,covert,Color.Lerp(tip,bar,j%4==1?.19f:.057f),11);
        }
        for(int n=0;n<3;n++)for(int i=0;i<11-n;i++){
            float u=(i+.23f*n)/(10-n);
            var start=Wrist(u*.86f);
            var end=Wrist(u*(1.03f-n*.08f))+reach*(.176f*u+.024f)-Z*(chord*(.77f-.206f*n)*(1-.41f*u*u));
            var bow=Vector3.Lerp(start,end,.51f)+Y*(.063f*span);
            Color pigment=Color.Lerp(covert,bar,n==1?.86f:(i%3==0?.337f:.119f));
            Feather(-11,joint,start,bow,end,reach*.083f,covert,pigment,7);
        }
        Limb(-11,shoulder-X*(s*.048f),Wrist(.71f)+Y*.093f,Wrist(1)+reach*.186f-Z*.035f,
            Z,t=>new Vector2(.18f*chord,.066f*span)*Sqrt(4*t*(1-t)),
            (t,a)=>Color.Lerp(covert,tip,t),15,10,joint);
    }
    protected void Talons(int s,int joint,Vector3 heel,float scale,Color horn){
        int at=m.VertexCount;
        var leg=heel+V(.016f*s,.185f,-.049f)*scale;
        var thigh=heel+V(-.019f*s,.367f,.041f)*scale;
        Stem(heel,leg,thigh,.017f*scale,.034f*scale,horn,-14);
        for(int i=-1;i<=2;i++){
            int side=i==2?0:i;
            var end=heel+V(side*.095f,-.024f,i==2?-.16f:.224f-Abs(side)*.062f)*scale;
            var nail=end+V(side*.026f,-.037f,i==2?-.044f:.054f)*scale;
            Stem(heel,(heel+end)*.5f+Y*(.027f*scale),end,.019f*scale,.012f*scale,horn,-14);
            Stem(end,Vector3.Lerp(end,nail,.77f)+Y*.023f*scale,nail,.013f*scale,.0015f*scale,Dark,-14);
        }
        m.BindJoint(at,joint);
    }
}
