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
        internal static string Winch(WorldState w,Worker p,bool cancel,int degrees,bool act,out bool ok){
            ok=false;
            if(p.WellId==0)return "Подойдите к колодцу";
            if(cancel){ok=true;if(act)Stow(p);return "";}
            if(degrees is < -90 or >90)return "Сначала отпустите ворот";
            ok=true;
            if(!act)return "";
            p.Depth=Mathf.Clamp(p.Depth+degrees,0,WellTurns);
            if(p.Depth>=WellTurns)p.FullBucket=true;
            if(p.Depth>0||!p.FullBucket)return "";
            int units=WorldQuery.WaterCapacity-p.Water;
            Stow(p);p.Water=WorldQuery.WaterCapacity;
            Progression.Earn(w,Discipline.Field,Mathf.Max(0,units),p);
            return "Вода   +"+units;
        }

        [ServerRpc(Access = Access.Well, Batch = true)]
        internal static RpcResult Winch(RpcContext ctx, int degrees)
        {
            string message = Winch(ctx.World, ctx.Player, false, degrees, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
