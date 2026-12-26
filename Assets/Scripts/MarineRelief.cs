using UnityEngine;
using static ForestMesh;

// Indexed height fields and closed, irregular outcrops. Keep each hard
// triangle on the same vertices used for rendering and light projection.
internal sealed partial class ForestMesh {
    int bedStart,bedStride;
    public void SeaBed(int radius,System.Func<float,float,float> bed,Color sand,Color shale){
        int first=p.Count,side=2*radius+1;
        bedStart=first;bedStride=side;
        for(int z=-radius;z<=radius;z++)for(int x=-radius;x<=radius;x++){
            float y=bed(x,z);
            Point(new Vector3(x,y,z),Vector3.up,sand,1);
        }
        for(int z=0;z<side;z++)for(int x=0;x<side;x++){
            int i=first+z*side+x;
            float dx=p[i+(x==0?0:-1)].y-p[i+(x==side-1?0:1)].y;
            float dz=p[i+(z==0?0:-side)].y-p[i+(z==side-1?0:side)].y;
            var n=new Vector3(dx,2,dz).normalized;
            normals[i]=n;
            float s=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.95f,n.y));
            float v=Mathf.PerlinNoise(x*.076f+14,z*.082f+9);
            colors[i]=Color.Lerp(shale,sand,s)*(.78f+.39f*v);
            if(x==side-1 || z==side-1 || p[i].x*p[i].x+p[i].z*p[i].z>radius*radius)continue;
            if(Mathf.Abs(p[i].y-p[i+side+1].y)<Mathf.Abs(p[i+1].y-p[i+side].y)){
                Face(i,i+side,i+side+1,true);Face(i,i+side+1,i+1,true);
            }else{
                Face(i,i+side,i+1,true);Face(i+1,i+side,i+side+1,true);
            }
        }
    }

    public void Outcrop(Vector3 center,float radius,float rise,Color tint,int facies,bool solid){
        // Loose gravel needs only an embedded skirt and a worn upper rim.
        int first=p.Count,rows=solid?6:1,segments=solid?11:6;
        float phase=Range(0,6.28f),aspect=Range(.55f,.98f);
        var u=Rad(phase);var v=Vector3.Cross(u,Vector3.up);
        var lean=Rad(phase+.6f)*radius*Range(.08f,.53f);
        for(int ring=0;ring<=rows;ring++){
            float t=ring/(float)rows;
            float angle=solid?Mathf.Lerp(-1.19f,1.34f,t):Mathf.Lerp(-.73f,.96f,t);
            float height=.5f+.5f*Mathf.Sin(angle);
            float section=Mathf.Pow(Mathf.Cos(angle),facies==1?.34f:.69f)*(1.14f-.36f*height);
            for(int j=0;j<segments;j++){
                float q=j*(2*Mathf.PI/segments);
                if(!solid)q+=Range(-.095f,.095f);
                float spur=1+.16f*Mathf.Cos(3*q+phase)+.1f*Mathf.Sin(5*q+height*3);
                float r=radius*section*spur*Range(.91f,1.08f);
                var slope=(u*Mathf.Cos(q)+aspect*v*Mathf.Sin(q))*r;
                float y=rise*height+.16f*Vector3.Dot(u,slope)+radius*.087f*Mathf.Sin(2*q+ring);
                if(!solid)y+=rise*Range(-.06f,.06f);
                var pos=center+lean*height+slope+Vector3.up*y;
                Point(pos,Vector3.zero,tint*(.66f+.46f*height)*Range(.95f,1.05f),0);
            }
        }
        void Build(int a,int b,int c){
            Face(a,b,c,solid);
            var n=Vector3.Cross(p[b]-p[a],p[c]-p[a]).normalized;
            normals[a]+=n;normals[b]+=n;normals[c]+=n;
        }
        for(int j=0;j<segments;j++){
            int a=first+j,b=first+(j+1)%segments;
            if(j>0&&j<segments-1)Build(first,a,b);
            for(int k=0;k<rows;k++,a+=segments,b+=segments){
                Build(a,a+segments,b);Build(b,a+segments,b+segments);
            }
            if(j>0&&j<segments-1)Build(first+rows*segments,b,a);
        }
        for(int j=first;j<p.Count;j++)normals[j]=normals[j].normalized;
    }

    // Curved holdfast, twisted midrib and trailing blade. The second UV
    // channel component carries an anchored bend weight, not a world phase.
    public void Blade(Vector3 origin,Vector3 d,float height,float width,Color leaf,float curve){
        float phase=origin.x*.61f+origin.z*.49f;
        Vector3 side=Vector3.Cross(d,Vector3.up).normalized;
        if(side.sqrMagnitude<.01f)side=Vector3.right;
        // A tuft a few centimetres tall needs fewer bend intervals than kelp.
        int sections=height<.82f?3:height<1.65f?4:Mathf.Clamp(Mathf.CeilToInt(height*1.86f),6,24);
        var halfway=origin+Vector3.up*(height*.5f*(1-.175f*curve))+d*(height*curve*.25f);
        var tip=origin+Vector3.up*(height*(1-.35f*curve))+d*(height*curve);
        if(growth!=null && height>.59f){
            if(height<1.31f)growth.Add(origin+bedOffset,tip+bedOffset,width);
            else{
                growth.Add(origin+bedOffset,halfway+bedOffset,width);
                growth.Add(halfway+bedOffset,tip+bedOffset,width);
            }
        }
        for(int j=0;j<=sections;j++){
            float f=j/(float)sections;
            float sway=.076f*Mathf.Sin(phase+f*6)*f;
            var a=origin+Vector3.up*(height*f*(1-.35f*curve*f))+d*height*(curve*f*f+sway);
            var tangent=(Vector3.up*(1-.7f*curve*f)+d*(2*f*curve)).normalized;
            var across=Quaternion.AngleAxis(38*Mathf.Sin(phase+f*3.5f),tangent)*side;
            var normal=Vector3.Cross(across,tangent).normalized;
            float span=width*(.027f+Mathf.Pow(Mathf.Sin(f*3.139f),.69f));
            for(int s=-1;s<=1;s++){
                var point=a+across*(s*span)+normal*((s==0?.28f:.083f*Mathf.Sin(phase+f*13+s))*span);
                var n=(normal+.41f*s*across).normalized;
                int l=Point(point,n,leaf*(.43f+.64f*f)*(s==0?1.07f:.91f),3);
                uv[l]=new Vector2(3,-1-Mathf.Max(0,point.y-origin.y));
                grain[l]=new Vector2(origin.x,origin.z);
                if(j==0||s==-1)continue;
                Face(l-4,l-3,l,false);Face(l-4,l,l-1,false);
            }
        }
    }
    // An elliptical cross-section tapers from the gills to a narrow caudal
    // peduncle. The tail shares its spine with the body as it flexes.
    public void ReefFish(Vector3 extent,Color back,Color belly,int rings,int radial){
        int first=p.Count;
        for(int j=0;j<=rings;j++){
            float s=j/(float)rings;
            float z=1-2*s;
            float r=Mathf.Pow(Mathf.Sin(s*3.14f),.72f)*(.47f+1.07f*(1-s))+.043f;
            for(int k=0;k<radial;k++){
                float a=k*Mathf.PI*2/radial;
                float x=Mathf.Cos(a),y=Mathf.Sin(a);
                var n=new Vector3(x/extent.x,y/extent.y,z/extent.z).normalized;
                var tint=Color.Lerp(belly,back,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.58f,.41f,y)));
                if(j==rings/3||j==rings/2||j==2*rings/3)tint*=.63f;
                var pos=Vector3.Scale(extent,new Vector3(x*r,y*r,z));
                Point(pos,n,tint,6);
            }
        }
        for(int k=0;k<radial;k++){
            int a=first+k,b=first+(k+1)%radial;
            if(k>0&&k<radial-1)Face(first,a,b,false);
            for(int j=0;j<rings;j++,a+=radial,b+=radial){
                Face(a,a+radial,b,false);Face(b,a+radial,b+radial,false);
            }
            if(k>0&&k<radial-1)Face(first+rings*radial,b,a,false);
        }
        for(int k=-1;k<=1;k+=2){
            var root=-Vector3.forward*extent.z*.86f;
            var tip=Vector3.Scale(extent,new Vector3(0,k*.79f,-1.54f));
            var notch=-Vector3.forward*extent.z*1.31f;
            var fin=Vector3.Scale(extent,new Vector3(0,k*.21f,-1.07f));
            Quad(root,fin,tip,notch,back,6);
        }
    }
    public void Swell(){
        const int side=145;
        int first=p.Count;
        for(int z=0;z<side;z++)for(int x=0;x<side;x++){
            int i=Point(new Vector3((x-72)*1.75f,0,(z-72)*1.75f),Vector3.up,Color.white,9);
            if(i-first>=side&&x>0){
                Face(i-side-1,i-1,i,false);Face(i-side-1,i,i-side,false);
            }
        }
    }
}

public sealed partial class DeepSea {
    static readonly int[] Sand={0xc4b994,0xcdb589,0xa6a28a,0xdbc4ad,0xb6a275,0xa5a6a4,0xb5ad8f};
    void Basin(ForestMesh m){
        var sand=C(Sand[isle]);
        m.SeaBed(110,Ground,sand,stone);
        // Low banks mark the two outer shoulders. Leave both ends of the
        // tunnel open and the entire belt of keepsakes free of rock piles.
        for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++){
            float angle=(i-2)*.46f+m.Range(-.14f,.14f);
            var outward=new Vector3(side*Cos(angle),0,Sin(angle));
            var tangent=Vector3.Cross(outward,Y);
            var q=outward*m.Range(71,81);
            float r=m.Range(3.7f,6.2f);
            // Keep the whole bank and its loose talus together. Leave both
            // ends of the spring court free even on the shortest radius.
            if(InGarden(q,2.44f*r))q=outward*84;
            for(int j=-1;j<=1;j++){
                var foot=q+tangent*(j*r*m.Range(.82f,1.34f));
                var b=Bottom(foot.x,foot.z);
                float width=r*(j==0?1:m.Range(.32f,.68f)),cut=width*.74f;
                float height=width*m.Range(.42f,.95f);
                m.FootShade(b,width*1.42f);
                m.Outcrop(b-Y*cut,width,cut+height,stone*m.Range(.79f,1.26f),isle,true);
            }
            // Keep the talus with its parent reef. Neither the approach
            // nor the paths to the six keepsakes need loose rock piles.
            for(int k=0;k<6;k++){
                var a=q+r*(tangent*m.Range(-1,1)-outward*m.Range(.85f,1.4f));
                var b=Bottom(a.x,a.z);
                float size=m.Range(.12f,.38f);
                m.Outcrop(b-Y*.32f*size,size,size*m.Range(.55f,.97f),Color.Lerp(stone,sand,m.Range(.04f,.62f)),isle,false);
            }
        }
        m.Oval(Y*-32,new Vector3(187,164,187),Color.white,8,32,20);
        m.Swell();
    }
}
