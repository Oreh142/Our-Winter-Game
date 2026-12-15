using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class TrainRiders
    {
        public static float ReturnTime => GameRules.Current.Transport.ReturnTime;
        public static float RailOffset(int seat)=>seat switch {1=>-3.65f,2=>.24f,3=>-10.17f,_=>-14.02f};
        public static Vector3 Footboard(float trainX,int seat)=>new(trainX+RailOffset(seat),.74f,RailTrajectory.Track-1.79f);
        static float TrainX(WorldState w,int depot) => depot==w.DispatchDepot
            ? RailTrajectory.At(WorldQuery.TrainDuration-w.Dispatch).x : RailTrajectory.Platform;

        public const float Reach=3.88f;
        public static Vector3 Bar(WorldState w,int depot,int slot) => Footboard(TrainX(w,depot),slot);

        internal static RpcResult Board(RpcContext ctx,int depot,int slot)
        {
            var w=ctx.World;
            var p=ctx.Player;
            var frame=RailTrajectory.Station(w,depot);
            var point=Bar(w,depot,slot);
            var local=RailTrajectory.Relative(frame,p.Pos);
            if(local.z<15.2f||Abs(point.x)>14.9f||Farm.DistanceSq(point,local)>Reach*Reach||
               depot==w.DispatchDepot&&(w.Incursion>0||w.Dispatch>0&&w.Dispatch<WorldQuery.TrainDuration-4.2f))
                return RpcResult.Reject(Loc.Get("Train.RailUnavailable"));
            if(ctx.Occupied(depot,slot))return RpcResult.Reject(Loc.Get("Train.RailOccupied"));
            var result=ctx.Begin(depot,RailwayStation.Grab,slot,Loc.Get("Train.Grab"),Access.Rail);
            if(!result.Allowed||ctx.IsPreview)return result;
            p.Pos=RailTrajectory.Place(frame,point);
            p.Yaw=frame.Yaw;p.Pitch=p.FallTime=0;
            return RpcResult.Success();
        }

        internal static RpcResult Ride(RpcContext ctx,bool cargo)
        {
            var w=ctx.World;
            var p=ctx.Player;
            if(p.FallTime>0)return RpcResult.Reject("");
            if(cargo)
            {
                string message=FarmCommands.SendCargo(w,p,p.RailDepot,!ctx.IsPreview,out bool ok);
                return new RpcResult(ok,message);
            }
            var frame=RailTrajectory.Station(w,p.RailDepot);
            float x=RailTrajectory.Relative(frame,p.Pos).x;
            if(x>15)return RpcResult.Reject(Loc.Get("Train.PastPlatform"));
            if(ctx.IsPreview)return RpcResult.Allow(Loc.Get("Train.Disembark"));
            p.Exit();p.Pos=RailTrajectory.Place(frame,new Vector3(x,0,14.77f));
            p.Yaw=frame.Yaw;p.Pitch=4;
            return RpcResult.Success();
        }

        // The first part of the fall runs parallel to the freight car. Then
        // the last grip gives way, the boots slip sideways and gravity takes over.
        public static float RimX => Sqrt(Max(1,IslandPlots.Radius*IslandPlots.Radius-Pow(RailTrajectory.Track-1.79f,2)));
        public static float ReleaseAt(int seat)=>Sqrt((RimX-RailTrajectory.Platform-RailOffset(seat))/RailTrajectory.AccelerationFactor);
        public static Vector3 FallingBody(float t,int seat)
        {
            float release=Max(0,t-1.72f);
            float start=ReleaseAt(seat);
            float x=RimX+RailTrajectory.AccelerationFactor*(2*start+t)*t-.92f*release*release;
            return new Vector3(x,.74f-.39f*Min(t,1.72f)-4.9f*release*release,
                RailTrajectory.Track-1.79f-.44f*Min(t,1.72f)-2.14f*release);
        }
        internal static void TrackRiders(WorldState w,float dt)
        {
            foreach(var p in w.Workers){
                if(p.RailSeat==0)continue;
                var frame=RailTrajectory.Station(w,p.RailDepot);
                if(p.FallTime==0){
                    var local=Footboard(TrainX(w,p.RailDepot),p.RailSeat);
                    p.Pos=RailTrajectory.Place(frame,local);
                    if(local.x<RimX)continue;
                    p.FallTime=Max(.001f,WorldQuery.TrainDuration-w.Dispatch-ReleaseAt(p.RailSeat));
                }else p.FallTime+=dt;
                if(p.FallTime<ReturnTime){
                    p.Pos=RailTrajectory.Place(frame,FallingBody(Min(p.FallTime,3.2f),p.RailSeat));
                    continue;
                }
                p.Exit();p.FallTime=0;
                p.Hp=GameRules.Current.Workers.Health;p.Water=WorldQuery.WaterCapacity;p.HurtCd=GameRules.Current.World.RespawnProtection;p.Respawn=0;
                p.Yaw=0;p.Pitch=14;p.Pos=Farm.Spawn;
            }
        }

    }
}
