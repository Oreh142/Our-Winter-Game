using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        static Beast SpawnBeast(WorldState w,BeastKind k,Vector3 pos)
        {
            int baseHp=k switch {
                BeastKind.Mite=>24, BeastKind.Wisp=>31, BeastKind.Bell=>260,
                BeastKind.Leviathan=>470, _=>350
            };
            float party=1+.45f*Mathf.Max(0,w.Workers.Count-1);
            int hp=Boss(k)?Mathf.RoundToInt(baseHp*party):baseHp;
            var b=new Beast { Id=++w.NextId, Kind=k, Hp=hp, MaxHp=hp, Pos=pos, Aim=pos };
            w.Beasts.Add(b);
            return b;
        }

        static int Damage(WorldState w,Beast b,int amount)
        {
            int floor=StormFloor(b);
            if(b.Hp==floor)return 0;
            b.Hp=Mathf.Max(floor,b.Hp-amount);
            b.Hurt=.18f;
            if(b.Hp>0) return 0;
            w.Beasts.Remove(b);
            Earn(w,Discipline.Freight,Boss(b.Kind)?21:4);
            w.Kills++;
            if(Boss(b.Kind))
            {
                w.Bosses++;
                bool giant=b.Kind==BeastKind.Leviathan;
                w.Money+=giant?30:5;
                w.Iron+=giant?6:3;
                w.Fertilizer+=giant?8:4;
                int extra=FitPack(w);
                if(w.Incursion>0) w.Incursion=w.Beasts.Count==0?0:Mathf.Min(w.Incursion,RetreatTime);
                string prize=giant?"+30 руб., +6 железа, +8 подкормок":"+5 руб., +3 железа, +4 подкормки";
                Announce(w,Name(b.Kind)+" повержен. "+prize+Overflow(extra));
                return extra;
            }
            else
            {
                if(b.Kind==BeastKind.Mite) w.Iron++;
                else w.Harvest[2]++;
                return FitPack(w);
            }
        }

        public static int Power(WorldState w) => 18+9*w.SickleLevel;

        static string Strike(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p.AttackCd>0) return "Замах";
            var target=FindBeast(w,cmd.Target);
            if(target==null)
            {
                // A short frontal arc keeps small moving enemies hittable when the cursor just misses.
                var forward=cmd.Point-p.Pos;
                forward.y=0;
                if(cmd.Point==Vector3.zero || forward.sqrMagnitude<.01f)
                    forward=new Vector3(Mathf.Sin(p.Yaw*Mathf.Deg2Rad),0,Mathf.Cos(p.Yaw*Mathf.Deg2Rad));
                forward=forward.normalized;
                float score=float.MaxValue;
                foreach(var b in w.Beasts)
                {
                    var delta=b.Pos-p.Pos;
                    delta.y=0;
                    float d=delta.magnitude;
                    if(d>AttackReach) continue;
                    float facing=d<.6f?1:Vector3.Dot(delta,forward)/d;
                    if(facing<.55f || d-facing>=score) continue;
                    score=d-facing;
                    target=b;
                }
            }
            bool inReach=target!=null && Near(target.Pos,p.Pos,AttackReach);
            if(target!=null && target.Id==cmd.Target && target.Kind==BeastKind.Leviathan)
            {
                // A blade may be six metres out from the body. Trust the player's
                // picking ray at the point of contact, even on a moving guest rig.
                bool blade=cmd.Point!=Vector3.zero && Near(cmd.Point,target.Pos,8.4f) &&
                    (cmd.Point-p.Pos-Vector3.up*1.5f).sqrMagnitude<=AttackReach*AttackReach;
                inReach=blade || Near(target.Pos,p.Pos,5.25f);
            }
            if(!inReach)
            {
                if(act) p.AttackCd=.35f;
                return target==null?"Взмах серпом":"Подойдите ближе";
            }
            ok=true;
            string name=Name(target.Kind);
            if(!act) return name+"  ·  "+target.Hp+"/"+target.MaxHp;
            p.AttackCd=.55f;
            int before=target.Hp;
            int extra=Damage(w,target,Power(w));
            int n=before-target.Hp;
            if(n==0)return "Левиафан   ·   Щит до залпа";
            if(target.Hp>0) return name+"  −"+n;
            return name+"  ·  Машина остановлена"+(Boss(target.Kind)?"":target.Kind==BeastKind.Mite?"  ·  +1 железо":"  ·  +1 лунник")+Overflow(extra);
        }

        static void Behave(WorldState w,Beast b,float dt)
        {
            b.Hurt=Mathf.Max(0,b.Hurt-dt);
            if(InTransit(w,b,dt))
            {
                b.Storm=null;
                return;
            }
            b.Timer=Mathf.Max(0,b.Timer-dt);
            if(b.Intent==Intent.Windup)
            {
                if(b.Timer<=0) Impact(w,b);
                return;
            }
            if(b.Kind==BeastKind.Leviathan && ContinueStorm(w,b,dt)) return;
            Worker prey=null;
            float d=float.MaxValue;
            foreach(var p in w.Workers)
            {
                if(p.Hp<=0 || p.Flying || p.Tractor || p.RailSeat!=0 || Guided(p)) continue;
                float sq=DistanceSq(b.Pos,p.Pos);
                if(sq>=d) continue;
                d=sq;
                prey=p;
            }
            if(prey==null) return;
            var ground=prey.Pos;
            ground.y=0;
            var approach=OutsideHouse(ground);
            var delta=ground-b.Pos;
            b.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            bool late=b.Hp*2<=b.MaxHp;
            if(b.Kind==BeastKind.Leviathan && b.Storm.Pending && b.Timer<=1.16f &&
                d<=16*16 && Route(b.Pos,approach)==approach)
            {
                StartStorm(b);
                return;
            }
            if(b.Timer>0)
            {
                // Leave the first 0.2 s of recovery still so the impact can be read.
                // Coils back away, the harvester circles in for a new cutting angle.
                if(b.Kind==BeastKind.Wisp && b.Timer<1.85f)
                    Manoeuvre(w,b,approach,2.2f,1.1f,dt,d<20?-1f:.1f);
                if(b.Kind==BeastKind.Reaper && b.Timer<1.6f)
                    Manoeuvre(w,b,approach,late?3.6f:2.6f,1.4f,dt,d<9?-.7f:.6f);
                if(b.Kind==BeastKind.Mite && b.Timer<1.05f && d<1.6f)
                    Manoeuvre(w,b,approach,1.8f,.6f,dt,-1);
                if(b.Kind==BeastKind.Leviathan && b.Timer<(late?1.2f:1.6f))
                    Manoeuvre(w,b,approach,late?3.9f:2.7f,-1.3f,dt,d<10?-.5f:.48f);
                return;
            }
            b.Intent=Intent.Hunt;
            float range,speed;
            switch(b.Kind)
            {
                case BeastKind.Mite: range=2.15f; speed=3.3f; break;
                case BeastKind.Wisp: range=6f; speed=2.4f; break;
                case BeastKind.Bell: range=3.1f; speed=late?3.2f:2.1f; break;
                case BeastKind.Leviathan: range=late?13f:11f; speed=late?4.8f:3.6f; break;
                default: range=8f; speed=late?4.2f:3.3f; break;
            }
            if(d>range*range || Route(b.Pos,approach)!=approach)
            {
                float rhythm=Mathf.Sin(w.Time*3.8f+b.Id*2.2f);
                if(b.Kind==BeastKind.Mite) speed*=1+.26f*rhythm;
                if(b.Kind==BeastKind.Bell) speed*=1+.44f*rhythm;
                if(b.Kind==BeastKind.Leviathan) speed*=1+.3f*rhythm;
                float side=b.Kind==BeastKind.Bell?0:b.Kind==BeastKind.Mite?.7f*rhythm:.45f;
                Manoeuvre(w,b,approach,speed,side,dt,1);
                return;
            }
            b.Intent=Intent.Windup;
            b.Aim=ground;
            switch(b.Kind)
            {
                case BeastKind.Mite:
                    b.Radius=1.25f; b.Timer=.75f;
                    break;
                case BeastKind.Wisp:
                    b.Radius=1.8f; b.Timer=1.2f;
                    break;
                case BeastKind.Bell:
                    b.Radius=late?5f:4.2f; b.Timer=late?1.35f:1.65f;
                    b.Aim=b.Pos;
                    break;
                case BeastKind.Reaper:
                    b.Radius=late?1.9f:1.5f; b.Timer=late?.85f:1.15f;
                    var dir=delta.sqrMagnitude<.04f?Vector3.forward:delta.normalized;
                    var end=Vector3.ClampMagnitude(ground+dir*2.25f,30);
                    b.Aim=Route(approach,end)==end?OutsideHouse(end):approach;
                    break;
                case BeastKind.Leviathan:
                    // Wide landing shock at close range, then a long sweeping rush.
                    // Radius is preserved during recovery and identifies the last move.
                    if(d<=4.5f*4.5f && b.Radius<3)
                    {
                        b.Aim=b.Pos;
                        b.Radius=late?6.3f:5.6f;
                        b.Timer=late?1.7f:1.95f;
                    }
                    else
                    {
                        var heading=delta.sqrMagnitude<.04f?Vector3.back:delta.normalized;
                        var landing=Vector3.ClampMagnitude(ground+heading*4.1f,30);
                        b.Aim=Route(approach,landing)==landing?OutsideHouse(landing):approach;
                        b.Radius=late?2.6f:2.2f;
                        b.Timer=late?1.1f:1.4f;
                    }
                    break;
            }
        }

        // Steering uses only replicated data. Avoid packs stacking on a single player,
        // alternate left/right flanks by id, and keep the last charge telegraph fixed.
        static void Manoeuvre(WorldState w,Beast b,Vector3 goal,float speed,float side,float dt,float approach)
        {
            var corner=Route(b.Pos,goal);
            if(corner!=goal)
            {
                b.Pos=Vector3.MoveTowards(b.Pos,corner,speed*dt);
                return;
            }
            var forward=(goal-b.Pos).normalized;
            if(forward==Vector3.zero) forward=Vector3.forward;
            var right=new Vector3(forward.z,0,-forward.x);
            var move=forward*approach+right*((b.Id&1)==0?side:-side);
            foreach(var other in w.Beasts)
            {
                if(other==b) continue;
                var away=b.Pos-other.Pos;
                float dist=away.magnitude;
                if(dist<1.4f) move+=away.normalized*(1.4f-dist)*.8f;
            }
            var next=Vector3.ClampMagnitude(b.Pos+move.normalized*(speed*dt),30.5f);
            if(OutsideHouse(next)!=next)
                next=Vector3.MoveTowards(b.Pos,goal,speed*dt);
            b.Pos=OutsideHouse(next);
        }

        const float Left=5f, Right=12f, Bottom=-1f, Top=7.5f;

        // The path boundary includes extra clearance around walls and the porch.
        // A player at the door can be just inside that margin. Route to the closest
        // accessible point while still testing impact against their real position.
        static Vector3 OutsideHouse(Vector3 p)
        {
            if(p.x<=Left || p.x>=Right || p.z<=Bottom || p.z>=Top) return p;
            float dx=Mathf.Min(p.x-Left,Right-p.x);
            float dz=Mathf.Min(p.z-Bottom,Top-p.z);
            if(dx<dz) p.x=p.x-Left<Right-p.x ? Left:Right;
            else p.z=p.z-Bottom<Top-p.z ? Bottom:Top;
            return p;
        }

        // The farmhouse is the main solid obstacle. Pick a visible corner when
        // the segment crosses the building instead of walking through the walls.
        static Vector3 Route(Vector3 a,Vector3 goal)
        {
            const float left=Left, right=Right, low=Bottom, high=Top;
            if((a.x<=left&&goal.x<=left)||(a.x>=right&&goal.x>=right)||
               (a.z<=low&&goal.z<=low)||(a.z>=high&&goal.z>=high)) return goal;
            // Move around the short side when approaching from north or south.
            float x=goal.x<=left?left:goal.x>=right?right:a.x<8.5f?left:right;
            float z=goal.z<=low?low:goal.z>=high?high:a.z<3.25f?low:high;
            if(a.z>=high && a.x>left && a.x<right) return new Vector3(x,0,high);
            if(a.z<=low && a.x>left && a.x<right) return new Vector3(x,0,low);
            if(a.x<=left && a.z>low && a.z<high) return new Vector3(left,0,z);
            if(a.x>=right && a.z>low && a.z<high) return new Vector3(right,0,z);
            if(a.x<=left && goal.x>=right) return new Vector3(right,0,a.z>=high?high:low);
            if(a.x>=right && goal.x<=left) return new Vector3(left,0,a.z>=high?high:low);
            if(a.z>=high && goal.z<=low) return new Vector3(a.x<=left?left:right,0,low);
            if(a.z<=low && goal.z>=high) return new Vector3(a.x<=left?left:right,0,high);
            return goal;
        }

        static void Impact(WorldState w,Beast b)
        {
            bool giant=b.Kind==BeastKind.Leviathan;
            bool rush=b.Kind==BeastKind.Reaper || (giant && (b.Aim-b.Pos).sqrMagnitude>.1f);
            int damage=b.Kind switch {
                BeastKind.Mite=>12, BeastKind.Wisp=>16, BeastKind.Bell=>30,
                BeastKind.Leviathan=>rush?23:27, _=>36
            };
            foreach(var p in w.Workers)
            {
                if(p.Hp<=0 || p.HurtCd>0 || p.Flying || p.Tractor || p.RailSeat!=0 || Guided(p)) continue;
                var at=b.Aim;
                if(rush)
                {
                    Vector3 line=b.Aim-b.Pos;
                    float f=Vector3.Dot(p.Pos-b.Pos,line)/Mathf.Max(.001f,line.sqrMagnitude);
                    at=b.Pos+Mathf.Clamp01(f)*line;
                }
                if(!Near(p.Pos,at,b.Radius)) continue;
                HitWorker(p,damage);
            }
            if(rush || b.Kind==BeastKind.Mite) b.Pos=OutsideHouse(b.Aim);
            b.Intent=Intent.Recover;
            if(giant) (b.Storm??=new LeviathanStorm()).Pending=true;
            b.Timer=giant?(b.Hp*2<=b.MaxHp?1.8f:2.3f):b.Kind==BeastKind.Wisp?2.05f:rush?1.8f:1.25f;
        }

        static void HitWorker(Worker p,int damage)
        {
            p.Hp=Mathf.Max(0,p.Hp-damage);
            p.HurtCd=.9f;
            if(p.Hp!=0) return;
            Stand(p);
            p.Respawn=5f;
        }
    }
}
