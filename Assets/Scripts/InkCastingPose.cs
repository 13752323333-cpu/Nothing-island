using UnityEngine;
using static UnityEngine.Mathf;

// Scroll IDs share the saved manual order. The remaining cues
// exist only for animation, so they can never occupy a hotbar slot.
internal enum SpellForm {
    Left,Stars,Return,Frost,Rain,Dew,Lotus,Bloom,Thunder,Crane,Tide,Dream,Ember,Comet,Bamboo,
    Right,Pair,Heavy,Windup,Guard,Parry,Counter,Hurt
}

internal sealed partial class InkSigns {
    internal bool riposte;
    // Sample the same elapsed time as the projectiles, ward and held button.
    // No animation events can spend mana or apply a second hit.
    internal readonly struct Cue {
        internal readonly SpellForm form;
        internal readonly float phase,weight;
        readonly float gather,extend,follow;
        readonly int weapon;
        bool Wielding=>weapon!=0 && form is SpellForm.Left or SpellForm.Right or SpellForm.Pair;
        static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        static SpellForm BeatForm(int beat,bool counter)=>counter?SpellForm.Counter:beat switch{
            2=>SpellForm.Right,3=>SpellForm.Pair,4=>SpellForm.Heavy,_=>SpellForm.Left
        };
        internal Cue(InkSigns signs,InkDuel duel){
            this=default;
            bool fighting=duel!=null && duel.Active;
            weapon=fighting?duel.Arts.Weapon:signs?.Gear.Weapon??0;
            float pulse=signs?.Pulse??0;
            float bloom=fighting?duel.Bloom:0;
            if(signs?.hold.Held==true){
                form=SpellForm.Windup;phase=signs.hold.Fill;
                gather=weight=S(0,.19f,phase);
                return;
            }
            int id=signs?.Last??0;
            var guard=fighting?duel.defense:signs?.defense??default;
            if(guard.Held && (pulse<=0 || !signs.riposte) && (!fighting || duel.Counter<=duel.Arts.CounterTime-.36f)){
                form=SpellForm.Guard;
                phase=Clamp01(guard.Age/.32f);
                extend=S(.012f,.155f,guard.Age);
                weight=S(0,.095f,guard.Age);
                gather=1-extend;
                return;
            }
            float elapsed=PulseLength(id)-pulse;
            if(bloom>0 && (pulse<=0 || .84f-bloom<elapsed)){
                form=SpellForm.Bloom;phase=Clamp01(1-bloom/.84f);
            }else if(pulse>0){
                form=id==0?BeatForm(signs.Beat,signs.riposte):(SpellForm)id;
                phase=Clamp01(elapsed/PulseLength(id));
            }else if(fighting && duel.Hurt>0){
                form=SpellForm.Hurt;phase=1-duel.Hurt/.40f;
            }else if(fighting && duel.Counter>duel.Arts.CounterTime-.36f){
                form=SpellForm.Parry;phase=Clamp01((duel.Arts.CounterTime-duel.Counter)/.36f);
            }else if(fighting && duel.Guard>0){
                form=SpellForm.Guard;
                float age=duel.GuardLength-duel.Guard;
                phase=age/Max(.01f,duel.GuardLength);
                extend=S(.012f,.165f,age);
                weight=S(0,.098f,age)*S(0,.185f,duel.Guard);
                gather=1-extend;
                return;
            }else return;
            // Anticipation, proximal acceleration, elbow extension, wrist
            // finish, follow through and recovery. A stored charge has
            // already completed its anticipation when the button releases.
            bool quick=form is SpellForm.Heavy or SpellForm.Counter or SpellForm.Hurt or SpellForm.Parry;
            float u=phase+(quick?.128f:0);
            gather=S(0,.132f,u)-S(.132f,.352f,u);
            extend=S(.095f,.398f,u);
            follow=S(.43f,.89f,u);
            weight=S(0,quick?.168f:.253f,phase)*(1-S(quick?.33f:.49f,.988f,phase));
        }
        internal float Brace=>weight*(form switch{
            SpellForm.Windup=>.24f+.95f*phase,SpellForm.Heavy or SpellForm.Counter=>.68f-.5f*follow,
            SpellForm.Guard=>.83f,SpellForm.Hurt=>1.12f,SpellForm.Bloom=>1.05f*gather,
            SpellForm.Return or SpellForm.Tide or SpellForm.Bamboo=>.71f*gather+.49f*extend,
            _=>.42f*gather+.17f*extend
        });
        internal float Lead=>form switch{
            SpellForm.Left or SpellForm.Thunder=>1,SpellForm.Stars=>.7f,SpellForm.Dream=>.36f,
            SpellForm.Crane=>-.4f,SpellForm.Bamboo=>.55f,SpellForm.Ember=>-.82f,
            SpellForm.Right or SpellForm.Return or SpellForm.Parry=>-1,
            SpellForm.Heavy or SpellForm.Counter=>.78f,SpellForm.Windup=>.84f,
            _=>0
        };
        internal float Hip=>weight*Lead*(form==SpellForm.Windup?-7:5*extend-4*gather-3*follow);
        internal void Accent(ref SpiritGestures.Pose p){
            if(weight<=0)return;
            bool winding=form==SpellForm.Windup;
            float effort=form switch{
                SpellForm.Pair or SpellForm.Tide=>1.35f,SpellForm.Counter or SpellForm.Heavy=>1.8f,
                SpellForm.Guard=>1.18f,SpellForm.Hurt=>-1.61f,SpellForm.Dew or SpellForm.Dream=>.43f,_=>1
            };
            float thrust=extend-.67f*follow;
            float twist=winding?-17:Lead*(8.4f*thrust-7.2f*gather)*effort;
            float bend=form switch{
                SpellForm.Thunder or SpellForm.Comet=>-7*thrust,
                SpellForm.Ember or SpellForm.Dew or SpellForm.Lotus=>5.7f*gather,
                SpellForm.Guard=>7,SpellForm.Hurt=>-10.6f*gather+6.4f*thrust,
                _=>effort*(5.1f*thrust-3.3f*gather)
            };
            p.twist=Lerp(p.twist,twist,weight);
            p.bend=Lerp(p.bend,bend,weight);
            p.sway=Lerp(p.sway,Lead*(.63f*gather-.47f*thrust),weight);
            p.yaw=Lerp(p.yaw,-.83f*twist,weight);
            float look=form switch{
                SpellForm.Hurt=>-12*gather,SpellForm.Dew=>-7,
                SpellForm.Thunder or SpellForm.Comet=>-7*thrust,SpellForm.Tide=>6*thrust,_=>3*thrust
            };
            p.pitch=Lerp(p.pitch,look,weight);
            p.lean=Lerp(p.lean,-3*Lead*thrust,weight);
            p.focus*=1-weight;
            p.attention=Lerp(p.attention,1,weight);
            p.wing+=weight*(winding?10+5*phase:(form is SpellForm.Ember or SpellForm.Crane?14:9)*thrust-4*gather);
            p.close=Lerp(p.close,form==SpellForm.Hurt?.81f*gather:.13f*thrust,weight);
            p.smile+=weight*(form is SpellForm.Dew or SpellForm.Dream?.23f:0);
        }
        internal float Fan(int hand){
            float angle=form switch{
                SpellForm.Frost=>32,SpellForm.Bloom=>25,SpellForm.Return=>hand==0?26:6,
                SpellForm.Rain=>17,SpellForm.Crane=>39,SpellForm.Tide=>18,SpellForm.Dream=>13,
                SpellForm.Comet=>28-18*follow,SpellForm.Bamboo=>17,SpellForm.Parry=>34,
                SpellForm.Thunder=>8,SpellForm.Ember=>9,
                SpellForm.Windup=>8,_=>0
            };
            return angle*weight*(form==SpellForm.Windup?1:extend);
        }

        // Peak pose, in rig-local degrees. Arm flexion and palm supination
        // are independent. Mirror procedurally only for symmetrical cues.
        readonly struct Arm {
            internal readonly float shoulder,elbow,spread,cup,inward,open;
            internal Arm(float lift,float fold,float gap,float roll=23,float across=0,float fingers=.82f){
                shoulder=lift;elbow=fold;spread=gap;cup=roll;inward=across;open=fingers;
            }
        }
        Arm WeaponArm(bool left){
            bool returnCut=form==SpellForm.Right,finish=form==SpellForm.Pair;
            float reach=extend-.55f*follow;
            switch(weapon){
                case InkWeapon.Sword:
                    return left?new Arm(finish?95-37*reach:returnCut?82:67,25,
                        (returnCut?1:-1)*(19*reach-11),32,12,.16f):new Arm(9,41,15,22,0,.51f);
                case InkWeapon.Fan:
                    return left?new Arm(61,32,20-28*reach,48,7,.24f):new Arm(22,51,18,20);
                case InkWeapon.Spear:
                    return left?new Arm(finish?84:72,19,3,20,7,.14f):new Arm(39,67,-8,34,17,.34f);
                case InkWeapon.Twins:
                    return new Arm(finish?81:left!=returnCut?77:56,22,23-24*reach,34,10,.13f);
                case InkWeapon.Hammer:
                    return left?new Arm(106-58*reach,34,9,23,6,.12f):new Arm(54,67,-4,27,10,.52f);
                case InkWeapon.Bow:
                    return left?new Arm(79,17,4,23,4,.13f):new Arm(56,95,21,17,9,.12f+.54f*follow);
                default:
                    return left?new Arm(76,34,-8+15*reach,24,9,.19f):new Arm(58,31,14,29,5,.87f);
            }
        }
        Arm Peak(bool left){
            if(Wielding)return WeaponArm(left);
            switch(form){
                case SpellForm.Left:case SpellForm.Right:
                    return (left==(form==SpellForm.Left))?new Arm(71,19,3,31,2,.61f):new Arm(-16,24,11,7,0,.25f);
                case SpellForm.Pair:return new Arm(left?71:78,21,11,17);
                case SpellForm.Windup:return new Arm(left?38:56,left?78:64,12-9*phase,44,13,.78f-.38f*phase);
                case SpellForm.Heavy:return new Arm(82,13,1,15,3,1);
                case SpellForm.Guard:return new Arm(left?38:51,left?86:68,-4,54,27,.42f);
                case SpellForm.Parry:return new Arm(left?61:78,37,12,14,6);
                case SpellForm.Counter:return left?new Arm(87,14,5,30):new Arm(44,68,12,43,8);
                case SpellForm.Hurt:return new Arm(20,64,19,7,17,.28f);
                case SpellForm.Stars:return left?new Arm(76,18,1,28,2,.52f):new Arm(48,54,-4,45,14,.38f);
                case SpellForm.Return:return left?new Arm(58,32,19,-17,0,1):new Arm(75,44,3,49,17);
                case SpellForm.Frost:return new Arm(102,21,7,10,0,1);
                case SpellForm.Rain:return new Arm(left?84:68,left?34:50,10,38,12);
                case SpellForm.Dew:return new Arm(38,61,-7,61,24,.68f);
                case SpellForm.Lotus:return left?new Arm(56,65,1,54,16,.45f):new Arm(31,59,-9,53,18,.64f);
                case SpellForm.Bloom:return new Arm(95,26,14,56,0,1);
                case SpellForm.Thunder:return left?new Arm(121,21,8,11,2,.51f):new Arm(21,65,15,-2,29,.28f);
                case SpellForm.Crane:return new Arm(left?76:67,29,16,-19,0,1);
                case SpellForm.Tide:return new Arm(54+23*extend+(left?-4:0),38-19*extend,7,8,4,1);
                case SpellForm.Dream:return left?new Arm(49,59,1,40,21):new Arm(72,50,9,58,3,.51f);
                case SpellForm.Ember:return left?new Arm(41,71,-5,54,16):new Arm(84,40,7,56,9);
                case SpellForm.Comet:return new Arm(left?108:91,38,11,56,1,.66f);
                case SpellForm.Bamboo:return new Arm(left?68:57,left?29:47,9,-11,5,1);
                default:return new Arm(0,18,8,0,0,.34f);
            }
        }
        internal void Pose(int hand,ref float lift,ref float fold,ref float spread,ref float palm,
                           ref float wrist,ref SpiritGestures.Arm fingers){
            if(weight<=0)return;
            bool left=hand==0;
            var key=Peak(left);
            bool brace=!Wielding && (form==SpellForm.Left && !left || form==SpellForm.Right && left);
            bool hold=form is SpellForm.Windup or SpellForm.Guard;
            float delay=form switch{
                SpellForm.Rain or SpellForm.Return or SpellForm.Dream=>left?.071f:0,
                SpellForm.Stars or SpellForm.Crane or SpellForm.Comet=>left?0:.056f,_=>0
            };
            float u=phase-delay;
            float send=hold?1:Clamp01(extend-.34f*follow-.72f*delay);
            float elbow=hold?1:S(.16f,.453f,u)-.4f*S(.48f,.91f,u);
            float flick=hold?.58f:S(.26f,.51f,u)-S(.56f,.90f,u);
            float accent=form switch{
                SpellForm.Comet=>-50*follow,SpellForm.Bloom=>24*follow,SpellForm.Tide=>-9*follow,
                SpellForm.Thunder=>-30*follow,SpellForm.Dream=>10*Sin(u*PI*2),_=>0
            };
            float liftGoal=brace?-7-9*send:key.shoulder-(hold?0:23)*(1-send)+accent;
            float curl=brace?0:(1-elbow)*(key.elbow>50?9:26);
            float open=brace?4+7*send:key.spread*(.42f+.58f*send)+(hold?0:7*follow-5*gather);
            lift=Lerp(lift,liftGoal,weight);
            fold=Lerp(fold,key.elbow+curl,weight);
            spread=Lerp(spread,open,weight);
            float turn=key.cup*(.73f+.27f*flick);
            float tip=key.cup>35?7+3*flick:brace?2:-5+16*flick;
            palm=Lerp(palm,tip,weight);
            wrist=Lerp(wrist,3+3*follow+(form==SpellForm.Return?9*Cos(u*PI):0),weight);
            fingers.turn=Lerp(fingers.turn,turn,weight);
            fingers.across=Lerp(fingers.across,key.inward+(hold || brace?0:13*(1-elbow)),weight);
            fingers.open=Lerp(fingers.open,key.open*(hold?1:.38f+.62f*flick),weight);
        }
        // Correct the azimuth of the *whole chain* before smoothing. A
        // fitted forearm is not vertical in the bind pose. Rotating the
        // wrist alone to meet the opposite palm would break the hinge.
        internal Quaternion Align(TravelerRig.Side arm,Transform root,int hand,
                                  Quaternion upper,Quaternion lower,Quaternion palm){
            if(weight<=0)return upper;
            float side=hand==0?-1:1;
            float spacing=Wielding?(weapon==InkWeapon.Bow && hand==1?.31f:.183f):form switch{
                SpellForm.Dew=>.065f,SpellForm.Lotus=>.087f,
                SpellForm.Windup=>.155f-.079f*phase,
                SpellForm.Guard=>-.034f,SpellForm.Ember=>.099f,
                SpellForm.Heavy=>.075f,SpellForm.Pair=>.19f,
                SpellForm.Stars=>hand==0?.146f:.103f,
                SpellForm.Bloom or SpellForm.Rain=>Lerp(.062f,.494f,extend),
                SpellForm.Tide=>Lerp(.112f,.293f,extend),
                SpellForm.Thunder when hand==1=>.024f,SpellForm.Return when hand==1=>.061f,
                SpellForm.Dream when hand==0=>.035f,SpellForm.Bamboo=>.255f,
                SpellForm.Left when hand==0=>.178f,SpellForm.Right when hand==1=>.178f,
                SpellForm.Counter when hand==0=>.099f,_=>.99f
            };
            if(spacing>.5f)return upper;
            Quaternion parent=arm.clavicle.Frame;
            var lever=upper*(arm.humerus+lower*(arm.radius+palm*arm.handPad));
            var ray=Quaternion.Inverse(root.rotation)*parent*lever;
            float horizontal=Sqrt(ray.x*ray.x+ray.z*ray.z);
            float x=side*spacing-root.InverseTransformPoint(arm.arm.bone.position).x;
            float desired=Asin(Clamp(x/Max(.1f,horizontal),-.87f,.87f))*Rad2Deg;
            float yaw=DeltaAngle(Atan2(ray.x,ray.z)*Rad2Deg,desired);
            float strength=weight*S(.083f,.18f,horizontal);
            return Quaternion.AngleAxis(Clamp(yaw,-68,68)*strength,
                Quaternion.Inverse(parent)*root.up)*upper;
        }
        internal float Finger(int index,int hand){
            if(weight<=0 || index==4)return 0;
            float amount=form switch{
                SpellForm.Stars=>index<2?-3:22,SpellForm.Thunder when hand==0=>index==0?-4:25,
                SpellForm.Lotus or SpellForm.Dream=>index<2?9:1,
                SpellForm.Pair or SpellForm.Rain=>index==0?0:index*3,
                SpellForm.Guard or SpellForm.Hurt=>12,SpellForm.Windup=>7+13*phase,
                SpellForm.Heavy or SpellForm.Frost or SpellForm.Crane=>-2,_=>0
            };
            return weight*amount;
        }
    }
}
