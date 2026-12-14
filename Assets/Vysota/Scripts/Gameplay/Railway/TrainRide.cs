using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class TrainRiders
    {
        public static float ReturnTime => GameRules.Current.Transport.ReturnTime;
        public static float RailOffset(int seat)=>seat switch {1=>-3.65f,2=>.24f,3=>-10.17f,_=>-14.02f};
        public static Vector3 Footboard(float trainX,int seat)=>new(trainX+RailOffset(seat),.74f,RailTrajectory.Track-1.79f);
        static float TrainX(WorldState w)=>RailTrajectory.At(WorldQuery.TrainDuration-w.Dispatch).x;

        public static int ClosestBar(WorldState w,Worker p)
        {
            if(p.Flying||p.Seat!=0||p.RailSeat!=0||p.Pos.z<15.2f||w.Incursion>0||
               w.Dispatch>0&&w.Dispatch<WorldQuery.TrainDuration-4.2f)return 0;
            float x=TrainX(w);
            int chosen=0;
            float best=3.88f*3.88f;
            for(int n=1;n<=4;n++){
                var point=Footboard(x,n);
                if(Abs(point.x)>14.9f)continue;
                float d=Farm.DistanceSq(p.Pos,point);
                if(d>best)continue;
                bool busy=false;
                foreach(var q in w.Workers)if(q.RailSeat==n){busy=true;break;}
                if(!busy){best=d;chosen=n;}
            }
            return chosen;
        }

        internal static string RideTrain(WorldState w,Worker p,bool cargo,bool act,out bool ok)
        {
            ok=false;
            if(p.FallTime>0)return "";
            if(p.RailSeat>0&&cargo&&w.Dispatch<=0)return FarmCommands.SendCargo(w,p,act,out ok);
            if(cargo)return "Сначала сойдите с поезда";
            if(p.RailSeat>0){
                if(p.Pos.x>15)return "Платформа позади";
                ok=true;
                if(act){
                    p.RailSeat=0;p.Pos=new Vector3(p.Pos.x,0,14.77f);
                    p.Yaw=0;p.Pitch=4;
                }
                return act?"":"Сойти на платформу";
            }
            int free=ClosestBar(w,p);
            if(free==0)return "Нет свободного поручня рядом";
            ok=true;
            if(act){
                p.RailSeat=free;p.Pos=Footboard(TrainX(w),free);
                p.Yaw=p.Pitch=p.FallTime=0;
            }
            return act?"":"Зацепиться за поручень";
        }

        // The first part of the fall runs parallel to the freight car. Then
        // the last grip gives way, the boots slip sideways and gravity takes over.
        public static float ReleaseAt(int seat)=>Sqrt((32-RailTrajectory.Platform-RailOffset(seat))/RailTrajectory.AccelerationFactor);
        public static Vector3 FallingBody(float t,int seat)
        {
            float release=Max(0,t-1.72f);
            float start=ReleaseAt(seat);
            float x=32+RailTrajectory.AccelerationFactor*(2*start+t)*t-.92f*release*release;
            return new Vector3(x,.74f-.39f*Min(t,1.72f)-4.9f*release*release,
                RailTrajectory.Track-1.79f-.44f*Min(t,1.72f)-2.14f*release);
        }
        internal static void TrackRiders(WorldState w,float dt)
        {
            foreach(var p in w.Workers){
                if(p.RailSeat==0)continue;
                if(p.FallTime==0){
                    p.Pos=Footboard(TrainX(w),p.RailSeat);
                    if(p.Pos.x<32)continue;
                    p.FallTime=Max(.001f,WorldQuery.TrainDuration-w.Dispatch-ReleaseAt(p.RailSeat));
                }else p.FallTime+=dt;
                if(p.FallTime<ReturnTime){
                    p.Pos=FallingBody(Min(p.FallTime,3.2f),p.RailSeat);
                    continue;
                }
                p.RailSeat=0;p.FallTime=0;
                p.Hp=GameRules.Current.Workers.Health;p.Water=WorldQuery.WaterCapacity;p.HurtCd=GameRules.Current.World.RespawnProtection;p.Respawn=0;
                p.Yaw=0;p.Pitch=14;p.Pos=Farm.Spawn;
            }
        }

        [ServerRpc(Access = Access.Crew | Access.Rail)]
        internal static RpcResult Rail(RpcContext ctx)
        {
            string message = RideTrain(ctx.World, ctx.Player, false, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
