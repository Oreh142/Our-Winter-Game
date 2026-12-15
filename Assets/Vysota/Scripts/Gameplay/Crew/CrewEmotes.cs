using UnityEngine;

namespace Vysota
{
    public enum EmoteId : byte { None, Cinema, Salute, Like, Call, Tecktonik, Gallop }

    public static class CrewEmotes
    {
        public const int Count=(int)EmoteId.Gallop;
        public static bool Dance(EmoteId id)=>id is EmoteId.Tecktonik or EmoteId.Gallop;
        public static float Duration(EmoteId id)=>Dance(id)?GameRules.Current.World.DanceSeconds:GameRules.Current.World.GestureSeconds;
        public static bool Available(Worker p)=>p.Hp>0&&p.Activity==0&&p.FallTime<=0&&p.DropSpeed<=0&&
            p.Snag==0&&p.HookedBy==0&&!p.Reeling&&p.Hook==0&&p.AttackCd<=0;
        public static bool Playing(Worker p)=>p.Emote is >0 and <=Count&&Available(p);

        [ServerRpc]
        internal static RpcResult PerformEmote(RpcContext ctx,int choice)
        {
            var p=ctx.Player;
            if(choice<0||choice>Count||choice!=0&&!Available(p))return RpcResult.Reject("");
            if(!ctx.IsPreview)
            {
                p.Emote=(byte)choice;
                p.EmoteTime=0;
                p.DanceOrigin=Dance((EmoteId)choice)?p.Pos:null;
            }
            return RpcResult.Success();
        }

        internal static void Stop(Worker p)
        {
            p.Emote=0;p.EmoteTime=0;p.DanceOrigin=null;
        }

        internal static void Tick(Worker p,float dt)
        {
            if(p.Emote==0)return;
            var id=(EmoteId)p.Emote;
            // The command cancels even when walking against a wall. Also check
            // actual displacement on the host if a guest omits the command.
            if(!Playing(p)||p.EmoteTime+dt>=Duration(id)||
               Dance(id)&&(p.Pos-(p.DanceOrigin??=p.Pos)).sqrMagnitude>.0025f)
                Stop(p);
            else p.EmoteTime+=dt;
        }
    }
}
