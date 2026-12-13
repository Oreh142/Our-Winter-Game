using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        static void SpawnBeast(WorldState w,BeastKind k,Vector3 pos)
        {
            int baseHp=k switch {
                BeastKind.Mite=>24, BeastKind.Wisp=>31, BeastKind.Bell=>260, _=>350
            };
            float party=1+.45f*Mathf.Max(0,w.Workers.Count-1);
            int hp=Boss(k)?Mathf.RoundToInt(baseHp*party*(1+.1f*Mathf.Min(8,w.Bosses/2))):baseHp;
            w.Beasts.Add(new Beast { Id=++w.NextId, Kind=k, Hp=hp, MaxHp=hp, Pos=pos, Aim=pos });
        }

        static void Damage(WorldState w,Beast b,int amount)
        {
            b.Hp=Mathf.Max(0,b.Hp-amount);
            b.Hurt=.18f;
            if(b.Hp>0) return;
            w.Beasts.Remove(b);
            w.Kills++;
            if(Boss(b.Kind))
            {
                w.Bosses++;
                w.Money+=5;
                w.Iron+=3;
                w.Fertilizer+=4;
                Announce(w,(w.Bosses==2?"Оба великана повержены! ":"")+Name(b.Kind)+" отступил. +5 руб., +3 железа, +4 подкормки");
            }
            else
            {
                if(b.Kind==BeastKind.Mite) w.Iron++;
                else w.Harvest[2]++;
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
            if(target==null || !Near(target.Pos,p.Pos,AttackReach))
            {
                if(act) p.AttackCd=.35f;
                return target==null?"Взмах серпом":"Подойдите ближе";
            }
            ok=true;
            string name=Name(target.Kind);
            if(!act) return name+"  ·  "+target.Hp+"/"+target.MaxHp;
            p.AttackCd=.55f;
            int n=Mathf.Min(target.Hp,Power(w));
            Damage(w,target,n);
            if(target.Hp>0) return name+"  −"+n;
            return name+" повержен"+(Boss(target.Kind)?"":target.Kind==BeastKind.Mite?"  ·  +1 железо":"  ·  +1 лунник");
        }

        static void Behave(WorldState w,Beast b,float dt)
        {
            b.Hurt=Mathf.Max(0,b.Hurt-dt);
            b.Timer=Mathf.Max(0,b.Timer-dt);
            if(b.Intent==Intent.Windup)
            {
                if(b.Timer<=0) Impact(w,b);
                return;
            }
            if(b.Timer>0) return;
            b.Intent=Intent.Hunt;
            Worker prey=null;
            float d=float.MaxValue;
            foreach(var p in w.Workers)
            {
                if(p.Hp<=0) continue;
                float sq=DistanceSq(b.Pos,p.Pos);
                if(sq>=d) continue;
                d=sq;
                prey=p;
            }
            if(prey==null) return;
            var ground=prey.Pos;
            ground.y=0;
            var delta=ground-b.Pos;
            b.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            bool late=b.Hp*2<=b.MaxHp;
            float range,speed;
            switch(b.Kind)
            {
                case BeastKind.Mite: range=1.9f; speed=2.65f; break;
                case BeastKind.Wisp: range=6f; speed=1.85f; break;
                case BeastKind.Bell: range=3.1f; speed=late?2.6f:1.75f; break;
                default: range=8f; speed=late?3.3f:2.45f; break;
            }
            if(d>range*range)
            {
                b.Pos=Vector3.MoveTowards(b.Pos,Route(b.Pos,ground),speed*dt);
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
                    b.Aim=Vector3.ClampMagnitude(ground+dir*2.25f,30);
                    break;
            }
        }

        // The farmhouse is the main solid obstacle. Pick a visible corner when
        // the segment crosses the building instead of walking through the walls.
        static Vector3 Route(Vector3 a,Vector3 goal)
        {
            const float left=5f, right=12f, low=-1f, high=7.5f;
            if((a.x<=left&&goal.x<=left)||(a.x>=right&&goal.x>=right)||
               (a.z<=low&&goal.z<=low)||(a.z>=high&&goal.z>=high)) return goal;
            // Move around the short side when approaching from north or south.
            float x=goal.x<left?left:goal.x>right?right:a.x<8.5f?left:right;
            float z=goal.z<low?low:goal.z>high?high:a.z<3.25f?low:high;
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
            bool rush=b.Kind==BeastKind.Reaper;
            int damage=b.Kind switch {
                BeastKind.Mite=>12, BeastKind.Wisp=>16, BeastKind.Bell=>30, _=>36
            };
            foreach(var p in w.Workers)
            {
                if(p.Hp<=0 || p.HurtCd>0) continue;
                var at=b.Aim;
                if(rush)
                {
                    Vector3 line=b.Aim-b.Pos;
                    float f=Vector3.Dot(p.Pos-b.Pos,line)/Mathf.Max(.001f,line.sqrMagnitude);
                    at=b.Pos+Mathf.Clamp01(f)*line;
                }
                if(!Near(p.Pos,at,b.Radius)) continue;
                p.Hp=Mathf.Max(0,p.Hp-damage);
                p.HurtCd=.9f;
                if(p.Hp==0) p.Respawn=5f;
            }
            if(rush || b.Kind==BeastKind.Mite) b.Pos=b.Aim;
            b.Intent=Intent.Recover;
            b.Timer=b.Kind==BeastKind.Wisp?2.05f:rush?1.8f:1.25f;
        }
    }
}
