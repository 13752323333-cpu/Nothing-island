using UnityEngine;
using static UnityEngine.Mathf;

// Frame the actual prop in its own light. No second collection scene, actor
// movement, inventory change or progress flag is needed to look at it.
internal readonly struct RelicView {
    public readonly Vector3 center,direction,rearOffset;
    public readonly float reach,height;
    internal RelicView(Vector3 center,Vector3 towardEye,float reach,float height,Vector3 rearOffset=default){
        this.center=center;direction=towardEye.normalized;
        this.reach=reach;this.height=height;this.rearOffset=rearOffset;
    }
    internal static RelicView Interpolate(RelicView a,RelicView b,float v)=>
        new RelicView(Vector3.Lerp(a.center,b.center,v),Vector3.Slerp(a.direction,b.direction,v),
            Lerp(a.reach,b.reach,v),Lerp(a.height,b.height,v),Vector3.Lerp(a.rearOffset,b.rearOffset,v));
}

public sealed partial class DeepSea {
    internal RelicView Study(bool detailShot){
        var center=Encounter;
        var front=-Z;
        bool close=detailShot;
        switch(Isle){
            case TideMoment.Shell:
                if(close && Story.Opening>.47f)return new RelicView(detail.position+Y*.783f-X*.311f+Z*.263f,
                    front+Y*.232f,5.26f,3.52f);
                var lift=Story.Opening;
                return close?new RelicView(center+X*.68f+Y*.38f,front+Y*.82f,5.11f,2.78f):
                    new RelicView(center+Y*(.21f+.71f*lift),front-X*.17f+Y*(.65f-.44f*lift),9.81f,6.17f);
            case TideMoment.Letter:
                float f=SmoothStep(0,1,unroll);
                if(close && f>.2f)return new RelicView(unfolded.TransformPoint(X*1.075f),-unfolded.forward,3.49f,2.426f);
                if(close)return new RelicView(moving.TransformPoint(Y*.29f-Z*.719f),-moving.forward,2.77f,1.631f);
                return new RelicView(center+X*(.619f*f)+Y*.29f-Z*.336f,front+X*.162f+Y*.104f,6.56f,5.27f);
            case TideMoment.Ship:
                return close?new RelicView(moving.position,front+X*.163f-Y*.017f,2.36f,1.972f):
                    new RelicView(center-Y*.162f,front-X*.084f+Y*.046f,5.51f,4.23f);
            case TideMoment.Bubbles:
                if(close)return new RelicView(moving.TransformPoint(-Y*.958f+X*.232f),-moving.forward,2.21f,1.511f);
                return new RelicView(center,.22f*X+front+Y*.071f,5.27f,4.36f);
            case TideMoment.Pearl:
                if(close)return new RelicView(moving.position-Y*.277f,front-X*.63f+Y*.118f,4.213f,3.147f);
                return new RelicView(center-Y*.048f,front+X*.234f+Y*.221f,7.451f,5.96f);
            case TideMoment.Whale:
                var singer=animals[0];
                if(close)return new RelicView(singer.TransformPoint(new Vector3(-.907f,.13f,1.036f)),
                    -singer.right+singer.forward*.593f+Y*.094f,8.84f,6.011f);
                if(Duet)center=Vector3.Lerp(center,companion.position,.29f);
                return new RelicView(center,-singer.right+singer.forward*.222f+Y*.083f,19.96f,14.056f);
            default:
                if(close && Story.Opening>.72f)
                    return new RelicView(Origin+anchor+Y*1.37f+Z*3.65f,front+Y*.112f+X*.073f,6.17f,3.72f);
                if(close)return new RelicView(moving.TransformPoint(X*2.23f+Y*2.52f-Z*.438f),
                    -moving.forward+moving.right*.147f+Y*.057f,3.183f,2.312f);
                return new RelicView(center+Y*1.397f,front+X*.142f+Y*.069f,12.282f,9.45f);
        }
    }
}

internal sealed partial class ShoreKin {
    internal RelicView Study(int id,bool close){
        if(Toy(id))return ToyView(id,close);
        var center=Subject(id);
        var origin=models[id];
        var front=Front(id);
        var across=Vector3.Cross(Y,front);
        if(!close){
            if(id==8 && Island==6)return new RelicView(center+Y*.294f,front+across*.236f+Y*.171f,4.96f,3.83f);
            bool post=id==2 || id==5;
            return new RelicView(center+across*(post?.225f:0),front+across*(id==3?.763f:-.172f)+Y*.173f,
                post?4.799f:4.036f,post?3.676f:id==0?3.23f:id==7?3.196f:3.087f);
        }
        switch(id){
            case 0:return new RelicView(origin.TransformPoint(0,1.157f,.25f),front+across*.337f,2.111f,1.919f);
            case 1:return new RelicView(center+Y*.286f,front+Y*.11f,2.447f,1.436f);
            case 2:return new RelicView(center+Y*.014f,front+across*.206f+Y*.069f,2.571f,1.657f);
            case 3:return new RelicView(center+front*.194f,front+across*.697f+Y*.098f,2.051f,1.771f);
            case 4:return new RelicView(center+Y*.315f,front+across*.313f+Y*.119f,2.505f,1.43f);
            case 5:return new RelicView(center-Y*.297f+front*.11f,front+Y*.126f,2.178f,1.283f);
            case 6:return new RelicView(center+Y*.279f+front*.57f,front+Y*.124f+across*.4f,2.336f,1.705f);
            case 7:return new RelicView(center+Y*.285f,front+Y*.797f,2.379f,1.768f);
            default:
                if(Island==6)return new RelicView(origin.TransformPoint(.685f,.943f,-.158f),
                    front-across*.663f+Y*.129f,1.59f,1.281f);
                return new RelicView(origin.TransformPoint(0,1.563f,.416f),front+Y*.115f,2.12f,1.226f);
        }
    }
}

internal sealed class RelicLens {
    public bool Showing=>Site>=0;
    public int Site {get;private set;}=-1;
    public bool Close {get;private set;}
    float spin,tilt,zoom,blend,limiter;
    public bool Reverse=>Abs(spin)>121;
    public void Leave(){Site=-1;}
    public void Turn(int site,bool switchView,float yaw,float pitch,float magnify,float dt){
        if(Site!=site){
            Site=site;Close=false;
            blend=limiter=spin=tilt=zoom=0;
        }
        if(switchView){
            Close=!Close;
            spin=tilt=zoom=0;
        }
        spin=Repeat(spin+yaw+180,360)-180;
        tilt=Clamp(tilt+pitch,-46,63);
        zoom=Clamp(zoom+magnify,-.44f,.27f);
        blend=MoveTowards(blend,Close?1:0,dt*2.81f);
    }
    public void Place(RelicView wide,RelicView close,float aspect,float dt,ref Vector3 eye,
        ref Vector3 focus,out float field){
        var view=RelicView.Interpolate(wide,close,SmoothStep(0,1,blend));
        float arc=Atan2(view.direction.x,view.direction.z)*Rad2Deg+spin;
        float pitch=Clamp(Asin(Clamp(view.direction.y,-1,1))*Rad2Deg+tilt,-65,72);
        var toward=Quaternion.Euler(-pitch,arc,0)*Vector3.forward;
        focus=view.center+view.rearOffset*SmoothStep(0,1,InverseLerp(74,142,Abs(spin)));
        float free=IslandContact.Reach(focus,toward,view.reach,.135f);
        // A lamp under a crossbeam or a seat beside a trunk may not have
        // room for a fixed boom. Fit the lens at the unobstructed distance.
        free=Max(.29f,free-.034f);
        float limit=free/view.reach;
        limiter=limiter<=0?limit:Min(limit,limiter+dt*2.44f);
        float reach=view.reach*limiter;
        eye=focus+toward*reach;
        float fit=view.height*(1+zoom)*Max(1,1.39f/Max(.6f,aspect));
        field=Clamp(2*Atan2(fit*.5f,reach)*Rad2Deg,14,88);
    }
}
