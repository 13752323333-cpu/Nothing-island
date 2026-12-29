using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Controls are in units of the island radius. Structural ribs are built
// with the solid ledge. Inlay, leaves and silk go in its existing trim pass.
public sealed partial class SkyIslands {
    Transform rotor;
    WaterBody gear;
    float previousWind;
    bool spinning;
    internal void TurnMill(Vector3 p,float t,Vector3? guest){
        if(!rotor || !rotor.gameObject.activeInHierarchy)return;
        var center=rotor.position;
        float dt=t-previousWind;
        previousWind=t;
        float gap=(center-p).sqrMagnitude;
        if(guest.HasValue)gap=Min(gap,(center-guest.Value).sqrMagnitude);
        if(gap>300*300){spinning=false;return;}
        if(!spinning){gear.Reset();spinning=true;return;}
        if(dt<=0)return;
        // Move from the last accepted turn, so the wheel never has to
        // catch up to the clock after a flyer blocks the next blade.
        dt=Min(dt,.1f);
        var turn=rotor.rotation*Quaternion.AngleAxis(dt*(14+3*Sin(t*.81f)),Ahead);
        if(gap<14*14 && !gear.TurnTo(turn,p,guest))return;
        rotor.rotation=turn;
        if(gap<14*14)Physics.SyncTransforms();
    }
    sealed class Landmark {
        readonly SkyIslands host;
        readonly Dyes dyes;
        readonly Vector3 origin;
        readonly float r;
        readonly bool trim;
        readonly Color gold,ink,light,glaze,ivory,alloy;
        int cast;
        public Landmark(SkyIslands garden,int i,Vector3 cell,bool detail,bool wheel=false){
            host=garden;trim=detail;r=Radii[i];
            origin=cell+Ahead*(r*(i==11?.579f:.439f));
            dyes=Pigment(i);
            ink=dyes.ink;light=dyes.light;gold=garden.gold;alloy=garden.bronze;
            ivory=C(0xffe6b8);glaze=Color.Lerp(ink,light,.43f);
            if(wheel)return;
            if(!trim)Array.Clear(host.shadows,0,host.shadows.Length);
            switch(i){
                case 0: TwinPiers();break;
                case 1: Sails();break;
                case 2: Shell();break;
                case 3: Crossing();break;
                case 4: Strings();break;
                case 5: Mill();break;
                case 6: Beacon();break;
                case 7: Dew();break;
                case 8: Grain();break;
                case 9: Combers();break;
                case 10: Sunset();break;
                case 11: StarGlass();break;
                case 12: Wisteria();break;
                case 13: Moon();break;
            }
        }
        Vector3 P(float x,float h,float z=0)=>origin+new Vector3(x,h,z)*r;
        // Negative radii denote overhanging elements without a grounded base.
        void Shadow(Vector3 p,float h,float width){
            if(!trim && cast<host.shadows.Length)host.shadows[cast++]=new Vector4(p.x,p.z,h*r,width*r);
        }
        void Rod(Vector3 a,Vector3 b,float w,float v,Color c,float kind=Brass,int count=6)=>
            host.Spire(a,b,w*r,v*r,c,count,kind);
        void Base(Vector3 foot,float height,float width){
            float w=width*r;
            Vector3 At(float u)=>foot+Up*(r*height*u);
            if(trim){
                Rod(At(.13f),At(.18f),width*1.13f,width*1.1f,gold);
                Rod(At(.9f),At(.933f),width,width,gold);
                for(int k=0;k<6;k++){
                    var d=Circle(k*Tau/6);
                    var side=Vector3.Cross(d,Up)*w*.18f;
                    var center=At(.46f)+d*w*.841f;
                    host.Band(At(.21f)+d*w*.91f,center+side,At(.78f)+d*w*.77f,center-side,light,Glow);
                }
                return;
            }
            Shadow(foot,height,width);
            Rod(foot-Up*.09f,At(.13f),width*1.24f,width*1.13f,dyes.cliff,Basalt,12);
            Rod(At(.125f),At(.84f),width*.948f,width*.78f,ink,Porcelain,12);
            Rod(At(.84f),At(.93f),width*.8f,width*1.04f,alloy,Brass,12);
            Rod(At(.93f),At(1),width*1.035f,width*.9f,glaze,Porcelain,12);
        }
        // Parallel transport around a planar curve. Continuous rings and two
        // end faces avoid a stack of discs inside a fly-through arch.
        void Bend(Func<float,Vector3> path,Vector3 axis,float w,float v,Color color,float kind,int steps,int sides=6){
            Vector3 previous=path(0);
            Vector3 across=Vector3.Cross(axis,path(.004f)-previous).normalized*w*r;
            float depth=w*r;
            for(int k=1;k<=steps;k++){
                float u=(float)k/steps;
                var q=path(u);
                var tangent=path(Min(u+.004f,1))-path(u-.004f);
                float size=Lerp(w,v,u)*r;
                var side=Vector3.Cross(axis,tangent).normalized*size;
                Vector3 At(float a,bool end)=>(end?q:previous)+(end?side:across)*Cos(a)
                    +axis*((end?size:depth)*Sin(a));
                for(int j=0;j<sides;j++){
                    float a=j*Tau/sides,b=(j+1)*Tau/sides;
                    var p0=At(a,false);var p1=At(b,false);
                    var p2=At(b,true);var p3=At(a,true);
                    host.Band(p0,p1,p2,p3,color,kind);
                    if(k==1)host.Tri(previous,p1,p0,color,kind);
                    if(k==steps)host.Tri(q,p3,p2,color,kind);
                }
                previous=q;across=side;depth=size;
            }
        }
        void Bow(Vector3 a,Vector3 control,Vector3 b,float w,float v,Color color,float kind=Porcelain,int n=10){
            var normal=Vector3.Cross(control-a,b-a);
            if(normal.sqrMagnitude<.0001f){Rod(a,b,w,v,color,kind);return;}
            Bend(t=>Vector3.Lerp(Vector3.Lerp(a,control,t),Vector3.Lerp(control,b,t),t),
                normal.normalized,w,v,color,kind,n);
        }
        void Ring(Vector3 p,Vector3 a,Vector3 b,float radius,float width,Color col,float kind=Brass,int n=32)=>
            Bend(t=>p+(a*Cos(t*Tau)+b*Sin(t*Tau))*(radius*r),
                Vector3.Cross(a,b).normalized,width,width,col,kind,n);
        void Drop(Vector3 mid,float wide,float bottom,float top,Color color,float kind=Glow,int count=8){
            // Convex curved lower cup and a longer taper up to the hanger.
            Vector3 V(int j,float y,float s)=>mid+Up*(y*r)+Circle(j*Tau/count)*(s*wide*r);
            for(int k=0;k<count;k++){
                var a=V(k,-.68f*bottom,.77f);var b=V(k+1,-.68f*bottom,.77f);
                var c=V(k,0,1);var d=V(k+1,0,1);
                var e=V(k,top*.42f,.68f);var f=V(k+1,top*.42f,.68f);
                host.Tri(mid-Up*(bottom*r),a,b,color*.78f,kind);
                host.Band(a,c,d,b,color*.88f,kind);
                host.Band(c,e,f,d,color,kind);
                host.Tri(e,mid+Up*(top*r),f,Color.Lerp(color,Color.white,.28f),kind);
            }
        }
        void Charm(Vector3 hook,float distance,float width){
            var center=hook-Up*(distance*r);
            Rod(hook,center+Up*(width*r),.0037f,.0022f,gold,Brass,4);
            Drop(center,width,width*1.64f,width*1.1f,light);
            Rod(center+Up*(width*.78f*r),center+Up*(width*1.28f*r),width*.85f,width*.32f,alloy);
            Rod(center-Up*(width*1.45f*r),center-Up*(width*2.12f*r),width*.41f,.001f,gold);
        }
        void Blade(Vector3 a,Vector3 b,Vector3 span,Vector3 bulge,Color color,float kind=Fold){
            var shoulder=Vector3.Lerp(a,b,.46f);
            var m=shoulder+bulge*r;
            var left=shoulder-span*r;var right=shoulder+span*r;
            host.Tri(a,left,m,color*.77f,kind);
            host.Tri(a,m,right,color*.96f,kind);
            host.Tri(m,left,b,color,kind);
            host.Tri(m,b,right,Color.Lerp(color,ivory,.17f),kind);
        }
        void Star(Vector3 p,float scale,Color tint,int n=8){
            for(int j=0;j<n;j++){
                var d=Dial(j*Tau/n);
                var side=Vector3.Cross(d,Back);
                Blade(p,p+d*r*scale*(j%2==0?1:.51f),side*scale*.147f,Back*.089f*scale,tint,Glow);
            }
            Drop(p,.147f*scale,.21f*scale,.24f*scale,ivory);
        }
        void TwinPiers(){
            for(int s=-1;s<=1;s+=2){
                var foot=P(s*.41f,0,-.21f);
                float height=s==1?.69f:.99f;
                Shadow(foot,height,.155f);
                host.Beacon(foot,r,r*height,trim);
                var wing=P(s*.064f,.54f);
                if(!trim){
                    Bow(foot+Up*(.214f*r),P(s*.23f,.29f),wing,.046f,.017f,ink);
                    continue;
                }
                Charm(wing,.124f,.035f);
                for(int j=0;j<5;j++){
                    var p=foot+Up*(.24f+.053f*j)*r;
                    Blade(p,p+(Right*s*(.21f-.024f*j)+Up*.19f)*r,Up*.042f,Back*.028f,glaze);
                }
            }
            if(trim){
                Ring(P(0,.776f),Right,Up,.168f,.012f,gold);
                Star(P(0,.776f),.142f,light);
            }
        }
        void Sails(){
            // Two rigid luffs frame wind-filled cloth. Taper each panel
            // separately so the battens meet both edges of the sail.
            for(int i=0;i<2;i++){
                int side=i==0?1:-1;
                float h=i==0?1.26f:.873f;
                var foot=P(-side*.066f,0,i*.22f-.05f);
                Base(foot,.163f,.071f);
                var top=foot+Up*(h*r);
                if(!trim){
                    Rod(foot,top,.027f,.014f,ink,Porcelain);
                    Rod(foot+Up*.22f*r,foot+(Right*side*.51f+Up*.31f)*r,.018f,.011f,alloy);
                    continue;
                }
                var corner=foot+(Right*side*.51f+Up*.31f)*r;
                Rod(top,corner,.004f,.004f,gold,Brass,4);
                Drop(top,.041f,.051f,.149f,light);
                Vector3 Cloth(int j,int k){
                    float u=j/7f,t=k/8f;
                    float edge=.47f*(1-u*.91f);
                    var p=foot+Up*(r*Lerp(.221f+.091f*t,h-.076f,u));
                    return p+r*(Right*side*t*edge+Back*(.161f-.093f*u)*Sin(PI*t));
                }
                for(int j=0;j<7;j++){
                    for(int k=0;k<8;k++){
                        var a=Cloth(j,k);var b=Cloth(j,k+1);
                        int first=host.points.Count;
                        host.Band(a,b,Cloth(j+1,k+1),Cloth(j+1,k),
                            j==0||j==5?gold:i==0?ink:ivory,Silk);
                        for(int n=first;n<host.uv.Count;n++){
                            int vertex=n-first;
                            float u=vertex==0 || vertex==1 || vertex==3?j:j+1;
                            float v=vertex==1 || vertex==2 || vertex==4?k+1:k;
                            host.uv[n]=new Vector2(Silk,.35f*Abs(Sin(PI*u*.5f))*Sin(PI*v/8));
                        }
                        if(j%2==0)Rod(a,b,.0039f,.0039f,alloy,Brass,4);
                    }
                }
                Charm(corner,.16f,.026f);
            }
        }
        void Shell(){
            var hub=P(-.03f,.50f);
            Base(P(.077f,0),.163f,.181f);
            Vector3 Whorl(float t){
                float a=-PI*.31f+t*PI*3.6f;
                return hub+Dial(a)*r*(.058f+.417f*t);
            }
            if(!trim){
                Bend(Whorl,Ahead,.039f,.106f,glaze,Porcelain,42,7);
                Shadow(hub,.67f,-.34f);
                return;
            }
            Bend(t=>Whorl(t)+Back*r*(.039f+.067f*t),Ahead,.009f,.019f,gold,Brass,50,5);
            Drop(hub,.106f,.119f,.18f,light);
            for(int k=2;k<=19;k++){
                float u=k/20f;
                var q=Whorl(u);
                var d=(q-hub).normalized;
                var side=Vector3.Cross(d,Ahead);
                Blade(q,q+d*(.1f+.23f*u)*r+side*.119f*r,side*.061f,Back*.067f,Color.Lerp(ink,light,u));
            }
        }
        void Crossing(){
            for(int s=-1;s<=1;s+=2){
                var foot=P(s*.438f,0);
                Base(foot,.59f,.079f);
                if(!trim){
                    Rod(foot+Up*r*.51f,foot+Up*r*.79f,.073f,.044f,ink,Porcelain,10);
                    continue;
                }
                Charm(P(s*.612f,.72f),.24f,.054f);
                for(int k=0;k<4;k++)Rod(P(.438f*s,.658f+.033f*k),P(.438f*s,.67f+.033f*k),.063f,.061f,gold);
            }
            Vector3 Beam(float u,float height,float z){
                float d=2*u-1;
                return P(d*.73f,height+.178f*d*d*d*d,z);
            }
            if(!trim){
                Bend(t=>Beam(t,.701f,0),Ahead,.058f,.057f,ink,Porcelain,20);
                Rod(P(-.47f,.556f),P(.47f,.556f),.031f,.031f,glaze,Porcelain,8);
                Shadow(P(0,0),.7f,-.111f);
                return;
            }
            for(int j=0;j<2;j++){
                float z=j==0?.159f:-.159f;
                Bend(t=>Beam(t,.745f,z),Ahead,.021f,.021f,gold,Brass,20);
                for(int k=0;k<24;k++){
                    var a=Beam(k/24f,.745f,z);var b=Beam((k+1)/24f,.745f,z);
                    var c=Beam((k+1)/24f,.851f,0);var d=Beam(k/24f,.851f,0);
                    host.Band(a,b,c,d,k%3==0?glaze:ink,Porcelain);
                    Rod(a,d,.006f,.006f,alloy,Brass,4);
                }
            }
            Ring(P(0,.633f,-.08f),Right,Up,.117f,.017f,gold);
            Star(P(0,.633f,-.08f),.096f,light);
        }
        void Strings(){
            var start=P(0,.178f);
            Base(P(0,0),.187f,.19f);
            for(int s=-1;s<=1;s+=2){
                var top=P(s*.341f,1.084f+s*.137f);
                if(!trim){
                    Bow(start,P(s*.598f,.304f),top,.084f,.034f,ink,Porcelain,18);
                    Shadow(top,.721f,-.097f);
                    continue;
                }
                host.Gem(top,.057f*r,.077f*r,.258f*r,7);
                Bow(start+Back*.087f*r,P(s*.598f,.304f,-.05f),top+Back*.035f*r,.013f,.009f,gold,Brass,18);
            }
            if(!trim){
                Rod(P(-.352f,.82f),P(.352f,1.097f),.037f,.036f,alloy);
                return;
            }
            for(int k=-5;k<=5;k++){
                float u=.049f*k;
                var root=P(u*.831f,.201f+.151f*Abs(k)/5f);
                var high=P(u,.959f+.387f*u);
                Rod(root,high,.0039f,.0024f,ivory,Glow,4);
                Drop(Vector3.Lerp(root,high,.26f+.24f*Cos(k*.9f)),.017f,.018f,.041f,light,Glow,5);
            }
        }
        void Mill(){
            var foot=P(0,0);
            Base(foot,.27f,.193f);
            var hub=P(0,.804f,-.224f);
            if(!trim){
                Rod(P(0,.24f),P(0,.934f),.15f,.091f,ivory,Marble,10);
                Rod(P(0,.911f),P(0,1.163f),.18f,.006f,ink,Porcelain,10);
                Rod(hub-Back*.24f*r,hub+Back*.029f*r,.093f,.091f,alloy,Brass,10);
                Shadow(foot,.93f,.131f);
                return;
            }
            Ring(P(0,.911f),Right,Ahead,.18f,.011f,gold);
            for(int k=0;k<8;k++){
                var d=Circle(k*Tau/8);
                Blade(P(0,.391f)+d*r*.136f,P(0,.651f)+d*r*.111f,
                    Vector3.Cross(d,Up)*.024f,d*.021f,ink);
                if(d.z>-.2f)Charm(P(0,.911f)+d*.171f*r,.145f,.019f);
            }
        }
        internal static void Rotor(SkyIslands host,Transform gauge){
            const int mill=5;
            var painter=new Landmark(host,mill,Ledges[mill],true,true);
            painter.Wheel();
            host.rotor=host.Flush("Windmill vanes",true);
            host.rotor.position=painter.P(0,.804f,-.224f);
            host.gear=new WaterBody(host.rotor,WaterBody.Gauge(gauge),Radii[mill]*.602f,
                IslandContact.MovingLayer);
        }
        void Wheel(){
            Rod(Ahead*.019f*r,Back*.099f*r,.098f,.081f,alloy,Brass,10);
            for(int k=0;k<5;k++){
                var d=Dial(k*Tau/5+.411f);
                var w=Vector3.Cross(d,Back);
                Rod(Vector3.zero,d*.581f*r,.033f,.019f,alloy);
                for(int j=0;j<6;j++){
                    Vector3 Panel(int row,int side){
                        float u=row/6f;
                        return r*(d*(.168f+.393f*u)+w*((.062f+.087f*u)*side)+
                            Back*(side*.052f*(1-u)+.022f));
                    }
                    var a=Panel(j,0);var b=Panel(j,1);
                    var c=Panel(j+1,1);var e=Panel(j+1,0);
                    var offset=Ahead*.003f*r;
                    var cloth=j==1||j==4?ink:ivory;
                    host.Band(a,b,c,e,cloth,Silk);
                    host.Band(e+offset,c+offset,b+offset,a+offset,cloth*.93f,Silk);
                    host.Band(b,b+offset,c+offset,c,alloy,Brass);
                    Rod(a,b,.006f,.004f,alloy,Brass,4);
                }
                Drop(d*.548f*r,.033f,.039f,.059f,light);
            }
            Star(Back*.109f*r,.134f,light);
        }
        void Beacon(){
            Base(P(0,0),.39f,.22f);
            var basin=P(0,.44f);
            if(!trim){
                Rod(P(0,.358f),basin,.19f,.32f,alloy,Brass,12);
                Rod(basin,P(0,.487f),.319f,.293f,glaze,Porcelain,12);
                Shadow(basin,.84f,-.22f);
            }else{
                Ring(basin,Right,Ahead,.318f,.019f,gold);
                Ring(P(0,.488f),Right,Ahead,.297f,.011f,ivory,Glow);
            }
            for(int j=0;j<11;j++){
                var d=Circle(j*Tau/11);
                var side=Vector3.Cross(d,Up);
                var start=basin+d*r*.191f;
                var end=P(0,.73f+.51f*Variation(j))+side*.093f*r+d*(j%2==0?.15f:.29f)*r;
                if(!trim){
                    Bow(start,start+d*.084f*r+Up*.28f*r,end,.077f,.003f,
                        j%2==0?light:C(0xde541c),Glow);
                }else{
                    Blade(start,end+d*.13f*r,side*.081f,d*.055f,j%2==0?gold:ink);
                    Drop(end+Up*.066f*r,.022f,.04f,.097f,ivory);
                }
            }
        }
        void Dew(){
            var p=P(0,.485f);
            if(!trim){
                Shadow(p,.55f,-.23f);
                Drop(p,.176f,.211f,.361f,light,Crystal,16);
            }else{
                Ring(p-Up*.049f*r,Right,Ahead,.181f,.007f,ivory,Glow);
                Drop(p+Back*.164f*r+Up*.043f*r,.039f,.044f,.086f,ivory);
            }
            for(int s=-1;s<=1;s+=2){
                var root=P(s*.216f,0);
                Base(root,.124f,.079f);
                if(!trim){
                    Bow(root+Up*.093f*r,P(s*.612f,.396f),P(0,1.061f),.084f,.017f,glaze);
                    Shadow(P(.29f*s,0),.717f,.087f);
                    continue;
                }
                Bow(P(s*.216f,.093f,-.082f),P(s*.612f,.396f,-.063f),P(0,1.061f,-.02f),
                    .013f,.008f,ivory,Glow);
                for(int j=0;j<6;j++){
                    var d=Circle(j*.88f*s+.34f);
                    var side=Vector3.Cross(d,Up);
                    Blade(root+Up*.059f*r,root+r*(d*.253f+Up*(.167f+.183f*Variation(j))),
                        side*.067f,Up*.041f,Color.Lerp(ink,light,j*.17f));
                }
            }
            if(trim){
                Rod(P(0,1.05f),P(0,.802f),.009f,.004f,gold);
                Star(P(0,1.051f,-.029f),.16f,light);
            }
        }
        void Grain(){
            for(int k=-2;k<=2;k++){
                float h=1.218f-.246f*Abs(k)+.063f*Sin(3.7f*k);
                var root=P(k*.126f,.014f,k%2*.107f);
                Vector3 Stalk(float u)=>root+r*(Up*(u*h)+Right*(k*.127f*u*u+.056f*u*Cos(k)));
                if(!trim){
                    Shadow(root,h*.87f,.093f);
                    Bend(Stalk,Ahead,.023f,.013f,alloy,Brass,10);
                    Rod(root-Up*.051f*r,root+Up*r*.104f,.069f,.047f,ink,Porcelain,8);
                    continue;
                }
                for(int j=0;j<10;j++){
                    var a=Stalk(.51f+.051f*j);
                    var d=j%2==0?Right:-Right;
                    var tip=Stalk(.608f+.051f*j)+r*d*(.092f-.0046f*j);
                    var c=j%2==0?gold:light;
                    Blade(a,tip,Right*.034f,Back*.039f,c);
                    Blade(tip,a,Right*.034f,Ahead*.039f,c);
                    Rod(tip,tip+(d*.035f+Up*.127f)*r,.004f,.001f,ivory,Glow,4);
                }
                for(int s=-1;s<=1;s+=2){
                    Blade(Stalk(.153f),Stalk(.542f)+r*Right*(s*.177f),
                        Vector3.Cross(Up+Right*(s*.44f),Ahead)*.042f,Back*.038f,glaze);
                }
                Drop(Stalk(1),.031f,.091f,.182f,ivory);
                if(Abs(k)==2)Charm(Stalk(.728f),.36f,.024f);
            }
        }
        void Combers(){
            for(int k=0;k<3;k++){
                int s=k==1?-1:1;
                float h=k==0?1:k==1?.681f:.45f;
                var hub=P(k==0?-.117f:k==1?.37f:-.408f,.57f*h,.21f-.212f*k);
                Vector3 Spiral(float u){
                    float a=PI*(-.47f+u*1.42f);
                    var arm=Right*(s*Cos(a))+Up*Sin(a);
                    return hub+arm*(r*h*(.571f-.436f*u));
                }
                if(!trim){
                    Bend(Spiral,Ahead,.105f*h,.021f,ink,Porcelain,29,8);
                    Shadow(Spiral(.08f),h*.81f,.151f*h);
                    continue;
                }
                for(int j=0;j<3;j++){
                    float scale=j*.037f-.041f;
                    Vector3 Strip(float f)=>Spiral(f)+r*Back*(.104f*h*(1-f)+.02f*f)+
                        (Spiral(f)-hub).normalized*(scale*r*h);
                    Bend(Strip,Ahead,h*.012f,h*.007f,j==1?light:ivory,j==1?Glow:Brass,29,4);
                }
                for(int j=0;j<19;j++){
                    var q=Spiral(.31f+.024f*j);
                    var d=(q-hub).normalized;
                    var across=Vector3.Cross(d,Back);
                    float length=(.126f+.158f*Variation(j))*h;
                    Blade(q,q+r*(d*length+across*.158f*h),across*.048f*h,Back*.079f*h,
                        Color.Lerp(glaze,ivory,j*.047f));
                    Drop(q+r*(d*length+across*.158f*h),.018f,.029f,.026f,ivory);
                }
                Drop(hub,.095f*h,.093f*h,.128f*h,ivory);
            }
        }
        void Sunset(){
            var disk=P(0,.494f);
            Base(P(0,0),.16f,.211f);
            if(!trim){
                Rod(disk+Ahead*.087f*r,disk- Ahead*.054f*r,.283f,.272f,light,Glow,24);
                Ring(disk,Right,Up,.329f,.029f,ink,Porcelain);
                Shadow(disk,.731f,-.309f);
                Rod(P(0,.13f),P(0,.254f),.086f,.067f,alloy);
                return;
            }
            Ring(disk+Back*.071f*r,Right,Up,.273f,.013f,gold);
            for(int k=-7;k<=7;k++){
                var dir=Dial(PI*.5f+k*.237f);
                var side=Vector3.Cross(dir,Back);
                var foot=disk+dir*(.301f*r);
                float reach=k%2==0?.721f:.521f;
                var end=disk+dir*r*reach;
                var oil=Color.Lerp(ink,light,(7-Abs(k))*.134f);
                Blade(foot,end,side*.062f,Back*.081f,oil);
                Blade(foot+Back*.018f*r,end+Back*.02f*r,side*.026f,Back*.092f,k%2==0?gold:ivory,Glow);
                if(Abs(k)>4 && k%2!=0)Charm(end,.234f,.032f);
            }
            for(int k=0;k<3;k++){
                float w=.25f-k*.043f;
                Rod(P(-w,.41f-.066f*k,-.061f),P(w,.41f-.066f*k,-.061f),.017f,.013f,ink,Porcelain);
            }
        }
        void StarGlass(){
            var pinch=P(0,.528f);
            Base(P(0,0),.115f,.261f);
            if(!trim){
                Rod(P(0,.124f),P(0,.321f),.214f,.008f,gold,Sand,16);
                Rod(P(0,.115f),P(0,.137f),.33f,.283f,ink,Porcelain,16);
                Rod(P(0,.92f),P(0,.97f),.284f,.338f,ink,Porcelain,16);
                Rod(P(0,.97f),P(0,.994f),.338f,.301f,alloy,Brass,16);
                Shadow(pinch,.969f,-.239f);
            }else{
                Ring(P(0,.95f),Right,Ahead,.334f,.016f,light,Glow,24);
                Ring(P(0,.812f),Right,Ahead,.232f,.006f,gold);
                Ring(pinch,Right,Ahead,.043f,.012f,ivory,Glow,16);
                Star(P(0,1.127f),.234f,ivory);
                Ring(P(0,.892f),Right,Ahead,.269f,.009f,gold);
                // A waist and two curved shoulders confine a moving
                // stream of grains. Only the stepped base is solid.
                for(int s=-1;s<=1;s+=2){
                    Vector3 Axis(float v)=>pinch+Up*(s*.383f*r*v);
                    float Width(float v)=>.024f+.228f*v*v;
                    for(int n=0;n<8;n++){
                        float a=n*.125f,b=a+.125f;
                        if(s==1 && n<=6){
                            for(int j=0;j<16;j++){
                                Vector3 G(int k,float f)=>Axis(f)+Circle(Tau*k/16)*(Width(f)*r);
                                host.Band(G(j,a),G(j,b),G(j+1,b),G(j+1,a),
                                    Color.Lerp(alloy,light,b),Sand);
                            }
                        }
                        if(n==2 || n==6)Ring(Axis(a),Right,Ahead,Width(a),.005f,light,Glow,16);
                    }
                }
                for(int k=0;k<95;k++){
                    float size=.0031f+.0031f*Variation(k);
                    var p=pinch+Circle(2.4f*k)*r*.021f*Variation(k*7);
                    int first=host.points.Count;
                    Drop(p,size,.009f,.007f,k%4==0?ivory:gold,GrainDust,4);
                    for(int n=first;n<host.uv.Count;n++)
                        host.uv[n]=new Vector2(GrainDust,-(k+.5f)/95);
                }
            }
            for(int j=0;j<10;j++){
                var d=Circle((j+.5f)*Tau/10);
                var baseAt=P(0,.109f)+d*.304f*r;
                if(!trim){
                    if(j%2!=0)continue;
                    Bow(baseAt,pinch+d*.423f*r,P(0,.942f)+d*.304f*r,.027f,.022f,ink);
                    Shadow(baseAt,.937f,.044f);
                    continue;
                }
                for(int s=-1;s<=1;s+=2){
                    Bow(pinch+d*.027f*r,pinch+(d*.014f+Up*(s*.283f))*r,
                        pinch+(d*.264f+Up*(s*.394f))*r,.007f,.012f,gold,Brass);
                }
                if(j%2==0)Star(pinch+d*.369f*r,.09f,light);
            }
        }
        void Wisteria(){
            for(int s=-1;s<=1;s+=2){
                var foot=P(s*.408f,0);
                Base(foot,.21f,.106f);
                if(!trim){
                    Bow(foot+Up*(r*.15f),P(s*.478f,.812f),P(-s*.086f,.984f),.091f,.032f,ink,Marble,14);
                    Bow(P(s*.413f,.374f),P(s*.49f,.79f),P(s*.691f,.831f),.046f,.017f,ink,Marble);
                    Shadow(foot,.844f,.146f);
                    Shadow(P(s*.137f,.912f),.91f,-.202f);
                    continue;
                }
                Bow(P(s*.408f,.158f,-.088f),P(s*.478f,.817f,-.064f),P(-s*.086f,.984f,-.037f),.02f,.01f,alloy,Brass);
            }
            if(!trim)return;
            for(int s=-1;s<=1;s+=2)
                Bow(P(-.681f,.818f,.072f*s),P(0,1.093f,-.078f*s),P(.681f,.818f,.072f*s),.032f,.024f,ink);
            for(int j=-12;j<=12;j++){
                int count=4+RoundToInt(8*Variation(j));
                if(Abs(j)<5)count=4+Abs(j);
                var hook=P(j*.056f,.978f-.132f*Abs(j)/12,.106f*Sin(3.6f*j));
                float u=(j+12)/24f;
                var support=P(j*.056f,.818f+.55f*u*(1-u),.07f*Sign(hook.z-origin.z)*(1-2*u*(1-u)));
                Rod(hook,support,.009f,.015f,ink,Porcelain,5);
                var end=hook-Up*(count*.045f*r);
                Rod(hook,end,.004f,.002f,gold,Brass,4);
                for(int n=0;n<7;n++){
                    var d=Circle(n*2.4f+j);
                    Blade(hook,hook+(d*.16f+Up*(.056f+.081f*Variation(j+n)))*r,
                        Vector3.Cross(d,Up)*.058f,Up*.051f,Color.Lerp(ink,C(0x79a181),Variation(n)));
                }
                int start=host.points.Count;
                for(int n=0;n<count;n++){
                    var at=Vector3.Lerp(hook,end,(float)n/count);
                    for(int k=0;k<3;k++){
                        var d=Circle(k*Tau/3+n*.962f);
                        var side=Vector3.Cross(d,Up);
                        float f=(float)n/count;
                        var tip=at+r*(d*(.061f-.041f*f)-Up*.093f);
                        Blade(at,tip,side*(.037f-.017f*f),d*.019f,Color.Lerp(C(0x8647ae),C(0xffddfd),f),Fold);
                    }
                }
                for(int k=start;k<host.uv.Count;k++){
                    float weight=InverseLerp(hook.y,end.y,host.points[k].y);
                    host.uv[k]=new Vector2(Fold,weight*weight*.54f);
                }
                if(j%3==0)Charm(end,.129f,.019f);
            }
        }
        void Moon(){
            var hub=P(0,.463f);
            if(!trim){
                Ring(hub,Right,Up,.488f,.071f,ink,Porcelain,40);
                for(int s=-1;s<=1;s+=2){
                    Shadow(P(s*.434f,.012f),.723f,.073f);
                    Bow(P(s*.29f,0),P(s*.641f,.079f),P(s*.739f,.5f),.101f,.012f,glaze,Porcelain);
                }
                Shadow(hub,.921f,-.102f);
                return;
            }
            for(int s=-1;s<=1;s+=2){
                Ring(hub+Ahead*(s*r*.065f),Right,Up,.48f,.016f,ivory,Glow,40);
                Ring(hub+Ahead*(s*r*.064f),Right,Up,.526f,.011f,gold,Brass,40);
                for(int n=0;n<9;n++){
                    var foot=P(s*(.358f+.029f*n),.062f+.027f*n,-.087f);
                    var reach=(Right*(s*(.23f-.011f*n))+Up*(.153f+.032f*n))*r;
                    Blade(foot,foot+reach,Vector3.Cross(reach,Ahead).normalized*.052f,Back*.038f,
                        Color.Lerp(glaze,ivory,n*.117f));
                }
            }
            for(int j=0;j<32;j++){
                var d=Dial(j*Tau/32);
                var p=hub+d*r*.427f+Back*r*.051f;
                var side=Vector3.Cross(d,Ahead)*.029f;
                Blade(p,p+d*.111f*r,side,Back*.049f,j%4==0?light:gold);
                if(j>2 && j<14 && j%2==0)Charm(p,.091f+.061f*Variation(j),.021f);
            }
            Star(P(0,1.04f),.121f,light);
        }
    }
}
