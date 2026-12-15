using UnityEngine;

namespace Vysota
{
    public static class WorldQuery
    {
        public static float Grid => GameRules.Current.World.Grid;
        public static float Reach => GameRules.Current.World.Reach;
        public static float AttackReach => GameRules.Current.World.AttackReach;
        public static float DayLength => GameRules.Current.World.DayLength;
        public static float SunsetAt => GameRules.Current.World.SunsetAt;
        public static float NightAt => GameRules.Current.World.NightAt;
        public static float TrainDuration => GameRules.Current.World.TrainDuration;
        public static int WaterCapacity => GameRules.Current.World.WaterCapacity;
        public static int MaxSickle => GameRules.Current.World.MaxSickle;
        public static readonly Vector3 Well=new Vector3(-5,0,2), Depot=new Vector3(0,0,17);
        public static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x/Grid)*Grid,0,Mathf.Round(p.z/Grid)*Grid);
        public static Worker Player(WorldState w,ulong id)
        {
            foreach (var p in w.Workers) if(p.Id==id) return p;
            return null;
        }
        public static Site FindSite(WorldState w,int id)
        {
            foreach (var s in w.Sites) if(s.Id==id) return s;
            return null;
        }
        public static Site Nearest(WorldState w,SiteKind kind,Vector3 at)
        {
            Site result=null;
            float best=float.PositiveInfinity;
            foreach(var s in w.Sites)
            {
                if(s.Kind!=kind)continue;
                var d=(s.Pos-at).sqrMagnitude;
                if(d<best){best=d;result=s;}
            }
            return result;
        }
        public static Beast FindBeast(WorldState w,int id)
        {
            foreach (var b in w.Beasts) if(b.Id==id) return b;
            return null;
        }
        public static bool Boss(BeastKind kind) => kind==BeastKind.Bell || kind==BeastKind.Reaper || kind==BeastKind.Leviathan || kind==BeastKind.Vacuum;
    }
}
