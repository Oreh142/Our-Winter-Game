using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // A short-lived event, not a stream of per-fish transforms. An id also
    // identifies the sound edge on each client, including the driver.
    [Serializable,ReplicatedEntity]
    public sealed partial class HornBlast
    {
        [EntityId] public int Id;
        [Replicated] private int _Car;
        [Replicated] private Vector3 _Origin;
        [Replicated] private float _Start;
        [Replicated] private ulong _Frightened;
        public float Age(WorldState w)=>w.Time>=Start?w.Time-Start:w.Time+WorldQuery.DayLength-Start;
    }

    public static class CarHorn
    {
        static TransportRules Rules=>GameRules.Current.Transport;
        [ServerRpc(Access=Access.Flying|Access.Line)]
        internal static RpcResult Honk(RpcContext ctx)
        {
            var w=ctx.World;
            var p=ctx.Player;
            if(!p.Flying||p.Car<=0||p.Car>w.Cars.Count||p.Passenger||CrewActions.Driver(w,p.Car)!=p)
                return RpcResult.Reject("");
            foreach(var previous in w.Horns)
                if(previous.Car==p.Car&&previous.Age(w)<Rules.HornInterval)return RpcResult.Reject("");
            if(!ctx.IsPreview)
            {
                var call=new HornBlast {Id=++w.NextId,Origin=p.Pos,Car=p.Car,Start=w.Time};
                for(int i=1;i<=SkyFishing.SchoolSize;i++)
                {
                    if(!SkyFishing.InSky(w,i)||SkyFishing.Angler(w,i)!=null||Fleeing(w,i))continue;
                    if((SkyFishing.Orbit(w,i,0)-p.Pos).sqrMagnitude<=Rules.HornRange*Rules.HornRange)
                        call.Frightened|=1UL<<i;
                }
                w.Horns.Add(call);
            }
            return RpcResult.Success();
        }

        internal static void Tick(WorldState w)
        {
            for(int i=w.Horns.Count-1;i>=0;i--)
                if(w.Horns[i].Age(w)>=Max(Rules.HornInterval,Rules.HornRecovery))w.Horns.RemoveAt(i);
        }

        static HornBlast Source(WorldState w,int id)
        {
            foreach(var call in w.Horns)
                if((call.Frightened&(1UL<<id))!=0&&call.Age(w)<Rules.HornRecovery)return call;
            return null;
        }
        public static bool Fleeing(WorldState w,int id)=>Source(w,id)!=null;

        internal static Vector3 Scatter(WorldState w,int id,float advance)
        {
            var call=Source(w,id);
            if(call==null)return Vector3.zero;
            float elapsed=call.Age(w);
            float t=Clamp01((elapsed+advance)/Rules.HornRecovery);
            var away=SkyFishing.Orbit(w,id,-elapsed)-call.Origin;
            var split=new Vector3(Cos(2.4f*id),.55f,Sin(2.4f*id));
            var heading=(away.normalized+.58f*split).normalized;
            float burst=SmoothStep(0,1,t/.21f)*(1-SmoothStep(0,1,(t-.26f)/.74f));
            return heading*(SkyFishing.Giant(id)?8:12)*burst;
        }
    }
}
