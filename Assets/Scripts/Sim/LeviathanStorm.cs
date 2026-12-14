using System;
using UnityEngine;

namespace Vysota
{
    // The boss stands still for the whole pattern. Pos and Yaw are the frame
    // of reference, so reconnecting needs no history or per-rocket packets.
    [Serializable] public sealed class LeviathanStorm
    {
        public int Phase=1, Serial;
        public bool Pending, Active, Open;
        public float Clock;
        public ulong Spent;
    }

    public static class StormCombat
    {
        public const int MaxStormLanes = 48;
        public static float StormHitRadius => GameRules.Current.Combat.StormHitRadius;

        public static int StormPhase(Beast b) =>
            b.Hp*3>b.MaxHp*2?1:b.Hp*3>b.MaxHp?2:3;
        // A strong crew may reach the next threshold during a single
        // windup. Hold at most one boundary until this phase's first wave
        // is on the field. A resumed, already lower HP value is never raised.
        internal static int StormFloor(Beast b)
        {
            if(b.Kind!=BeastKind.Leviathan)return 0;
            // On the way back to the train there is no further salvo to
            // unlock a shield. The last hit must still be able to land.
            if(b.Storm==null && b.Intent==Intent.Hunt && b.Timer<=0)return 0;
            int phase=StormPhase(b);
            if(b.Storm?.Open==true && b.Storm.Phase==phase)return 0;
            // More than one crew member may score a hit in a single host
            // frame. Once a third is crossed, guard the next one immediately.
            if(b.Storm?.Open==false)phase=b.Storm.Phase;
            int limit=b.MaxHp*(3-phase)/3+1;
            return limit<=b.Hp?limit:0;
        }
        public static bool StormGuarded(Beast b) => b.Hp>0 && b.Hp==StormFloor(b);
        static StormPhaseDefinition Pattern(int phase) => GameRules.Current.Combat.Entry(Mathf.Clamp(phase - 1, 0, GameRules.Current.Combat.Count - 1));
        public static float StormOpens(int phase) => StormWarning(phase)+Pattern(phase).OpenDelay;
        public static int StormLines(int phase) => Pattern(phase).Lines;
        public static int StormWaves(int phase) => Pattern(phase).Waves;
        public static float StormInterval(int phase) => Pattern(phase).Interval;
        public static float StormWarning(int phase) => Pattern(phase).Warning;
        public static int StormFired(LeviathanStorm s)
        {
            int n=0;
            if(s.Active)
                while(n<StormWaves(s.Phase) && s.Clock>=StormWarning(s.Phase)+StormInterval(s.Phase)*n)n++;
            return n;
        }
        static float StormSpeed(int phase) => Pattern(phase).Speed;
        static float StormLength(int phase) => Pattern(phase).Length;
        public static float StormEnd(int phase) => StormWarning(phase)+
            (StormWaves(phase)-1)*StormInterval(phase)+StormLength(phase)/StormSpeed(phase);

        public readonly struct StormLane
        {
            public readonly Vector3 Start, Direction;
            public readonly float Speed, Length, Launch;
            public readonly bool Gap;

            public StormLane(Vector3 start,Vector3 direction,float speed,float length,float launch,bool gap)
            {
                Start=start;
                Direction=direction;
                Speed=speed;
                Length=length;
                Launch=launch;
                Gap=gap;
            }
            public float End => Launch+Length/Speed;
            public Vector3 At(float time) => Start+Direction*Mathf.Clamp(Speed*(time-Launch),0,Length);
        }

        // One generator for collision, world markings, preview and the actual
        // models. The empty lanes are deliberate and can never inflict damage.
        public static StormLane StormPath(Beast b,int i)
        {
            int phase=b.Storm.Phase;
            int stride=StormLines(phase), wave=i/stride, slot=i%stride;
            float time=StormWarning(phase)+StormInterval(phase)*wave;
            float angle=b.Yaw;
            if(phase==1) angle+=slot*(360f/stride);
            if(phase==3) angle+=slot*(360f/stride)+wave*22.5f;
            float a=angle*Mathf.Deg2Rad;
            var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            var start=b.Pos+dir*1.6f;
            bool gap=slot%4==1;
            if(phase==2)
            {
                // Two curtains with staggered gaps. Lanes are 1.2 m apart;
                // moving two lanes sideways reaches the next opening.
                start=b.Pos-dir*1.6f+new Vector3(dir.z,0,-dir.x)*((slot-(stride-1)*.5f)*1.2f);
                gap=slot%4==(1+2*wave)%4;
            }
            float length=StormLength(phase);
            // Clip the entire lane at the farmhouse. Markings never advertise
            // a route through a wall, even if the front starts inside it.
            float enter=0,exit=length;
            if(CrossSlab(start.x,dir.x,Combat.Left,Combat.Right,ref enter,ref exit) &&
                CrossSlab(start.z,dir.z,Combat.Bottom,Combat.Top,ref enter,ref exit))
                length=Mathf.Max(0,enter-.12f);
            return new StormLane(start,dir,StormSpeed(phase),length,time,gap);
        }

        static bool CrossSlab(float at,float speed,float lo,float hi,ref float enter,ref float exit)
        {
            if(Mathf.Abs(speed)<.00001f)return at>lo && at<hi;
            float a=(lo-at)/speed, b=(hi-at)/speed;
            enter=Mathf.Max(enter,Mathf.Min(a,b));
            exit=Mathf.Min(exit,Mathf.Max(a,b));
            return enter<exit;
        }

        internal static void StartStorm(Beast b)
        {
            var s=b.Storm;
            s.Pending=false;
            s.Active=true;
            s.Clock=0;
            s.Spent=0;
            s.Serial++;
            b.Intent=Intent.Recover;
            b.Timer=0;
            b.Aim=b.Pos;
        }

        internal static bool ContinueStorm(WorldState w,Beast b,float dt)
        {
            var s=b.Storm??=new LeviathanStorm();
            int phase=StormPhase(b);
            if(s.Phase!=phase)
            {
                // A broken seal cancels old projectiles. The next pattern
                // always starts with its full warning, even after a burst hit.
                s.Phase=phase;
                s.Pending=true;
                s.Active=false;
                s.Open=false;
                b.Timer=Mathf.Min(b.Timer,1.16f);
            }
            if(!s.Active && StormGuarded(b))
            {
                s.Pending=true;
                b.Timer=Mathf.Min(b.Timer,1.16f);
            }
            if(!s.Active)return false;
            float previous=s.Clock;
            s.Clock+=dt;
            if(s.Clock>=StormOpens(phase))s.Open=true;
            int count=StormLines(phase)*StormWaves(phase);
            for(int i=0;i<count;i++)
            {
                ulong bit=1UL<<i;
                if((s.Spent&bit)!=0)continue;
                var lane=StormPath(b,i);
                if(lane.Gap || lane.Length<=0 || s.Clock<lane.Launch || previous>lane.End)continue;
                Vector3 from=lane.At(previous);
                float step=Vector3.Dot(lane.At(s.Clock)-from,lane.Direction);
                // Swept test avoids missing a player when a host frame slips.
                // Resolve the first contact only, independent of join order.
                Worker victim=null;
                float first=float.MaxValue;
                foreach(var p in w.Workers)
                {
                    if(p.Hp<=0 || p.HurtCd>0 || p.Flying || p.Tractor || p.RailSeat!=0 || RescueLines.Guided(p))continue;
                    float along=Vector3.Dot(p.Pos-from,lane.Direction);
                    float nearest=Mathf.Clamp(along,0,step);
                    if(!Farm.Near(p.Pos,from+lane.Direction*nearest,StormHitRadius))continue;
                    if(along>first || (along==first && victim!=null && p.Id>=victim.Id))continue;
                    victim=p;
                    first=along;
                }
                if(victim==null)continue;
                s.Spent|=bit;
                Combat.HitWorker(victim,Pattern(phase).Damage);
            }
            if(s.Clock>=StormEnd(phase))
            {
                s.Active=false;
                b.Timer=phase==3?.92f:1.36f;
            }
            return true;
        }
    }
}
