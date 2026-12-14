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
        internal static void Stow(Worker p){p.WellId=0;p.Depth=0;p.FullBucket=false;}
        internal static string StartWell(WorldState w,Worker p,Site s,bool act,out bool ok){
            ok=false;
            if(AtWell(w,s.Id)!=null)return "Колодец занят";
            ok=true;
            if(!act)return "Крутить ворот";
            Stow(p);p.WellId=s.Id;
            return "";
        }
        internal static string Winch(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok){
            ok=false;
            if(p.WellId==0)return "Подойдите к колодцу";
            if(cmd.Action==Verb.Cancel){ok=true;if(act)Stow(p);return "";}
            if(cmd.Action!=Verb.Winch||cmd.Target is < -90 or >90)return "Сначала отпустите ворот";
            ok=true;
            if(!act)return "";
            p.Depth=Mathf.Clamp(p.Depth+cmd.Target,0,WellTurns);
            if(p.Depth>=WellTurns)p.FullBucket=true;
            if(p.Depth>0||!p.FullBucket)return "";
            int units=WorldQuery.WaterCapacity-p.Water;
            Stow(p);p.Water=WorldQuery.WaterCapacity;
            Progression.Earn(w,Discipline.Field,Mathf.Max(0,units),p);
            return "Вода   +"+units;
        }
    }
}
