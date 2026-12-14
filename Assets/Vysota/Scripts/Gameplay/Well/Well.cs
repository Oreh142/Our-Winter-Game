using UnityEngine;

namespace Vysota
{
    public static class WellWinch
    {
        public static int WellTurns => GameRules.Current.Water.WellTurns;
        public static Worker AtWell(WorldState w,int id){
            foreach(var p in w.Workers)if(p.WellId==id)return p;
            return null;
        }
        internal static void Stow(Worker p){p.Exit();p.Depth=0;p.FullBucket=false;}
        internal static string Winch(WorldState w,Worker p,int degrees,bool act,out bool ok){
            ok=false;
            if(p.WellId==0)return Loc.Get("Well.Approach");
            if(degrees is < -90 or >90)return Loc.Get("Worker.ReleaseWinch");
            ok=true;
            if(!act)return "";
            p.Depth=Mathf.Clamp(p.Depth+degrees,0,WellTurns);
            if(p.Depth>=WellTurns)p.FullBucket=true;
            if(p.Depth>0||!p.FullBucket)return "";
            int units=WorldQuery.WaterCapacity-p.Water;
            Stow(p);p.Water=WorldQuery.WaterCapacity;
            Progression.Earn(w,Discipline.Field,Mathf.Max(0,units),p);
            return Loc.Get("Well.Gain")+units;
        }

    }
}
