using UnityEngine;
using static UnityEngine.Mathf;

// Shared modelling tools. Width and depth are radii in the moving frame,
// not the extents of a billboard. UV1 follows the spine through every bend.
internal sealed partial class ForestMesh {
    internal readonly struct Rib {
        internal readonly Vector3 at;
        internal readonly float w,h;
        internal Rib(Vector3 at,float width,float depth){this.at=at;w=width;h=depth;}
        internal Rib(float x,float y,float z,float width,float depth):this(new Vector3(x,y,z),width,depth){}
    }
    internal void Carve(Vector3 side,Color baseTint,Color tipTint,int surface,int sides,float bevel,params Rib[] profile){
        int root=p.Count,rows=profile.Length;
        var cross=side.normalized;
        for(int j=0;j<rows;j++){
            int a=Max(0,j-1),b=Min(j+1,rows-1);
            var rib=profile[j];
            var dir=(profile[b].at-profile[a].at).normalized;
            if(dir.sqrMagnitude<.5f)dir=Vector3.forward;
            cross-=dir*Vector3.Dot(dir,cross);
            if(cross.sqrMagnitude<.00001f)cross=Vector3.Cross(dir,Abs(dir.y)>.8f?Vector3.right:Vector3.up);
            cross.Normalize();
            var v=Vector3.Cross(dir,cross);
            float f=j/(rows-1f),length=Max(.0001f,(profile[b].at-profile[a].at).magnitude);
            float dw=(profile[a].w-profile[b].w)/length,dh=(profile[a].h-profile[b].h)/length;
            float w=Max(.0001f,rib.w),h=Max(.0001f,rib.h);
            for(int i=0;i<sides;i++){
                float angle=2*PI*i/sides;
                float x=Cos(angle),y=Sin(angle);
                float s=Lerp(1,1-.42f*Abs(x*y)*2,bevel);
                var axis=cross*(x/w)+v*(y/h);
                float slope=(x*x*dw/w+y*y*dh/h)*s;
                var normal=(axis+dir*slope).normalized;
                var tint=Color.Lerp(baseTint,tipTint,f)*(.91f+.09f*Cos(angle*2));
                int k=Point(rib.at+(cross*(x*w)+v*(y*h))*s,normal,tint,surface);
                grain[k]=new Vector2(i/(float)sides,f);
                if(j==0)continue;
                int l=root+j*sides+(i+1)%sides;
                Face(k-sides,l-sides,l,false);
                Face(k-sides,l,k,false);
            }
        }
        Cap(root,1,sides,(profile[0].at-profile[1].at).normalized,baseTint,surface,true,true);
        Cap(root+(rows-1)*sides,1,sides,(profile[rows-1].at-profile[rows-2].at).normalized,
            tipTint,surface,false,true);
    }

    // A swept, tapered claw or horn with a continuous highlight along the spine.
    internal void Tusk(Vector3 root,Vector3 control,Vector3 end,float size,Color start,Color finish,int kind=2,int count=9){
        Vector3 Spine(float t)=>Vector3.Lerp(Vector3.Lerp(root,control,t),Vector3.Lerp(control,end,t),t);
        var dir=(end-root).normalized;
        var cross=Vector3.Cross(dir,Abs(dir.y)>.86f?Vector3.forward:Vector3.up);
        var ribs=new Rib[7];
        for(int k=0;k<7;k++){
            float t=k/6f;
            float r=size*(.018f+.982f*Pow(1-t,.72f))*(k==0?.92f:1);
            ribs[k]=new Rib(Spine(t),r,.85f*r);
        }
        Carve(cross,start,finish,kind,count,.15f,ribs);
    }

    // Overlapping scales, rolled feathers and beaten armour use the same
    // lenticular cross section, with a ridge on both faces of the vane.
    internal void Scute(Vector3 root,Vector3 span,Vector3 half,Vector3 bend,float gauge,Color start,Color end,int type=1){
        float width=half.magnitude;
        if(width<.0001f || span.sqrMagnitude<.000001f)return;
        Carve(half,start,end,type,8,.71f,
            new Rib(root,width*.43f,gauge*.62f),
            new Rib(root+span*.23f+bend*.6f,width*.87f,gauge),
            new Rib(root+span*.5f+bend,width,gauge*.88f),
            new Rib(root+span*.77f+bend*.68f,width*.69f,gauge*.57f),
            new Rib(root+span*.93f+bend*.28f,width*.28f,gauge*.31f),
            new Rib(root+span,width*.014f,gauge*.05f));
    }
}
