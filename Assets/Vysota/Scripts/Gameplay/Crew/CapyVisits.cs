using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class CapyVisits
    {
        static WorldRules Rules=>GameRules.Current.World;
        public static float Length=>Rules.CapyFlight*2+Rules.CapyStay;
        public static bool Visiting(WorldState w)=>w.CapySpot!=Vector3.zero;

        // Reuse the meadow exclusions, leaving enough room for two small floats.
        // Try close to the crew first. A busy farm may have no safe landing.
        static Vector3 Landing(WorldState w)
        {
            uint hash=Meadow.Hash(w.Seed,w.Day*4096+FloorToInt(w.Time));
            var center=Farm.Spawn;
            if(w.Workers.Count>0)
            {
                var p=w.Workers[(int)(hash%(uint)w.Workers.Count)];
                if(!p.Flying&&!p.OnBus&&p.Hp>0&&p.Pos.magnitude<IslandPlots.Radius)
                    center=new Vector3(p.Pos.x,0,p.Pos.z);
            }
            float angle=hash%360*Deg2Rad;
            for(int i=0;i<96;i++,angle+=2.39996f)
            {
                var at=(i<48?center:Vector3.zero)+new Vector3(Cos(angle),0,Sin(angle))*
                    (i<48?5+i*.21f:6+(i-48)*.64f);
                if(!Meadow.ClearGround(w,at))continue;
                bool bush=false;
                for(int j=0;j<Meadow.Count;j++)
                    if(Meadow.At(w,j)==Cover.Bush&&Farm.Near(Meadow.Point(w.Seed,j),at,2))
                    {bush=true;break;}
                if(!bush)return at;
            }
            return default;
        }

        internal static void Tick(WorldState w,float dt)
        {
            w.CapyClock+=dt;
            if(!Visiting(w))
            {
                if(w.CapyClock<Rules.CapyFirst)return;
                w.CapySpot=Landing(w);
                w.CapyClock=Visiting(w)?0:Rules.CapyFirst-Min(Rules.CapyFirst,15);
                return;
            }
            // Leave early if somebody builds here. Visitors never reserve space.
            float lift=Rules.CapyFlight+Rules.CapyStay;
            if(w.CapyClock<lift&&IslandPlan.Blocked(w,w.CapySpot,1.52f))w.CapyClock=lift;
            if(w.CapyClock<Length)return;
            w.CapySpot=default;
            float variation=.82f+.36f*(Meadow.Hash(w.Seed,w.Day*512+FloorToInt(w.Time))%101)/100;
            w.CapyClock=Rules.CapyFirst-Rules.CapyInterval*variation;
        }
    }
}
