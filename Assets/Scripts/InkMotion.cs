using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Ink=WispCanvas.Ink;

internal sealed partial class InkSigns {
    // One clock for free casts and duels. Fired is the gameplay cooldown
    // and can outlast the gesture or overlap a different sign.
    internal readonly struct Stroke {
        const int Flower=-1;
        readonly int id,beat;
        readonly bool winding;
        readonly float u,gather,extend,release;
        internal readonly float weight,fan;
        internal Stroke(InkSigns signs,InkDuel duel){
            float pulse=signs?.Pulse??0;
            float bloom=duel!=null && duel.Active?duel.Bloom:0;
            winding=signs!=null && signs.hold.Held;
            if(pulse<=0 && bloom<=0 && !winding){this=default;return;}
            int sign=signs?.Last??0;
            float age=PulseLength(sign)-pulse;
            bool flower=bloom>0 && (pulse<=0 || .84f-bloom<age);
            id=winding?0:flower?Flower:sign;
            beat=id==0 && signs!=null?signs.Beat:0;
            if(winding){
                u=signs.hold.Fill;
                weight=SmoothStep(0,1,Clamp01(u*6));
                gather=1;extend=release=0;fan=8*weight;return;
            }
            float phase=Clamp01(flower?1-bloom/.84f:age/PulseLength(sign));
            u=phase;
            float Ramp(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,phase));
            // Let the elbow lead instead of snapping to the raised pose
            // on the first few frames. Overlap the release with extension.
            gather=Ramp(0,.17f)-Ramp(.17f,.39f);
            extend=Ramp(.09f,.43f);
            release=Ramp(.41f,.93f);
            weight=Ramp(0,.33f)-Ramp(.46f,1);
            // Spread around the upright axis. Rolling an arm after it
            // passes shoulder height pulls the hands back across the face.
            float arc=id switch{Frost=>30,Flower=>21,Return=>17,Rain=>13,_=>0};
            fan=arc*weight*extend;
        }
        internal void Accent(ref SpiritGestures.Pose pose){
            if(weight<=0)return;
            float push=extend-release;
            float side=id==0?(beat==2?-1:beat>=3?.25f:1):id==Stars?.7f:0;
            if(winding){
                pose.twist=Lerp(pose.twist,-17,weight);pose.bend=Lerp(pose.bend,-4,weight);
                pose.wing+=weight*(9+5*u);pose.yaw=Lerp(pose.yaw,11,weight);
                pose.focus*=1-weight;return;
            }
            float twist=side*(8*push-3*gather-2*release);
            pose.twist=Lerp(pose.twist,twist,weight);
            pose.bend=Lerp(pose.bend,(beat==4?11:beat==3?6:3)*push-1.5f*gather,weight);
            pose.yaw=Lerp(pose.yaw,-.8f*twist,weight);
            pose.pitch=Lerp(pose.pitch,3*push,weight);
            pose.lean=Lerp(pose.lean,-3*side*push,weight);
            pose.focus*=1-weight;
            pose.attention=Lerp(pose.attention,1,weight);
            pose.wing+=weight*(7*push-3*gather);
            pose.close=Lerp(pose.close,.13f*push,weight);
        }
        internal void Pose(int hand,ref float lift,ref float fold,ref float spread,ref float palm,
                           ref float wrist,ref SpiritGestures.Arm fingers){
            if(weight<=0)return;
            if(winding){
                lift=Lerp(lift,hand==0?38:56,weight);
                fold=Lerp(fold,hand==0?78:64,weight);
                spread=Lerp(spread,12-9*u,weight);
                palm=Lerp(palm,9,weight);
                fingers.turn=Lerp(fingers.turn,44,weight);
                fingers.open=Lerp(fingers.open,.78f-.35f*u,weight);return;
            }
            bool brace=id==0 && beat<3 && hand==(beat==2?0:1);
            bool cup=id==Dew || id==Lotus;
            float angle=id switch{Frost=>96,Return=>62,Rain=>79,Dew=>39,Lotus=>48,Flower=>82,Stars when hand==1=>42,_=>66};
            float elbow=id switch{Dew=>60,Lotus=>70,Return=>37,Stars when hand==1=>57,Flower=>27,_=>24};
            float gap=id switch{Frost=>5,Return=>10,Rain=>10,Dew=>4,Lotus=>1,Flower=>9,_=>5};
            // Draw the elbow in, lead with the heel of the hand and let the
            // wrist turn over after extension. The free arm counterbalances.
            if(id==0 && beat>=3){
                angle=beat==4?83:74;elbow=beat==4?12:23;gap=beat==4?2:11;
            }
            float reach=extend-.38f*release;
            lift=Lerp(lift,brace?-7-10*reach:angle-23*(1-reach)+3*Sin(u*PI),weight);
            fold=Lerp(fold,brace?27-5*reach:elbow+17*(1-reach),weight);
            spread=Lerp(spread,brace?4+8*reach:gap*(.5f+.5f*extend)+5*release,weight);
            float flick=id==0 || id==Stars?-5+17*extend-16*release:3-11*extend+11*release;
            palm=Lerp(palm,brace?2:cup?7:flick,weight);
            wrist=Lerp(wrist,3+3*release+(id==Return?9*Cos(u*PI):0),weight);
            fingers.turn=Lerp(fingers.turn,brace?7:cup?51:26-10*release,weight);
            fingers.across=Lerp(fingers.across,cup?16:brace?0:16*(1-extend),weight);
            float open=brace?.24f:id==Stars?.5f:id==Lotus?.38f:.84f;
            fingers.open=Lerp(fingers.open,open*(.42f+.58f*extend),weight);
        }
    }
}

internal sealed partial class WindMotes {
    // Actual world-space strokes, drawn by the same depth-tested ribbon
    // pass as the returning thorns. No screen-space damage or spawned prefab.
    void WriteSigns(InkSigns hands,Spirit player,InkDuel fight,float t){
        foreach(var bolt in hands.shots){
            if(bolt.time<=0)continue;
            var color=bolt.beat==4?C(0xffae54):bolt.beat==3?C(0xffed98):bolt.sign==0?C(0x86ffef):C(InkSigns.Tints[bolt.sign]);
            var at=bolt.at;
            if(bolt.time<=.17f){
                float u=1-bolt.time/.17f;
                brush.Arc(at,lens.right,lens.up,.08f+.56f*u,t,6.26f,.063f,color,.92f*(1-u),t,21);
                for(int k=0;k<5;k++){
                    float a=1.2566f*k+.31f;
                    Dot(at+(Cos(a)*lens.right+Sin(a)*lens.up)*u*.68f,.124f,color,1-u,Ink.Spark,a);
                }
                continue;
            }
            var tail=at-bolt.aim*Min(1.9f,.07f+29*(1.22f-bolt.time));
            Ray(tail,at,lens.up*.075f,.194f,C(0x4b81fc),color,.96f,t,12);
            Ray(tail,at,-lens.up*.17f,.073f,C(0xffd193),pale,.78f,t,11);
            Dot(at,.59f,color,.88f,Ink.Fog,t);
            Dot(at,.34f,pale,.99f,Ink.Star,t*6);
            Dot(at,.153f,light,1);
        }
        var chest=player.root.position+Y*1.05f;
        if(hands.Warding>0 || hands.Protection>0){
            float alpha=Clamp01(Max(hands.Warding,hands.Protection)*4);
            Color tint=C(InkSigns.Tints[hands.Warding>0?InkSigns.Return:InkSigns.Dew]);
            for(int i=-1;i<=1;i+=2)
                brush.Arc(chest,Vector3.right,(Vector3.forward+.38f*i*Y).normalized,
                    1.14f,t*4*i,5.55f,.073f,tint,.87f*alpha,t+i,35);
        }
        if(hands.Seed>0){
            for(int i=0;i<2;i++)Dot(chest+Rad(t*2+i*PI)*.82f+Y*.14f,.182f,C(0xffd1fa),
                Min(1,hands.Seed*3),Ink.Drop,t+i);
        }
        if(hands.hold.Held){
            float fill=hands.hold.Fill;
            var seed=(player.Palm(0)+player.Palm(1))*.5f+player.root.forward*.15f;
            var gold=C(0xffbb65);
            Dot(seed,.42f+.65f*fill,gold,.80f,Ink.Fog,t);
            Dot(seed,.13f+.22f*fill,light,1,Ink.Star,t*6);
            for(int i=-1;i<=1;i+=2){
                var axis=(lens.up+i*.31f*lens.forward).normalized;
                brush.Arc(seed,lens.right,axis,.62f-.29f*fill,i*t*5,1.2f+4.91f*fill,.048f,gold,.88f,t,26);
            }
            return;
        }
        if(hands.Pulse<=0)return;
        int id=hands.Last;
        float f=1-Clamp01(hands.Pulse/(id==0?.48f:.79f)),a0=Sin(PI*Pow(f,.72f));
        var hue=id>0?C(InkSigns.Tints[id]):hands.Beat>=3?C(0xffcf74):C(0x85f2ff);
        for(int i=0;i<(id==0?1:2);i++){
            if(id==0 && fight.Active)break;
            var palm=player.Palm(id==0 && hands.Beat==2?1:i);
            Dot(palm,.43f,hue,a0*.83f,Ink.Fog,t);
            Dot(palm,.16f,light,a0,Ink.Star,t);
            brush.Arc(palm,lens.right,lens.up,.119f+.19f*f,(i*2-1)*7*f,5.38f,.038f,hue,.95f*a0,t,18);
        }
        if(id==0 || id==InkSigns.Stars)return;
        if(id==InkSigns.Dew || id==InkSigns.Lotus || id==InkSigns.Rain){
            var center=(player.Palm(0)+player.Palm(1))*.5f+Y*(.24f+.6f*f);
            OpenLotus(center,t,f,id==InkSigns.Rain?.84f:.48f,hue);
        }
        float radius=id==InkSigns.Frost?.29f+3.55f*(1-Pow(1-f,3)):.56f+.91f*f;
        var origin=chest+Y*(f*.65f-.42f);
        for(int s=-1;s<=1;s+=2){
            var axis=(Vector3.forward+s*.22f*Y).normalized;
            brush.Arc(origin,Vector3.right,axis,radius,s*t*2,5.84f,
                id==InkSigns.Frost?.102f:.058f,hue,.91f*a0,t+s,42);
            for(int k=0;k<9;k++){
                float angle=s*2.1f*f+.69813f*k;
                var point=origin+(Vector3.right*Cos(angle)+axis*Sin(angle))*radius;
                Dot(point,.11f+.09f*a0,hue,a0,Ink.Spark,angle);
            }
        }
    }
}
